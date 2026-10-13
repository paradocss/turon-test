<script>
    import { createEventDispatcher } from 'svelte';
    import Img from './Img.svelte';
    import Icon from './Icon.svelte';
    import Price from './Price.svelte';
    import { DONATE } from '@/ui/ds/currency.js';

    export let img = "";
    export let icon = "image";
    export let title = "";
    export let desc = "";
    export let perks = [];
    export let maxPerks = 4;
    export let price = null;
    export let oldPrice = null;
    export let currency = DONATE;
    export let priceLabel = "";
    export let badges = [];
    export let cta = "Купить";
    export let ctaKind = "primary";
    export let ctaDisabled = false;
    export let tone = "255, 45, 85";
    export let active = false;
    export let fit = "contain";

    const dispatch = createEventDispatcher();
    $: shown = (perks || []).slice(0, maxPerks);
    $: rest = (perks || []).length - shown.length;
</script>

<div class="ds-card" class:active style="--tone:{tone}" on:click={() => dispatch("open")}>
    <div class="ds-card__media">
        <div class="ds-card__glow"></div>
        <Img src={img} alt={title} {icon} {fit} />
        {#if badges && badges.length}
            <div class="ds-badges">
                {#each badges as b}<span class="ds-badge {b.kind || ''}">{b.text}</span>{/each}
            </div>
        {/if}
    </div>
    <div class="ds-card__body">
        <div class="ds-card__title">{title}</div>
        {#if desc}<div class="ds-card__desc">{desc}</div>{/if}
        {#if shown.length}
            <ul class="ds-perks">
                {#each shown as p}<li><Icon name="check" /><span>{p}</span></li>{/each}
                {#if rest > 0}<li class="more">и ещё {rest}</li>{/if}
            </ul>
        {/if}
        <slot />
        <div class="ds-card__foot">
            {#if price !== null}
                <div class="ds-card__price">
                    {#if priceLabel}<span class="ds-card__plabel">{priceLabel}</span>{/if}
                    <Price {price} {oldPrice} {currency} />
                </div>
            {:else}
                <div class="ds-card__price"><slot name="price" /></div>
            {/if}
            <button class="ds-btn {ctaKind}" disabled={ctaDisabled} on:click|stopPropagation={() => dispatch("buy")}>{cta}</button>
        </div>
    </div>
</div>
