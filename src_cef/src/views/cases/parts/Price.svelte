<script>
    // Цена в UZC: иконка gem + число цвета donate (валюту показывает иконка)
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    export let value = 0;
    export let size = "";   // "" | "sm" | "lg"
    export let suffix = false;
</script>

<span class="ui-price ui-price--donate cs-price {size ? 'ui-price--' + size : ''}"><Icon name="gem" />{fmt(value)}{#if suffix}&nbsp;UZC{/if}</span>
