<script>
    import Icon from '@/ui/ds/Icon.svelte';
    import { toasts } from '../store.js';
    const ICON = { success: "check", error: "triangle-alert", info: "info" };
</script>

<div class="cs-toasts" aria-live="polite">
    {#each $toasts as t (t.id)}
        <div class="ui-toast ui-toast--{t.kind}" role="status">
            <div class="ui-toast__icon"><Icon name={ICON[t.kind] || "info"} /></div>
            <div class="ui-toast__main">
                <div class="ui-toast__title">{t.title}</div>
                {#if t.text}<div class="ui-toast__text">{t.text}</div>{/if}
            </div>
        </div>
    {/each}
</div>
