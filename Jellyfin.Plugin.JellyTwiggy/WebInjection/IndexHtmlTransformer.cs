namespace Jellyfin.Plugin.JellyTwiggy.WebInjection;

/// <summary>Payload passed by File Transformation to the callback; it deserializes <c>{ "contents": "..." }</c> into this type.</summary>
public class TransformationPayload
{
    /// <summary>Gets or sets the current file contents.</summary>
    public string? Contents { get; set; }
}

/// <summary>Adds the Jelly Twiggy client scripts to jellyfin-web's index.html.</summary>
public static class IndexHtmlTransformer
{
    private const string ScriptMarker = "plugin=\"JellyTwiggy\"";
    private const string CombinedMarker = "plugin=\"JellyTwiggyCombinedWatching\"";

    /// <summary>File Transformation callback: adds the early API interceptor and the regular client entry point.</summary>
    public static string Transform(TransformationPayload payload)
    {
        var html = payload.Contents ?? string.Empty;
        if (!html.Contains(CombinedMarker, StringComparison.Ordinal))
        {
            var head = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
            var headEnd = head >= 0 ? html.IndexOf('>', head) : -1;
            if (headEnd >= 0)
            {
                // Parser-blocking on purpose: jellyfin-web must see the patched fetch from its first API call.
                var tag = $"<script {CombinedMarker} src=\"../JellyTwiggy/client/js/combined-watching.js?v={Plugin.ClientCacheKey}\"></script>\n";
                html = html.Insert(headEnd + 1, tag);
            }
        }

        if (!html.Contains(ScriptMarker, StringComparison.Ordinal))
        {
            var bodyClose = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            if (bodyClose >= 0)
            {
                // Relative to /web/index.html, so it also works when Jellyfin runs under a base URL.
                var tag = $"<script {ScriptMarker} src=\"../JellyTwiggy/client/js/jelly-twiggy.js?v={Plugin.ClientCacheKey}\" defer></script>\n";
                html = html.Insert(bodyClose, tag);
            }
        }

        return html;
    }
}
