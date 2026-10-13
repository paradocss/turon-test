<script>
    // Кнопка с правами: cmd — команда из $init.access ({ ok, min }). Нет доступа → кнопка приглушена
    // и показывает замок «с N ур.»; min < 0 → корона «Только директор».
    // data-cmd / data-denied читает use:autohide (блок прячется, если все его кнопки недоступны).
    // kind: "" | primary | danger | ghost | on | confirm.
    import Icon from '@/ui/ds/Icon.svelte';
    import { init } from './store';
    export let cmd = '';
    export let kind = '';
    export let icon = '';
    export let block = false;
    export let disabled = false;
    export let title = '';

    let a = { ok: true, min: 0 };
    $: a = cmd ? (($init && $init.access && $init.access[cmd]) || { ok: false, min: 9 }) : { ok: true, min: 0 };
    $: dir = !a.ok && a.min < 0;
    $: off = disabled || !a.ok;
    $: kindCls = kind === 'green' ? '' : kind;
</script>

<button type="button" class="abtn {kindCls ? 'abtn--' + kindCls : ''}" class:abtn--block={block} disabled={off}
        data-cmd={cmd || null} data-denied={cmd && !a.ok ? '1' : null}
        title={!a.ok ? (dir ? 'Только для директора' : `Требуется ${a.min} уровень администратора`) : title}
        on:click>
    {#if icon}<Icon name={icon} />{/if}
    <span class="abtn__t"><slot /></span>
    {#if !a.ok}
        <span class="abtn__lock" class:abtn__lock--dir={dir}>
            <Icon name={dir ? 'crown' : 'lock'} />{dir ? 'Только директор' : `с ${a.min} ур.`}
        </span>
    {/if}
</button>
