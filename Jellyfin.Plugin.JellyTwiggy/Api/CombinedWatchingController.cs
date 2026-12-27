using System.Security.Claims;
using Jellyfin.Api.ModelBinders;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.JellyTwiggy.Storage;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.TV;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyTwiggy.Api;

/// <summary>Provides native Jellyfin DTOs for the combined web home row.</summary>
[ApiController]
[Route("JellyTwiggy/CombinedWatching")]
[Authorize]
public class CombinedWatchingController : ControllerBase
{
    private const string AdministratorRole = "Administrator";

    private readonly IUserManager _userManager;
    private readonly ILibraryManager _libraryManager;
    private readonly ITVSeriesManager _tvSeriesManager;
    private readonly IDtoService _dtoService;
    private readonly IUserDataManager _userDataManager;
    private readonly UserSettingsStore _settings;

    /// <summary>Initializes a new instance of the <see cref="CombinedWatchingController"/> class.</summary>
    public CombinedWatchingController(
        IUserManager userManager,
        ILibraryManager libraryManager,
        ITVSeriesManager tvSeriesManager,
        IDtoService dtoService,
        IUserDataManager userDataManager,
        UserSettingsStore settings)
    {
        _userManager = userManager;
        _libraryManager = libraryManager;
        _tvSeriesManager = tvSeriesManager;
        _dtoService = dtoService;
        _userDataManager = userDataManager;
        _settings = settings;
    }

    /// <summary>Gets resumable items followed by Next Up, deduplicated by item and series.</summary>
    [HttpGet("Items")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<QueryResult<BaseItemDto>> GetItems(
        [FromQuery] Guid? userId,
        [FromQuery] int limit = 12,
        [FromQuery, ModelBinder(typeof(CommaDelimitedCollectionModelBinder))] ItemFields[]? fields = null,
        [FromQuery] bool enableImages = true,
        [FromQuery] int? imageTypeLimit = null,
        [FromQuery, ModelBinder(typeof(CommaDelimitedCollectionModelBinder))] ImageType[]? enableImageTypes = null,
        [FromQuery] bool enableUserData = true,
        [FromQuery] int maxDaysForNextUp = 365,
        [FromQuery] bool enableRewatching = false)
    {
        var callerId = GetCallerId();
        if (callerId.HasValue && userId.HasValue && callerId.Value != userId.Value
            && !User.IsInRole(AdministratorRole))
        {
            return Forbid();
        }

        var resolvedUserId = callerId ?? userId;
        if (resolvedUserId is null || resolvedUserId == Guid.Empty)
        {
            return BadRequest();
        }

        var user = _userManager.GetUserById(resolvedUserId.Value);
        if (user is null)
        {
            return NotFound();
        }

        var settings = _settings.Get(user.Id);
        if (!settings.MergeNextUpIntoResume)
        {
            return Empty();
        }

        var effectiveLimit = Math.Clamp(limit, 1, 48);
        var dtoOptions = new DtoOptions { Fields = fields ?? [] };
        dtoOptions.EnableImages = enableImages;
        dtoOptions.EnableUserData = enableUserData;
        if (imageTypeLimit.HasValue)
        {
            dtoOptions.ImageTypeLimit = imageTypeLimit.Value;
        }
        if (enableImageTypes is not null)
        {
            dtoOptions.ImageTypes = enableImageTypes;
        }

        var resumeResult = _libraryManager.GetItemsResult(new InternalItemsQuery(user)
        {
            OrderBy = [(ItemSortBy.DatePlayed, SortOrder.Descending)],
            IsResumable = true,
            Limit = effectiveLimit,
            MediaTypes = [MediaType.Video],
            Recursive = true,
            EnableTotalRecordCount = false,
            DtoOptions = dtoOptions,
            IsVirtualItem = false,
            CollapseBoxSetItems = false,
            IncludeOwnedItems = true
        });

        var resumeItems = resumeResult.Items
            .Where(item => !settings.HideWatchedFromResume || _userDataManager.GetUserData(user, item)?.Played != true)
            .ToList();
        var nextUpResult = _tvSeriesManager.GetNextUp(new NextUpQuery
        {
            User = user,
            Limit = effectiveLimit,
            EnableTotalRecordCount = false,
            EnableResumable = false,
            EnableRewatching = enableRewatching,
            NextUpDateCutoff = DateTime.UtcNow.AddDays(-Math.Clamp(maxDaysForNextUp, 0, 3650))
        }, dtoOptions);

        var seenIds = new HashSet<Guid>();
        var resumeSeries = resumeItems.OfType<Episode>()
            .Select(episode => episode.SeriesId)
            .Where(id => id != Guid.Empty)
            .ToHashSet();
        var items = resumeItems.Where(item => seenIds.Add(item.Id)).ToList();
        items.AddRange(nextUpResult.Items.Where(item => seenIds.Add(item.Id)
            && (item is not Episode episode || episode.SeriesId == Guid.Empty || !resumeSeries.Contains(episode.SeriesId))));

        var dtos = _dtoService.GetBaseItemDtos(items.Take(effectiveLimit).ToArray(), dtoOptions, user);
        return new QueryResult<BaseItemDto>
        {
            Items = dtos,
            TotalRecordCount = dtos.Count,
            StartIndex = 0
        };
    }

    /// <summary>Returns an empty native query result for the suppressed Next Up row.</summary>
    [HttpGet("Empty")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<QueryResult<BaseItemDto>> Empty()
    {
        return new QueryResult<BaseItemDto>
        {
            Items = [],
            TotalRecordCount = 0,
            StartIndex = 0
        };
    }

    private Guid? GetCallerId()
    {
        var value = User.FindFirstValue("Jellyfin-UserId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}
