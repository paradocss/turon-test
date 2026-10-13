<script>
    // Редактор номера (общий для точки у полиции и донат-раздела «Номера»).
    // mode="private": физлицо 01 D 899 RB за $ — регион (платно), «Крутить цифры / буквы», «Сохранить в инвентарь».
    // mode="legal":   юрлицо 01 899 UZB за UZC — шаг 1 «Выберите буквы» (список за фиксированную цену),
    //                 шаг 2 «Цифры» (прокрутка за UZC, регион бесплатно), «Сохранить в инвентарь».
    // state: { draft, regions[], prices{}, letterSets[], money|redbucks }. События наружу: region(code), spin(what), save, start(code).
    import { createEventDispatcher, onDestroy } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvDropdown from '@/ui/ds/SrvDropdown.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { REGIONS, regionName } from '@/ui/ds/plate.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import Plate from './Plate.svelte';

    export let mode = "private";
    export let state = null;
    export let busy = false;

    const dispatch = createEventDispatcher();
    const LETTERS = "ABCDEFGHJKLMNPRSTUVWXYZ";

    $: legal = mode === "legal";
    $: draft = state && state.draft;
    $: regions = (state && state.regions && state.regions.length) ? state.regions : REGIONS;
    $: prices = (state && state.prices) || {};
    $: letterSets = (state && state.letterSets) || [];
    $: balance = state ? (legal ? Number(state.redbucks) || 0 : Number(state.money) || 0) : 0;
    $: cur = legal ? DONATE : "$";
    $: regionOptions = regions.map(r => ({ value: r.code, label: `${r.code} · ${r.name}` }));
    $: spinDigitsPrice = Number(prices.spinDigits) || 0;
    $: spinLettersPrice = Number(prices.spinLetters) || 0;
    $: regionPrice = legal ? 0 : (Number(prices.regionChange) || 0);
    $: savePrice = legal ? 0 : (Number(prices.registration) || 0);
    $: premiumFrom = letterSets.length ? Math.max.apply(null, letterSets.map(l => Number(l.price) || 0)) : 0;
    $: commonSets = letterSets.filter(l => (Number(l.price) || 0) < premiumFrom || letterSets.length === 1);
    $: premiumSets = letterSets.filter(l => (Number(l.price) || 0) >= premiumFrom && letterSets.length > 1);

    // ── Анимация прокрутки 0,5 с: пока крутится — случайные символы, затем новые значения
    let anim = null;        // { what: "digits" | "letters" | "all" }
    let animText = null;    // текст таблички во время анимации
    let timer = null, stopTimer = null;
    let lastDigits = null, lastLetters = null;

    const mainOf = (d) => !d ? "" : (d.kind === "legal" ? `${d.digits} ${d.letters}` : `${d.letters[0]} ${d.digits} ${d.letters.slice(1)}`);
    const rndDigits = () => String(Math.floor(Math.random() * 1000)).padStart(3, "0");
    const rndLetters = (n) => { let s = ""; for (let i = 0; i < n; i++) s += LETTERS[Math.floor(Math.random() * LETTERS.length)]; return s; };

    const startAnim = (what, d) => {
        stopAnim();
        anim = { what };
        const tick = () => {
            const digits = what === "letters" ? d.digits : rndDigits();
            const letters = what === "digits" ? d.letters : rndLetters(3);
            animText = mainOf({ kind: d.kind, digits, letters });
        };
        tick();
        timer = setInterval(tick, 60);
        stopTimer = setTimeout(stopAnim, 500);
    };
    const stopAnim = () => {
        if (timer) clearInterval(timer);
        if (stopTimer) clearTimeout(stopTimer);
        timer = stopTimer = null;
        anim = null;
        animText = null;
    };
    onDestroy(stopAnim);

    // Черновик обновился с сервера → крутим ту часть, что изменилась
    $: if (draft) {
        if (lastDigits !== null && (draft.digits !== lastDigits || draft.letters !== lastLetters)) {
            const what = draft.letters !== lastLetters && draft.digits !== lastDigits ? "all" : (draft.letters !== lastLetters ? "letters" : "digits");
            startAnim(what, draft);
        }
        lastDigits = draft.digits;
        lastLetters = draft.letters;
    } else {
        lastDigits = lastLetters = null;
    }

    const can = (price) => !busy && !anim && balance >= price;
    const onRegion = (e) => { if (draft && e.detail !== draft.region) dispatch("region", e.detail); };
    const spin = (what) => { if (can(what === "letters" ? spinLettersPrice : spinDigitsPrice)) dispatch("spin", what); };
    const save = () => { if (can(savePrice)) dispatch("save"); };
    const start = (code, price) => { if (!busy && balance >= price) dispatch("start", code); };
</script>

<div class="pl-editor" class:is-legal={legal}>
    {#if legal && !draft}
        <!-- Шаг 1: буквы -->
        <div class="pl-step">
            <span class="pl-step__num">1</span>
            <div>
                <div class="pl-step__title">Выберите буквы</div>
                <div class="pl-step__sub">Буквы фиксируются после покупки, цифры крутятся отдельно</div>
            </div>
        </div>
        {#if letterSets.length === 0}
            <div class="ui-empty"><div class="ui-empty__title">Список буквосочетаний пуст</div></div>
        {/if}
        {#if premiumSets.length}
            <div class="pl-sets__head"><Icon name="crown" size="sm" /><span>Красивые</span></div>
            <div class="pl-sets">
                {#each premiumSets as l (l.code)}
                    <button class="pl-set pl-set--premium" type="button" disabled={busy || balance < l.price} on:click={() => start(l.code, l.price)}>
                        <Plate size="s" region="01" main={`899 ${l.code}`} />
                        <span class="pl-set__row">
                            <span class="ui-badge ui-badge--vip">Красивый</span>
                            <span class="ui-price ui-price--donate ui-price--sm"><Icon name="gem" size="sm" />{fmt(l.price)}</span>
                        </span>
                    </button>
                {/each}
            </div>
        {/if}
        {#if commonSets.length}
            <div class="pl-sets__head"><span>Обычные</span></div>
            <div class="pl-sets">
                {#each commonSets as l (l.code)}
                    <button class="pl-set" type="button" disabled={busy || balance < l.price} on:click={() => start(l.code, l.price)}>
                        <Plate size="s" region="01" main={`899 ${l.code}`} />
                        <span class="pl-set__row">
                            <span class="ui-badge">Обычный</span>
                            <span class="ui-price ui-price--donate ui-price--sm"><Icon name="gem" size="sm" />{fmt(l.price)}</span>
                        </span>
                    </button>
                {/each}
            </div>
        {/if}
        <div class="pl-hint"><Icon name="info" size="sm" /><span>Купить за {fmt(letterSets.length ? Math.min.apply(null, letterSets.map(l => l.price)) : 0)}–{fmt(premiumFrom)} {DONATE}: после покупки буквы фиксированы, цифры — случайные, их можно крутить за {fmt(spinDigitsPrice)} {DONATE}.</span></div>
    {:else if draft}
        {#if legal}
            <div class="pl-step">
                <span class="pl-step__num">2</span>
                <div>
                    <div class="pl-step__title">Цифры</div>
                    <div class="pl-step__sub">Буквы «{draft.letters}» куплены · регион меняется бесплатно</div>
                </div>
            </div>
        {/if}

        <div class="pl-hero">
            <Plate size="l" number={draft.number} region={draft.region} main={animText != null ? animText : mainOf(draft)} class={anim ? "is-spinning" : ""} />
        </div>

        <div class="pl-region">
            <span class="pl-region__label">Регион: <b>{draft.region} {regionName(draft.region, regions)}</b></span>
            <SrvDropdown value={draft.region} options={regionOptions} width="calc(16 * var(--srv-rem))" disabled={busy || !!anim} on:change={onRegion} />
            {#if regionPrice > 0}
                <span class="pl-region__price" class:is-short={balance < regionPrice}>смена · {fmt(regionPrice)} $</span>
            {:else}
                <span class="pl-region__price">смена бесплатно</span>
            {/if}
        </div>

        <div class="pl-actions">
            <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" disabled={!can(spinDigitsPrice)} on:click={() => spin("digits")}>
                <span>Крутить цифры</span><span class="pl-btn__price" class:is-short={balance < spinDigitsPrice}>· {fmt(spinDigitsPrice)} {cur}</span>
            </button>
            {#if !legal}
                <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" disabled={!can(spinLettersPrice)} on:click={() => spin("letters")}>
                    <span>Крутить буквы</span><span class="pl-btn__price" class:is-short={balance < spinLettersPrice}>· {fmt(spinLettersPrice)} {cur}</span>
                </button>
            {/if}
        </div>

        <div class="pl-save">
            <button class="ui-btn {legal ? 'ui-btn--donate' : 'ui-btn--primary'} ui-btn--l" type="button" disabled={!can(savePrice)} on:click={save}>
                <Icon name="package" />
                <span>Сохранить в инвентарь</span>
                {#if savePrice > 0}<span class="pl-btn__price" class:is-short={balance < savePrice}>· {fmt(savePrice)} {cur}</span>{/if}
            </button>
            {#if balance < Math.min(savePrice, spinDigitsPrice) && !legal}
                <span class="pl-save__warn"><Icon name="triangle-alert" size="sm" /><span>Недостаточно $ на руках</span></span>
            {:else if legal && balance < spinDigitsPrice}
                <span class="pl-save__warn"><Icon name="triangle-alert" size="sm" /><span>Недостаточно {DONATE} для прокрутки</span></span>
            {/if}
        </div>

        {#if legal}
            <div class="pl-hint"><Icon name="info" size="sm" /><span>Незавершённый номер при закрытии не возвращает {DONATE}. Потрачено: {fmt(draft.paid || 0)} {DONATE}.</span></div>
        {:else}
            <div class="pl-hint"><Icon name="info" size="sm" /><span>Первый вариант — бесплатно. Номер становится предметом: его можно поставить на свою машину, продать или передать.</span></div>
        {/if}
    {:else}
        <div class="ui-empty"><div class="ui-empty__title">Загрузка…</div></div>
    {/if}
</div>
