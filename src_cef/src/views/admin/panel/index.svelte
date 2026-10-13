<script context="module">
    let lastTab = null;
</script>

<script>
    // Админ-панель (F6) на дизайн-системе SERVER NAME. Окно ~75% экрана по центру, масштаб — --srv-rem.
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import '@/ui/ds/icons-admin.js';
    import './admin.scss';
    import { onMount, onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import Icon from '@/ui/ds/Icon.svelte';
    import { init, state, players, close, request, resetAll } from './store';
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
    import Prices from './tabs/Prices.svelte';
    import { reportsData } from '@/views/player/reports/index';

    const tabs = [
        { id: 'players', name: 'Игроки', icon: 'users', comp: Players, cmds: ['tp', 'metp', 'sp', 'sethp', 'revive', 'givemoney', 'additem', 'givegun', 'jail', 'unjail', 'mute', 'unmute', 'warn', 'kick', 'ban', 'hardban', 'givevip', 'setadmin'] },
        { id: 'toggles', name: 'Переключатели', icon: 'sliders-horizontal', comp: Toggles, cmds: ['noclip', 'agm', 'hideme', 'hidenick', 'esp'] },
        { id: 'vehicles', name: 'Транспорт', icon: 'car', comp: Vehicles, cmds: ['veh', 'fixcar', 'flip', 'delveh', 'delmyveh', 'afuel'] },
        { id: 'teleports', name: 'Телепорты', icon: 'map-pin', comp: Teleports, cmds: ['tpc', 'mypos'] },
        { id: 'reports', name: 'Репорты', icon: 'message-square', comp: Reports },
        { id: 'server', name: 'Сервер', icon: 'server', comp: Server, cmds: ['global', 'saveserver', 'payday', 'restart', 'MoneyMultiplier', 'expmultiplier', 'sw', 'st'] },
        { id: 'fractions', name: 'Фракции', icon: 'flag', comp: Fractions, cmds: ['setleader', 'setfracrank', 'delleader', 'delfrac'] },
        { id: 'logs', name: 'Логи', icon: 'terminal', comp: Logs, cmds: ['alog'] },
        { id: 'give', name: 'Выдача', icon: 'gift', comp: Give, cmds: ['givemoney', 'givereds', 'giveexp', 'givelvl', 'givecase'] },
        { id: 'prices', name: 'Цены', icon: 'hand-coins', comp: Prices, cmds: ['prices'] },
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
    $: hiddenCount = tabs.length - visibleTabs.length;
    $: if ($init && visibleTabs.length && !visibleTabs.find(t => t.id === current)) current = visibleTabs[0].id;
    $: active = visibleTabs.find(t => t.id === current) || visibleTabs[0] || tabs[0];

    // Директор — тот, кому открыта хоть одна команда «только для директора» (min < 0)
    $: isDir = !!($init && $init.access && Object.keys($init.access).some(k => $init.access[k] && $init.access[k].min < 0 && $init.access[k].ok));
    $: myIni = $init ? String($init.name || '?').split('_').map(s => s.charAt(0)).join('').slice(0, 2).toUpperCase() : '';
    $: restart = $state && $state.restartLeft > 0
        ? `${Math.floor($state.restartLeft / 60)}:${String($state.restartLeft % 60).padStart(2, '0')}` : '';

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

<div class="srv-ui adm-root">
    <div class="awin" role="dialog" aria-label="Админ-панель">
        <header class="atop">
            <Icon name="shield-check" />
            <span class="atop__title">Админ-панель</span>
            <span class="atop__sub">TURON UZ RP · онлайн {($players || []).length}</span>
            <span class="atop__sp"></span>
            {#if restart}
                <span class="pill-warn"><Icon name="rotate-ccw" /><span>Рестарт через {restart}</span></span>
            {/if}
            {#if $init}
                <span class="atop__me">
                    <span class="atop__av">{myIni}</span>
                    <b>{$init.name}</b>
                    <span class="amuted">ID {$init.id}</span>
                    <span class="abadge">A{$init.level}</span>
                    {#if isDir}<span class="abadge abadge--vip"><Icon name="crown" />директор</span>{/if}
                </span>
            {/if}
            <button class="abtn abtn--ghost atop__close" type="button" on:click={close} title="Закрыть (Esc или F6)" aria-label="Закрыть (Esc или F6)">
                <span class="ui-kbd">Esc</span><span class="ui-kbd">F6</span><Icon name="x" />
            </button>
        </header>
        <div class="awin-body">
            <nav class="anav" aria-label="Разделы админ-панели">
                {#each visibleTabs as tab}
                    <button class="anav__item" class:is-selected={tab.id === active.id} type="button" data-tab={tab.id} on:click={() => select(tab.id)}>
                        <Icon name={tab.icon} />
                        <span>{tab.name}</span>
                        {#if tab.id === 'players' && $init && ($players || []).length}
                            <b class="anav__cnt">{$players.length}</b>
                        {/if}
                        {#if tab.id === 'reports' && $reportsData.length}
                            <b class="anav__cnt is-hot">{$reportsData.length}</b>
                        {/if}
                    </button>
                {/each}
                <span class="anav__sp"></span>
                <div class="ahint anav__foot">
                    {#if !$init}Загрузка прав…{:else if hiddenCount}Скрыто разделов без доступных команд: {hiddenCount}{:else}Доступны все разделы{/if}
                </div>
            </nav>
            {#if $init}
                <svelte:component this={active.comp} on:goto={(e) => select(e.detail)} />
            {:else}
                <div class="amain"><div class="aload"><span class="aspin"></span><span>Получение данных с сервера…</span></div></div>
            {/if}
        </div>
    </div>
</div>
