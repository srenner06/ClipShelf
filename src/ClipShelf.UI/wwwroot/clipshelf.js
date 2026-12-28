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
    const button = (['m', 'f2', 'escape'].includes(key) ? findPlayer() : document)?.querySelector(`[data-shortcut~="${key}"]`);
    if (button?.matches('input'))
        button.focus();
    else
        button?.click();
    return !!button;
};

const undoFromMessage = () => {
    const button = [...document.querySelectorAll('.shelf-undo .mud-snackbar-action-button')].pop();
    button?.click();
    return !!button;
};

const pressDelete = () => {
    if (document.fullscreenElement)
        return false;

    const buttons = [...document.querySelectorAll('[data-shortcut~="delete"]:not(:disabled)')];
    const openRow = findPlayer()?.closest('li');
    const button = buttons.find(b => !b.closest('li')) ?? buttons.find(b => openRow?.contains(b));
    button?.click();
    return !!button;
};

const shortcuts = {
    'arrowdown': () => openRow(1),
    'arrowup': () => openRow(-1),
    'arrowleft': target => seek(-seekStep, target),
    'arrowright': target => seek(seekStep, target),
    'shift+arrowleft': () => stepOpenVideo(-1),
    'shift+arrowright': () => stepOpenVideo(1),
    ' ': play,
    'm': () => press('m'),
    'f2': () => press('f2'),
    'escape': () => !document.fullscreenElement && press('escape'),
    'p': () => press('p'),
    'g': () => press('g'),
    'u': () => press('u'),
    'delete': pressDelete,
    'x': () => {
        const box = findSelectedRow()?.closest('li').querySelector('input[type=checkbox]');
        box?.click();
        return !!box;
    },
    'ctrl+z': () => press('ctrl+z') || undoFromMessage(),
    '?': () => press('?'),
};

let isTabbing = false;

document.addEventListener('pointermove', () => {
    isTabbing = false;
}, true);

document.addEventListener('pointerdown', () => document.documentElement.toggleAttribute('data-tabbing', false), true);

const doubleClickTime = 250;
let lastRowClickTime = 0;

document.addEventListener('click', event => {
    if (!event.target.closest?.('.shelf-row, .shelf-item'))
        return;

    const isDoubleClick = event.detail > 1 && event.timeStamp - lastRowClickTime < doubleClickTime;
    lastRowClickTime = event.timeStamp;
    if (isDoubleClick)
        event.stopImmediatePropagation();
}, true);

document.addEventListener('focusin', event => {
    const isFromUser = event.sourceCapabilities !== null;
    if (isFromUser && !isTabbing && event.target.matches('.shelf-player video, .shelf-player-frame'))
        event.target.closest('.shelf-player').focus({ preventScroll: true });
});

document.addEventListener('keydown', event => {
    if (event.key === 'Tab') {
        isTabbing = true;
        document.documentElement.toggleAttribute('data-tabbing', true);
    }

    if (event.repeat && event.key === heldStep?.key) {
        event.preventDefault();
        return;
    }

    const isTyping = event.target.closest?.('input:not([type=checkbox]), textarea, [contenteditable]');
    if (isTyping || event.altKey || event.metaKey || document.querySelector('.mud-dialog, .mud-popover-open'))
        return;

    const isArrow = event.key.startsWith('Arrow');
    const key = (event.ctrlKey ? 'ctrl+' : '') + (event.shiftKey && isArrow ? 'shift+' : '') + event.key.toLowerCase();
    if (!Object.hasOwn(shortcuts, key) || (event.repeat && !isArrow))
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

const formatTime = seconds => {
    const pad = number => String(number).padStart(2, '0');
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor(seconds / 60) % 60;
    const rest = pad(Math.floor(seconds) % 60);
    return hours > 0 ? `${hours}:${pad(minutes)}:${rest}` : `${minutes}:${rest}`;
};

const waitFor = (video, eventName) => new Promise((resolve, reject) => {
    const listeners = new AbortController();
    const listen = (name, settle) => video.addEventListener(name, () => {
        listeners.abort();
        settle();
    }, { signal: listeners.signal });

    listen(eventName, resolve);
    listen('error', reject);
});

const drawFrame = async (video, seconds, canvas) => {
    const seeked = waitFor(video, 'seeked');
    video.currentTime = seconds;
    await seeked;

    const scale = Math.max(canvas.width / video.videoWidth, canvas.height / video.videoHeight);
    const width = video.videoWidth * scale;
    const height = video.videoHeight * scale;
    canvas.getContext('2d').drawImage(video, (canvas.width - width) / 2, (canvas.height - height) / 2, width, height);
};

const stripDelay = 400;
const stripPictureWidth = 96;
const momentReach = 7;

const createStripPictures = strip => {
    const count = Math.max(Math.round(strip.clientWidth / stripPictureWidth), 1);
    const pictures = Array.from({ length: count }, () => Object.assign(document.createElement('canvas'), { width: 192, height: 108 }));
    strip.querySelector('.shelf-strip-pictures').replaceChildren(...pictures);
    return pictures;
};

const fillStrip = async (strip, url) => {
    const player = findVideo(strip);
    const frames = strip.querySelector('video');
    const position = strip.querySelector('.shelf-strip-position');
    const closeup = strip.querySelector('.shelf-strip-closeup');
    const pictures = createStripPictures(strip);

    await new Promise(resolve => setTimeout(resolve, stripDelay));
    if (!strip.isConnected)
        return;

    const loaded = waitFor(frames, 'loadedmetadata');
    frames.src = url;
    await loaded;

    const length = frames.duration;
    let filled = 0;
    let pointedAt = null;
    let isDrawing = false;

    const draw = async () => {
        if (isDrawing)
            return;

        isDrawing = true;
        while (strip.isConnected && (pointedAt !== null || filled < pictures.length)) {
            if (pointedAt !== null) {
                const seconds = pointedAt;
                pointedAt = null;
                await drawFrame(frames, seconds, closeup.querySelector('canvas'));
                closeup.classList.toggle('shelf-strip-ready', strip.matches(':hover'));
            } else {
                await drawFrame(frames, length * (filled + 0.5) / pictures.length, pictures[filled]);
                filled++;
            }
        }
        isDrawing = false;
    };

    const findTarget = event => {
        const { left, width } = strip.getBoundingClientRect();
        const pointer = event.clientX - left;
        const getDistance = moment => Math.abs(moment.dataset.seconds / length * width - pointer);
        const moment = [...strip.querySelectorAll('.shelf-strip-moment')]
            .filter(candidate => getDistance(candidate) <= momentReach)
            .sort((a, b) => getDistance(a) - getDistance(b))[0];

        return moment
            ? { seconds: Number(moment.dataset.seconds), text: moment.dataset.text }
            : { seconds: Math.min(Math.max(pointer / width, 0), 1) * length, text: '' };
    };

    const showPosition = () => position.style.left = `${player.currentTime / length * 100}%`;
    player.addEventListener('timeupdate', showPosition);
    showPosition();

    strip.addEventListener('pointermove', event => {
        const { seconds, text } = findTarget(event);
        pointedAt = seconds;
        closeup.querySelector('span').textContent = `${formatTime(seconds)} ${text}`.trim();
        const { left, width } = strip.getBoundingClientRect();
        const farthestLeft = width - closeup.offsetWidth - 8;
        closeup.style.left = `${Math.max(Math.min(event.clientX - left - closeup.offsetWidth / 2, farthestLeft), 8)}px`;
        draw();
    });
    strip.addEventListener('pointerleave', () => {
        pointedAt = null;
        closeup.classList.remove('shelf-strip-ready');
    });
    strip.addEventListener('click', event => {
        player.currentTime = Math.min(findTarget(event).seconds, length - 1);
        player.play().catch(() => { });
    });

    await draw();
};

const largestCoverWidth = 1920;

const captureFrame = async video => {
    if (video.seeking)
        await waitFor(video, 'seeked');

    const scale = Math.min(largestCoverWidth / video.videoWidth, 1);
    const canvas = new OffscreenCanvas(Math.round(video.videoWidth * scale), Math.round(video.videoHeight * scale));
    canvas.getContext('2d').drawImage(video, 0, 0, canvas.width, canvas.height);
    const image = await canvas.convertToBlob({ type: 'image/jpeg', quality: 0.92 });
    return new Uint8Array(await image.arrayBuffer());
};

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
    stepFrame,
    captureFrame,
    fillStrip: (strip, url) => {
        fillStrip(strip, url).catch(() => { });
    },
    revealRow: content => {
        const margin = 16;
        const row = content.closest('li').getBoundingClientRect();
        const distance = Math.min(row.bottom + margin - innerHeight, row.top - margin);
        if (distance > 0)
            scrollBy({ top: distance, behavior: 'smooth' });
    },
};
