<script>
    // Выпадающий список дизайн-системы (макет «Компонент · Выпадающий список с поиском»).
    // Нативный <select> во встроенном браузере RAGE не раскрывается — поэтому свой.
    // options: [{ value, label, sub?, off? }]. Поиск появляется сам, если опций больше 12.
    // У нижней кромки прокручиваемого контейнера список раскрывается вверх.
    // Клавиатура: ↓/Enter — открыть, ↑/↓ — выбор, Enter — подтвердить, Esc — закрыть (не закрывая окно под ним).
    import './srv-dropdown.scss';
    import { tick, createEventDispatcher } from 'svelte';
    import Icon from './Icon.svelte';

    export let value;
    export let options = [];
    export let placeholder = 'Выберите…';
    export let disabled = false;
    export let width = '';
    export let limit = 50;
    let className = '';
    export { className as class };

    const dispatch = createEventDispatcher();

    let open = false;
    let up = false;
    let root;
    let menu;
    let query = '';
    let searchInput;
    let hi = 0;

    $: current = options.find(o => o.value === value || String(o.value) === String(value));
    $: search = options.length > 12;
    $: filtered = query
        ? options.filter(o => (String(o.label) + ' ' + (o.sub || '')).toLowerCase().includes(query.toLowerCase().trim()))
        : options;
    $: shown = filtered.slice(0, limit);

    const spaceAround = () => {
        const rect = root.getBoundingClientRect();
        let bottom = window.innerHeight;
        let top = 0;
        for (let el = root.parentElement; el; el = el.parentElement) {
            const ov = getComputedStyle(el).overflowY;
            if (ov === 'auto' || ov === 'scroll' || ov === 'hidden') {
                const r = el.getBoundingClientRect();
                bottom = Math.min(bottom, r.bottom);
                top = Math.max(top, r.top);
                break;
            }
        }
        return { below: bottom - rect.bottom, above: rect.top - top };
    };

    const openMenu = async () => {
        if (disabled) return;
        open = true;
        query = '';
        const fs = parseFloat(getComputedStyle(root).fontSize) || 13;
        const need = Math.min(shown.length * fs * 2.2 + (search ? fs * 3 : fs), fs * 19);
        const sp = spaceAround();
        up = sp.below < need && sp.above > sp.below;
        hi = Math.max(0, shown.findIndex(o => current && o.value === current.value));
        await tick();
        if (search && searchInput) searchInput.focus();
        scrollHi();
    };
    const closeMenu = () => {
        open = false;
        query = '';
    };
    const toggle = () => (open ? closeMenu() : openMenu());

    const choose = (o) => {
        if (!o || o.off) return;
        value = o.value;
        closeMenu();
        dispatch('change', o.value);
        root && root.querySelector('.srv-dd__btn') && root.querySelector('.srv-dd__btn').focus();
    };

    const scrollHi = async () => {
        await tick();
        if (!menu) return;
        const el = menu.querySelector('.srv-dd__opt.is-hi');
        if (el && el.scrollIntoView) el.scrollIntoView({ block: 'nearest' });
    };

    const onKeydown = (e) => {
        if (!open) {
            if (e.keyCode === 40 || e.keyCode === 13) { e.preventDefault(); openMenu(); }
            return;
        }
        if (e.keyCode === 40) { e.preventDefault(); hi = Math.min(shown.length - 1, hi + 1); scrollHi(); }
        else if (e.keyCode === 38) { e.preventDefault(); hi = Math.max(0, hi - 1); scrollHi(); }
        else if (e.keyCode === 13) { e.preventDefault(); choose(shown[hi]); }
        else if (e.keyCode === 27) { e.preventDefault(); e.stopPropagation(); }
    };
    // Esc ловим на keyup и не пускаем выше — иначе закроется вся панель
    const onKeyup = (e) => {
        if (e.keyCode === 27 && open) {
            e.stopPropagation();
            closeMenu();
        }
    };
    const onWindowDown = (e) => {
        if (open && root && !root.contains(e.target)) closeMenu();
    };
    const onQuery = () => { hi = 0; };
</script>

<svelte:window on:mousedown={onWindowDown} />

<div class="srv-dd {className}" class:is-open={open} bind:this={root} style={width ? `min-width:${width}` : ''}
     on:keydown={onKeydown} on:keyup={onKeyup}>
    <button type="button" class="srv-dd__btn" class:is-open={open} {disabled} on:click={toggle}
            aria-haspopup="listbox" aria-expanded={open ? 'true' : 'false'}>
        <span class="srv-dd__val" class:srv-dd__ph={!current}>{current ? current.label : placeholder}</span>
        <Icon name="chevron-down" class="srv-dd__chev" />
    </button>
    {#if open}
        <div class="srv-dd__menu" class:srv-dd__menu--up={up} role="listbox" bind:this={menu}>
            {#if search}
                <input class="srv-dd__search" type="text" placeholder="Поиск…" aria-label="Поиск по списку"
                       bind:this={searchInput} bind:value={query} on:input={onQuery} />
            {/if}
            {#each shown as o, i}
                <button type="button" class="srv-dd__opt" role="option" disabled={o.off}
                        class:is-selected={current && o.value === current.value} class:is-hi={i === hi}
                        aria-selected={current && o.value === current.value ? 'true' : 'false'}
                        on:mouseenter={() => (hi = i)} on:click={() => choose(o)}>
                    <span>{o.label}</span>{#if o.sub}<small>{o.sub}</small>{/if}
                </button>
            {/each}
            {#if !filtered.length}
                <div class="srv-dd__empty">Ничего не найдено</div>
            {:else if filtered.length > limit}
                <div class="srv-dd__empty">Ещё {filtered.length - limit} — уточните поиск</div>
            {/if}
            <div class="srv-dd__empty srv-dd__keys">↑ ↓ выбор · Enter — подтвердить · Esc — закрыть</div>
        </div>
    {/if}
</div>
