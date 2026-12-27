// Runs before jellyfin-web: its native rows render the server-side combined result or native fallbacks.
(function () {
    'use strict';

    if (window.JellyTwiggyCombinedWatching) {
        return;
    }

    const nativeFetch = window.fetch;
    const nativeOpen = XMLHttpRequest.prototype.open;

    function urlOf(input) {
        if (typeof input === 'string') {
            return input;
        }
        if (input instanceof URL) {
            return input.href;
        }
        return input?.url || '';
    }

    function kindOf(value) {
        const url = new URL(value, window.location.href);
        if (/\/UserItems\/Resume$/i.test(url.pathname) || /\/Users\/[^/]+\/Items\/Resume$/i.test(url.pathname)) {
            return 'resume';
        }
        if (/\/Shows\/NextUp$/i.test(url.pathname)) {
            return 'nextup';
        }
        return null;
    }

    function userId(url) {
        return url.searchParams.get('userId')
            || url.pathname.match(/\/Users\/([^/]+)\/Items\/Resume$/i)?.[1]
            || null;
    }

    function endpoint(url, path) {
        return url.pathname.replace(/\/(?:UserItems\/Resume|Users\/[^/]+\/Items\/Resume|Shows\/NextUp)$/i, path);
    }

    function localSetting(id, name) {
        try {
            return localStorage.getItem(`${id}-${name}`);
        } catch {
            return null;
        }
    }

    function rewrite(value, kind) {
        const url = new URL(value, window.location.href);
        const id = userId(url);
        url.pathname = endpoint(url, kind === 'nextup'
            ? '/JellyTwiggy/CombinedWatching/Empty'
            : '/JellyTwiggy/CombinedWatching/Items');
        if (!url.searchParams.has('userId') && id) {
            url.searchParams.set('userId', id);
        }
        if (kind === 'resume') {
            const days = Number.parseInt(localSetting(id, 'maxDaysForNextUp') || '365', 10);
            url.searchParams.set('maxDaysForNextUp', String(Number.isFinite(days) ? days : 365));
            url.searchParams.set('enableRewatching', localSetting(id, 'enableRewatchingInNextUp') === 'true' ? 'true' : 'false');
        }
        return url.href;
    }

    window.fetch = function (input, options) {
        const value = urlOf(input);
        const kind = kindOf(value);
        const url = new URL(value, window.location.href);
        if (!kind || !userId(url)) {
            return nativeFetch.apply(this, arguments);
        }

        const rewritten = rewrite(url.href, kind);
        if (typeof input === 'string' || input instanceof URL) {
            return nativeFetch.call(this, rewritten, options);
        }
        return nativeFetch.call(this, new Request(rewritten, input), options);
    };

    XMLHttpRequest.prototype.open = function (method, url) {
        if (typeof url === 'string') {
            const parsed = new URL(url, window.location.href);
            const kind = kindOf(parsed.href);
            if (kind && userId(parsed)) {
                arguments[1] = rewrite(parsed.href, kind);
            }
        }
        return nativeOpen.apply(this, arguments);
    };

    window.JellyTwiggyCombinedWatching = {
        clear() {}
    };
})();
