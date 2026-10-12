<script>
    import { init } from './store';
    export let cmd = '';
    export let kind = '';
    export let disabled = false;
    export let title = '';

    let a = { ok: true, min: 0 };
    $: a = cmd ? (($init && $init.access && $init.access[cmd]) || { ok: false, min: 9 }) : { ok: true, min: 0 };
    $: hint = a.ok ? '' : (a.min < 0 ? 'дир.' : `${a.min} ур.`);
    $: off = disabled || !a.ok;
</script>

<button class="ap-btn {kind}" class:off disabled={off}
        title={!a.ok ? (a.min < 0 ? 'Только для директора' : `Требуется ${a.min} уровень администратора`) : title}
        on:click>
    <slot />
    {#if hint}<span class="ap-lock">{hint}</span>{/if}
</button>
