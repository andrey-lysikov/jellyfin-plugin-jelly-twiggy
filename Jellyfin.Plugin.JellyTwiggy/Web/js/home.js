// Optional combined Continue Watching row: resumable items first, then Next Up.
(function (JT) {
    'use strict';

    const HOME_ROUTE = /^#\/home(\.html)?(\?|$)|^$|^#\/?$/;
    const CARD_CLASS = 'jt-home-card';
    const MERGED = 'data-jt-home-merged';
    const states = new WeakMap();

    function home() {
        if (!HOME_ROUTE.test(JT.route())) {
            return null;
        }
        return JT.visiblePage('.homePage')?.querySelector('.homeSectionsContainer') || null;
    }

    function sections(container) {
        return Array.from(container.querySelectorAll(':scope > .verticalSection'));
    }

    function nextUpSection(container) {
        return sections(container).find((section) =>
            section.querySelector('a[href*="#/nextup"], a[href*="/nextup"], a[href*="type=nextup"]')) || null;
    }

    function resumeSection(container, nextUp) {
        return sections(container).find((section) => section !== nextUp
            && section.querySelector('.itemsContainer[data-monitor="videoplayback,markplayed"]')) || null;
    }

    function itemsContainer(section) {
        return section?.querySelector('.itemsContainer:not(.jt-home-items)') || null;
    }

    function cards(container, source) {
        return Array.from(container?.children || []).filter((card) =>
            card.classList.contains('card') && card.dataset.id
            && (!source || card.dataset.jtHomeSource === source));
    }

    function indexOf(card) {
        return Number.parseInt(card.dataset.index || '0', 10);
    }

    function byIndex(a, b) {
        return indexOf(a) - indexOf(b);
    }

    function unique(cardsList) {
        const byId = new Map();
        for (const card of cardsList) {
            byId.set(JT.normalizeId(card.dataset.id), card);
        }
        return Array.from(byId.values()).sort(byIndex);
    }

    function watchContainer(container) {
        let state = states.get(container);
        if (state) {
            return state;
        }

        state = { version: 0, seen: -1 };
        const previous = container.afterRefresh;
        container.afterRefresh = function (result) {
            state.version++;
            try {
                previous?.call(this, result);
            } finally {
                requestAnimationFrame(update);
            }
        };
        states.set(container, state);
        return state;
    }

    function currentCards(nativeItems, combinedItems, source) {
        const state = watchContainer(nativeItems);
        const refreshed = state.seen !== state.version;
        let owned = cards(combinedItems, source);
        if (refreshed) {
            owned.forEach((card) => card.remove());
            owned = [];
        }

        const native = cards(nativeItems);
        const nativeIds = new Set(native.map((card) => JT.normalizeId(card.dataset.id)));
        owned = owned.filter((card) => {
            if (nativeIds.has(JT.normalizeId(card.dataset.id))) {
                card.remove();
                return false;
            }
            return true;
        });
        state.seen = state.version;
        return unique([...native, ...owned]);
    }

    function seriesId(card) {
        if (card.dataset.type !== 'Episode') {
            return null;
        }
        const link = card.querySelector('.cardText a[href*="/details"]');
        if (!link) {
            return null;
        }
        const href = link.getAttribute('href') || '';
        const query = href.includes('?') ? href.slice(href.indexOf('?') + 1) : '';
        return JT.normalizeId(new URLSearchParams(query).get('id') || link.dataset.id) || null;
    }

    function customElement(tag, type, className) {
        const options = document.registerElement ? type : { is: type };
        const element = document.createElement(tag, options);
        element.setAttribute('is', type);
        element.className = className;
        return element;
    }

    function combinedContainer(resume, resumeItems) {
        let combined = resume.querySelector('.jt-home-items');
        const parent = resumeItems.parentElement;
        const nativeScroller = parent?.getAttribute('is') === 'emby-scroller' || parent?.classList.contains('emby-scroller')
            ? parent
            : null;
        if (combined) {
            (nativeScroller || resumeItems).classList.add('jt-home-native-items');
            return combined;
        }

        combined = customElement('div', 'emby-itemscontainer', `${resumeItems.className} jt-home-items`);
        if (nativeScroller) {
            const scroller = customElement('div', 'emby-scroller', `${nativeScroller.className} jt-home-scroller`);
            for (const attribute of Array.from(nativeScroller.attributes)) {
                if (!['class', 'id', 'is'].includes(attribute.name)) {
                    scroller.setAttribute(attribute.name, attribute.value);
                }
            }
            scroller.appendChild(combined);
            nativeScroller.insertAdjacentElement('afterend', scroller);
            nativeScroller.classList.add('jt-home-native-items');
        } else {
            resumeItems.insertAdjacentElement('afterend', combined);
            resumeItems.classList.add('jt-home-native-items');
        }
        return combined;
    }

    function openCard(event) {
        if (event.defaultPrevented || event.button !== 0
            || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
            return;
        }
        const target = event.target.nodeType === Node.ELEMENT_NODE ? event.target : event.target.parentElement;
        const action = target?.closest('.itemAction, a[href]');
        if (!action || (action.dataset.action && action.dataset.action !== 'link')) {
            return;
        }
        const href = action.getAttribute('href')
            || event.currentTarget.querySelector('.cardImageContainer[href]')?.getAttribute('href');
        if (!href?.includes('/details')) {
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();
        if (href.startsWith('#')) {
            window.location.hash = href;
        } else {
            window.location.href = href;
        }
    }

    function mark(card, source) {
        card.classList.add(CARD_CLASS);
        card.dataset.jtHomeSource = source;
        card.addEventListener('click', openCard, true);
        return card;
    }

    function unmark(card) {
        card.classList.remove(CARD_CLASS);
        card.removeAttribute('data-jt-home-source');
        card.removeEventListener('click', openCard, true);
        card.querySelectorAll('.jt-home-image').forEach((image) => image.remove());
        card.querySelectorAll('.jt-home-image-source').forEach((image) => {
            image.classList.remove('jt-home-image-source');
            image.style.display = '';
            image.removeAttribute('aria-hidden');
            image.removeAttribute('tabindex');
        });
    }

    function loadImage(element) {
        const image = element.cloneNode(true);
        const url = image.getAttribute('data-src');
        image.classList.remove('lazy', 'lazy-hidden', 'lazy-image-fadein', 'lazy-image-fadein-fast', 'blurhashed', 'non-blurhashable');
        image.classList.add('jt-home-image');
        image.removeAttribute('data-blurhash');
        if (url) {
            if (image.tagName === 'IMG') {
                image.src = url;
            } else {
                image.style.backgroundImage = `url(${JSON.stringify(url)})`;
            }
            image.removeAttribute('data-src');
        }

        // Keep the observed original hidden: native lazy loading and blurhash can finish without touching the copy.
        element.classList.add('jt-home-image-source');
        element.style.display = 'none';
        element.setAttribute('aria-hidden', 'true');
        element.tabIndex = -1;
        element.insertAdjacentElement('afterend', image);
        const canvas = element.previousSibling;
        if (canvas?.tagName === 'CANVAS') {
            canvas.classList.add('lazy-hidden');
        }
        element.parentElement?.querySelector('.cardPadder')?.classList.add('lazy-hidden-children');
    }

    // Moved cards get independent artwork, so a late intersection event cannot unload the visible image.
    function prepareCards(container) {
        container.querySelectorAll('.cardImageContainer.lazy:not(.jt-home-image-source)').forEach(loadImage);
    }

    function restoreContainer(container) {
        const nextUp = nextUpSection(container);
        const owned = { resume: [], nextup: [] };
        for (const combined of container.querySelectorAll('.jt-home-items')) {
            for (const card of cards(combined)) {
                owned[card.dataset.jtHomeSource || 'resume'].push(card);
            }
        }

        for (const section of sections(container)) {
            const combined = section.querySelector('.jt-home-items');
            const nativeItems = itemsContainer(section);
            const affected = section.hasAttribute(MERGED) || section.classList.contains('jt-home-nextup-source');
            if (affected && nativeItems && (combined || section === nextUp)) {
                const source = section === nextUp ? 'nextup' : 'resume';
                const restored = unique([...owned[source], ...cards(nativeItems)]);
                for (const card of restored) {
                    unmark(card);
                }
                nativeItems.replaceChildren(...restored);
                section.classList.toggle('hide', restored.length === 0);
            }
            section.querySelectorAll('.jt-home-native-items').forEach((element) => element.classList.remove('jt-home-native-items'));
            for (const scroller of section.querySelectorAll('.jt-home-scroller')) {
                const buttons = scroller.previousElementSibling;
                if (buttons?.getAttribute('is') === 'emby-scrollbuttons') {
                    buttons.remove();
                }
                scroller.remove();
            }
            if (combined && !combined.closest('.jt-home-scroller')) {
                combined.remove();
            }
            section.classList.remove('jt-home-nextup-source');
            section.removeAttribute(MERGED);
        }
    }

    function restoreAll() {
        document.querySelectorAll('.homeSectionsContainer').forEach(restoreContainer);
    }

    function merge(container, resume, nextUp) {
        const resumeItems = itemsContainer(resume);
        const nextUpItems = itemsContainer(nextUp);
        if (!resumeItems || !nextUpItems) {
            return;
        }

        const combined = combinedContainer(resume, resumeItems);
        const resumeCards = currentCards(resumeItems, combined, 'resume');
        const nextUpCards = currentCards(nextUpItems, combined, 'nextup');
        const resumeIds = new Set(resumeCards.map((card) => JT.normalizeId(card.dataset.id)));
        const resumeSeries = new Set(resumeCards.map(seriesId).filter(Boolean));
        const nextUpKeys = new Set();
        const wantedNextUp = [];

        for (const card of nextUpCards) {
            const id = JT.normalizeId(card.dataset.id);
            const series = seriesId(card);
            const key = series ? `series:${series}` : `item:${id}`;
            if (resumeIds.has(id) || (series && resumeSeries.has(series)) || nextUpKeys.has(key)) {
                nextUpItems.appendChild(card);
                unmark(card);
                continue;
            }
            nextUpKeys.add(key);
            wantedNextUp.push(mark(card, 'nextup'));
        }

        combined.replaceChildren(
            ...resumeCards.map((card) => mark(card, 'resume')),
            ...wantedNextUp);
        prepareCards(combined);
        resume.setAttribute(MERGED, '');
        nextUp.classList.add('jt-home-nextup-source');
        nextUp.removeAttribute(MERGED);
        resume.classList.toggle('hide', combined.children.length === 0);
    }

    function update() {
        const container = home();
        if (!container || !JT.settings?.MergeNextUpIntoResume) {
            restoreAll();
            return;
        }

        const nextUp = nextUpSection(container);
        const resume = resumeSection(container, nextUp);
        if (!nextUp || !resume) {
            restoreContainer(container);
            return;
        }
        merge(container, resume, nextUp);
    }

    JT.refreshHome = update;

    JT.register({
        init() {
            JT.onDomChange(update);
            JT.onNavigate(() => {
                restoreAll();
                update();
            });
            JT.onUserChange(() => {
                restoreAll();
                update();
            });
        }
    });
})(window.JellyTwiggy);
