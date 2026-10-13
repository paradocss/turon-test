<script>
    // Экран «Кейсы» на новой дизайн-системе. Самостоятельный блок в корне .srv-ui:
    // сейчас встроен в донат-магазин (раздел «Кейсы»), позже переезжает в главное меню без изменений.
    // standalone = true — сам ловит Esc и по последнему Esc вызывает onClose.
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import './cases.scss';
    import { onMount } from 'svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { state, feed, requestState, requestFeed, requestItems } from './store.js';
    import { view, go, handleEsc } from './nav.js';
    import CaseList from './CaseList.svelte';
    import CasePage from './CasePage.svelte';
    import MyCases from './MyCases.svelte';
    import MyWins from './MyWins.svelte';
    import ResultModal from './parts/ResultModal.svelte';
    import Modals from './parts/Modals.svelte';
    import Toasts from './parts/Toasts.svelte';

    export let standalone = false;
    export let onClose = () => {};

    const TABS = [
        { id: "list", label: "Все кейсы" },
        { id: "mine", label: "Мои кейсы" },
        { id: "wins", label: "Мои выигрыши" },
    ];

    onMount(() => {
        requestState();
        if ($feed === null) requestFeed();
    });

    // Предметы всех кейсов нужны для «лучшего приза» на карточках — один запрос на кейс за сессию
    $: (($state && $state.cases) || []).forEach(c => requestItems(c.id));

    $: owned = (($state && $state.cases) || []).reduce((a, c) => a + (c.owned || 0), 0);
    $: winsCount = ($state && $state.winsCount) || 0;
    $: active = $view.name === "case" ? "list" : $view.name;

    const onKey = (e) => {
        if (!standalone || e.keyCode !== 27) return;
        if (!handleEsc()) onClose();
    };
</script>

<svelte:window on:keyup={onKey} />

<div class="srv-ui cs-root">
    <nav class="cs-nav" aria-label="Кейсы">
        {#each TABS as t}
            <button class="cs-chip" class:is-selected={active === t.id} type="button" on:click={() => go(t.id)}>
                {t.label}
                {#if t.id === "mine" && owned > 0}<span class="ui-badge ui-badge--count">{fmt(owned)}</span>{/if}
                {#if t.id === "wins" && winsCount > 0}<span class="ui-badge ui-badge--count">{fmt(winsCount)}</span>{/if}
            </button>
        {/each}
        <span class="cs-nav__hint"><span class="ui-kbd">Esc</span>назад</span>
    </nav>

    {#if $view.name === "case"}
        {#key $view.caseId}
            <CasePage caseId={$view.caseId} autoOpen={$view.autoOpen} />
        {/key}
    {:else if $view.name === "mine"}
        <MyCases />
    {:else if $view.name === "wins"}
        <MyWins />
    {:else}
        <CaseList />
    {/if}

    <ResultModal />
    <Modals />
    <Toasts />
</div>
