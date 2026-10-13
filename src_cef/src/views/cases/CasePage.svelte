<script>
    // Страница кейса: покупка ×1 / ×10 (−10%), «Купить и открыть», открытие своих, гарант, шансы, содержимое по редкостям
    import { onMount, onDestroy } from 'svelte';
    import { accountUnique } from 'store/account';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt, plural, pct, minutesToClock } from '@/ui/ds/fmt.js';
    import { state, items, opening, busy, reelCase, requestItems, buy, open, finishSpin, rarity, toast, RARITY } from './store.js';
    import { go, modal } from './nav.js';
    import { caseRarity, finalPrice, hasUnique, sortItems, chanceByRarity } from './util.js';
    import Art from './parts/Art.svelte';
    import Price from './parts/Price.svelte';
    import Reel from './parts/Reel.svelte';

    export let caseId;
    export let autoOpen = 0;

    $: c = $state && $state.cases ? $state.cases.find(x => x.id === caseId) : null;
    $: list = $items[caseId];
    $: sorted = sortItems(list);
    $: byRarity = chanceByRarity(list);
    $: r = rarity(caseRarity(c, list));
    $: requestItems(caseId);

    onMount(() => reelCase.set(caseId));
    onDestroy(() => {
        reelCase.set(null);
        finishSpin(); // ушли со страницы во время прокрутки — сразу показываем выигрыш
    });

    // ── открытие своих
    let fast = false;
    let n = 1;
    $: owned = c ? c.owned || 0 : 0;
    $: counts = [1, 5, 10].filter(v => v === 1 || v <= owned);
    $: openN = Math.max(1, Math.min(n, owned || 1));
    $: waiting = $opening && $opening.phase === "wait";
    const doOpen = () => {
        if (!c || owned <= 0 || waiting) return;
        open(caseId, openN, fast);
    };

    let autoDone = false;
    $: if (autoOpen && !autoDone && c) {
        autoDone = true;
        if (owned > 0) open(caseId, Math.min(autoOpen, owned), fast);
    }

    // ── покупка
    let qty = 1;
    $: base = c ? (qty === 10 ? c.price10 : c.price) : 0;
    $: total = c ? finalPrice(base, caseId, $accountUnique) : 0;
    $: oldPrice = c && (qty === 10 || hasUnique($accountUnique, caseId)) ? c.price * qty : 0;
    $: balance = $state ? $state.balance || 0 : 0;
    $: discount = $state ? Math.round(($state.x10Discount || 0) * 100) : 0;

    const doBuy = (then) => {
        if (!c || $busy.buy || waiting) return;
        if (balance < total) {
            toast("error", "Недостаточно UZC", `Нужно ${fmt(total)} UZC, на счёте ${fmt(balance)}. Пополните баланс.`);
            return;
        }
        buy(caseId, qty, then, fast);
    };

    // ── лента
    let reel;
    $: spinning = $opening && $opening.phase === "spin" && $opening.caseId === caseId;
    export const skip = () => reel && reel.skip();

    $: pityDone = c && c.pityEvery > 0 ? c.pityEvery - c.pityLeft : 0;
</script>

{#if !$state}
    <span class="ui-skel" style="height: calc(15 * var(--srv-rem)); border-radius: var(--radius-lg); margin-bottom: 1.5em;"></span>
{:else if !c}
    <div class="ui-empty cs-empty">
        <div class="ui-empty__art"><Icon name="gift" /></div>
        <p class="ui-empty__title">Кейс недоступен</p>
        <p class="ui-empty__text">Его убрали из продажи или он ещё не загрузился. Вернитесь к списку кейсов.</p>
        <button class="ui-btn ui-btn--primary" type="button" on:click={() => go("list")}>Все кейсы</button>
    </div>
{:else}
    {#if spinning}
        <section class="cs-tile cs-reelbox">
            <span class="cs-reelbox__title t-overline">Открываем «{c.name}»</span>
            <Reel bind:this={reel} pool={list || []} win={$opening.wins[0]} on:done={finishSpin} />
            <button class="ui-btn ui-btn--secondary ui-btn--s cs-reelbox__skip" type="button" on:click={skip}><Icon name="skip-forward" /><span>Пропустить</span></button>
        </section>
    {:else}
        <section class="cs-hero {r.cls}">
            <div class="cs-hero__art"><Art image={c.image} alt={c.name} kind="case" /></div>
            <div class="cs-hero__info">
                <button class="ui-btn ui-btn--ghost ui-btn--s cs-hero__back" type="button" on:click={() => go("list")}><Icon name="chevron-left" /><span>Все кейсы</span></button>
                <div class="cs-hero__title t-clamp" title={c.name}>{c.name}</div>
                {#if c.desc}<p class="cs-hero__desc">{c.desc}</p>{/if}
                {#if c.pityEvery > 0}
                    <div class="cs-pity">
                        <div class="ui-progress-head">
                            <span class="t-secondary">До гарантированного приза: {c.pityLeft} {plural(c.pityLeft, "открытие", "открытия", "открытий")}</span>
                            <span class="{rarity(c.pityRarity).cls}" style="color: var(--r); font-weight: 700;">{rarity(c.pityRarity).low} редкость</span>
                        </div>
                        <div class="cs-hbar {rarity(c.pityRarity).cls}"><span style="width: {Math.round(pityDone / c.pityEvery * 100)}%; background: var(--r);"></span></div>
                    </div>
                {/if}
            </div>
            <div class="cs-acts">
                <div class="cs-act">
                    <div class="cs-act__head"><span class="t-overline">Ваши кейсы</span><span class="cs-act__meta">В запасе <b>{fmt(owned)} шт.</b></span></div>
                    <div class="cs-act__mid">
                        {#if owned > 0}
                            <span class="t-secondary cs-small">Сколько</span>
                            <span class="cs-spacer"></span>
                            {#each counts as v}
                                <button class="cs-cnt" class:is-selected={v === openN} type="button" aria-label="Открыть {v}" on:click={() => n = v}>{v}</button>
                            {/each}
                        {:else}
                            <span class="t-secondary cs-small">{c.price > 0 ? "Кейсов нет — купите справа" : "Кейсов нет — бесплатный придёт за время в игре"}</span>
                        {/if}
                    </div>
                    <button class="ui-btn ui-btn--primary ui-btn--l" class:is-loading={waiting} type="button" disabled={owned <= 0} on:click={doOpen}>
                        <Icon name="gift" /><span>{openN <= 1 ? "Открыть кейс" : `Открыть ${openN} ${plural(openN, "кейс", "кейса", "кейсов")}`}</span>
                    </button>
                    <div class="cs-act__foot">
                        <label class="ui-toggle"><input type="checkbox" bind:checked={fast} /><span class="ui-toggle__track"></span><span>Без анимации ленты</span></label>
                    </div>
                </div>

                {#if c.price > 0}
                    <div class="cs-act cs-act--buy">
                        <div class="cs-act__head"><span class="t-overline">Купить</span><span class="cs-act__meta">{fmt(finalPrice(c.price, caseId, $accountUnique))} UZC за штуку</span></div>
                        <div class="cs-act__mid">
                            <button class="cs-cnt" class:is-selected={qty === 1} type="button" on:click={() => qty = 1}>×1</button>
                            <button class="cs-cnt" class:is-selected={qty === 10} type="button" on:click={() => qty = 10}>×10</button>
                            {#if qty === 10 && discount > 0}<span class="ui-badge ui-badge--sale">−{discount}%</span>{/if}
                            <span class="cs-spacer"></span>
                            {#if oldPrice > total}<s class="cs-old">{fmt(oldPrice)}</s>{/if}
                            <Price value={total} />
                        </div>
                        <div class="cs-act__btns">
                            <button class="ui-btn ui-btn--secondary ui-btn--l" class:is-loading={$busy.buy} type="button" on:click={() => doBuy(null)}>Купить</button>
                            <button class="ui-btn ui-btn--donate ui-btn--l" class:is-loading={$busy.buy || waiting} type="button" on:click={() => doBuy("open")}>Купить и открыть{qty === 10 ? " ×10" : ""}</button>
                        </div>
                        <div class="cs-act__foot">На счёте {fmt(balance)} UZC</div>
                    </div>
                {:else}
                    <div class="cs-act">
                        <div class="cs-act__head"><span class="t-overline">Бесплатный кейс</span><Icon name="clock" size="sm" class="t-muted" /></div>
                        {#if $state.playtimeEvery > 0 && $state.playtimeCase === caseId}
                            <div class="t-secondary cs-small">Каждые {minutesToClock($state.playtimeEvery)} игры без АФК кейс сам появится в «Мои кейсы».</div>
                            <div class="ui-progress-head cs-tiny" style="margin: 0;"><span class="t-secondary">Осталось {minutesToClock($state.playtimeEvery - $state.playtime)}</span><span class="t-num-small">{Math.min(100, Math.round($state.playtime / $state.playtimeEvery * 100))}%</span></div>
                            <div class="cs-hbar"><span style="width: {Math.min(100, Math.round($state.playtime / $state.playtimeEvery * 100))}%;"></span></div>
                        {:else}
                            <div class="t-secondary cs-small">Этот кейс не продаётся — его выдают в наградах и событиях.</div>
                        {/if}
                    </div>
                {/if}
            </div>
        </section>
    {/if}

    <section>
        <div class="cs-head">
            <h2 class="cs-h2">Что внутри</h2>
            <span class="t-muted cs-small">{list ? `${list.length} ${plural(list.length, "предмет", "предмета", "предметов")} · справа цена продажи` : "Загружаем…"}</span>
            <span class="cs-spacer"></span>
            <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" disabled={!list} on:click={() => modal.set({ type: "odds", caseId })}><Icon name="percent" /><span>Шансы</span></button>
            {#if list}
                {#each [3, 2, 1, 0] as k}
                    {#if byRarity[k] > 0}
                        <span class="cs-legend {RARITY[k].cls}"><span class="cs-legend__sw"></span>{RARITY[k].name} {pct(byRarity[k])}</span>
                    {/if}
                {/each}
            {/if}
        </div>
        {#if !list}
            <div class="cs-grid cs-grid--6">{#each Array(12) as _}<span class="ui-skel" style="height: calc(10 * var(--srv-rem)); border-radius: var(--radius-md);"></span>{/each}</div>
        {:else if !list.length}
            <div class="ui-empty cs-empty"><div class="ui-empty__art"><Icon name="gift" /></div><p class="ui-empty__title">Содержимое уточняется</p></div>
        {:else}
            <div class="cs-grid cs-grid--6">
                {#each sorted as i (i.index)}
                    <div class="cs-loot {rarity(i.rarity).cls}" title={i.desc || i.name}>
                        <div class="cs-loot__art"><Art image={i.image} alt={i.name} /></div>
                        <span class="cs-loot__name t-clamp">{i.name}{i.max > i.min && i.min > 1 ? ` ${fmt(i.min)}–${fmt(i.max)}` : ""}</span>
                        <span class="cs-loot__meta"><span>{pct(i.chance)}</span><span>{i.sell > 0 ? fmt(i.sell) + " UZC" : "только забрать"}</span></span>
                    </div>
                {/each}
            </div>
        {/if}
    </section>
{/if}
