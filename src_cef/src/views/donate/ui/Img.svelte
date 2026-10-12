<script>
    // Картинка с аккуратной заглушкой: никогда не показывает «битое» изображение.
    import Icon from './Icon.svelte';
    export let src = "";
    export let alt = "";
    export let icon = "image";
    export let fit = "contain";

    let failed = false;
    let loaded = false;
    const reset = () => { failed = false; loaded = false; };
    $: reset(src);
</script>

{#if src && !failed}
    <img class="ds-img" class:loaded {src} {alt} style="object-fit:{fit}" draggable="false"
         on:error={() => failed = true} on:load={() => loaded = true} />
{:else}
    <div class="ds-ph"><Icon name={icon} /></div>
{/if}
