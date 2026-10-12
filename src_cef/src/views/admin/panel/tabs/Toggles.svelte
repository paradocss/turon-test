<script>
    import { onMount } from 'svelte';
    import { executeClient } from 'api/rage';
    import Btn from '../Btn.svelte';
    import { state, local, action, localToggle, request } from '../store';

    onMount(() => {
        request('state');
        executeClient('client.adminpanel.getLocal');
    });

    const espModes = [
        { v: 0, n: 'Выкл' },
        { v: 1, n: 'Игроки' },
        { v: 2, n: 'Транспорт' },
        { v: 3, n: 'Игроки + транспорт' },
        { v: 4, n: 'Мебель и предметы' },
    ];
</script>

<div class="ap-grid" style="grid-template-columns: repeat(2, 1fr); gap: 12px;">
    <div class="ap-toggle">
        <div>
            <div class="ap-toggle-name">Полёт / NoClip</div>
            <div class="ap-muted">Тот же режим, что на F8 (FlyCam). WASD, Space/Ctrl, ЛКМ — быстрее.</div>
        </div>
        <Btn cmd="noclip" kind={$local.noclip ? 'on' : ''} on:click={() => localToggle('noclip')}>{$local.noclip ? 'Включён' : 'Выключен'}</Btn>
    </div>
    <div class="ap-toggle">
        <div>
            <div class="ap-toggle-name">Бессмертие (agm)</div>
            <div class="ap-muted">Админ-годмод</div>
        </div>
        <Btn cmd="agm" kind={$state.agm ? 'on' : ''} on:click={() => action('agm')}>{$state.agm ? 'Включено' : 'Выключено'}</Btn>
    </div>
    <div class="ap-toggle">
        <div>
            <div class="ap-toggle-name">Невидимость (hideme)</div>
            <div class="ap-muted">Скрывает вас от /tp, /metp и списков у младших админов</div>
        </div>
        <Btn cmd="hideme" kind={$state.hideme ? 'on' : ''} on:click={() => action('hideme')}>{$state.hideme ? 'Включена' : 'Выключена'}</Btn>
    </div>
    <div class="ap-toggle">
        <div>
            <div class="ap-toggle-name">Скрыть ник (hidenick)</div>
            <div class="ap-muted">Ник над головой не отображается</div>
        </div>
        <Btn cmd="hidenick" kind={$state.hidenick ? 'on' : ''} on:click={() => action('hidenick')}>{$state.hidenick ? 'Включено' : 'Выключено'}</Btn>
    </div>
    <div class="ap-toggle" style="grid-column: span 2">
        <div>
            <div class="ap-toggle-name">ESP</div>
            <div class="ap-muted">Тот же режим, что на F12</div>
        </div>
        <div class="ap-row" style="margin: 0">
            {#each espModes as m}
                <Btn cmd="esp" kind={$local.esp === m.v ? 'on' : ''} on:click={() => localToggle('esp', m.v)}>{m.n}</Btn>
            {/each}
        </div>
    </div>
</div>
