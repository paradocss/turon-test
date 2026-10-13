<script>
    // «Мои кейсы»: купленные и подаренные кейсы + прогресс бесплатного кейса за время в игре
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt, plural, minutesToClock } from '@/ui/ds/fmt.js';
    import { state, items, opening, open, rarity } from './store.js';
    import { go } from './nav.js';
    import { caseRarity } from './util.js';
    import Art from './parts/Art.svelte';
    import Price from './parts/Price.svelte';

    $: cases = ($state && $state.cases) || [];
    $: mine = cases.filter(c => c.owned > 0);
    $: total = mine.reduce((a, c) => a + c.owned, 0);
    $: every = ($state && $state.playtimeEvery) || 0;
    $: played = Math.min(every, ($state && $state.playtime) || 0);
    $: freeCase = $state && cases.find(c => c.id === $state.playtimeCase);
    $: freePct = every > 0 ? Math.min(100, Math.round(played / every * 100)) : 0;
    $: waiting = $opening && $opening.phase === "wait";
</script>

{#if every > 0 && freeCase}
    <section class="cs-free">
        <div class="cs-free__art r-blue"><Art image={freeCase.image} alt={freeCase.name} kind="case" /></div>
        <div>
            <div class="cs-free__title">Бесплатный кейс</div>
            <div class="t-secondary cs-small" style="margin: 0.125em 0 0.625em;">«{freeCase.name}» — каждые {minutesToClock(every)} игры без АФК. Пока вы АФК, таймер стоит на паузе.</div>
            <div class="ui-progress-head cs-tiny" style="margin-bottom: 0.25em;"><span class="t-secondary">Осталось {minutesToClock(every - played)} из {minutesToClock(every)}</span><span class="t-num-small">{freePct}%</span></div>
            <div class="cs-hbar"><span style="width: {freePct}%;"></span></div>
        </div>
        <div class="cs-free__side">
            <button class="ui-btn ui-btn--primary ui-btn--l" type="button" disabled><Icon name="clock" /><span>Через {minutesToClock(every - played)}</span></button>
            <span class="t-muted cs-tiny">Кейс сам попадёт в «Мои кейсы»</span>
        </div>
    </section>
{/if}

<div class="cs-head">
    <h2 class="cs-h2">Мои кейсы</h2>
    {#if $state}<span class="t-muted cs-small">{fmt(total)} {plural(total, "кейс", "кейса", "кейсов")} · {mine.length} вид.</span>{/if}
    <span class="cs-spacer"></span>
    <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => go("list")}><span>Купить ещё</span><Icon name="chevron-right" /></button>
</div>

{#if !$state}
    <div class="cs-grid cs-grid--4">{#each Array(4) as _}<span class="ui-skel cs-skel-card"></span>{/each}</div>
{:else if !mine.length}
    <div class="ui-empty cs-empty">
        <div class="ui-empty__art"><Icon name="gift" /></div>
        <p class="ui-empty__title">Неоткрытых кейсов нет</p>
        <p class="ui-empty__text">Купленные и подаренные кейсы появятся здесь.{every > 0 ? ` Бесплатный — раз в ${minutesToClock(every)} игры.` : ""}</p>
        <button class="ui-btn ui-btn--primary" type="button" on:click={() => go("list")}>К витрине кейсов</button>
    </div>
{:else}
    <div class="cs-grid cs-grid--4">
        {#each mine as c (c.id)}
            <div class="cs-mc {rarity(caseRarity(c, $items[c.id])).cls}">
                <div class="cs-mc__art"><Art image={c.image} alt={c.name} kind="case" /><span class="cs-mc__q">×{fmt(c.owned)}</span></div>
                <div>
                    <div class="cs-mc__n t-clamp" title={c.name}>{c.name}</div>
                    <div class="t-muted cs-tiny">{#if c.price > 0}<Price value={c.price} size="sm" /> за штуку{:else}бесплатный кейс{/if}</div>
                </div>
                <div class="cs-mc__btns">
                    <button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={waiting} on:click={() => go("case", c.id, 1)}>Открыть</button>
                    <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" disabled={c.owned < 2 || waiting} on:click={() => open(c.id, Math.min(10, c.owned))}>
                        {c.owned < 2 ? "Открыть все" : `Открыть ${Math.min(10, c.owned)}${c.owned > 10 ? ` из ${fmt(c.owned)}` : ""}`}
                    </button>
                </div>
            </div>
        {/each}
    </div>
{/if}
