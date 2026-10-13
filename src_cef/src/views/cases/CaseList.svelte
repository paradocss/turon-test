<script>
    // «Все кейсы»: витрина + бесплатный кейс за время в игре + лента выпадений
    import { accountUnique } from 'store/account';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt, plural, minutesToClock } from '@/ui/ds/fmt.js';
    import { state, items, rarity } from './store.js';
    import { go } from './nav.js';
    import { caseRarity, finalPrice, hasUnique } from './util.js';
    import Art from './parts/Art.svelte';
    import Price from './parts/Price.svelte';
    import DropFeed from './parts/DropFeed.svelte';

    // Категории приходят с сервера (casesConfig.json → Categories); пустые не показываем
    let filter = "all";

    $: cases = ($state && $state.cases) || [];
    $: categories = (($state && $state.categories) || [])
        .map(c => ({ id: "cat:" + c.id, label: c.name, ids: c.cases || [] }))
        .filter(c => cases.some(x => c.ids.indexOf(x.id) !== -1));
    $: FILTERS = [{ id: "all", label: "Все" }, ...categories, { id: "mine", label: "Есть у меня" }];
    $: if (!FILTERS.find(f => f.id === filter)) filter = "all";
    $: active = FILTERS.find(f => f.id === filter);
    $: shown = cases.filter(c => filter === "all" || (filter === "mine" && c.owned > 0)
        || (active && active.ids && active.ids.indexOf(c.id) !== -1));


    $: pityCase = cases.find(c => c.pityEvery > 0);

    $: every = ($state && $state.playtimeEvery) || 0;
    $: played = ($state && $state.playtime) || 0;
    $: freeCase = $state && cases.find(c => c.id === $state.playtimeCase);
</script>

<div class="cs-cols">
    <div class="cs-main">
        <div class="cs-toolbar">
            <div class="ui-seg" role="tablist">
                {#each FILTERS as f}
                    <button class="ui-seg__item" class:is-selected={filter === f.id} type="button" role="tab" on:click={() => filter = f.id}>{f.label}</button>
                {/each}
            </div>
            {#if pityCase}
                <span class="t-muted cs-small">Гарант: {rarity(pityCase.pityRarity).low} редкость не реже чем раз в {pityCase.pityEvery} {plural(pityCase.pityEvery, "открытие", "открытия", "открытий")} кейса</span>
            {/if}
        </div>

        {#if !$state}
            <div class="cs-grid cs-grid--4">
                {#each Array(8) as _}<span class="ui-skel cs-skel-card"></span>{/each}
            </div>
        {:else if !shown.length}
            <div class="ui-empty cs-empty">
                <div class="ui-empty__art"><Icon name="gift" /></div>
                <p class="ui-empty__title">{filter === "mine" ? "Неоткрытых кейсов нет" : "Здесь пока пусто"}</p>
                <p class="ui-empty__text">{filter === "mine" ? "Купленные и подаренные кейсы появятся здесь." : "Кейсов в этой подборке нет. Посмотрите все кейсы."}</p>
                <button class="ui-btn ui-btn--primary" type="button" on:click={() => filter = "all"}>Все кейсы</button>
            </div>
        {:else}
            <div class="cs-grid cs-grid--4">
                {#each shown as c (c.id)}
                    <!-- div, а не button: внутри <button> CEF игры (Chromium 97) теряет картинку с mix-blend-mode и ломает раскладку низа -->
                    <div role="button" tabindex="0" class="ui-card ui-card--interactive ui-case cs-case {rarity(caseRarity(c, $items[c.id])).cls}"
                            on:click={() => go("case", c.id)} on:keydown={(e) => (e.key === "Enter" || e.key === " ") && go("case", c.id)} title={c.name}>
                        {#if c.owned > 0}<span class="ui-case__owned">У вас: {fmt(c.owned)}</span>{/if}
                        {#if c.price > 0 && hasUnique($accountUnique, c.id)}
                            <span class="ui-card__badges"><span class="ui-badge ui-badge--sale">−30%</span></span>
                        {:else if c.price <= 0}
                            <span class="ui-card__badges"><span class="ui-badge ui-badge--success">Бесплатный</span></span>
                        {/if}
                        <div class="cs-case__art"><Art image={c.image} alt={c.name} kind="case" /></div>
                        <h3 class="ui-card__title t-clamp">{c.name}</h3>
                        <div class="r-text cs-case__rar">Лучший приз — {rarity(caseRarity(c, $items[c.id])).low} редкость</div>
                        <div class="ui-card__foot">
                            {#if c.price > 0}
                                <Price value={finalPrice(c.price, c.id, $accountUnique)} />
                            {:else}
                                <span class="t-muted cs-small">За время в игре</span>
                            {/if}
                            <span class="ui-btn ui-btn--s {c.owned > 0 ? 'ui-btn--primary' : 'ui-btn--secondary'}">{c.owned > 0 ? "Открыть" : c.price > 0 ? "Купить" : "Подробнее"}</span>
                        </div>
                    </div>
                {/each}
            </div>
        {/if}
    </div>

    <aside class="cs-aside">
        {#if every > 0 && freeCase}
            <div class="cs-tile cs-tile--accent cs-free-mini">
                <div class="cs-free-mini__art r-blue"><Art image={freeCase.image} alt={freeCase.name} kind="case" /></div>
                <div class="cs-free-mini__main">
                    <div style="font-weight: 700;" class="t-clamp">{freeCase.name}</div>
                    <div class="t-secondary cs-small">бесплатно · через {minutesToClock(every - played)} игры</div>
                    <div class="cs-hbar" style="margin-top: 0.5em;"><span style="width: {Math.min(100, Math.round(played / every * 100))}%;"></span></div>
                </div>
                <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => go("mine")}>Мои кейсы</button>
            </div>
        {/if}
        <div class="cs-tile cs-feedbox">
            <div class="cs-feedbox__head">
                <span class="cs-dot"></span>
                <span class="cs-k" style="color: var(--text-primary); flex: 1;">Выпадает сейчас</span>
                <span class="t-muted cs-tiny">последние 30</span>
            </div>
            <div class="cs-feedbox__list" style="padding: 0 0.5em 0.5em;"><DropFeed variant="drops" limit={14} /></div>
        </div>
    </aside>
</div>
