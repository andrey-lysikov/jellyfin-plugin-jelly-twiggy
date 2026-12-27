using System.Security.Claims;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.JellyTwiggy.Storage;
using MediaBrowser.Common.Extensions;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.TV;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyTwiggy.Api;

/// <summary>Provides native Jellyfin DTOs for the combined web home row.</summary>
[ApiController]
[Route("JellyTwiggy/CombinedWatching")]
[Authorize]
public class CombinedWatchingController : ControllerBase
{
    private const string AdministratorRole = "Administrator";
    private static readonly HomeSectionType[] DefaultSections =
    [
        HomeSectionType.SmallLibraryTiles,
        HomeSectionType.Resume,
        HomeSectionType.ResumeAudio,
        HomeSectionType.ResumeBook,
        HomeSectionType.LiveTv,
        HomeSectionType.NextUp,
        HomeSectionType.LatestMedia,
        HomeSectionType.None,
        HomeSectionType.None,
        HomeSectionType.None
    ];

    private readonly IUserManager _userManager;
    private readonly ILibraryManager _libraryManager;
    private readonly ITVSeriesManager _tvSeriesManager;
    private readonly IDtoService _dtoService;
    private readonly IUserDataManager _userDataManager;
    private readonly IDisplayPreferencesManager _displayPreferences;
    private readonly UserSettingsStore _settings;

    /// <summary>Initializes a new instance of the <see cref="CombinedWatchingController"/> class.</summary>
    public CombinedWatchingController(
        IUserManager userManager,
        ILibraryManager libraryManager,
        ITVSeriesManager tvSeriesManager,
        IDtoService dtoService,
        IUserDataManager userDataManager,
        IDisplayPreferencesManager displayPreferences,
        UserSettingsStore settings)
    {
        _userManager = userManager;
        _libraryManager = libraryManager;
        _tvSeriesManager = tvSeriesManager;
        _dtoService = dtoService;
        _userDataManager = userDataManager;
        _displayPreferences = displayPreferences;
        _settings = settings;
    }

    /// <summary>Gets resumable items followed by Next Up, or the native Resume result when combining is unavailable.</summary>
    [HttpGet("Items")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<QueryResult<BaseItemDto>> GetItems(
        [FromQuery] Guid? userId,
        [FromQuery] int limit = 12,
        [FromQuery] ItemFields[]? fields = null,
        [FromQuery] bool enableImages = true,
        [FromQuery] int? imageTypeLimit = null,
        [FromQuery] ImageType[]? enableImageTypes = null,
        [FromQuery] bool enableUserData = true,
        [FromQuery] int maxDaysForNextUp = 365,
        [FromQuery] bool enableRewatching = false)
    {
        var callerId = GetCallerId();
        if (!CanAccessUser(callerId, userId))
        {
            return Forbid();
        }
        var user = _userManager.GetUserById(callerId ?? userId ?? Guid.Empty);
        if (user is null)
        {
            return NotFound();
        }

        var settings = _settings.Get(user.Id);
        var effectiveLimit = Math.Clamp(limit, 1, 48);
        var dtoOptions = CreateOptions(fields, enableImages, imageTypeLimit, enableImageTypes, enableUserData);
        var resumeItems = QueryResume(user, effectiveLimit, dtoOptions, settings.HideWatchedFromResume);
        if (!settings.MergeNextUpIntoResume || !BothSections(user.Id))
        {
            return ToResult(resumeItems.Take(effectiveLimit), dtoOptions, user.Id);
        }

        var nextUpItems = QueryNextUp(
            user.Id,
            effectiveLimit,
            dtoOptions,
            DateTime.UtcNow.AddDays(-Math.Clamp(maxDaysForNextUp, 0, 3650)),
            enableRewatching,
            false);
        var seenIds = new HashSet<Guid>();
        var resumeSeries = resumeItems.OfType<Episode>()
            .Select(episode => episode.SeriesId)
            .Where(id => id != Guid.Empty)
            .ToHashSet();
        var items = resumeItems.Where(item => seenIds.Add(item.Id)).ToList();
        items.AddRange(nextUpItems.Where(item => seenIds.Add(item.Id)
            && (item is not Episode episode || episode.SeriesId == Guid.Empty || !resumeSeries.Contains(episode.SeriesId))));
        return ToResult(items.Take(effectiveLimit), dtoOptions, user.Id);
    }

    /// <summary>Suppresses the native Next Up row, or returns its normal result when combining is unavailable.</summary>
    [HttpGet("Empty")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<QueryResult<BaseItemDto>> GetEmpty(
        [FromQuery] Guid? userId,
        [FromQuery] int limit = 24,
        [FromQuery] ItemFields[]? fields = null,
        [FromQuery] bool enableImages = true,
        [FromQuery] int? imageTypeLimit = null,
        [FromQuery] ImageType[]? enableImageTypes = null,
        [FromQuery] bool enableUserData = true,
        [FromQuery] DateTime? nextUpDateCutoff = null,
        [FromQuery] bool enableResumable = true,
        [FromQuery] bool enableRewatching = false)
    {
        var callerId = GetCallerId();
        if (!CanAccessUser(callerId, userId))
        {
            return Forbid();
        }
        var user = _userManager.GetUserById(callerId ?? userId ?? Guid.Empty);
        if (user is null)
        {
            return NotFound();
        }

        var dtoOptions = CreateOptions(fields, enableImages, imageTypeLimit, enableImageTypes, enableUserData);
        var settings = _settings.Get(user.Id);
        if (settings.MergeNextUpIntoResume && BothSections(user.Id))
        {
            return ToResult([], dtoOptions, user.Id);
        }

        var items = QueryNextUp(
            user.Id,
            Math.Clamp(limit, 1, 48),
            dtoOptions,
            nextUpDateCutoff ?? DateTime.MinValue,
            enableRewatching,
            enableResumable);
        return ToResult(items, dtoOptions, user.Id);
    }

    private IReadOnlyList<BaseItem> QueryResume(Jellyfin.Database.Implementations.Entities.User user, int limit, DtoOptions options, bool hideWatched)
    {
        return _libraryManager.GetItemsResult(new InternalItemsQuery(user)
        {
            OrderBy = [(ItemSortBy.DatePlayed, SortOrder.Descending)],
            IsResumable = true,
            Limit = limit,
            MediaTypes = [MediaType.Video],
            Recursive = true,
            EnableTotalRecordCount = false,
            DtoOptions = options,
            IsVirtualItem = false,
            CollapseBoxSetItems = false,
            IncludeOwnedItems = true
        }).Items.Where(item => !hideWatched || _userDataManager.GetUserData(user, item)?.Played != true).ToList();
    }

    private IReadOnlyList<BaseItem> QueryNextUp(Guid userId, int limit, DtoOptions options, DateTime cutoff, bool rewatching, bool resumable)
    {
        var user = _userManager.GetUserById(userId);
        return _tvSeriesManager.GetNextUp(new NextUpQuery
        {
            User = user,
            Limit = limit,
            EnableTotalRecordCount = false,
            EnableResumable = resumable,
            EnableRewatching = rewatching,
            NextUpDateCutoff = cutoff
        }, options).Items;
    }

    private QueryResult<BaseItemDto> ToResult(IEnumerable<BaseItem> items, DtoOptions options, Guid userId)
    {
        var user = _userManager.GetUserById(userId);
        var dtos = _dtoService.GetBaseItemDtos(items.ToArray(), options, user);
        return new QueryResult<BaseItemDto>
        {
            Items = dtos,
            TotalRecordCount = dtos.Count,
            StartIndex = 0
        };
    }

    private bool BothSections(Guid userId)
    {
        var preferences = _displayPreferences.GetDisplayPreferences(userId, "usersettings".GetMD5(), "emby");
        var configured = new Dictionary<int, HomeSectionType>();
        foreach (var section in preferences.HomeSections)
        {
            configured[section.Order] = section.Type;
        }
        var resume = false;
        var nextUp = false;
        for (var index = 0; index < DefaultSections.Length; index++)
        {
            var section = configured.GetValueOrDefault(index, DefaultSections[index]);
            resume = resume || section == HomeSectionType.Resume;
            nextUp = nextUp || section == HomeSectionType.NextUp;
        }
        return resume && nextUp;
    }

    private static DtoOptions CreateOptions(ItemFields[]? fields, bool images, int? imageLimit, ImageType[]? imageTypes, bool userData)
    {
        var options = new DtoOptions { Fields = fields ?? [], EnableImages = images, EnableUserData = userData };
        if (imageLimit.HasValue)
        {
            options.ImageTypeLimit = imageLimit.Value;
        }
        if (imageTypes is not null)
        {
            options.ImageTypes = imageTypes;
        }
        return options;
    }

    private bool CanAccessUser(Guid? callerId, Guid? requestedId)
    {
        return !callerId.HasValue || !requestedId.HasValue || callerId == requestedId || User.IsInRole(AdministratorRole);
    }

    private Guid? GetCallerId()
    {
        var value = User.FindFirstValue("Jellyfin-UserId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}
