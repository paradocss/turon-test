<script>
    import { format } from 'api/formatter';
    import Coin from './Coin.svelte';
    export let price = 0;
    export let oldPrice = null;
    export let currency = "RB";
    export let size = "";
    const fmt = (v) => format("money", Math.round(v || 0)) || "0";
</script>

<div class="ds-price {size}">
    {#if currency === "RB"}<Coin />{:else}<span class="ds-price__cur">$</span>{/if}
    <span class="ds-price__now">{fmt(price)}</span>
    {#if oldPrice && oldPrice > price}<s class="ds-price__old">{fmt(oldPrice)}</s>{/if}
</div>
