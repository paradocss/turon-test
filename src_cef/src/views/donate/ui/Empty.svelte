<script>
    import Icon from './Icon.svelte';
    export let icon = "box";
    export let title = "Здесь пока пусто";
    export let text = "";
</script>

<div class="ds-empty">
    <div class="ds-empty__icon"><Icon name={icon} /></div>
    <div class="ds-empty__title">{title}</div>
    {#if text}<div class="ds-empty__text">{text}</div>{/if}
    <slot />
</div>
