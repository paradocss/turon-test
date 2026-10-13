<script>
    // Награды · Ежедневные (макет RewardsDaily.dc.html, адаптирован под сервер): неделя пн–вс + недельный бонус.
    // Сервер Events/EverydayAward.cs: награда дня — за 6 ч в игре сегодня, недельная — за 70 ч за неделю; неделя сбрасывается
    // в понедельник. client.rewardslist.day.load → rewardList.day.init(json [{day, desc, type, itemId, data, image, status, time}]),
    // status: 1 получено · 2 можно забрать · 3 пропущено · 4 нужно ещё time минут. Забрать — client.rewardslist.day.take(day).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { getPngUrl, getTypeToTitle } from '@/views/player/menu/elements/rewardslist/elements/data.js';
    import CaseArt from '@/ui/ds/CaseArt.svelte';

    const DAYS = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс"];
    const DAYS_FULL = ["Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота", "Воскресенье"];
    const BONUS = 7;

    let list = null;
    addListernEvent("rewardList.day.init", (json) => { try { list = JSON.parse(json); } catch (e) { list = []; } });
    executeClient("client.rewardslist.day.load");

    const titleOf = (i) => i.desc || getTypeToTitle(i.type, i.itemId) || "Награда";
    const isCase = (i) => /кейс/i.test(titleOf(i));
    const hm = (m) => { m = Math.max(0, Number(m) || 0); return `${Math.floor(m / 60)} ч ${String(m % 60).padStart(2, "0")} мин`; };

    $: days = (list || []).filter((i) => i.day < BONUS);
    $: bonus = (list || []).find((i) => i.day === BONUS);
    $: today = days.find((i) => i.status === 2 || i.status === 4) || null;
    $: got = days.filter((i) => i.status === 1).length;
    $: skipped = days.filter((i) => i.status === 3).length;

    let busy = false;
    const take = (i) => {
        if (!i || i.status !== 2 || busy) return;
        busy = true;
        executeClient("client.rewardslist.day.take", i.day);
        setTimeout(() => busy = false, 1500);
    };
</script>

<div class="mm-scr mm-scr--RewardsDaily">
<div class="win-body">
{#if !list}
    <div class="tile aload" style="flex: 1; display: flex;"><span class="aspin" style="width: calc(2.5 * var(--srv-rem)); height: calc(2.5 * var(--srv-rem));"></span><span>Загружаем награды…</span></div>
{:else if !list.length}
    <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-calendar" aria-hidden="true"></i></div><p class="ui-empty__title">Ежедневные награды сейчас недоступны</p><p class="ui-empty__text">Функцию отключила администрация — загляните позже.</p></div>
{:else}
    <div class="dl">
        <aside class="dside">
            <section class="hero">
                <div class="tile__k" style="color: var(--accent);"><i class="ic ic-calendar" aria-hidden="true"></i><span>{today ? DAYS_FULL[today.day] : "Неделя"}</span></div>
                <div>
                    <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Получено на этой неделе</div>
                    <div class="streak"><span class="big">{got}</span><span class="t-secondary" style="font-weight: 700;">из 7 дней</span></div>
                </div>
                <div><div class="ui-progress-head" style="margin-bottom: calc(0.25 * var(--srv-rem)); font-size: calc(0.75 * var(--srv-rem));"><span class="t-secondary">Неделя</span><span>{got} / 7</span></div><div class="hbar"><span style="width: {got / 7 * 100}%; background: var(--accent);"></span></div></div>
                {#if today}
                    <div class="nxt" style="background: var(--overlay); border-color: transparent;">
                        <span class="dcell__ic" style="background: var(--accent-soft); color: var(--accent); overflow: hidden;">{#if getPngUrl(today)}<img src={getPngUrl(today)} alt="" style="width: 80%; height: 80%; object-fit: contain;" />{:else}<i class="ic ic-gift" aria-hidden="true"></i>{/if}</span>
                        <div style="flex: 1; min-width: 0;"><div class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">Награда сегодня</div><b>{titleOf(today)}</b></div>
                    </div>
                    {#if today.status === 2}
                        <button class="ui-btn ui-btn--primary ui-btn--l ui-btn--block" type="button" disabled={busy} on:click={() => take(today)}><i class="ic ic-gift" aria-hidden="true"></i><span>Забрать награду дня</span></button>
                        <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); text-align: center;">Забрать до 00:00 по серверному времени</div>
                    {:else}
                        <button class="ui-btn ui-btn--secondary ui-btn--l ui-btn--block" type="button" disabled><i class="ic ic-clock-3" aria-hidden="true"></i><span>Ещё {hm(today.time)} в игре</span></button>
                        <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); text-align: center;">Награда дня открывается после 6 часов в игре за сегодня</div>
                    {/if}
                {:else}
                    <button class="ui-btn ui-btn--secondary ui-btn--l ui-btn--block" type="button" disabled><i class="ic ic-check" aria-hidden="true"></i><span>Сегодня получено</span></button>
                    <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); text-align: center;">Следующая награда — после 00:00</div>
                {/if}
            </section>

            <div class="warnbox"><i class="ic ic-triangle-alert" aria-hidden="true"></i><div><b>Не пропускайте дни.</b> Награду дня можно забрать только в этот день — пропущенные дни не возвращаются. {skipped ? `На этой неделе пропущено: ${skipped}.` : ""}</div></div>

            {#if bonus}
                <div class="nxt">
                    <span class="dcell__ic r-legendary" style="background: var(--r-grad); color: var(--r); box-shadow: inset 0 0 0 1px var(--r-c);"><i class="ic ic-crown" aria-hidden="true"></i></span>
                    <div style="flex: 1; min-width: 0;"><div class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">Недельная награда · 70 ч в игре за неделю</div><b>{titleOf(bonus)}</b></div>
                    {#if bonus.status === 2}<button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={busy} on:click={() => take(bonus)}>Забрать</button>
                    {:else if bonus.status === 1}<span class="ui-badge ui-badge--success">Получено</span>
                    {:else if bonus.status === 4}<span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); white-space: nowrap;">ещё {hm(bonus.time)}</span>{/if}
                </div>
            {/if}
            <div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); margin-top: auto;">Неделя начинается в понедельник: календарь и прогресс недельной награды обнуляются. Кейсы попадают в «Мои кейсы».</div>
        </aside>

        <section style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem)); min-height: 0;">
            <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><h2 class="mm-h2">Награды недели</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">каждый день — 6 часов в игре</span><span style="flex: 1;"></span><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); display: inline-flex; align-items: center; gap: calc(0.375 * var(--srv-rem));"><span class="dot" style="background: var(--accent);"></span><span>сегодня</span><span class="dot dot--on" style="margin-left: calc(0.625 * var(--srv-rem));"></span><span>получено</span></span></div>
            <div class="cal" style="grid-template-columns: repeat(4, minmax(0, 1fr));">
                {#each [...days, ...(bonus ? [bonus] : [])] as d (d.day)}
                    <button class="dcell" class:is-big={d.day === BONUS} class:r-legendary={d.day === BONUS} class:is-today={d.status === 2 || (d.status === 4 && d.day !== BONUS)} class:is-done={d.status === 1 || d.status === 3} type="button" on:click={() => take(d)} aria-label={`${d.day === BONUS ? "Недельная награда" : DAYS_FULL[d.day]}: ${titleOf(d)}`}>
                        <span class="dcell__d">{d.day === BONUS ? "НЕДЕЛЯ" : DAYS[d.day].toUpperCase()}</span>
                        {#if d.status === 1}<span class="dcell__ok"><i class="ic ic-check" aria-hidden="true"></i></span>{/if}
                        {#if isCase(d)}<div style="width: calc(5.5 * var(--srv-rem)); height: calc(4.125 * var(--srv-rem));"><CaseArt name={titleOf(d)} /></div>
                        {:else}<span class="dcell__ic" style="overflow: hidden;">{#if getPngUrl(d)}<img src={getPngUrl(d)} alt="" style="width: 80%; height: 80%; object-fit: contain;" />{:else}<i class="ic ic-gift" aria-hidden="true"></i>{/if}</span>{/if}
                        <span class="dcell__v">{titleOf(d)}</span>
                        <span class="dcell__s">{d.status === 1 ? "получено" : d.status === 2 ? "можно забрать" : d.status === 3 ? "пропущено" : d.status === 4 ? `ещё ${hm(d.time)}` : "впереди"}</span>
                        {#if d.status === 2}<span class="dcell__now">Забрать</span>{/if}
                    </button>
                {/each}
            </div>
        </section>
    </div>
{/if}
</div>
</div>
