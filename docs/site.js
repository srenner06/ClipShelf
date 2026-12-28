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

function preparePage() {
    const button = document.querySelector('.theme');
    button.hidden = false;
    button.addEventListener('click', switchTheme);

    for (const link of document.querySelectorAll('.page'))
        link.addEventListener('click', openPicture);

    const viewer = document.querySelector('.viewer');
    viewer.addEventListener('click', () => viewer.close());
    window.addEventListener('scroll', () => viewer.close());

    showTheme();
}

showTheme();
systemLight.addEventListener('change', showTheme);
document.addEventListener('DOMContentLoaded', preparePage);
