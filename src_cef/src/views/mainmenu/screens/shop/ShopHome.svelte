<script>
    // Магазин · Витрина (макет ShopHome.dc.html). Данные — как у донат-магазина: наборы rpc donate.getPack,
    // кейсы rpc donate.roulette.getList, «Предложение дня» — accountUnique ("cases_<i>_<used>" / "packages_<i>_<used>").
    import { getContext, onDestroy } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { accountUnique } from 'store/account';
    import { state as casesState, requestState } from '../../../cases/store.js';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import CaseArt from '@/ui/ds/CaseArt.svelte';
    import { caseTheme, RARITY_CLASS } from '@/ui/ds/caseArt.js';

    const ds = getContext("donate");

    let packs = null;
    // index = id кейса (как в ds.openCase и accountUnique «cases_<id>_<used>»)
    let cases = null;
    $: cases = $casesState && Array.isArray($casesState.cases) ? $casesState.cases.map((c) => ({ index: c.id, name: c.name, price: c.price, desc: c.desc || "" })) : null;
    let vip = null;
    let failed = false;
    const load = () => {
        failed = false;
        executeClientAsync("donate.getPack").then((r) => { packs = r && typeof r === "string" ? JSON.parse(r) : []; }).catch(() => failed = true);
        requestState(); // кейсы — новая система (views/cases/store.js), старый список рулетки пуст
        executeClientAsync("donate.vipLists").then((r) => { vip = r && typeof r === "string" ? JSON.parse(r) : []; }).catch(() => {});
    };
    load();
    $: ready = packs !== null && cases !== null;

    // ---- Баннер: 3 слайда, листаются сами каждые 7 с ----
    const findCase = (name) => (cases || []).find((c) => String(c.name).toLowerCase() === name);
    $: topCase = findCase("лютый кейс") || (cases || []).slice().sort((a, b) => b.price - a.price)[0];
    $: sub = (vip || []).find((v) => v.id === 0);
    $: minPack = (packs || []).reduce((m, p) => (m === null || p.price < m ? p.price : m), null);
    $: slides = [
        topCase && { r: RARITY_CLASS[caseTheme(topCase.name)[1]], art: topCase.name, tag: "Кейс", title: topCase.name,
            text: topCase.desc || "Автомобили, одежда и редкие предметы. У каждого кейса свой гарант.",
            price: fmt(topCase.price), note: "×10 — со скидкой", go: () => ds.openCase(topCase.index) },
        sub && { r: "r-pink", art: "Особенный кейс", tag: "Подписка", title: "Подписка на 30 дней",
            text: (sub.list || []).slice(0, 3).join(" "), price: fmt(sub.price), note: "за 30 дней", go: () => ds.go("premium") },
        minPack !== null && { r: "r-yellow", icon: "gift", tag: "Наборы", title: `Наборы от ${fmt(minPack)} ${DONATE}`,
            text: `Деньги, VIP, кейс, лицензии и вещи одной покупкой. ${packs.length} наборов на выбор.`,
            price: "от " + fmt(minPack), note: `${packs.length} наборов`, go: () => ds.go("packs") },
    ].filter(Boolean);
    let s = 0;
    $: slide = slides[s % (slides.length || 1)];
    const timer = setInterval(() => { if (slides.length > 1) s = (s + 1) % slides.length; }, 7000);
    onDestroy(() => clearInterval(timer));

    // ---- Предложение дня ----
    let offer = null;
    $: {
        offer = null;
        if (ready && $accountUnique) {
            const d = String($accountUnique).split("_");
            const list = d[0] === "cases" ? cases : d[0] === "packages" ? packs : null;
            const id = Number(d[1]);
            const item = list && list.find((x) => Number(d[0] === "cases" ? x.index : x.id) === id);
            if (item) offer = { kind: d[0], item, used: !!Number(d[2]) };
        }
    }
    $: offerPrice = offer ? Math.round(offer.item.price * 0.7) : 0;
    const onOffer = () => {
        if (!offer || offer.used) return;
        if (offer.kind === "cases") ds.openCase(offer.item.index);
        else ds.buyPack(offer.item);
    };

    // Время до 00:00 по серверу — от локальных часов игрока
    let now = Date.now();
    const tick = setInterval(() => now = Date.now(), 1000);
    onDestroy(() => clearInterval(tick));
    $: left = (() => {
        const d = new Date(now), m = new Date(d); m.setHours(24, 0, 0, 0);
        const t = Math.max(0, Math.floor((m - d) / 1000));
        const p = (n) => String(n).padStart(2, "0");
        return `${p(Math.floor(t / 3600))}:${p(Math.floor(t / 60) % 60)}:${p(t % 60)}`;
    })();

    const SECTIONS = [
        { id: "packs", icon: "gift", title: "Наборы", sub: () => packs ? `${packs.length} наборов · от ${fmt(minPack || 0)} ${DONATE}` : "деньги, VIP, кейсы" },
        { id: "premium", icon: "crown", title: "VIP", sub: () => "VIP и подписка" },
        { id: "cases", icon: "package", title: "Кейсы", sub: () => "гарант у каждого кейса" },
        { id: "numbers", icon: "car", title: "Номера", sub: () => "авто и SIM" },
        { id: "exchange", icon: "banknote", title: "Обмен", sub: () => `${DONATE} → $ наличными` },
        { id: "services", icon: "user", title: "Услуги", sub: () => "имя, внешность, warn" },
    ];

    const openBattlePass = () => ds.go("bp");
</script>

<div class="mm-scr mm-scr--ShopHome">
{#if failed}
    <div class="win-body" style="align-items: center; justify-content: center;">
        <div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-triangle-alert" aria-hidden="true"></i></div><p class="ui-empty__title">Не удалось загрузить магазин</p><p class="ui-empty__text">Сервер не ответил. Баланс и покупки в безопасности — попробуйте ещё раз.</p><button class="ui-btn ui-btn--primary" type="button" on:click={load} style="margin-top: 16px;"><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Повторить</span></button></div>
    </div>
{:else if !ready}
    <div class="win-body" style="flex-direction: column;">
        <div style="display: grid; grid-template-columns: minmax(0, 1fr) calc(30 * var(--srv-rem)); gap: calc(1.25 * var(--srv-rem)); flex: 1; min-height: 0;">
            <div class="tile aload" style="display: flex;"><span class="aspin" style="width: calc(2.5 * var(--srv-rem)); height: calc(2.5 * var(--srv-rem));"></span><span>Загружаем магазин…</span></div>
            <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));"><span class="skel" style="width: 50%;"></span><span class="skel" style="height: calc(14 * var(--srv-rem));"></span><span class="skel" style="width: 70%;"></span></div>
        </div>
    </div>
{:else}
    <div class="win-body" style="flex-direction: column;">
        <div style="display: grid; grid-template-columns: minmax(0, 1fr) calc(30 * var(--srv-rem)); gap: calc(1.25 * var(--srv-rem)); flex: 1; min-height: 0;">
            {#if slide}
                <section class={slide.r} style="position: relative; border-radius: var(--radius-lg); overflow: hidden; background: var(--r-grad); box-shadow: inset 0 0 0 1px var(--r-c); display: flex; align-items: center; padding: calc(3 * var(--srv-rem)); gap: calc(3 * var(--srv-rem));">
                    <div style="flex: 1; display: flex; flex-direction: column; gap: calc(1 * var(--srv-rem)); max-width: calc(34 * var(--srv-rem));">
                        <span class="ui-badge ui-badge--hit" style="align-self: flex-start;">{slide.tag}</span>
                        <div style="font-family: var(--font-display); font-size: calc(3 * var(--srv-rem)); line-height: 1.05; font-weight: 800; text-transform: uppercase;">{slide.title}</div>
                        <p class="t-secondary" style="margin: 0; font-size: calc(1 * var(--srv-rem));">{slide.text}</p>
                        <div style="display: flex; align-items: center; gap: calc(1 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">
                            <button class="ui-btn ui-btn--donate ui-btn--l" type="button" on:click={slide.go}><i class="ic ic-gem" aria-hidden="true"></i><span>{slide.price}</span></button>
                            <span class="t-muted" style="font-size: calc(0.875 * var(--srv-rem));">{slide.note}</span>
                        </div>
                    </div>
                    {#if slide.art}
                        <div style="width: calc(30 * var(--srv-rem)); height: calc(24.375 * var(--srv-rem)); flex: none;"><CaseArt name={slide.art} /></div>
                    {:else}
                        <div class="mm-shot" style="width: calc(22 * var(--srv-rem)); height: calc(22 * var(--srv-rem)); flex: none; background: var(--overlay); border-radius: 50%;"><i class="ic ic-{slide.icon}" aria-hidden="true" style="color: var(--r); width: calc(9 * var(--srv-rem)); height: calc(9 * var(--srv-rem)); max-width: none; max-height: none;"></i></div>
                    {/if}
                    {#if slides.length > 1}
                        <div style="position: absolute; left: calc(3 * var(--srv-rem)); bottom: calc(1.75 * var(--srv-rem)); display: flex; gap: calc(0.5 * var(--srv-rem));">
                            {#each slides as x, i}<button class="sdot" class:is-selected={i === s % slides.length} type="button" on:click={() => s = i} aria-label={"Баннер " + (i + 1) + ": " + x.title}></button>{/each}
                        </div>
                    {/if}
                </section>
            {:else}
                <section class="tile"></section>
            {/if}

            {#if offer}
                <aside class="tile offer {offer.used ? 'is-used' : ''} {offer.kind === 'cases' ? RARITY_CLASS[caseTheme(offer.item.name)[1]] : 'r-yellow'}">
                    <div style="display: flex; align-items: center; justify-content: space-between;">
                        <div class="tile__k" style="color: var(--text-primary);"><i class="ic ic-sparkles" aria-hidden="true"></i>Предложение дня</div>
                        <span class="t-num-small" style="color: var(--warning);">{offer.used ? "новое через " + left : "до 00:00 · " + left}</span>
                    </div>
                    <div class="offer__art" style="height: calc(15.625 * var(--srv-rem));">
                        {#if offer.kind === "cases"}<CaseArt name={offer.item.name} />{:else}<div class="mm-shot" style="height: 100%;"><i class="ic ic-gift" aria-hidden="true" style="color: var(--r); width: calc(7 * var(--srv-rem)); height: calc(7 * var(--srv-rem));"></i></div>{/if}
                    </div>
                    <div style="display: flex; align-items: flex-start; justify-content: space-between; gap: calc(0.75 * var(--srv-rem));">
                        <div><div style="font-family: var(--font-display); font-size: calc(1.5 * var(--srv-rem)); font-weight: 800; line-height: 1.1;">{offer.item.name}</div><div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem)); margin-top: calc(0.25 * var(--srv-rem));">{offer.used ? "Скидка уже использована" : "Персонально для вас · одна покупка"}</div></div>
                        {#if offer.used}<span class="ui-badge ui-badge--success">Использовано</span>{:else}<span class="off">−30%</span>{/if}
                    </div>
                    {#if !offer.used}
                        <div style="display: flex; align-items: baseline; gap: calc(0.75 * var(--srv-rem));"><span class="ui-price ui-price--donate" style="font-size: calc(1.75 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i><span>{fmt(offerPrice)}</span></span><s class="t-muted" style="font-weight: 600;">{fmt(offer.item.price)} {DONATE}</s></div>
                        <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Одна покупка со скидкой, действует до 00:00{offer.kind === "cases" ? " — и на странице кейса тоже" : ""}.</div>
                        <button class="ui-btn ui-btn--donate ui-btn--l" type="button" on:click={onOffer} style="margin-top: auto;"><span>{offer.kind === "cases" ? "К кейсу" : "Купить"} за {fmt(offerPrice)} {DONATE}</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>
                    {:else}
                        <div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem));"><b style="display: block; color: var(--text-primary); font-size: calc(1 * var(--srv-rem));">Новое предложение завтра</b>В 00:00 по серверу выпадет новое случайное предложение со скидкой −30%.</div>
                        <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" on:click={() => ds.go("cases")} style="margin-top: auto;"><span>Все кейсы</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>
                    {/if}
                </aside>
            {:else}
                <aside class="tile offer is-used">
                    <div class="tile__k" style="color: var(--text-primary);"><i class="ic ic-sparkles" aria-hidden="true"></i>Предложение дня</div>
                    <div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem)); margin-top: auto;"><b style="display: block; color: var(--text-primary); font-size: calc(1 * var(--srv-rem));">Предложения пока нет</b>Персональная скидка −30% появится после 00:00 по серверу.</div>
                    <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" on:click={() => ds.go("cases")}><span>Все кейсы</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>
                </aside>
            {/if}
        </div>

        <section style="flex: none; display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)) 1.25fr; gap: calc(0.75 * var(--srv-rem));">
            {#each SECTIONS as t}
                <button class="sec" type="button" on:click={() => ds.go(t.id)}><span class="sec__ic"><i class="ic ic-{t.icon}" aria-hidden="true"></i></span><span style="min-width: 0; text-align: left;"><span style="display: block; font-weight: 700;">{t.title}</span><span class="t-muted" style="display: block; font-size: calc(0.75 * var(--srv-rem)); white-space: nowrap; overflow: hidden; text-overflow: ellipsis;">{t.sub()}</span></span></button>
            {/each}
            <button class="sec sec--bp" type="button" on:click={openBattlePass}><span class="sec__ic"><i class="ic ic-ticket" aria-hidden="true"></i></span><span style="flex: 1; min-width: 0; text-align: left;"><span style="display: block; font-weight: 700;">Battle Pass</span><span class="t-muted" style="display: block; font-size: calc(0.75 * var(--srv-rem));">Награды → Battle Pass</span></span><i class="ic ic-sm ic-arrow-up-right" aria-hidden="true" style="color: var(--warning);"></i></button>
        </section>
    </div>
{/if}
</div>
