<script>
    // Окно выигрыша: один приз — «Забрать» / «Продать за N UZC»; ×N — сводка с выбором «оставить / продать» по каждому.
    // Дорогой приз (win.expensive) продаётся только через двойное подтверждение (DoubleConfirm) → server.cases.sell(id, true).
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt, plural } from '@/ui/ds/fmt.js';
    import { opening, state, take, sell, closeResult, rarity, toast } from '../store.js';
    import { modal } from '../nav.js';
    import { itemTitle } from '../util.js';
    import Art from './Art.svelte';

    $: o = $opening;
    $: caseName = (() => {
        const c = o && $state && $state.cases ? $state.cases.find(x => x.id === o.caseId) : null;
        return c ? c.name : "";
    })();
    $: list = o ? o.wins : [];
    $: done = (o && o.done) || {};
    $: single = list.length === 1 ? list[0] : null;

    // ── один приз
    const takeOne = (w) => {
        take(w.id);
        closeResult();
        toast("success", "Приз забран", itemTitle(w));
    };
    const askSell = (w, after) => modal.set({ type: "sell", win: w, onDone: after });
    const sellOne = (w) => {
        if (w.expensive) return askSell(w, () => closeResult());
        sell(w.id, false);
        closeResult();
        toast("success", "Продано", `${itemTitle(w)} · +${fmt(w.sell)} UZC`);
    };
    const later = () => {
        closeResult();
        toast("info", "Приз сохранён", "Заберите или продайте его в «Мои выигрыши».");
    };

    // конфетти — только красная редкость
    const COLORS = ["var(--rarity-red)", "var(--rarity-yellow)", "var(--rarity-pink)", "var(--accent)"];
    const confetti = Array.from({ length: 36 }, (_, i) => ({
        left: Math.round(Math.random() * 100),
        delay: Math.round(Math.random() * 600),
        color: COLORS[i % COLORS.length],
        rot: Math.round(Math.random() * 180),
    }));

    // ── несколько призов
    let dec = {};
    let skipped = 0;
    $: if (!o) { dec = {}; skipped = 0; }
    $: open = list.filter(w => !done[w.id]);
    $: sellN = open.filter(w => dec[w.id] === "sell");
    $: keepN = open.length - sellN.length;
    $: sellSum = sellN.reduce((a, w) => a + w.sell, 0);
    const setDec = (w, v) => { dec = Object.assign({}, dec, { [w.id]: v }); };
    const pickSell = (w) => {
        if (!(w.sell > 0)) return;
        if (w.expensive) return askSell(w, null); // продаётся сразу после второго шага
        setDec(w, "sell");
    };
    const allKeep = () => { dec = {}; skipped = 0; };
    const allSell = () => {
        const n = {};
        let sk = 0;
        open.forEach(w => {
            if (!(w.sell > 0)) return;
            if (w.expensive) { sk++; return; }
            n[w.id] = "sell";
        });
        dec = n;
        skipped = sk;
    };
    const finish = () => {
        const s = sellN.slice(), k = open.filter(w => dec[w.id] !== "sell");
        k.forEach(w => take(w.id));
        s.forEach(w => sell(w.id, false));
        closeResult();
        const parts = [];
        if (k.length) parts.push(`${k.length} ${plural(k.length, "приз забран", "приза забрано", "призов забрано")}`);
        if (s.length) parts.push(`продано на ${fmt(sellSum)} UZC`);
        if (parts.length) toast("success", "Готово", parts.join(" · "));
    };
    $: doneLabel = !open.length ? "Закрыть"
        : sellN.length && keepN ? `Готово: забрать ${keepN}, продать ${sellN.length}`
        : sellN.length ? `Продать за ${fmt(sellSum)} UZC` : "Забрать всё";
</script>

{#if o && o.phase === "result" && single}
    <div class="ui-overlay cs-win-overlay">
        <div class="ui-win cs-win {rarity(single.rarity).cls}" role="dialog" aria-label="Выигрыш">
            {#if single.rarity >= 2}<div class="ui-win__flash"></div>{/if}
            {#if single.rarity >= 3}
                <div class="ui-confetti">{#each confetti as p}<i style="left: {p.left}%; background: {p.color}; animation-delay: {p.delay}ms; transform: rotate({p.rot}deg);"></i>{/each}</div>
            {/if}
            <div class="cs-win__in">
                <span class="t-overline">{caseName ? `Кейс «${caseName}»` : "Кейс"}</span>
                <h2 class="cs-win__title">{single.rarity >= 3 ? "Легендарный выигрыш" : "Ваш выигрыш"}</h2>
                <div class="ui-win__item"><Art image={single.image} alt={single.name} /></div>
                <span class="ui-badge ui-badge--rarity">{rarity(single.rarity).name}</span>
                <div class="cs-win__name">{itemTitle(single)}</div>
                {#if done[single.id]}
                    <div class="t-secondary">{done[single.id] === "sell" ? "Продано" : "Забрано"}</div>
                {:else}
                    <div class="cs-win__acts">
                        <button class="ui-btn ui-btn--primary ui-btn--l ui-btn--block" type="button" on:click={() => takeOne(single)}><Icon name="package" /><span>Забрать</span></button>
                        {#if single.sell > 0}
                            <button class="ui-btn {single.expensive ? 'ui-btn--danger' : 'ui-btn--secondary'} ui-btn--l ui-btn--block" type="button" on:click={() => sellOne(single)}>
                                <Icon name="hand-coins" /><span>Продать за {fmt(single.sell)} UZC</span>
                            </button>
                            {#if single.expensive}<div><span class="cs-pill-warn"><Icon name="triangle-alert" />Приз дороже кейса — продажа в два шага</span></div>{/if}
                        {:else}
                            <div class="t-muted cs-tiny">Этот приз нельзя продать — только забрать.</div>
                        {/if}
                        <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={later}>Решить позже</button>
                    </div>
                {/if}
            </div>
        </div>
    </div>
{:else if o && o.phase === "result" && list.length > 1}
    <div class="ui-overlay cs-win-overlay">
        <div class="ui-modal cs-multi" role="dialog">
            <div class="ui-modal__head">
                <div>
                    <div class="t-overline">{caseName ? `Кейс «${caseName}»` : "Кейс"}</div>
                    <h2 class="ui-modal__title">Выпало {list.length} {plural(list.length, "предмет", "предмета", "предметов")}</h2>
                </div>
                <button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s ui-modal__close" type="button" aria-label="Решить позже" title="Решить позже (Esc)" on:click={later}><Icon name="x" /></button>
            </div>
            <div class="cs-multi__body">
                <div class="cs-grid cs-grid--5">
                    {#each list as w, i (w.id)}
                        <div class="cs-res {rarity(w.rarity).cls}" class:is-sell={!done[w.id] && dec[w.id] === "sell"} class:is-done={!!done[w.id]} style="animation-delay: {i * 40}ms;" title={itemTitle(w)}>
                            <div class="cs-res__art"><Art image={w.image} alt={w.name} /></div>
                            <span class="ui-badge ui-badge--rarity">{rarity(w.rarity).name}</span>
                            <span class="cs-res__name t-clamp">{itemTitle(w)}</span>
                            {#if done[w.id]}
                                <span class="cs-res__state">{done[w.id] === "sell" ? "Продано" : "Забрано"}</span>
                            {:else}
                                <div class="cs-pick">
                                    <button type="button" class:is-keep={dec[w.id] !== "sell"} on:click={() => setDec(w, "keep")}>Забрать</button>
                                    <button type="button" class:is-sell={dec[w.id] === "sell"} disabled={!(w.sell > 0)} title={w.expensive ? "Дороже кейса — продажа в два шага" : ""} on:click={() => pickSell(w)}>{w.sell > 0 ? `Продать ${fmt(w.sell)}` : "Нельзя"}</button>
                                </div>
                            {/if}
                        </div>
                    {/each}
                </div>
                <div class="cs-multi__side">
                    <div class="cs-kv"><span>Забрать</span><span>{keepN} шт.</span></div>
                    <div class="cs-kv"><span>Продать</span><span style="color: var(--success);">{sellN.length ? `${sellN.length} шт. · +${fmt(sellSum)} UZC` : "—"}</span></div>
                    <div class="cs-grid" style="grid-template-columns: 1fr 1fr; gap: 0.5em;">
                        <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={allKeep}>Всё забрать</button>
                        <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={allSell}>Всё продать</button>
                    </div>
                    {#if skipped > 0}<div class="t-muted cs-tiny">Пропущено дорогих: {skipped} — их можно продать по одному</div>{/if}
                    <button class="ui-btn ui-btn--primary ui-btn--l ui-btn--block" type="button" on:click={open.length ? finish : closeResult}>{doneLabel}</button>
                    <button class="ui-btn ui-btn--ghost ui-btn--s ui-btn--block" type="button" on:click={later}>Решить позже</button>
                    <div class="t-muted cs-tiny">Незабранные призы ждут в «Мои выигрыши».</div>
                </div>
            </div>
        </div>
    </div>
{/if}
