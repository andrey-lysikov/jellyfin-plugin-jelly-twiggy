// Runs before jellyfin-web: its native Resume row renders the combined server result.
(function () {
    'use strict';

    if (window.JellyTwiggyCombinedWatching) {
        return;
    }

    const DEFAULT_SECTIONS = ['smalllibrarytiles', 'resume', 'resumeaudio', 'resumebook', 'livetv', 'nextup', 'latestmedia', 'none', 'none', 'none'];
    const states = new Map();
    const enabledUsers = new Map();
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
        const fromQuery = url.searchParams.get('userId');
        if (fromQuery) {
            return fromQuery;
        }
        return url.pathname.match(/\/Users\/([^/]+)\/Items\/Resume$/i)?.[1] || null;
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

    function bothSections(preferences, id) {
        const custom = preferences?.CustomPrefs;
        let resume = false;
        let nextUp = false;
        for (let index = 0; index < DEFAULT_SECTIONS.length; index++) {
            const name = `homesection${index}`;
            let section = custom ? custom[name] : localSetting(id, name);
            section = section || DEFAULT_SECTIONS[index];
            if (section === 'folders') {
                section = DEFAULT_SECTIONS[0];
            }
            resume = resume || section === 'resume';
            nextUp = nextUp || section === 'nextup';
        }
        return resume && nextUp;
    }

    function request(url, headers) {
        return nativeFetch.call(window, url, {
            method: 'GET',
            headers,
            credentials: 'same-origin',
            cache: 'no-cache'
        }).then((response) => {
            if (!response.ok) {
                throw new Error(`Combined watching settings: ${response.status}`);
            }
            return response.json();
        });
    }

    function loadState(input, options, url, id) {
        if (states.has(id)) {
            return states.get(id);
        }

        let headers;
        try {
            headers = new Request(input, options).headers;
        } catch {
            headers = new Headers();
        }
        const base = new URL(url.href);
        const settingsUrl = new URL(base.href);
        settingsUrl.pathname = endpoint(base, '/JellyTwiggy/UserSettings');
        settingsUrl.search = '';
        const preferencesUrl = new URL(base.href);
        preferencesUrl.pathname = endpoint(base, '/DisplayPreferences/usersettings');
        preferencesUrl.search = `?client=emby&userId=${encodeURIComponent(id)}`;

        const promise = Promise.all([
            request(settingsUrl.href, headers),
            request(preferencesUrl.href, headers)
        ]).then(([settings, preferences]) => ({
            enabled: settings.MergeNextUpIntoResume === true && bothSections(preferences, id)
        })).then((state) => {
            enabledUsers.set(id, state.enabled);
            return state;
        }).catch(() => {
            states.delete(id);
            enabledUsers.set(id, false);
            return { enabled: false };
        });
        states.set(id, promise);
        return promise;
    }

    function rewrite(value, kind) {
        const url = new URL(value, window.location.href);
        const id = userId(url);
        if (kind === 'nextup') {
            url.pathname = endpoint(url, '/JellyTwiggy/CombinedWatching/Empty');
            url.search = '';
            return url.href;
        }

        url.pathname = endpoint(url, '/JellyTwiggy/CombinedWatching/Items');
        if (!url.searchParams.has('userId') && id) {
            url.searchParams.set('userId', id);
        }
        const days = Number.parseInt(localSetting(id, 'maxDaysForNextUp') || '365', 10);
        url.searchParams.set('maxDaysForNextUp', String(Number.isFinite(days) ? days : 365));
        url.searchParams.set('enableRewatching', localSetting(id, 'enableRewatchingInNextUp') === 'true' ? 'true' : 'false');
        return url.href;
    }

    window.fetch = function (input, options) {
        const value = urlOf(input);
        const kind = kindOf(value);
        const url = new URL(value, window.location.href);
        const id = userId(url);
        if (!kind || !id) {
            return nativeFetch.apply(this, arguments);
        }

        return loadState(input, options, url, id).then((state) => {
            if (!state.enabled) {
                return nativeFetch.call(this, input, options);
            }
            const rewritten = rewrite(url.href, kind);
            if (typeof input === 'string' || input instanceof URL) {
                return nativeFetch.call(this, rewritten, options);
            }
            return nativeFetch.call(this, new Request(rewritten, input), options);
        });
    };

    XMLHttpRequest.prototype.open = function (method, url) {
        if (typeof url === 'string') {
            const parsed = new URL(url, window.location.href);
            const kind = kindOf(parsed.href);
            const id = userId(parsed);
            if (kind && id && enabledUsers.get(id) === true) {
                arguments[1] = rewrite(parsed.href, kind);
            }
        }
        return nativeOpen.apply(this, arguments);
    };

    window.JellyTwiggyCombinedWatching = {
        clear() {
            states.clear();
            enabledUsers.clear();
        }
    };
})();
