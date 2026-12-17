const toggleBtn = document.getElementById('navToggle');
const mainNav = document.getElementById('mainNav');
function setMenu(open) {
    mainNav.classList.toggle('is-open', open);
    toggleBtn.setAttribute('aria-expanded', String(open));
    toggleBtn.setAttribute('aria-label', open ? 'Đóng menu' : 'Mở menu');
}
toggleBtn.addEventListener('click', () => setMenu(!mainNav.classList.contains('is-open')));
document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && mainNav.classList.contains('is-open')) {
        setMenu(false);
        toggleBtn.focus();
    }
});
document.addEventListener('click', e => {
    if (!mainNav.contains(e.target) && !toggleBtn.contains(e.target)) setMenu(false);
});
// Ảnh do Admin tải lên có thể không còn trên ổ đĩa sau khi chuyển máy.
function photoFallback(img) {
    if (img instanceof HTMLImageElement && !img.dataset.fallback) {
        img.dataset.fallback = 'true';
        img.src = '/images/no-image.png';
        img.style.objectFit = 'contain';
    }
}
document.addEventListener('error', e => photoFallback(e.target), true);
for (const img of document.images) {
    if (img.complete && !img.naturalWidth) photoFallback(img);
}
