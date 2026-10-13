<script>
    // Награды · Донат-награды (макет RewardsDonate.dc.html, рабочее состояние): награды за сумму пополнений за неделю.
    // Сервер Events/EverydayAward.cs: пороги — settings/donatePrices.json → WeeklyTopupThresholds, прогресс — accountData.
    // ReceivedAwardDonate (сбрасывается в понедельник). client.rewardslist.donate.load → rewardList.donate.init(json
    // [{index, desc, type, itemId, data, image, status, donate, maxDonate}]); забрать — client.rewardslist.donate.take(index).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { getPngUrl, getTypeToTitle } from '@/views/player/menu/elements/rewardslist/elements/data.js';
    import CaseArt from '@/ui/ds/CaseArt.svelte';

    export let onTopup = () => {};

    let list = null;
    addListernEvent("rewardList.donate.init", (json) => { try { list = JSON.parse(json); } catch (e) { list = []; } });
    executeClient("client.rewardslist.donate.load");

    const titleOf = (i) => i.desc || getTypeToTitle(i.type, i.itemId) || "Награда";
    const RAR = ["r-common", "r-rare", "r-epic", "r-legendary", "r-legendary"];
    $: tiers = (list || []).slice().sort((a, b) => a.maxDonate - b.maxDonate);
    $: top = tiers.length ? tiers[tiers.length - 1].maxDonate : 0;
    // прогресс недели: порог минус «осталось» у ещё не взятого уровня (сервер шлёт remaining)
    $: done = tiers.reduce((m, t) => Math.max(m, t.status === 1 || t.status === 2 ? t.maxDonate : Math.max(0, t.maxDonate - (Number(t.donate) || 0))), 0);
    $: ready = tiers.filter((t) => t.status === 2);
    $: next = tiers.find((t) => t.status !== 1 && t.status !== 2);
    let busy = false;
    const take = (t) => { if (t.status === 2 && !busy) { busy = true; executeClient("client.rewardslist.donate.take", t.index); setTimeout(() => busy = false, 1500); } };
    const takeAll = () => ready.forEach((t, k) => setTimeout(() => executeClient("client.rewardslist.donate.take", t.index), k * 300));
</script>

<div class="mm-scr mm-scr--RewardsDonate">
<div class="win-body" style="flex-direction: column; gap: calc(1 * var(--srv-rem));">
{#if !list}
    <div class="tile aload" style="flex: 1; display: flex;"><span class="aspin" style="width: calc(2.5 * var(--srv-rem)); height: calc(2.5 * var(--srv-rem));"></span><span>Загружаем награды…</span></div>
{:else if !list.length}
    <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-gem" aria-hidden="true"></i></div><p class="ui-empty__title">Донат-награды сейчас недоступны</p><p class="ui-empty__text">Функцию отключила администрация — загляните позже.</p></div>
{:else}
    <section class="dh">
        <div>
            <div class="tile__k" style="color: var(--donate);"><i class="ic ic-gem" aria-hidden="true"></i>Пополнено за эту неделю</div>
            <div class="big" style="color: var(--donate); margin: calc(0.25 * var(--srv-rem)) 0 calc(0.125 * var(--srv-rem));">{fmt(done)} {DONATE}</div>
            <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{next ? `До следующей награды — ${fmt(Math.max(0, next.maxDonate - done))} ${DONATE}` : "Все награды недели открыты"}</div>
            <div style="display: flex; gap: calc(0.5 * var(--srv-rem)); margin-top: calc(0.75 * var(--srv-rem)); align-items: center;">
                <button class="ui-btn ui-btn--donate" type="button" on:click={onTopup}><i class="ic ic-circle-plus" aria-hidden="true"></i><span>Пополнить</span></button>
                <button class="ui-btn ui-btn--primary" type="button" disabled={!ready.length || busy} on:click={takeAll}>{ready.length ? `Забрать все · ${ready.length}` : "Нечего забирать"}</button>
            </div>
            <div style="margin-top: calc(0.625 * var(--srv-rem));"><span class="pill-warn"><i class="ic ic-sm ic-wrench" aria-hidden="true"></i><span>Пополнение пока не подключено — сумма недели начнёт расти после запуска оплаты</span></span></div>
        </div>
        <div>
            <div class="scale">
                <div class="scale__track"></div>
                <div class="scale__fill" style="width: {top ? Math.min(100, done / top * 100) : 0}%;"></div>
                {#each tiers as t}
                    <div class="node" class:is-done={t.status === 1} class:is-ready={t.status === 2} style="left: {top ? t.maxDonate / top * 100 : 0}%;"><span class="node__dot"><i class="ic ic-{t.status === 1 ? 'check' : t.status === 2 ? 'gift' : 'lock'}" aria-hidden="true"></i></span><span class="node__v">{fmt(t.maxDonate)}</span></div>
                {/each}
            </div>
            <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); text-align: center; margin-top: calc(0.5 * var(--srv-rem));">Считаются пополнения за текущую неделю, в понедельник сумма обнуляется. Каждую награду недели можно получить один раз.</div>
        </div>
    </section>

    <section class="tg">
        {#each tiers as t, k}
            <article class="tc {RAR[Math.min(k, RAR.length - 1)]}" class:is-gray={t.status !== 1 && t.status !== 2}>
                <div class="tc__th"><span>от {fmt(t.maxDonate)} {DONATE}</span><span class="ui-badge" style="background: var(--overlay); color: var(--r);">{t.status === 1 ? "получено" : t.status === 2 ? "доступно" : `ещё ${fmt(Math.max(0, t.maxDonate - done))}`}</span></div>
                <div class="tc__art" style="height: calc(6 * var(--srv-rem));">{#if /кейс/i.test(titleOf(t))}<CaseArt name={titleOf(t)} />{:else if getPngUrl(t)}<img src={getPngUrl(t)} alt="" style="width: 100%; height: 100%; object-fit: contain;" />{:else}<i class="ic ic-xl ic-gift" aria-hidden="true"></i>{/if}</div>
                <div class="tc__ln"><i class="ic ic-gift" aria-hidden="true" style="color: var(--r);"></i><span>{titleOf(t)}</span></div>
                <div style="margin-top: auto; padding-top: calc(0.25 * var(--srv-rem));">
                    {#if t.status === 2}<button class="ui-btn ui-btn--primary ui-btn--s ui-btn--block" type="button" disabled={busy} on:click={() => take(t)}><i class="ic ic-sm ic-gift" aria-hidden="true"></i><span>Забрать</span></button>
                    {:else if t.status === 1}<button class="ui-btn ui-btn--secondary ui-btn--s ui-btn--block" type="button" disabled><i class="ic ic-sm ic-check" aria-hidden="true"></i><span>Получено</span></button>
                    {:else}<button class="ui-btn ui-btn--ghost ui-btn--s ui-btn--block" type="button" disabled><i class="ic ic-sm ic-lock" aria-hidden="true"></i><span>Пополните ещё {fmt(Math.max(0, t.maxDonate - done))} {DONATE}</span></button>{/if}
                </div>
            </article>
        {/each}
    </section>
{/if}
</div>
</div>
