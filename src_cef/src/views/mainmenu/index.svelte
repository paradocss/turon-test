<script>
    // Главное меню игрока (новая дизайн-система, фаза 1). Отдельный view 'MainMenu' — старое меню (M, PlayerGameMenu) не заменяет.
    // Открытие в игре: событие клиента 'client.mainmenu.open' (src_client/player/mainmenu.js), к клавише не привязано.
    // viewData: { tab, sub } — стартовый раздел (по умолчанию Персонаж → Основное).
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import '@/ui/ds/icons-mainmenu.js';
    import './mainmenu.scss';
    import { onMount } from 'svelte';
    import { executeClient } from 'api/rage';
    import SrvEmptyState from '@/ui/ds/SrvEmptyState.svelte';
    import { profile } from './data.js';
    import { TABS, READY, firstSub } from './nav.js';
    import Header from './parts/Header.svelte';
    import CharRail from './parts/CharRail.svelte';
    import CharMain from './screens/CharMain.svelte';
    import CharStats from './screens/CharStats.svelte';
    import CasesRoot from '../cases/CasesRoot.svelte';
    import { view as casesView, go as casesGo, handleEsc as casesEsc } from '../cases/nav.js';

    export let viewData = null;

    let tab = (viewData && viewData.tab) || "char";
    let sub = (viewData && viewData.sub) || firstSub(tab);

    // Подразделы «Кейсов» — это навигация самого экрана кейсов (views/cases/nav.js)
    $: if (tab === "cases") sub = $casesView.name === "case" ? "list" : $casesView.name;

    const setTab = (id) => {
        tab = id;
        if (id === "cases") casesGo("list");
        else sub = firstSub(id);
    };
    const setSub = (id) => {
        if (tab === "cases") casesGo(id);
        else sub = id;
    };

    const close = () => executeClient("client.mainmenu.close");
    // Пока магазин в новом меню не готов — «+» и ссылки на магазин открывают действующий донат-магазин
    const openShop = () => executeClient("client.mainmenu.openDonate");

    $: tabTitle = (TABS.find(t => t.id === tab) || {}).label || "";
    $: subTitle = (((TABS.find(t => t.id === tab) || {}).chips || []).find(c => c.id === sub) || {}).label || "";
    $: ready = READY[`${tab}/${sub}`];
    $: withRail = tab === "char";

    const onKey = (e) => {
        const tag = (e.target && e.target.tagName) || "";
        if (tag === "INPUT" || tag === "TEXTAREA") return;
        if (e.keyCode === 27) {
            if (tab === "cases" && casesEsc()) return;
            close();
        } else if (e.keyCode === 37 || e.keyCode === 39) {
            const i = TABS.findIndex(t => t.id === tab);
            const n = (i + (e.keyCode === 39 ? 1 : -1) + TABS.length) % TABS.length;
            setTab(TABS[n].id);
        }
    };

    // Свежая статистика (как старое меню при открытии: server.gamemenu.updatestats → client.inventory.stats)
    onMount(() => executeClient("client.mainmenu.stats"));
</script>

<svelte:window on:keyup={onKey} />

<div class="srv-ui mm-root">
    <div class="mm-win" role="dialog" aria-label="Главное меню">
        <Header {tab} {sub} money={$profile.money} rb={$profile.rb}
            on:tab={(e) => setTab(e.detail)} on:sub={(e) => setSub(e.detail)}
            on:topup={openShop} on:close={close} />

        <div class="mm-body">
            {#if withRail}<CharRail p={$profile} />{/if}

            {#if tab === "char" && sub === "main"}
                <CharMain p={$profile} on:go={(e) => sub = e.detail} on:shop={openShop} />
            {:else if tab === "char" && sub === "stats"}
                <CharStats p={$profile} />
            {:else if tab === "cases"}
                <div class="mm-scroll mm-cases"><CasesRoot /></div>
            {:else if tab === "shop" && !ready}
                <div class="mm-center">
                    <SrvEmptyState icon="construction" title="Раздел в разработке"
                        text="Магазин переезжает в это меню. Пока покупки доступны в донат-магазине."
                        action="Открыть донат-магазин" actionKind="primary" on:action={openShop} />
                </div>
            {:else}
                <div class="mm-center">
                    <SrvEmptyState icon="construction" title="Раздел в разработке"
                        text={`«${tabTitle}${subTitle ? " · " + subTitle : ""}» появится в следующих обновлениях меню.`} />
                </div>
            {/if}
        </div>
    </div>
</div>
