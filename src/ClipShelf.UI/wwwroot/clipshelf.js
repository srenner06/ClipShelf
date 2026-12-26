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

window.clipShelf = {
    revealRow: content => {
        const margin = 16;
        const row = content.closest('li').getBoundingClientRect();
        const distance = Math.min(row.bottom + margin - innerHeight, row.top - margin);
        if (distance > 0)
            scrollBy({ top: distance, behavior: 'smooth' });
    },
};
