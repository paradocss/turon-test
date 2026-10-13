<script>
    // Магазин внутри главного меню: те же разделы, что в донат-магазине (views/donate/main/sections), тот же контекст
    // "donate" (go / openBuy / openTopup / openCase / buyPack), покупка — те же события client.donate.*.
    // section — id раздела доната: home | packs | premium | services | numbers | exchange | games.
    import '../../donate/ui/donate.scss';
    import { setContext, onDestroy, createEventDispatcher } from 'svelte';
    import { fade } from 'svelte/transition';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import Toasts from '../../donate/ui/Toasts.svelte';
    import BuyModal from '../../donate/ui/BuyModal.svelte';
    import { onBalanceChange } from '../../donate/ui/toast.js';
    import { uniquePrice, hasUniqueDiscount } from '../../donate/ui/pricing.js';
    import TopupModal from '../../donate/main/TopupModal.svelte';
    import Home from '../../donate/main/sections/Home.svelte';
    import Packs from '../../donate/main/sections/Packs.svelte';
    import Premium from '../../donate/main/sections/Premium.svelte';
    import Services from '../../donate/main/sections/Services.svelte';
    import Numbers from '../../donate/main/sections/Numbers.svelte';
    import Exchange from '../../donate/main/sections/Exchange.svelte';
    import Games from '../../donate/main/sections/Games.svelte';

    export let section = "home";
    // topup: открыть окно пополнения сразу (подраздел «Пополнить» или «+» у баланса)
    export let topup = false;

    const dispatch = createEventDispatcher();
    const VIEWS = { home: Home, packs: Packs, premium: Premium, services: Services, numbers: Numbers, exchange: Exchange, games: Games };
    $: view = VIEWS[section] || Home;

    // modal: { type: "buy", data } | { type: "topup" }
    let modal = null;
    const closeModal = () => {
        modal = null;
        dispatch("modal", false);
    };
    const openBuy = (data) => { modal = { type: "buy", data }; dispatch("modal", true); };
    const openTopup = () => { modal = { type: "topup" }; dispatch("modal", true); };
    $: if (topup) { openTopup(); topup = false; }

    let content;
    // Переходы из разделов (кнопки «Все кейсы», «Наборы» и т. п.) — меню само решает, какая вкладка
    const go = (id) => {
        dispatch("go", id);
        if (content) content.scrollTop = 0;
    };
    const openCase = (index) => dispatch("case", index);

    const buyPack = (item) => {
        const price = uniquePrice(item.price, "packages", item.id, $accountUnique);
        openBuy({
            title: `Набор «${item.name}»`,
            img: document.cloud + `donate/personal/${item.id + 1}.png`,
            icon: "box",
            perks: item.list,
            price,
            oldPrice: hasUniqueDiscount($accountUnique, "packages", item.id) ? item.price : null,
            onConfirm: () => executeClient("client.donate.buy.set", item.id),
        });
    };

    setContext("donate", { go, openBuy, openTopup, openCase, buyPack });

    // Esc в меню: сначала закрывается окно покупки
    export const handleEsc = () => {
        if (!modal) return false;
        closeModal();
        return true;
    };

    // Тост «Покупка совершена» по факту списания UZC
    let prevBalance = null;
    const unsubBalance = accountRedbucks.subscribe((value) => {
        onBalanceChange(prevBalance, value);
        prevBalance = value;
    });
    onDestroy(unsubBalance);

    let isLoad = false;
    executeClient("client.donate.load");
    addListernEvent("donate.init", () => isLoad = true);
</script>

<div class="ds-root ds-embed">
    <section class="ds-content" class:blurred={!!modal} bind:this={content}>
        {#if isLoad}
            {#key section}
                <div class="ds-page" in:fade={{ duration: 160 }}>
                    <svelte:component this={view} />
                </div>
            {/key}
        {:else}
            <div class="ds-loading"><span class="ds-spinner"></span>Загружаем магазин…</div>
        {/if}
    </section>

    {#if modal && modal.type === "buy"}
        <BuyModal data={modal.data} close={closeModal} {openTopup} />
    {:else if modal && modal.type === "topup"}
        <TopupModal close={closeModal} />
    {/if}

    <Toasts />
</div>
