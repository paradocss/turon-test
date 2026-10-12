<script>
    import { fly } from 'svelte/transition';
    import { flip } from 'svelte/animate';
    import { toasts } from './toast.js';
    import Icon from './Icon.svelte';
    const ICON = { success: "check", error: "alert", info: "info" };
</script>

<div class="ds-toasts">
    {#each $toasts as t (t.id)}
        <div class="ds-toast {t.kind}" animate:flip={{ duration: 200 }} in:fly={{ y: 24, duration: 220 }} out:fly={{ y: 12, duration: 180 }}>
            <span class="ds-toast__icon"><Icon name={ICON[t.kind]} /></span>
            <span>{t.text}</span>
        </div>
    {/each}
</div>
