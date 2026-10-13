<script>
    // Магазин внутри главного меню. Экраны по макетам Claude Design — screens/shop/*; разделы, которые ещё не
    // перенесены, временно показываются из донат-магазина (views/donate/main/sections) внутри .ds-embed.
    // Контекст "donate" (go / openBuy / openTopup / openCase / buyPack) общий для тех и других, покупка — client.donate.*.
    // section — id раздела: home | packs | premium | services | numbers | exchange | games.
    import '../menu.gen.css';
    import '../screens.gen.css';
    import '../../donate/ui/donate.scss';
    import { setContext, onDestroy, createEventDispatcher } from 'svelte';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { onBalanceChange } from '../../donate/ui/toast.js';
    import Toasts from '../../donate/ui/Toasts.svelte';
    import { uniquePrice, hasUniqueDiscount } from '../../donate/ui/pricing.js';
    import TopupModal from '../../donate/main/TopupModal.svelte';
    import ShopBuyModal from './shop/ShopBuyModal.svelte';
    import ShopHome from './shop/ShopHome.svelte';
    import ShopPacks from './shop/ShopPacks.svelte';
    import ShopCurrency from './shop/ShopCurrency.svelte';
    import ShopNumbers from './shop/ShopNumbers.svelte';
    import Premium from '../../donate/main/sections/Premium.svelte';
    import Services from '../../donate/main/sections/Services.svelte';
    import Games from '../../donate/main/sections/Games.svelte';

    export let section = "home";
    // topup: открыть окно пополнения сразу (подраздел «Пополнить» или «+» у баланса)
    export let topup = false;

    const dispatch = createEventDispatcher();
    const NEW = { home: ShopHome, packs: ShopPacks, exchange: ShopCurrency, numbers: ShopNumbers };
    const OLD = { premium: Premium, services: Services, games: Games };

    // modal: { type: "buy", data } | { type: "topup" }
    let modal = null;
    const closeModal = () => modal = null;
    const openBuy = (data) => modal = { type: "buy", data };
    const openTopup = () => modal = { type: "topup" };
    $: if (topup) { openTopup(); topup = false; }

    // Переходы из разделов (кнопки «Все кейсы», «Наборы» и т. п.) — меню само решает, какая вкладка
    const go = (id) => dispatch("go", id);
    const openCase = (index) => dispatch("case", index);

    const buyPack = (item) => {
        const price = uniquePrice(item.price, "packages", item.id, $accountUnique);
        openBuy({
            title: `Набор «${item.name}»`,
            icon: "gift",
            perks: item.list,
            price,
            oldPrice: hasUniqueDiscount($accountUnique, "packages", item.id) ? item.price : null,
            onConfirm: () => executeClient("client.donate.buy.set", item.id),
        });
    };

    setContext("donate", { go, openBuy, openTopup, openCase, buyPack });

    // Esc в меню: сначала окно самого экрана (если у него есть handleEsc), потом окно покупки
    let screen;
    export const handleEsc = () => {
        if (screen && typeof screen.handleEsc === "function" && screen.handleEsc()) return true;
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

    // Данные донат-магазина (VIP, наборы, кейсы) — сервер шлёт client.donate.init → donate.init
    let isLoad = false;
    executeClient("client.donate.load");
    addListernEvent("donate.init", () => isLoad = true);
</script>

<div class="mm-scr mm-shop">
    {#if NEW[section]}
        {#key section}<svelte:component this={NEW[section]} bind:this={screen} />{/key}
    {:else}
        <div class="ds-root ds-embed">
            <section class="ds-content">
                {#if isLoad}
                    {#key section}<div class="ds-page"><svelte:component this={OLD[section] || Premium} /></div>{/key}
                {:else}
                    <div class="ds-loading"><span class="ds-spinner"></span>Загружаем магазин…</div>
                {/if}
            </section>
        </div>
    {/if}

    {#if modal && modal.type === "buy"}
        <ShopBuyModal data={modal.data} close={closeModal} {openTopup} />
    {:else if modal && modal.type === "topup"}
        <div class="ds-root" style="z-index: 1000;"><TopupModal close={closeModal} /></div>
    {/if}

    <div class="ds-root" style="pointer-events: none; z-index: 1001;"><Toasts /></div>
</div>

<style>
    .mm-shop {
        flex: 1;
        min-width: 0;
        min-height: 0;
        display: flex;
        flex-direction: column;
    }
    .mm-shop > :global(.mm-scr) {
        flex: 1;
        min-height: 0;
        display: flex;
        flex-direction: column;
    }
</style>
