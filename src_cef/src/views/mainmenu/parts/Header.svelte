<script>
    // Шапка окна (макет MenuHeader.dc.html): бренд, вкладки, балансы $ / UZC с «+», закрыть; ниже — подразделы-чипы.
    import { createEventDispatcher } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { TABS } from '../nav.js';
    import logoUrl from '@/ui/ds/brand/logo.svg';

    export let tab = "char";
    export let sub = "main";
    export let money = 0;
    export let rb = 0;

    const dispatch = createEventDispatcher();

    $: chips = (TABS.find(t => t.id === tab) || {}).chips || [];
</script>

<header class="mm-head">
    <div class="mm-head__row">
        <img class="mm-brand" src={logoUrl} alt="TURON UZ RP" />
        <nav class="mm-tabs" aria-label="Разделы">
            {#each TABS as t}
                <button class="ui-tab" class:is-selected={t.id === tab} type="button" on:click={() => dispatch("tab", t.id)}>{t.label}</button>
            {/each}
        </nav>
        <span class="ui-balance ui-balance--money mm-balance" title="Наличные">
            <span class="ui-price ui-price--money"><Icon name="banknote" size="sm" />{fmt(money)}</span>
        </span>
        <span class="ui-balance ui-balance--donate mm-balance" title="Донат-валюта">
            <span class="ui-price ui-price--donate"><Icon name="gem" size="sm" />{fmt(rb)}</span>
            <button class="ui-btn ui-btn--donate ui-btn--icon" type="button" aria-label="Пополнить UZC" title="Пополнить UZC" on:click={() => dispatch("topup")}><Icon name="circle-plus" size="sm" /></button>
        </span>
        <button class="ui-btn ui-btn--ghost ui-btn--icon" type="button" aria-label="Закрыть меню (Esc)" title="Закрыть (Esc)" on:click={() => dispatch("close")}><Icon name="x" /></button>
    </div>
    <div class="mm-chips">
        {#each chips as c}
            <button class="mm-chip" class:is-selected={c.id === sub} class:is-dim={c.dim} type="button" on:click={() => dispatch("sub", c.id)}>{c.label}</button>
        {/each}
        <span class="mm-spacer"></span>
        <span class="mm-keys"><span class="ui-kbd">←</span><span class="ui-kbd">→</span>разделы<span class="ui-kbd mm-keys__gap">Esc</span>закрыть</span>
    </div>
</header>
