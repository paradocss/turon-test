<script>
    // Свой выпадающий список: нативный <select> во встроенном браузере RAGE не раскрывается.
    // options: [{ value, label }]; для длинных списков (> 12) есть поиск.
    import { tick } from 'svelte';
    export let value;
    export let options = [];
    export let placeholder = '—';
    export let width = '';
    let className = '';
    export { className as class };

    let open = false;
    let root;
    let query = '';
    let searchInput;

    $: current = options.find(o => o.value === value || String(o.value) === String(value));
    $: shown = query
        ? options.filter(o => String(o.label).toLowerCase().includes(query.toLowerCase().trim()))
        : options;

    let up = false;
    // Раскрывать вверх, если снизу не хватает места внутри прокручиваемого контейнера
    const spaceBelow = () => {
        const rect = root.getBoundingClientRect();
        let limit = window.innerHeight;
        for (let el = root.parentElement; el; el = el.parentElement) {
            const ov = getComputedStyle(el).overflowY;
            if (ov === 'auto' || ov === 'scroll' || ov === 'hidden') {
                limit = Math.min(limit, el.getBoundingClientRect().bottom);
                break;
            }
        }
        return { below: limit - rect.bottom, above: rect.top };
    };

    const toggle = async () => {
        open = !open;
        query = '';
        if (open) {
            const need = Math.min(options.length * 32 + (options.length > 12 ? 44 : 8), 310);
            const sp = spaceBelow();
            up = sp.below < need && sp.above > sp.below;
        }
        if (open && options.length > 12) {
            await tick();
            searchInput && searchInput.focus();
        }
    };
    const choose = (o) => {
        value = o.value;
        open = false;
    };
    const onWindowDown = (e) => {
        if (open && root && !root.contains(e.target)) open = false;
    };
</script>

<svelte:window on:mousedown={onWindowDown} />

<div class="ap-select {className}" class:open class:up bind:this={root} style={width ? `min-width:${width}` : ''}>
    <button type="button" class="ap-select__btn" on:click={toggle}>
        <span class="ap-select__label" class:ap-muted={!current}>{current ? current.label : placeholder}</span>
        <span class="ap-select__arrow">▾</span>
    </button>
    {#if open}
        <div class="ap-select__menu">
            {#if options.length > 12}
                <input class="ap-select__search" placeholder="Поиск…" bind:this={searchInput} bind:value={query} />
            {/if}
            <div class="ap-select__list">
                {#each shown as o}
                    <div class="ap-select__opt" class:active={current && o.value === current.value} on:click={() => choose(o)}>{o.label}</div>
                {:else}
                    <div class="ap-select__empty">Ничего не найдено</div>
                {/each}
            </div>
        </div>
    {/if}
</div>
