<script>
    // Пустое состояние дизайн-системы (.ui-empty): иконка в круге, заголовок, пояснение, необязательное действие.
    // <SrvEmptyState icon="construction" title="Раздел в разработке" text="…" action="Открыть" on:action />
    // Работает только внутри .srv-ui (стили из bundle.css).
    import { createEventDispatcher } from 'svelte';
    import Icon from './Icon.svelte';

    export let icon = "info";
    export let title = "";
    export let text = "";
    export let action = "";          // подпись кнопки; пусто — без кнопки
    export let actionKind = "secondary"; // primary | secondary | ghost | donate
    export let error = false;

    const dispatch = createEventDispatcher();
</script>

<div class="ui-empty" class:ui-empty--error={error} role="status">
    <div class="ui-empty__art"><Icon name={icon} /></div>
    {#if title}<h3 class="ui-empty__title">{title}</h3>{/if}
    {#if text}<p class="ui-empty__text">{text}</p>{/if}
    <slot />
    {#if action}
        <button class="ui-btn ui-btn--{actionKind}" type="button" on:click={() => dispatch("action")}>{action}</button>
    {/if}
</div>
