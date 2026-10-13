<script>
    // Портрет персонажа (макет CharRail.dc.html): уровень, VIP, ник, ID (скрыт по умолчанию), опыт, фракция / работа / онлайн.
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { fmtHours, fmtMinutes } from '../util.js';

    export let p; // profile из data.js

    let showId = false;

    $: expPct = p.expNeed > 0 ? Math.max(0, Math.min(100, Math.round(p.exp / p.expNeed * 100))) : 0;
    $: factionLine = p.fraction ? (p.fractionRank ? `${p.fraction} · ${p.fractionRank}` : p.fraction) : "Не состоит";
</script>

<aside class="mm-rail">
    <div class="mm-portrait">
        <div class="mm-portrait__fig" aria-hidden="true"><Icon name="user-round" /></div>
        <div class="mm-portrait__top">
            <span class="mm-lvl" title="Уровень"><small>ур.</small><span>{p.level}</span></span>
            {#if p.vipName}<span class="ui-badge ui-badge--vip mm-vip-badge"><Icon name="crown" size="sm" />{p.vipName}</span>{/if}
        </div>
        <div class="mm-portrait__name">
            <div class="mm-nick">{p.name || "—"}</div>
            <div class="mm-idline">
                <span>ID {showId ? p.uuid : "•••••"}</span>
                <button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s" type="button" aria-label={showId ? "Скрыть ID" : "Показать ID"} title={showId ? "Скрыть ID" : "Показать ID"} on:click={() => showId = !showId}>
                    <Icon name={showId ? "eye-off" : "eye"} size="sm" />
                </button>
            </div>
            <div style="margin-top: calc(0.625 * var(--srv-rem));">
                <div class="ui-progress-head"><span class="t-muted">до {p.level + 1} уровня</span><span class="t-num-small">{fmt(p.exp)} / {fmt(p.expNeed)}</span></div>
                <div class="mm-hbar"><span style="width: {expPct}%;"></span></div>
            </div>
        </div>
    </div>
    <div class="mm-tile mm-tile--rail">
        <div class="mm-kv"><span>Фракция</span><span>{factionLine}</span></div>
        <div class="mm-kv"><span>Работа</span><span>{p.work}</span></div>
        <div class="mm-kv"><span>В игре</span><span>{#if p.hasStats}{fmtHours(p.time.total)} · сегодня {fmtMinutes(p.time.today)}{:else}—{/if}</span></div>
    </div>
</aside>
