const root = document.documentElement;
const systemLight = matchMedia('(prefers-color-scheme: light)');

function getTheme() {
    return localStorage.getItem('theme') ?? (systemLight.matches ? 'light' : 'dark');
}

function showTheme() {
    const theme = getTheme();
    root.dataset.theme = theme;

    for (const source of document.querySelectorAll('picture source'))
        source.media = theme === 'light' ? 'all' : 'not all';

    for (const color of document.querySelectorAll('meta[name="theme-color"]'))
        color.content = theme === 'light' ? '#f4f5f7' : '#15171b';
}

function switchTheme() {
    localStorage.setItem('theme', getTheme() === 'light' ? 'dark' : 'light');
    showTheme();
}

function openPicture(event) {
    const picture = event.currentTarget.querySelector('img');
    event.currentTarget.href = picture.currentSrc;
    if (event.ctrlKey || event.shiftKey || event.metaKey)
        return;

    event.preventDefault();
    const viewer = document.querySelector('.viewer');
    const largePicture = viewer.querySelector('img');
    largePicture.src = picture.currentSrc;
    largePicture.alt = picture.alt;
    viewer.showModal();
    viewer.scrollTo(0, 0);
}

function readVersion(text) {
    return /^v?(\d+)\.(\d+)\.(\d+)$/.exec(text ?? '')?.slice(1).map(Number);
}

function isNewer(version, other) {
    const index = version.findIndex((part, i) => part !== other[i]);
    return index >= 0 && version[index] > other[index];
}

async function showUpdate() {
    const notice = document.querySelector('.update');
    const installed = readVersion(new URLSearchParams(location.search).get('version'));
    if (!notice || !installed)
        return;

    document.querySelector('nav a[lang]').search = location.search;

    const response = await fetch('https://api.github.com/repos/srenner06/ClipShelf/releases/latest').catch(() => null);
    const newest = response?.ok ? readVersion((await response.json()).tag_name) : null;
    if (!newest || !isNewer(newest, installed))
        return;

    notice.querySelector('.installed').textContent = installed.join('.');
    notice.querySelector('.newest').textContent = newest.join('.');
    notice.hidden = false;
}

function preparePage() {
    const button = document.querySelector('.theme');
    button.hidden = false;
    button.addEventListener('click', switchTheme);

    for (const link of document.querySelectorAll('.page'))
        link.addEventListener('click', openPicture);

    const viewer = document.querySelector('.viewer');
    viewer?.addEventListener('click', () => viewer.close());
    window.addEventListener('scroll', () => viewer?.close());

    showTheme();
    showUpdate();
}

showTheme();
systemLight.addEventListener('change', showTheme);
document.addEventListener('DOMContentLoaded', preparePage);
