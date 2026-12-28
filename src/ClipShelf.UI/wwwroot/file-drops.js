let endDrag = 0;

const findDropZone = target => {
    const zone = target.closest?.('[data-file-drop]');
    if (zone)
        return { element: zone, id: zone.dataset.fileDrop, label: zone.dataset.dropLabel };

    const page = target.closest?.('main') && document.querySelector('[data-file-drop-page]');
    return page ? { element: target.closest('main'), id: page.dataset.fileDropPage, label: page.dataset.dropLabel } : null;
};

const showDropZone = zone => {
    for (const element of document.querySelectorAll('.shelf-drop-target')) {
        if (element !== zone?.element)
            element.classList.remove('shelf-drop-target');
    }

    zone?.element.setAttribute('data-drop-text', zone.label);
    zone?.element.classList.add('shelf-drop-target');
};

for (const type of ['dragover', 'drop']) {
    addEventListener(type, event => {
        const hasFiles = event.dataTransfer.types.includes('Files');
        if (event.target.closest?.(hasFiles ? 'input[type=file]' : 'input, textarea')) {
            showDropZone(null);
            return;
        }

        event.preventDefault();
        const zone = hasFiles ? findDropZone(event.target) : null;
        event.dataTransfer.dropEffect = zone ? 'copy' : 'none';

        clearTimeout(endDrag);
        if (type === 'dragover') {
            showDropZone(zone);
            document.documentElement.classList.toggle('shelf-dragging', hasFiles);
            endDrag = setTimeout(stopDrag, 300);
            return;
        }

        stopDrag();
        if (zone)
            chrome.webview.postMessageWithAdditionalObjects(`clipshelf-files:${zone.id}`, event.dataTransfer.files);
    });
}

function stopDrag() {
    showDropZone(null);
    document.documentElement.classList.remove('shelf-dragging');
}
