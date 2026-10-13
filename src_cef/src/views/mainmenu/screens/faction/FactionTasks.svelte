<script>
    // Фракция · Задания (макет FactionTasks.dc.html). Планшет (fapi.js, только фракции): tasksMyLoad — личные задания,
    // tasksLoad — задания фракции → table.tasks [{name, desc, count, maxCount, status, success, exp, awards, time}].
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import { api, parse } from './fapi.js';

    export let g;
    const A = api(g);

    let tab = 0;
    let tasks = null;
    addListernEvent("table.tasks", (j) => tasks = parse(j) || []);
    const load = (t) => { tab = t; tasks = null; A.call(t === 0 ? "tasksMyLoad" : "tasksLoad"); };
    load(0);
    $: done = (tasks || []).filter((t) => t.status).length;
</script>

<div class="mm-scr mm-scr--FactionTasks">
<div class="win-body">
    <section class="win-col" style="gap: calc(0.75 * var(--srv-rem)); min-height: 0;">
        <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));">
            <div class="ui-seg">
                <button class="ui-seg__item" class:is-selected={tab === 0} type="button" on:click={() => load(0)}>Мои задания</button>
                <button class="ui-seg__item" class:is-selected={tab === 1} type="button" on:click={() => load(1)}>Задания фракции</button>
            </div>
            {#if tasks}<span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">выполнено {done} из {tasks.length}</span>{/if}
        </div>
        {#if g !== "frac"}
            <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-flag" aria-hidden="true"></i></div><p class="ui-empty__title">Задания есть только у фракций</p><p class="ui-empty__text">У организаций своих заданий нет.</p></div>
        {:else if !tasks}
            <div class="t-muted">Загружаем задания…</div>
        {:else if !tasks.length}
            <div class="tile" style="flex: 1; display: flex; align-items: center; justify-content: center;"><div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-flag" aria-hidden="true"></i></div><p class="ui-empty__title">Заданий пока нет</p><p class="ui-empty__text">Новые задания появятся после обновления.</p></div></div>
        {:else}
            <div style="flex: 1; min-height: 0; overflow: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
                {#each tasks as t}
                    <div class="tq" class:is-done={t.status}>
                        <span class="tq__ic"><i class="ic ic-{t.status ? 'circle-check' : 'flag'}" aria-hidden="true"></i></span>
                        <div style="min-width: 0;">
                            <div class="tq__t"><span>{t.name}</span></div>
                            <div class="tq__d">{t.desc}</div>
                            <div class="hbar" style="margin-top: calc(0.5 * var(--srv-rem)); height: 6px;"><span style="width: {t.maxCount ? Math.min(100, t.count / t.maxCount * 100) : 0}%; background: var({t.status ? '--success' : '--accent'});"></span></div>
                        </div>
                        <div class="tq__p"><b>{fmt(t.count)} / {fmt(t.maxCount)}</b>{#if t.exp}<span style="color: var(--accent);">+{t.exp} {tab === 0 ? "очков" : "опыта фракции"}</span>{/if}</div>
                        <div style="text-align: center; font-size: calc(0.75 * var(--srv-rem));">{#if t.status}<span style="color: var(--success); display: inline-flex; align-items: center; gap: calc(0.25 * var(--srv-rem));"><i class="ic ic-sm ic-circle-check" aria-hidden="true"></i>Выполнено</span>{:else}<span class="t-muted">Осталось {fmt(Math.max(0, t.maxCount - t.count))}</span>{/if}</div>
                    </div>
                {/each}
            </div>
        {/if}
        <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Очки за личные задания идут в прогресс ранга. Задания фракции выполняются всем составом.</div>
    </section>
</div>
</div>
