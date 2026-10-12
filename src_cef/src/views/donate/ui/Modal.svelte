<script>
    import { fade, scale } from 'svelte/transition';
    import Icon from './Icon.svelte';
    export let close;
    export let width = "";
</script>

<div class="ds-overlay" on:click|self={close} transition:fade={{ duration: 180 }}>
    <div class="ds-modal" style={width ? `width:${width}` : ""} in:scale={{ start: 0.96, duration: 200 }} out:scale={{ start: 0.98, duration: 140 }}>
        <button class="ds-iconbtn ds-modal__close" on:click={close} title="Закрыть (ESC)"><Icon name="close" /></button>
        <slot />
    </div>
</div>
