<script>
    import { format } from 'api/formatter';
    import Coin from './Coin.svelte';
    import { DONATE, isDonateCurrency } from '@/ui/ds/currency.js';
    export let price = 0;
    export let oldPrice = null;
    export let currency = DONATE;
    export let size = "";
    const fmt = (v) => format("money", Math.round(v || 0)) || "0";
</script>

<div class="ds-price {size}">
    {#if isDonateCurrency(currency)}<Coin />{:else}<span class="ds-price__cur">$</span>{/if}
    <span class="ds-price__now">{fmt(price)}</span>
    {#if oldPrice && oldPrice > price}<s class="ds-price__old">{fmt(oldPrice)}</s>{/if}
</div>
