<script context="module">
    let lastTab = null;
</script>

<script>
    import './main.css';
    import { onMount, onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import { init, state, close, request, resetAll } from './store';
    import { canAny } from './access';

    import Players from './tabs/Players.svelte';
    import Toggles from './tabs/Toggles.svelte';
    import Vehicles from './tabs/Vehicles.svelte';
    import Teleports from './tabs/Teleports.svelte';
    import Reports from './tabs/Reports.svelte';
    import Fractions from './tabs/Fractions.svelte';
    import Give from './tabs/Give.svelte';
    import Server from './tabs/Server.svelte';
    import Logs from './tabs/Logs.svelte';
    import { reportsData } from '@/views/player/reports/index';

    const tabs = [
        { id: 'players', name: 'Игроки', comp: Players, cmds: ['tp', 'metp', 'sp', 'sethp', 'revive', 'givemoney', 'additem', 'givegun', 'jail', 'unjail', 'mute', 'unmute', 'warn', 'kick', 'ban', 'hardban', 'givevip', 'setadmin'] },
        { id: 'toggles', name: 'Переключатели', comp: Toggles, cmds: ['noclip', 'agm', 'hideme', 'hidenick', 'esp'] },
        { id: 'vehicles', name: 'Транспорт', comp: Vehicles, cmds: ['veh', 'fixcar', 'flip', 'delveh', 'delmyveh', 'afuel'] },
        { id: 'teleports', name: 'Телепорты', comp: Teleports, cmds: ['tpc', 'mypos'] },
        { id: 'reports', name: 'Репорты', comp: Reports },
        { id: 'fractions', name: 'Фракции', comp: Fractions, cmds: ['setleader', 'setfracrank', 'delleader', 'delfrac'] },
        { id: 'give', name: 'Выдача', comp: Give, cmds: ['givemoney', 'givereds', 'giveexp', 'givelvl', 'givecase'] },
        { id: 'server', name: 'Сервер', comp: Server, cmds: ['global', 'saveserver', 'payday', 'restart', 'MoneyMultiplier', 'expmultiplier', 'sw', 'st'] },
        { id: 'logs', name: 'Логи', comp: Logs, cmds: ['alog'] },
    ];

    let LS_KEY = 'adminpanel.tab';
    // Последняя вкладка: в памяти интерфейса (живёт всю игровую сессию) + localStorage, если он работает
    let current = lastTab;
    if (!current) {
        try { current = window.localStorage.getItem(LS_KEY); } catch (e) {}
    }
    if (!current || !tabs.find(t => t.id === current)) current = 'players';

    const select = (id) => {
        current = id;
        lastTab = id;
        try { window.localStorage.setItem(LS_KEY, id); } catch (e) {}
    };

    // Вкладки по уровню: «Репорты» видны всем админам, остальные — если доступно хоть одно действие
    $: visibleTabs = $init ? tabs.filter(t => canAny($init, t.cmds)) : tabs;
    $: if ($init && visibleTabs.length && !visibleTabs.find(t => t.id === current)) current = visibleTabs[0].id;
    $: active = visibleTabs.find(t => t.id === current) || visibleTabs[0] || tabs[0];

    let refreshTimer;
    onMount(() => {
        executeClient('client.adminpanel.getLocal');
        refreshTimer = setInterval(() => {
            if (current === 'players') request('players');
        }, 5000);
    });
    onDestroy(() => {
        clearInterval(refreshTimer);
        resetAll();
    });

    const onKey = (e) => {
        if (e.keyCode === 27) close();
    };
</script>

<svelte:window on:keyup={onKey} />

<div class="apanel">
    <div class="ap-window">
        <div class="ap-header">
            <div class="ap-title">
                <span class="ap-logo">RA</span>
                <div>
                    <div class="ap-title-main">Админ-панель</div>
                    {#if $init}
                        <div class="ap-title-sub">{$init.name} [{$init.id}] · уровень {$init.level}
                            {#if $state.restartLeft > 0}<span class="ap-badge red">Рестарт через {Math.ceil($state.restartLeft / 60)} мин.</span>{/if}
                        </div>
                    {:else}
                        <div class="ap-title-sub">Загрузка…</div>
                    {/if}
                </div>
            </div>
            <button class="ap-close" on:click={close} title="Закрыть (ESC / F6)">✕</button>
        </div>
        <div class="ap-body">
            <div class="ap-tabs">
                {#each visibleTabs as tab}
                    <div class="ap-tab" class:active={tab.id === current} on:click={() => select(tab.id)}>
                        <span>{tab.name}</span>
                        {#if tab.id === 'reports' && $reportsData.length}
                            <span class="ap-count">{$reportsData.length}</span>
                        {/if}
                    </div>
                {/each}
            </div>
            <div class="ap-content">
                {#if $init}
                    <svelte:component this={active.comp} />
                {:else}
                    <div class="ap-empty">Получение данных с сервера…</div>
                {/if}
            </div>
        </div>
    </div>
</div>
