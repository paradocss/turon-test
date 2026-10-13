<script>
    // Лента выпадений сервера (последние 30, новые сверху; живые пуши — client.cases.feedPush)
    import { feed, rarity } from '../store.js';
    import Art from './Art.svelte';
    export let variant = "drops";   // "drops" — строки ui-drop (витрина), "feed" — колонка «Мои выигрыши»
    export let limit = 12;

    const hhmm = (t) => {
        const m = String(t || "").match(/T?(\d{1,2}):(\d{2})/);
        return m ? m[1].padStart(2, "0") + ":" + m[2] : "";
    };
    $: list = ($feed || []).slice(0, limit);
</script>

{#if $feed === null}
    {#each Array(6) as _}<span class="ui-skel" style="height: 1.75em; margin: 0.5em 0.75em;"></span>{/each}
{:else if !list.length}
    <div class="t-muted cs-small" style="padding: 0.75em;">Пока никто ничего не выиграл. Откройте кейс первым.</div>
{:else if variant === "drops"}
    <div class="ui-drops cs-drops">
        {#each list as d, i (d.time + d.player + d.item + i)}
            <div class="ui-drop {rarity(d.rarity).cls}" title="{d.player} — {d.item} · «{d.case}»">
                <span class="ui-drop__mark"><Art image={d.image} icon="gift" /></span>
                <span class="ui-drop__nick t-clamp">{d.player}</span>
                <span class="ui-drop__sep">—</span>
                <span class="ui-drop__item t-clamp">{d.item}{d.amount > 1 ? " ×" + d.amount : ""}</span>
                <span class="ui-drop__case">{hhmm(d.time)}</span>
            </div>
        {/each}
    </div>
{:else}
    {#each list as d, i (d.time + d.player + d.item + i)}
        <div class="cs-feed {rarity(d.rarity).cls}" title="«{d.case}»">
            <span class="cs-feed__d"></span>
            <span class="cs-feed__main"><b class="t-clamp">{d.item}{d.amount > 1 ? " ×" + d.amount : ""}</b><span class="t-muted t-clamp" style="display: block;">{d.player} · {d.case}</span></span>
            <span class="t-muted">{hhmm(d.time)}</span>
        </div>
    {/each}
{/if}
