const fallbackFrameRate = 60;

const getFrameRate = video => Number(video.dataset.frameRate) || fallbackFrameRate;

const getFrame = (video, seconds = video.currentTime) => Math.floor(seconds * getFrameRate(video) + 0.01);

const seekToFrame = (video, frame) => {
    video.currentTime = (Math.max(frame, 0) + 0.5) / getFrameRate(video);
};

const playbacks = new WeakMap();

const trackShownFrame = video => {
    const playback = { frame: null, isExact: true };
    const track = (_, { mediaTime }) => {
        playback.frame = Math.round(mediaTime * getFrameRate(video));
        video.requestVideoFrameCallback(track);
    };
    video.requestVideoFrameCallback(track);
    playbacks.set(video, playback);
};

const getShownFrame = video => {
    const playback = playbacks.get(video);
    return playback?.isExact && playback.frame !== null ? playback.frame : getFrame(video);
};

const primedReach = 25;
const segmentLength = 45;
const runUp = 6;
const refillDistance = 35;
const keptDistance = 70;
const widestPicture = 1280;

class NearbyFrames {
    constructor(video) {
        this.video = video;
        this.pictures = new Map();
        this.canvas = video.parentElement.querySelector('.shelf-player-frame-view');
        this.isHeld = false;
        this.isFilling = false;
        this.hasFailed = false;
        this.reader = Object.assign(document.createElement('video'), { muted: true, preload: 'auto', crossOrigin: 'anonymous' });
        this.removalObserver = new MutationObserver(() => {
            if (!video.isConnected)
                this.dispose();
        });
        this.removalObserver.observe(document.body, { childList: true, subtree: true });
    }

    get isUsable() {
        return !this.hasFailed && !document.fullscreenElement;
    }

    has(frame) {
        return !!this.pictures.get(frame);
    }

    prepare(frame, direction) {
        if (getFrameRate(this.reader) !== getFrameRate(this.video)) {
            this.clear();
            this.reader.dataset.frameRate = getFrameRate(this.video);
        }

        this.center = frame;
        this.direction = direction;
        for (const [other, picture] of this.pictures) {
            if (Math.abs(other - frame) > keptDistance) {
                picture?.close();
                this.pictures.delete(other);
            }
        }

        if (!this.isFilling && this.isUsable)
            this.fill();
    }

    async fill() {
        this.isFilling = true;
        try {
            if (!this.reader.src) {
                const loaded = waitFor(this.reader, 'loadedmetadata');
                this.reader.src = this.video.currentSrc;
                await loaded;
            }

            for (let segment = this.findSegment(); segment; segment = this.findSegment())
                await this.readSegment(segment);
        } catch {
            this.hasFailed = true;
        }
        this.isFilling = false;
    }

    findSegment() {
        if (!this.video.isConnected || !this.video.paused)
            return null;

        const lastFrame = getFrame(this.video, this.video.duration) - 1;
        if (!this.pictures.has(this.center))
            return { first: Math.max(this.center - primedReach, 0), last: Math.min(this.center + primedReach, lastFrame) };

        for (let distance = 1; distance <= refillDistance; distance++) {
            const frame = this.center + distance * this.direction;
            if (frame < 0 || frame > lastFrame)
                return null;

            if (!this.pictures.has(frame)) {
                const end = frame + (segmentLength - 1) * this.direction;
                return { first: Math.max(Math.min(frame, end), 0), last: Math.min(Math.max(frame, end), lastFrame) };
            }
        }

        return null;
    }

    async readSegment({ first, last }) {
        const seeked = waitFor(this.reader, 'seeked');
        seekToFrame(this.reader, first - runUp);
        await seeked;
        this.keepPicture(Math.max(first - runUp, 0));

        await new Promise((resolve, reject) => {
            const listeners = new AbortController();
            const finish = settle => {
                listeners.abort();
                this.reader.pause();
                settle();
            };
            const read = (_, { mediaTime }) => {
                if (listeners.signal.aborted)
                    return;

                const frame = Math.round(mediaTime * getFrameRate(this.video));
                if (frame <= last)
                    this.keepPicture(frame);

                if (frame >= last || !this.video.paused)
                    finish(resolve);
                else
                    this.reader.requestVideoFrameCallback(read);
            };
            for (const name of ['ended', 'emptied'])
                this.reader.addEventListener(name, () => finish(resolve), { signal: listeners.signal });
            this.reader.requestVideoFrameCallback(read);
            this.reader.play().catch(() => finish(reject));
        });

        if (!this.video.paused)
            return;

        for (let frame = first; frame <= last; frame++) {
            if (!this.pictures.has(frame))
                this.pictures.set(frame, null);
        }
    }

    keepPicture(frame) {
        if (this.video.paused && !this.has(frame))
            this.pictures.set(frame, this.copyPicture());
    }

    copyPicture() {
        const { videoWidth, videoHeight } = this.reader;
        const scale = Math.min(this.video.clientWidth * devicePixelRatio / videoWidth, widestPicture / videoWidth, 1);
        const copy = new OffscreenCanvas(Math.round(videoWidth * scale), Math.round(videoHeight * scale));
        copy.getContext('2d').drawImage(this.reader, 0, 0, copy.width, copy.height);
        return copy.transferToImageBitmap();
    }

    show(frame) {
        const picture = this.pictures.get(frame);
        if (!picture || !this.isUsable)
            return;

        if (this.canvas.width !== picture.width || this.canvas.height !== picture.height)
            Object.assign(this.canvas, { width: picture.width, height: picture.height });
        this.canvas.getContext('2d').drawImage(picture, 0, 0);
        this.canvas.style.height = `${this.video.getBoundingClientRect().height}px`;
        this.canvas.hidden = false;
        this.video.classList.add('shelf-stepping');
    }

    async hide() {
        await new Promise(requestAnimationFrame);
        await new Promise(requestAnimationFrame);
        if (this.isHeld || this.video.seeking)
            return;

        this.canvas.hidden = true;
        this.video.classList.remove('shelf-stepping');
    }

    clear() {
        for (const picture of this.pictures.values())
            picture?.close();
        this.pictures.clear();
    }

    dispose() {
        this.removalObserver.disconnect();
        this.clear();
        this.reader.removeAttribute('src');
        this.reader.load();
    }
}

let nearbyFrames = null;

const getNearbyFrames = video => {
    if (nearbyFrames?.video !== video) {
        nearbyFrames?.dispose();
        nearbyFrames = new NearbyFrames(video);
    }
    return nearbyFrames;
};

const listenToPlayers = (type, react) => document.addEventListener(type, ({ target }) => {
    if (target.matches('.shelf-player > video'))
        react(target);
}, true);

const prepareNearbyFrames = video => {
    if (!video.paused || video.ended || (nearbyFrames?.video !== video && video.currentTime === 0))
        return;

    const nearby = getNearbyFrames(video);
    if (!nearby.isHeld)
        nearby.prepare(getShownFrame(video), nearby.direction ?? 1);
};

listenToPlayers('play', video => {
    if (!playbacks.has(video))
        trackShownFrame(video);
    playbacks.get(video).isExact = !video.seeking;

    if (nearbyFrames?.video === video) {
        nearbyFrames.clear();
        nearbyFrames.hide();
    }
});

listenToPlayers('pause', prepareNearbyFrames);

listenToPlayers('seeking', video => {
    if (playbacks.has(video))
        playbacks.get(video).isExact = false;
});

listenToPlayers('seeked', video => {
    if (playbacks.has(video))
        playbacks.get(video).isExact = !video.paused;

    prepareNearbyFrames(video);
    if (nearbyFrames?.video === video)
        nearbyFrames.hide();
});

const stepFrame = (video, direction) => {
    video.pause();
    const nearby = getNearbyFrames(video);
    const frame = Math.max(getShownFrame(video) + direction, 0);
    seekToFrame(video, frame);
    nearby.show(frame);
    nearby.prepare(frame, direction);
};

const holdDelay = 300;
const holdSpeed = 0.5;

const runForward = video => {
    const { muted, playbackRate } = video;
    video.muted = true;
    video.playbackRate = holdSpeed;
    video.play().catch(() => { });

    return () => {
        video.pause();
        video.muted = muted;
        video.playbackRate = playbackRate;
        seekToFrame(video, getShownFrame(video));
    };
};

const timelineDelay = 500;

const runBackward = video => {
    const nearby = getNearbyFrames(video);
    const framesPerMillisecond = getFrameRate(video) * holdSpeed / 1000;
    let shownFrame = getFrame(video);
    let position = shownFrame;
    let previousTime = performance.now();
    let timelineTime = previousTime;
    let request = 0;
    nearby.isHeld = true;

    const run = time => {
        const target = Math.max(position - Math.max(time - previousTime, 0) * framesPerMillisecond, 0);
        previousTime = time;
        const frame = Math.floor(target);
        if (nearby.has(frame) || frame === shownFrame) {
            position = target;
            if (frame !== shownFrame) {
                shownFrame = frame;
                nearby.show(frame);
                nearby.prepare(frame, -1);
            }
        } else if (nearby.pictures.has(frame)) {
            position = frame - 0.01;
        } else if (!nearby.isUsable && !video.seeking) {
            position = target;
            shownFrame = frame;
            seekToFrame(video, frame);
        }

        if (nearby.isUsable && time - timelineTime > timelineDelay && !video.seeking) {
            timelineTime = time;
            seekToFrame(video, shownFrame);
        }
        request = requestAnimationFrame(run);
    };
    request = requestAnimationFrame(run);

    return () => {
        cancelAnimationFrame(request);
        nearby.isHeld = false;
        seekToFrame(video, shownFrame);
    };
};

let heldStep = null;

const releaseStep = () => {
    clearTimeout(heldStep?.timer);
    heldStep?.stop?.();
    heldStep = null;
};

const stepOpenVideo = direction => {
    const video = findPlayer()?.querySelector('video');
    if (!video)
        return false;

    releaseStep();
    stepFrame(video, direction);
    const step = {
        key: direction > 0 ? 'ArrowRight' : 'ArrowLeft',
        timer: setTimeout(() => step.stop = direction > 0 ? runForward(video) : runBackward(video), holdDelay),
    };
    heldStep = step;
    return true;
};

document.addEventListener('keyup', event => {
    if (event.key === heldStep?.key)
        releaseStep();
}, true);

addEventListener('blur', releaseStep);
