document.addEventListener('DOMContentLoaded', () => {
    const filterBar = document.querySelector('.filter-bar');
    const resultsBox = document.getElementById('categoryResults');
    const sortDropdown = document.getElementById('sortDropdown');
    const sortTrigger = document.getElementById('sortTrigger');
    const sortCurrentLabel = document.getElementById('sortCurrentLabel');

    if (!filterBar || !resultsBox) return;

    const baseUrl = filterBar.dataset.baseUrl;
    const state = {
        price: resultsBox.dataset.price || '',
        sort: resultsBox.dataset.sort || 'newest',
        page: parseInt(resultsBox.dataset.page || '1', 10)
    };

    history.replaceState({ ...state }, "", location.href);
    const buildUrl = () => {
        const params = new URLSearchParams();
        if (state.price) params.set('price', state.price);
        if (state.sort && state.sort !== 'newest') params.set('sort', state.sort);
        if (state.page > 1) params.set('page', String(state.page));
        const qs = params.toString();
        return qs ? `${baseUrl}?${qs}` : baseUrl;
    };

    const syncFilterUI = () => {
        filterBar.querySelectorAll('.price-chip').forEach(btn => {
            const active = btn.dataset.price === state.price;
            btn.classList.toggle('is-active', active);
            btn.setAttribute('aria-pressed', active ? 'true' : 'false');
        });

        filterBar.querySelectorAll('.sort-dropdown__item').forEach(btn => {
            const selected = btn.dataset.sort === state.sort;
            btn.classList.toggle('is-selected', selected);
            btn.parentElement?.setAttribute('aria-selected', selected ? 'true' : 'false');
            const check = btn.querySelector('.sort-dropdown__check');
            if (check) check.textContent = selected ? '✓' : '';
            if (selected && sortCurrentLabel) {
                sortCurrentLabel.textContent = btn.dataset.label || '';
            }
        });
    };

    const fetchProducts = async (pushHistory = true) => {
        const url = buildUrl();
        resultsBox.classList.add('is-loading');

        try {
            const res = await fetch(url, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (!res.ok) return;

            resultsBox.innerHTML = await res.text();
            syncFilterUI();

            if (pushHistory) {
                window.history.pushState({ ...state }, '', url);
            }
        } finally {
            resultsBox.classList.remove('is-loading');
        }
    };

    // 1. Chọn / bỏ chọn mức giá
    filterBar.querySelectorAll('.price-chip').forEach(btn => {
        btn.addEventListener('click', () => {
            const clickedPrice = btn.dataset.price || '';
            state.price = (state.price === clickedPrice) ? '' : clickedPrice;
            state.page = 1;
            fetchProducts();
        });
    });

    // 2. Mở / đóng dropdown sắp xếp
    const closeDropdown = () => {
        sortDropdown?.classList.remove('is-open');
        sortTrigger?.setAttribute('aria-expanded', 'false');
    };

    sortTrigger?.addEventListener('click', (e) => {
        e.stopPropagation();
        const willOpen = !sortDropdown.classList.contains('is-open');
        sortDropdown.classList.toggle('is-open', willOpen);
        sortTrigger.setAttribute('aria-expanded', willOpen ? 'true' : 'false');
    });

    filterBar.querySelectorAll('.sort-dropdown__item').forEach(btn => {
        btn.addEventListener('click', () => {
            state.sort = btn.dataset.sort || 'newest';
            state.page = 1;
            closeDropdown();
            fetchProducts();
        });
    });

    document.addEventListener('click', (e) => {
        if (sortDropdown && !sortDropdown.contains(e.target)) closeDropdown();
    });

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') closeDropdown();
    });

    // 3. Phân trang & nút "Bỏ lọc" (Event delegation vì HTML trong #categoryResults thay đổi sau fetch)
    resultsBox.addEventListener('click', (e) => {
        const pageLink = e.target.closest('.pager__item');
        if (pageLink) {
            e.preventDefault();
            state.page = parseInt(pageLink.dataset.page || '1', 10);
            fetchProducts();
            resultsBox.scrollIntoView({ behavior: 'smooth', block: 'start' });
            return;
        }

        if (e.target.closest('#clearFilterBtn')) {
            state.price = '';
            state.sort = 'newest';
            state.page = 1;
            fetchProducts();
        }
    });

    // 4. Hỗ trợ nút Back/Forward của trình duyệt
    window.addEventListener('popstate', (e) => {
        if (e.state) {
            state.price = e.state.price || '';
            state.sort = e.state.sort || 'newest';
            state.page = e.state.page || 1;
            fetchProducts(false);
        }
    });
});