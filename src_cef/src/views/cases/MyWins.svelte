<script>
    // «Мои выигрыши»: призы лежат здесь, пока их не заберут или не продадут. Справа — лента выпадений сервера.
    import { onMount } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { state, wins, requestWins, take, sell, rarity, toast } from './store.js';
    import { go, modal } from './nav.js';
    import { itemTitle } from './util.js';
    import Art from './parts/Art.svelte';
    import DropFeed from './parts/DropFeed.svelte';

    onMount(requestWins);

    // id, которые уже отправлены на сервер — скрываем сразу, не дожидаясь нового списка
    let gone = {};
    $: $wins, gone = {};
    $: list = ($wins || []).filter(w => !gone[w.id]);
    $: caseName = (id) => {
        const c = $state && $state.cases ? $state.cases.find(x => x.id === id) : null;
        return c ? c.name : "Кейс";
    };

    $: sellable = list.filter(w => w.sell > 0);
    $: cheap = sellable.filter(w => !w.expensive);
    $: pricey = sellable.filter(w => w.expensive);
    $: allSum = sellable.reduce((a, w) => a + w.sell, 0);
    $: cheapSum = cheap.reduce((a, w) => a + w.sell, 0);

    let skipped = 0;   // «Продать всё» пропускает дорогие — считаем на клиенте

    const hide = (ids) => { const n = Object.assign({}, gone); ids.forEach(id => n[id] = true); gone = n; };

    const takeOne = (w) => { take(w.id); hide([w.id]); toast("success", "Приз забран", itemTitle(w)); };
    const sellOne = (w) => {
        if (w.expensive) {
            modal.set({ type: "sell", win: w, onDone: () => hide([w.id]) });
            return;
        }
        sell(w.id, false);
        hide([w.id]);
        toast("success", "Продано", `${itemTitle(w)} · +${fmt(w.sell)} UZC`);
    };
    const takeAll = () => {
        if (!list.length) return;
        const n = list.length;
        take("all");
        hide(list.map(w => w.id));
        toast("success", `Забрано ${n} шт.`, "Вещи — в инвентаре, деньги и UZC — на счёте.");
    };
    const sellAll = () => {
        if (!cheap.length) return;
        const ids = cheap.map(w => w.id), count = cheap.length, sum = cheapSum, sk = pricey.length;
        modal.set({
            type: "sellAll", count, sum, skipped: sk,
            onDone: () => {
                hide(ids);
                skipped = sk;
                toast("success", `Продано ${count} шт.`, `+${fmt(sum)} UZC${sk ? ` · пропущено дорогих: ${sk}` : ""}`);
            },
        });
    };
</script>

<div class="cs-cols">
    <section class="cs-main">
        <div class="cs-sum">
            <div><div class="cs-k">Не забрано</div><div class="cs-mid">{$wins ? `${list.length} шт.` : "—"}</div></div>
            <div><div class="cs-k">Можно продать</div><div class="cs-mid" style="color: var(--success);">+{fmt(allSum)} UZC</div></div>
            <span class="cs-spacer"></span>
            {#if skipped > 0 && pricey.length}<span class="cs-pill-warn"><Icon name="triangle-alert" />Пропущено дорогих: {skipped}</span>{/if}
            <button class="ui-btn ui-btn--secondary" type="button" disabled={!list.length} on:click={takeAll}><Icon name="package" /><span>Забрать всё</span></button>
            <button class="ui-btn ui-btn--danger" type="button" disabled={!cheap.length} on:click={sellAll}>{cheap.length ? `Продать всё · +${fmt(cheapSum)} UZC` : "Продать всё"}</button>
        </div>

        <div class="cs-tile cs-list">
            {#if $wins === null}
                {#each Array(6) as _}<span class="ui-skel cs-skel-row"></span>{/each}
            {:else if !list.length}
                <div class="ui-empty cs-empty">
                    <div class="ui-empty__art"><Icon name="package" /></div>
                    <p class="ui-empty__title">Всё забрано</p>
                    <p class="ui-empty__text">Новые выигрыши из кейсов появятся здесь, пока вы их не заберёте или не продадите.</p>
                    <button class="ui-btn ui-btn--primary" type="button" on:click={() => go("mine")}>Мои кейсы</button>
                </div>
            {:else}
                {#each list as w (w.id)}
                    <div class="cs-wr {rarity(w.rarity).cls}">
                        <span class="cs-wr__ic"><Art image={w.image} alt={w.name} /></span>
                        <span style="min-width: 0;">
                            <span class="cs-wr__n t-clamp" title={itemTitle(w)}>{itemTitle(w)}</span>
                            <span class="cs-wr__s t-clamp">«{caseName(w.caseId)}»{w.expensive ? " · дороже кейса" : ""}</span>
                        </span>
                        <span style="text-align: right;"><span class="ui-badge ui-badge--rarity">{rarity(w.rarity).name}</span></span>
                        <span class="cs-wr__acts">
                            <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => takeOne(w)}>Забрать</button>
                            {#if w.sell > 0}
                                <button class="ui-btn {w.expensive ? 'ui-btn--danger' : 'ui-btn--ghost'} ui-btn--s" type="button" on:click={() => sellOne(w)}>Продать за {fmt(w.sell)} UZC</button>
                            {:else}
                                <span class="cs-wr__nosell">только забрать</span>
                            {/if}
                        </span>
                    </div>
                {/each}
            {/if}
        </div>
        <p class="cs-note">Призы дороже кейса продаются в два шага: кнопка «Продать» становится активной через 2 секунды. «Продать всё» их пропускает.</p>
    </section>

    <aside class="cs-aside">
        <div class="cs-tile cs-feedbox">
            <div class="cs-feedbox__head">
                <span class="cs-k" style="flex: 1;">Лента выпадений · сервер</span>
                <span class="cs-dot"></span>
                <span class="t-muted cs-tiny">последние 30</span>
            </div>
            <div class="cs-feedbox__list"><DropFeed variant="feed" limit={30} /></div>
            <div class="cs-feedbox__foot">Розовые и красные призы приходят уведомлением всем игрокам онлайн.</div>
        </div>
    </aside>
</div>
