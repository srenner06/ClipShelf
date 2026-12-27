for (const type of ['dragover', 'drop']) {
    addEventListener(type, event => {
        const allowed = event.dataTransfer.types.includes('Files') ? 'input[type=file]' : 'input, textarea';
        if (event.target.closest?.(allowed))
            return;

        event.preventDefault();
        event.dataTransfer.dropEffect = 'none';
    });
}

document.addEventListener('play', event => {
    for (const video of document.querySelectorAll('video')) {
        if (video !== event.target)
            video.pause();
    }
}, true);

const findPlayer = () => {
    const players = [...document.querySelectorAll('.shelf-player')];
    return players.find(player => player.querySelector('video')?.paused === false)
        ?? document.activeElement.closest('.shelf-player')
        ?? (players.length === 1 ? players[0] : null);
};

const findSelectedRow = () => document.querySelector('.shelf-row[aria-pressed="true"]');

const openRow = step => {
    const rows = [...document.querySelectorAll('.shelf-row')];
    const selectedRow = findSelectedRow();
    const row = rows[Math.max(rows.indexOf(selectedRow) + step, 0)];
    if (row !== selectedRow)
        row?.click();
    row?.focus({ preventScroll: true });
    row?.scrollIntoView({ block: 'nearest' });
    return rows.length > 0;
};

const play = target => {
    const video = findPlayer()?.querySelector('video');
    if (!video || target.closest('video, a, summary, input, button:not(.shelf-row)'))
        return false;

    if (video.paused)
        video.play().catch(() => { });
    else
        video.pause();
    return true;
};

const seekStep = 5;

const seek = (seconds, target) => {
    const video = findPlayer()?.querySelector('video');
    if (!video || target.closest('video, input'))
        return false;

    video.currentTime = Math.max(video.currentTime + seconds, 0);
    return true;
};

const press = key => {
    const button = (['m', 'escape'].includes(key) ? findPlayer() : document)?.querySelector(`[data-shortcut="${key}"]`);
    if (button?.matches('input'))
        button.focus();
    else
        button?.click();
    return !!button;
};

const shortcuts = {
    'arrowdown': () => openRow(1),
    'arrowup': () => openRow(-1),
    'arrowleft': target => seek(-seekStep, target),
    'arrowright': target => seek(seekStep, target),
    ' ': play,
    'm': () => press('m'),
    'escape': () => !document.fullscreenElement && press('escape'),
    'p': () => press('p'),
    'g': () => press('g'),
    'u': () => press('u'),
    'x': () => {
        const box = findSelectedRow()?.closest('li').querySelector('input[type=checkbox]');
        box?.click();
        return !!box;
    },
    'ctrl+z': () => press('ctrl+z'),
    '?': () => press('?'),
};

let isTabbing = false;

document.addEventListener('pointermove', () => {
    isTabbing = false;
}, true);

document.addEventListener('focusin', event => {
    const isFromUser = event.sourceCapabilities !== null;
    if (isFromUser && !isTabbing && event.target.matches('.shelf-player video'))
        event.target.closest('.shelf-player').focus({ preventScroll: true });
});

document.addEventListener('keydown', event => {
    if (event.key === 'Tab')
        isTabbing = true;

    const isTyping = event.target.closest?.('input:not([type=checkbox]), textarea, [contenteditable]');
    if (isTyping || event.altKey || event.metaKey || document.querySelector('.mud-dialog, .mud-popover-open'))
        return;

    const key = (event.ctrlKey ? 'ctrl+' : '') + event.key.toLowerCase();
    if (!Object.hasOwn(shortcuts, key) || (event.repeat && !key.startsWith('arrow')))
        return;

    if (shortcuts[key](event.target))
        event.preventDefault();
}, true);

document.addEventListener('keydown', event => {
    if (!event.ctrlKey || event.altKey || event.metaKey || event.repeat || !/^[1-5]$/.test(event.key) || document.querySelector('.mud-dialog'))
        return;

    event.preventDefault();
    document.querySelectorAll('.shelf-nav .mud-navmenu a')[event.key - 1]?.click();
}, true);

const zoom = action => document.querySelector(`[data-zoom="${action}"]`)?.click();

const zoomKeys = { '+': 'in', '=': 'in', '-': 'out', '0': 'reset' };

document.addEventListener('keydown', event => {
    if (!event.ctrlKey || event.altKey || event.metaKey || !Object.hasOwn(zoomKeys, event.key))
        return;

    event.preventDefault();
    zoom(zoomKeys[event.key]);
}, true);

const wheelStep = 30;
let wheelDistance = 0;

document.addEventListener('wheel', event => {
    if (!event.ctrlKey)
        return;

    event.preventDefault();
    wheelDistance = wheelDistance * event.deltaY < 0 ? event.deltaY : wheelDistance + event.deltaY;
    if (Math.abs(wheelDistance) < wheelStep)
        return;

    zoom(wheelDistance < 0 ? 'in' : 'out');
    wheelDistance = 0;
}, { capture: true, passive: false });

document.addEventListener('click', event => {
    for (const help of document.querySelectorAll('.shelf-shortcuts[open]')) {
        if (!help.contains(event.target))
            help.open = false;
    }
});

const findVideo = element => element.closest('.shelf-player').querySelector('video');

window.clipShelf = {
    setLanguage: (language, errorText) => {
        document.documentElement.lang = language;
        document.getElementById('blazor-error-ui').textContent = errorText;
    },
    getLength: video => Number.isFinite(video?.duration) ? video.duration : null,
    getTime: element => findVideo(element).currentTime,
    jumpTo: (element, seconds) => {
        const video = findVideo(element);
        video.currentTime = seconds;
        video.play().catch(() => { });
    },
    revealRow: content => {
        const margin = 16;
        const row = content.closest('li').getBoundingClientRect();
        const distance = Math.min(row.bottom + margin - innerHeight, row.top - margin);
        if (distance > 0)
            scrollBy({ top: distance, behavior: 'smooth' });
    },
};
