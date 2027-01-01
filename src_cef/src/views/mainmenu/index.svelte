<script>
    // Главное меню игрока (новая дизайн-система). Отдельный view 'MainMenu' — старое меню (Esc, PlayerGameMenu) пока не заменяет.
    // Открытие в игре: F9 → вкладка «Магазин»; событие клиента 'client.mainmenu.open' (src_client/player/mainmenu.js).
    // viewData: { tab, sub } — стартовый раздел (по умолчанию Персонаж → Основное).
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import '@/ui/ds/icons-mainmenu.js';
    import './mainmenu.scss';
    import { onMount } from 'svelte';
    import { executeClient } from 'api/rage';
    import SrvEmptyState from '@/ui/ds/SrvEmptyState.svelte';
    import { profile } from './data.js';
    import { TABS, READY, firstSub, SHOP_SECTION, DONATE_TO_MENU } from './nav.js';
    import Header from './parts/Header.svelte';
    import CharRail from './parts/CharRail.svelte';
    import CharMain from './screens/CharMain.svelte';
    import CharStats from './screens/CharStats.svelte';
    import CharVehicles from './screens/char/CharVehicles.svelte';
    import CharSkills from './screens/char/CharSkills.svelte';
    import CharJobs from './screens/char/CharJobs.svelte';
    import CharProperty from './screens/char/CharProperty.svelte';
    import Shop from './screens/Shop.svelte';
    import RewardsBP from './screens/rewards/RewardsBP.svelte';
    import RewardsDaily from './screens/rewards/RewardsDaily.svelte';
    import RewardsDonate from './screens/rewards/RewardsDonate.svelte';
    import Faction from './screens/faction/Faction.svelte';
    import Support from './screens/support/Support.svelte';
    import Settings from './screens/settings/Settings.svelte';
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
        // «Инвентарь · I» — нового экрана пока нет: закрыть меню и открыть инвентарь, как клавиша I
        if (tab === "char" && id === "inv") { executeClient("client.mainmenu.inventory"); return; }
        if (tab === "cases") casesGo(id);
        else sub = id;
    };

    const close = () => executeClient("client.mainmenu.close");

    // Магазин живёт в этом меню (screens/Shop.svelte); «+» у баланса — Магазин → Пополнить
    let shop;
    let screen;   // экран вкладки с собственными окнами (handleEsc), например Награды → Battle Pass
    const openShop = () => { tab = "shop"; sub = "home"; };
    const openTopup = () => { tab = "shop"; sub = "topup"; };
    const shopGo = (id) => {
        const target = DONATE_TO_MENU[id];
        if (!target) return;
        if (target[0] === "cases") { setTab("cases"); return; }
        tab = target[0];
        sub = target[1];
    };
    const shopCase = (index) => {
        tab = "cases";
        casesGo("case", index);
    };
    $: shopSection = tab === "mini" ? "games" : (SHOP_SECTION[sub] || "home");

    $: tabTitle = (TABS.find(t => t.id === tab) || {}).label || "";
    $: subTitle = (((TABS.find(t => t.id === tab) || {}).chips || []).find(c => c.id === sub) || {}).label || "";
    $: ready = READY[`${tab}/${sub}`];
    $: withRail = tab === "char" && (sub === "main" || sub === "stats");

    const onKey = (e) => {
        const tag = (e.target && e.target.tagName) || "";
        if (tag === "INPUT" || tag === "TEXTAREA") return;
        if (e.keyCode === 27) {
            if (tab === "cases" && casesEsc()) return;
            if (shop && shop.handleEsc()) return;
            if (screen && typeof screen.handleEsc === "function" && screen.handleEsc()) return;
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
            on:topup={openTopup} on:close={close} />

        <div class="mm-body" class:mm-body--bare={tab === "shop" || tab === "mini" || (tab === "rewards" && (sub === "bp" || sub === "daily" || sub === "donate")) || ((tab === "faction" || tab === "support" || tab === "settings" || (tab === "char" && !withRail)) && ready)}>
            {#if withRail}<CharRail p={$profile} />{/if}

            {#if tab === "char" && sub === "main"}
                <CharMain p={$profile} on:go={(e) => sub = e.detail} on:shop={openShop} />
            {:else if tab === "char" && sub === "stats"}
                <CharStats p={$profile} />
            {:else if tab === "char" && sub === "veh"}
                <CharVehicles bind:this={screen} />
            {:else if tab === "char" && sub === "prop"}
                <CharProperty bind:this={screen} />
            {:else if tab === "char" && sub === "skills"}
                <CharSkills />
            {:else if tab === "char" && sub === "jobs"}
                <CharJobs />
            {:else if tab === "cases"}
                <div class="mm-scroll mm-cases"><CasesRoot /></div>
            {:else if tab === "rewards" && sub === "bp"}
                <RewardsBP bind:this={screen} />
            {:else if tab === "support" && ready}
                <Support {sub} on:sub={(e) => sub = e.detail} />
            {:else if tab === "settings" && ready}
                {#key sub}<Settings {sub} bind:this={screen} />{/key}
            {:else if tab === "faction" && ready}
                <Faction {sub} on:sub={(e) => sub = e.detail} />
            {:else if tab === "rewards" && sub === "daily"}
                <RewardsDaily />
            {:else if tab === "rewards" && sub === "donate"}
                <RewardsDonate onTopup={openTopup} />
            {:else if (tab === "shop" || tab === "mini") && ready}
                <Shop bind:this={shop} section={shopSection} on:go={(e) => shopGo(e.detail)} on:case={(e) => shopCase(e.detail)} />
            {:else}
                <div class="mm-center">
                    <SrvEmptyState icon="construction" title="Раздел в разработке"
                        text={`«${tabTitle}${subTitle ? " · " + subTitle : ""}» появится в следующих обновлениях меню.`} />
                </div>
            {/if}
        </div>
    </div>
</div>
