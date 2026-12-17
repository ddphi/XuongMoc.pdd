(() => {
    const main = document.querySelector('#mainImage');
    const thumbs = [...document.querySelectorAll('.gallery-thumbs button')];
    let current = 0;
    function showImage(index) {
        current = (index + thumbs.length) % thumbs.length;
        const thumbnail = thumbs[current].querySelector('img');
        main.src = thumbnail.src;
        main.alt = thumbnail.alt;
        thumbs.forEach((btn, i) => btn.setAttribute('aria-pressed', String(i === current)));
        const strip = thumbs[current].parentElement;
        strip.scrollLeft = thumbs[current].offsetLeft - (strip.clientWidth - thumbs[current].offsetWidth) / 2;
    }
    thumbs.forEach((button, i) => button.addEventListener('click', () => showImage(i)));
    document.querySelector('.gallery-prev')?.addEventListener('click', () => showImage(current - 1));
    document.querySelector('.gallery-next')?.addEventListener('click', () => showImage(current + 1));

    const materials = document.querySelectorAll('.materials button');
    materials.forEach(button => button.addEventListener('click', () => {
        materials.forEach(btn => btn.setAttribute('aria-pressed', String(btn === button)));
        document.querySelector('#priceOld').textContent = button.dataset.old;
        document.querySelector('#priceSale').textContent = button.dataset.sale;
        document.querySelector('#askPrice').hidden = !!button.dataset.sale;
    }));

    const tabs = [...document.querySelectorAll('.info-tabs button')];
    function selectTab(index) {
        tabs.forEach((tab, i) => {
            tab.setAttribute('aria-selected', String(i === index));
            tab.tabIndex = i === index ? 0 : -1;
            document.getElementById(tab.getAttribute('aria-controls')).hidden = i !== index;
        });
    }
    tabs.forEach((tab, i) => {
        tab.addEventListener('click', () => selectTab(i));
        tab.addEventListener('keydown', e => {
            const keys = { ArrowRight: (i + 1) % tabs.length, ArrowLeft: (i + tabs.length - 1) % tabs.length,
                           Home: 0, End: tabs.length - 1 };
            if (!Object.hasOwn(keys, e.key)) return;
            e.preventDefault();
            selectTab(keys[e.key]);
            tabs[keys[e.key]].focus();
        });
    });
})();
