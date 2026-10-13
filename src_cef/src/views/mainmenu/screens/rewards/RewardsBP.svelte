<script>
    // Награды · Battle Pass (макет RewardsBP.dc.html). Данные — src_client/battlepass/battlepass.js:
    // client.battlepass.menuLoad → (сервер BattlePass/Repository.cs: Open) → mm.bp.ready → rpc battlepass.getAll.
    // Действия: take(index, isPrem) / takeAll / buyLvl(index пакета BattlePassLevels) / setMissions(id) / skip;
    // премиум — client.donatepack.rb(0) (UZC, BattlePassPremium). Уровень i доступен, когда lvl > i (как в старом окне).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { onDestroy } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { accountRedbucks } from 'store/account';
    import { serverDonatePrices } from 'store/server';
    import { fmt, plural } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { getPngToItemId } from '@/views/player/menu/elements/inventory/getPng.js';

    const MAX_EXP = 50;     // BattlePass/Repository.cs MaxExp
    const PAGE = 10;
    const don = (n) => `${fmt(n)} ${DONATE}`;

    let data = null;
    let closed = false;
    let busy = false;
    let timeout = null;
    const fetchAll = () => executeClientAsync("battlepass.getAll").then((r) => {
        if (!r || typeof r !== "string") return;
        const d = JSON.parse(r);
        d.awards = (d.awards || []).map((a) => ({
            index: a.index,
            usual: { ...a.usual, ...(a.usual.Type >= 0 ? getPngToItemId(a.usual) : {}) },
            premium: { ...a.premium, ...(a.premium.Type >= 0 ? getPngToItemId(a.premium) : {}) },
        }));
        data = d;
        busy = false;
        clearTimeout(timeout);
    });
    const load = () => {
        closed = false;
        clearTimeout(timeout);
        timeout = setTimeout(() => { if (!data) closed = true; }, 5000);   // сезон закрыт — сервер молчит
        executeClient("client.battlepass.menuLoad");
    };
    load();
    addListernEvent("mm.bp.ready", fetchAll);
    for (const ev of ["battlePassTakeSuccess", "battlePassBuyPremiumSuccess", "battlePassUpdateLvlAndExp", "updateMissions"])
        addListernEvent(ev, () => { if (data) fetchAll(); });
    onDestroy(() => clearTimeout(timeout));

    // ---- Шапка ----
    $: lvl = data ? Number(data.lvl) || 0 : 0;
    $: exp = data ? Number(data.exp) || 0 : 0;
    $: maxLvl = data ? data.awards.length : 0;
    $: atMax = data && lvl >= maxLvl;
    $: isPrem = data && !!data.isPremium;
    $: P = $serverDonatePrices || {};
    $: premPrice = Number(P.BattlePassPremium) || 0;
    $: lvlPacks = (P.BattlePassLevels || []).map((x, i) => ({ i, price: Number(x.Price) || 0, levels: Number(x.Levels) || 0 }));
    $: skipPrice = Number(P.BattlePassSkipTask) || 0;
    $: refreshPrice = Number(P.BattlePassRefreshTasks) || 0;
    $: balance = $accountRedbucks || 0;
    $: minutesToExp = data ? Math.max(0, 180 - (Number(data.time) || 0)) : 0;

    // ---- Дорожка ----
    let start = null;
    $: if (data && start === null) start = Math.max(0, Math.min(Math.max(0, maxLvl - PAGE), lvl - 2));
    $: cols = data ? data.awards.slice(start, start + PAGE) : [];
    const stateOf = (r, i, prem) => {
        if (!r || r.Type === undefined || r.Type < 0) return "none";
        if (r.taked) return "done";
        if (prem && !isPrem) return "lock";
        return lvl > i ? "claim" : "closed";
    };
    $: claimable = data ? data.awards.reduce((n, a) => n + (stateOf(a.usual, a.index, false) === "claim" ? 1 : 0) + (stateOf(a.premium, a.index, true) === "claim" ? 1 : 0), 0) : 0;
    const take = (a, prem) => {
        const s = stateOf(prem ? a.premium : a.usual, a.index, prem);
        if (s === "claim" && !busy) { busy = true; executeClient("client.battlepass.take", a.index, prem); setTimeout(() => busy = false, 1500); }
        else if (s === "lock") modal = "prem";
    };
    const takeAll = () => { if (claimable && !busy) { busy = true; executeClient("client.battlepass.takeAll"); setTimeout(() => busy = false, 1500); } };
    const move = (d) => start = Math.max(0, Math.min(Math.max(0, maxLvl - PAGE), start + d));

    // ---- Вкладки ----
    let tab = "pass";
    $: missions = data ? (data.missions || []) : [];
    $: selMission = missions.find((m) => m.status === 1);
    $: doneMissions = missions.filter((m) => m.status === 2).length;
    const selectMission = (m) => { if (m.status === 0) executeClient("client.battlepass.setMissions", m.id); };

    // ---- Модалки ----
    let modal = null;    // "lvl" | "prem" | null
    let pack = 0;
    $: lp = lvlPacks[pack];
    const buyLvl = () => { if (lp && balance >= lp.price) { modal = null; executeClient("client.battlepass.buyLvl", lp.i); } };
    const buyPrem = () => { if (balance >= premPrice) { modal = null; executeClient("client.donatepack.rb", 0); } };
    export const handleEsc = () => { if (!modal) return false; modal = null; return true; };

    const lvWord = (n) => plural(n, "уровень", "уровня", "уровней");
    const RAR = (r) => r.Type === 3 ? "r-epic" : r.Type === 1 ? "r-legendary" : r.Type === 2 ? "r-rare" : "r-common";
    const nameOf = (r) => r.Type === 3 ? `${fmt(r.Count || 0)} ${DONATE}` : r.Type === 2 ? `${fmt(r.Count || 0)} $` : (r.title || r.Name || "Награда");
</script>

<div class="mm-scr mm-scr--RewardsBP">
<div class="win-body" style="flex-direction: column; gap: calc(1 * var(--srv-rem));">
{#if closed && !data}
    <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-ticket" aria-hidden="true"></i></div><p class="ui-empty__title">Сезон Battle Pass сейчас не идёт</p><p class="ui-empty__text">Следующий сезон объявят в новостях — уровни и задания появятся здесь.</p><button class="ui-btn ui-btn--secondary" type="button" on:click={load} style="margin-top: calc(1 * var(--srv-rem));"><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Проверить ещё раз</span></button></div>
{:else if !data}
    <section class="bph"><div style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));"><span class="skel" style="width: 60%;"></span><span class="skel" style="width: 75%;"></span></div></section>
    <div class="bpl"><section class="tile trk"><span class="skel" style="width: 30%;"></span></section><section class="tile xps"><span class="skel" style="width: 50%;"></span></section></div>
{:else}
    <section class="bph" class:is-prem={isPrem}>
        <div style="display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem)); min-width: 0;">
            <div class="tile__k" style="color: var(--rarity-legendary);"><i class="ic ic-ticket" aria-hidden="true"></i><span>Battle Pass</span></div>
            <div class="bph__s">Season <em>4</em></div>
            <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem)); display: flex; align-items: center; gap: calc(0.375 * var(--srv-rem));"><i class="ic ic-sm ic-timer" aria-hidden="true"></i><span>{maxLvl} {lvWord(maxLvl)} · бесплатная и премиум-дорожка</span></div>
        </div>
        <div class="bph__lv">
            <div class="lvbig" class:is-max={atMax}><small>Уровень</small><b>{lvl}</b><small>из {maxLvl}</small></div>
            <div style="flex: 1; min-width: 0;">
                <div class="ui-progress-head" style="margin-bottom: calc(0.375 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem));"><span class="t-secondary">{atMax ? "Максимальный уровень" : `Опыт до уровня ${lvl + 1}`}</span><b class="t-num">{atMax ? "—" : `${exp} / ${MAX_EXP}`}</b></div>
                <div class="xpbar" class:is-max={atMax}><span style="width: {atMax ? 100 : Math.min(100, exp / MAX_EXP * 100)}%;"></span></div>
                <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.375 * var(--srv-rem));">{atMax ? "Все уровни пройдены" : `+2 опыта за время в игре — через ${minutesToExp} мин`}</div>
            </div>
        </div>
        <div style="display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
            {#if !isPrem}
                <button class="ui-btn ui-btn--donate ui-btn--l" type="button" on:click={() => modal = "prem"}><i class="ic ic-crown" aria-hidden="true"></i><span>Купить премиум · {don(premPrice)}</span></button>
            {:else}
                <div class="pplate"><i class="ic ic-crown" aria-hidden="true"></i><div style="flex: 1; min-width: 0;"><b>Премиум активен</b><div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem));">Season 4 · премиум-дорожка на все уровни</div></div><i class="ic ic-circle-check" aria-hidden="true"></i></div>
            {/if}
            <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" on:click={() => modal = "lvl"} disabled={atMax || !lvlPacks.length}><i class="ic ic-trending-up" aria-hidden="true"></i><span>{atMax ? "Максимальный уровень" : "Купить уровни"}</span></button>
        </div>
    </section>

    <div class="bar">
        <div class="ui-seg">
            <button class="ui-seg__item" class:is-selected={tab === "pass"} type="button" on:click={() => tab = "pass"} style="height: calc(2.125 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem)); padding: 0 calc(1.125 * var(--srv-rem));">Дорожка уровней</button>
            <button class="ui-seg__item" class:is-selected={tab === "tasks"} type="button" on:click={() => tab = "tasks"} style="height: calc(2.125 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem)); padding: 0 calc(1.125 * var(--srv-rem));">Задания</button>
        </div>
        {#if tab === "pass"}
            <span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Ценность награды:</span>
            <span class="lg r-common"><i></i><span>предмет</span></span><span class="lg r-rare"><i></i><span>деньги</span></span><span class="lg r-epic"><i></i><span>{DONATE}</span></span><span class="lg r-legendary"><i></i><span>VIP</span></span>
        {:else}
            <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Миссии: выполнено {doneMissions} из {missions.length}</span>
        {/if}
        <span style="flex: 1;"></span>
        {#if tab === "pass"}
            <button class="ui-btn ui-btn--primary" type="button" on:click={takeAll} disabled={!claimable || busy}><i class="ic ic-gift" aria-hidden="true"></i><span>{claimable ? `Забрать все · ${claimable}` : "Нечего забирать"}</span></button>
        {/if}
    </div>

    <div class="bpl">
        {#if tab === "pass"}
            <section class="tile trk">
                <div class="trk__top">
                    <h2 class="mm-h2">Дорожка уровней</h2>
                    <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">уровни {start}–{Math.min(maxLvl - 1, start + PAGE - 1)} из 0–{maxLvl - 1}</span>
                    <span style="flex: 1;"></span>
                    <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => start = 0} disabled={start === 0}><i class="ic ic-sm ic-skip-back" aria-hidden="true"></i><span>0</span></button>
                    <button class="ui-btn ui-btn--secondary ui-btn--icon ui-btn--s" type="button" on:click={() => move(-PAGE)} disabled={start === 0} aria-label="Предыдущие уровни"><i class="ic ic-sm ic-chevron-left" aria-hidden="true"></i></button>
                    <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => start = Math.max(0, Math.min(Math.max(0, maxLvl - PAGE), lvl - 2))}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>К текущему</span></button>
                    <button class="ui-btn ui-btn--secondary ui-btn--icon ui-btn--s" type="button" on:click={() => move(PAGE)} disabled={start + PAGE >= maxLvl} aria-label="Следующие уровни"><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>
                    <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => start = Math.max(0, maxLvl - PAGE)} disabled={start + PAGE >= maxLvl}><span>{maxLvl - 1}</span><i class="ic ic-sm ic-skip-forward" aria-hidden="true"></i></button>
                </div>
                <div class="scrub" aria-hidden="true"><span class="scrub__done" style="width: {maxLvl ? lvl / maxLvl * 100 : 0}%;"></span><span class="scrub__win" style="left: {maxLvl ? start / maxLvl * 100 : 0}%; width: {maxLvl ? PAGE / maxLvl * 100 : 0}%;"></span><span class="scrub__me" style="left: {maxLvl ? Math.min(lvl, maxLvl - 1) / maxLvl * 100 : 0}%;"></span></div>
                <div class="trk__body">
                    <div class="trk__lab">
                        <div class="tl" style="background: transparent; padding: 0; align-items: center; justify-content: center;"><span class="t-muted" style="font-size: calc(0.625 * var(--srv-rem));">УРОВЕНЬ</span></div>
                        <div class="tl"><i class="ic ic-gift" aria-hidden="true"></i><span>Бесплатно</span><small>для всех игроков</small></div>
                        <div class="tl tl--prem"><i class="ic ic-{isPrem ? 'crown' : 'lock'}" aria-hidden="true"></i><span>Премиум</span><small>{isPrem ? "активен" : `за ${don(premPrice)}`}</small></div>
                    </div>
                    <div class="trk__cols">
                        {#each cols as a (a.index)}
                            <div class="lc" class:is-cur={a.index === lvl}>
                                <div class="ln" class:is-cur={a.index === lvl} class:is-past={a.index < lvl}><b>{a.index}</b></div>
                                {#each [[a.usual, false], [a.premium, true]] as [r, prem]}
                                    {@const s = stateOf(r, a.index, prem)}
                                    <div class="rc {s === 'none' ? '' : RAR(r)}" class:is-ready={s === "claim"} class:is-done={s === "done"} class:is-locked={s === "closed" || s === "lock" || s === "none"}>
                                        {#if s === "done"}<span class="rc__ok"><i class="ic ic-check" aria-hidden="true"></i></span>{/if}
                                        {#if s === "lock"}<span class="rc__pad"><i class="ic ic-lock" aria-hidden="true"></i></span>{/if}
                                        <div class="rc__art">{#if s !== "none" && r.png && r.png.length > 5}<img src={r.png} alt="" style="max-width: 100%; max-height: 100%; object-fit: contain;" />{:else}<i class="ic ic-{s === 'none' ? 'minus' : 'gift'}" aria-hidden="true"></i>{/if}</div>
                                        <span class="rc__name">{s === "none" ? "—" : nameOf(r)}</span>
                                        <span class="rc__sub">{s === "none" ? "" : r.Type === 0 && r.Count > 1 ? `×${r.Count}` : ""}</span>
                                        {#if s !== "none"}
                                            <button class="rc__btn" class:is-take={s === "claim"} class:is-got={s === "done"} class:is-lock={s === "closed" || s === "lock"} type="button" on:click={() => take(a, prem)} disabled={s === "done" || s === "closed" || busy}>
                                                <i class="ic ic-{s === 'done' ? 'check' : s === 'claim' ? 'gift' : 'lock'}" aria-hidden="true"></i>
                                                <span>{s === "done" ? "Получено" : s === "claim" ? "Забрать" : s === "lock" ? "Премиум" : "Закрыто"}</span>
                                            </button>
                                        {/if}
                                    </div>
                                {/each}
                            </div>
                        {/each}
                    </div>
                </div>
            </section>
        {:else}
            <section class="tasks">
                <section class="tile dm">
                    <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><h2 class="mm-h2">Задания уровня</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">ежедневные и недельные · опыт за выполнение</span></div>
                    <div class="dml">
                        {#each [...(data.tasksDay || []).map((t) => [t, "Ежедневное"]), ...(data.tasksWeek || []).map((t) => [t, "Недельное"])] as [t, kind]}
                            <div class="dmr" class:is-done={t.exp === -1}>
                                <span class="dmr__ic"><i class="ic ic-{kind === 'Ежедневное' ? 'calendar' : 'flag'}" aria-hidden="true"></i></span>
                                <div style="min-width: 0;"><div style="font-weight: 700; font-size: calc(0.875 * var(--srv-rem));">{t.name}</div><div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem));">{kind}</div></div>
                                <div class="hbar"><span style="width: {t.maxCount ? Math.min(100, t.count / t.maxCount * 100) : 0}%;"></span></div>
                                <span class="t-num t-secondary" style="font-size: calc(0.8125 * var(--srv-rem)); text-align: right;">{t.count} / {t.maxCount}</span>
                                <span class="dmr__xp">{t.exp === -1 ? "✓" : `+${t.exp}`}</span>
                            </div>
                        {:else}
                            <div class="t-muted" style="font-size: calc(0.875 * var(--srv-rem));">{atMax ? "Все уровни пройдены — задания уровня больше не выдаются." : "Новые задания появятся после обновления в 00:00."}</div>
                        {/each}
                    </div>
                </section>

                <section class="tile dm" style="flex: 1; min-height: 0; display: flex; flex-direction: column;">
                    <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));">
                        <h2 class="mm-h2">Сеть заданий</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">выберите одно задание · за выполнение — деньги и опыт</span><span style="flex: 1;"></span>
                        {#if selMission && skipPrice}<button class="ui-btn ui-btn--donate ui-btn--s" type="button" disabled={balance < skipPrice} on:click={() => executeClient("client.battlepass.skip")}>Выполнить сразу · {don(skipPrice)}</button>
                        {:else if !selMission && missions.length && doneMissions === missions.length && refreshPrice}<button class="ui-btn ui-btn--donate ui-btn--s" type="button" disabled={balance < refreshPrice} on:click={() => executeClient("client.battlepass.skip")}>Новые задания · {don(refreshPrice)}</button>{/if}
                    </div>
                    <div class="tg" style="flex: 1; min-height: 0; overflow: auto;">
                        {#each missions as m (m.id)}
                            <article class="tk" class:is-done={m.status === 2} class:is-sel={m.status === 1}>
                                <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><span class="tk__ic"><i class="ic ic-{m.status === 2 ? 'circle-check' : m.status === 1 ? 'flag' : 'star'}" aria-hidden="true"></i></span><span class="tk__d">{m.status === 2 ? "Выполнено" : m.status === 1 ? "Активно" : "Доступно"}</span></div>
                                <div><div class="tk__n">{m.title || m.name}</div><div class="tk__desc">{m.descr || ""}</div></div>
                                {#if m.status === 1}<div><div class="ui-progress-head" style="margin-bottom: calc(0.25 * var(--srv-rem)); font-size: calc(0.75 * var(--srv-rem));"><span class="t-secondary">Прогресс</span><b class="t-num">{m.count} / {m.maxCount}</b></div><div class="hbar"><span style="width: {m.maxCount ? Math.min(100, m.count / m.maxCount * 100) : 0}%;"></span></div></div>{/if}
                                <div class="rwd"><span class="rwd__x" style="color: var(--accent);"><i class="ic ic-sm ic-star" aria-hidden="true"></i><span>+{m.exp} опыта</span></span>{#if m.money}<span class="rwd__x" style="color: var(--money);"><i class="ic ic-sm ic-banknote" aria-hidden="true"></i><span>{fmt(m.money)} $</span></span>{/if}<span style="flex: 1;"></span>
                                    {#if m.status === 0}<button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => selectMission(m)}>Выбрать</button>{/if}
                                </div>
                            </article>
                        {:else}
                            <div class="t-muted" style="font-size: calc(0.875 * var(--srv-rem));">Задания загружаются…</div>
                        {/each}
                    </div>
                </section>
            </section>
        {/if}

        <aside class="tile xps">
            <div style="display: flex; align-items: center; gap: calc(0.5 * var(--srv-rem));"><h2 class="mm-h2">Откуда опыт</h2><span style="flex: 1;"></span><span class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem));">{MAX_EXP} опыта = 1 уровень</span></div>
            <div class="xr"><span class="xr__ic"><i class="ic ic-clock-3" aria-hidden="true"></i></span><div style="min-width: 0;"><div class="xr__t">Время в игре</div><div class="xr__s">каждые 3 часа в игре</div></div><span class="xr__v">+2</span></div>
            <div class="xr"><span class="xr__ic"><i class="ic ic-calendar" aria-hidden="true"></i></span><div style="min-width: 0;"><div class="xr__t">Задания уровня</div><div class="xr__s">ежедневные и недельные, опыт у каждого свой</div></div><span class="xr__v">+N</span></div>
            <div class="xr"><span class="xr__ic"><i class="ic ic-flag" aria-hidden="true"></i></span><div style="min-width: 0;"><div class="xr__t">Сеть заданий</div><div class="xr__s">одно активное, за выполнение — деньги и опыт</div></div><span class="xr__v">+N</span></div>
            <div class="xr"><span class="xr__ic"><i class="ic ic-package" aria-hidden="true"></i></span><div style="min-width: 0;"><div class="xr__t">Открытие кейса</div><div class="xr__s">за каждый кейс, и при открытии пачкой</div></div><span class="xr__v">+50</span></div>
            <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); line-height: 1.4;">Излишек опыта переходит на следующий уровень. Купленный премиум открывает и награды уже пройденных уровней.</div>
        </aside>
    </div>
{/if}
</div>

{#if modal === "lvl"}
    <div class="amodal-wrap" style="z-index: 1000;" on:click|self={() => modal = null}><div class="ui-modal" role="dialog" aria-label="Купить уровни" style="width: calc(34 * var(--srv-rem));">
        <div class="ui-modal__head"><h2 class="ui-modal__title">Купить уровни</h2><button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s ui-modal__close" type="button" on:click={() => modal = null} aria-label="Закрыть"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button></div>
        <div class="ui-modal__body">
            <p style="margin: 0 0 calc(0.75 * var(--srv-rem));">Сейчас уровень {lvl}. Опыт текущего уровня сохранится.</p>
            <div style="display: grid; grid-template-columns: repeat({Math.max(1, lvlPacks.length)}, minmax(0, 1fr)); gap: calc(0.625 * var(--srv-rem));">
                {#each lvlPacks as o}
                    <button class="lvo" class:is-selected={pack === o.i} type="button" on:click={() => pack = o.i} disabled={lvl + o.levels > maxLvl}>
                        <span class="lvo__n">+{o.levels}</span><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">{lvWord(o.levels)}</span>
                        <span class="ui-price ui-price--donate" style="font-size: calc(1 * var(--srv-rem)); margin-top: calc(0.375 * var(--srv-rem));"><i class="ic ic-sm ic-gem" aria-hidden="true" style="margin-right: calc(0.3125 * var(--srv-rem));"></i>{fmt(o.price)}</span>
                        <span class="t-secondary" style="font-size: calc(0.75 * var(--srv-rem));">станет {Math.min(maxLvl, lvl + o.levels)}</span>
                    </button>
                {/each}
            </div>
            {#if lp}
                <div class="sumrow"><span>+{lp.levels} {lvWord(lp.levels)}</span><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(lp.price)}</span></div>
                {#if balance < lp.price}<div class="nofunds"><i class="ic ic-sm ic-triangle-alert" aria-hidden="true"></i><span>Не хватает {don(lp.price - balance)}</span></div>
                {:else}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">На счёте {don(balance)} · останется {don(balance - lp.price)}</div>{/if}
            {/if}
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}>Отмена</button><button class="ui-btn ui-btn--donate" type="button" on:click={buyLvl} disabled={!lp || balance < lp.price}>{lp ? `Купить за ${don(lp.price)}` : "Купить"}</button></div>
    </div></div>
{:else if modal === "prem"}
    <div class="amodal-wrap" style="z-index: 1000;" on:click|self={() => modal = null}><div class="ui-modal" role="dialog" aria-label="Премиум Battle Pass" style="width: calc(32 * var(--srv-rem));">
        <div class="ui-modal__head"><h2 class="ui-modal__title" style="color: var(--rarity-legendary);">Премиум · Season 4</h2><button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s ui-modal__close" type="button" on:click={() => modal = null} aria-label="Закрыть"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button></div>
        <div class="ui-modal__body">
            <div class="perk"><i class="ic ic-crown" aria-hidden="true"></i><div>Премиум-дорожка на все {maxLvl} {lvWord(maxLvl)}<small>вторая награда на каждом уровне, от 0 до {maxLvl - 1}</small></div></div>
            <div class="perk"><i class="ic ic-rotate-ccw" aria-hidden="true"></i><div>Награды пройденных уровней — задним числом<small>сейчас пройдено {lvl} {lvWord(lvl)}</small></div></div>
            <div class="sumrow"><span>К оплате</span><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(premPrice)}</span></div>
            {#if balance < premPrice}<div class="nofunds"><i class="ic ic-sm ic-triangle-alert" aria-hidden="true"></i><span>Не хватает {don(premPrice - balance)}</span></div>
            {:else}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">На счёте {don(balance)} · останется {don(balance - premPrice)}</div>{/if}
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}>Отмена</button><button class="ui-btn ui-btn--donate" type="button" on:click={buyPrem} disabled={balance < premPrice}><i class="ic ic-crown" aria-hidden="true"></i><span>Купить премиум</span></button></div>
    </div></div>
{/if}
</div>
