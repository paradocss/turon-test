<script>
    // Магазин и мини-игры внутри главного меню — экраны по макетам Claude Design (screens/shop/*).
    // Контекст "donate" (go / openBuy / openTopup / openCase / buyPack) общий для экранов; покупка — события client.donate.*.
    // section — id экрана: home | packs | premium | services | numbers | exchange | topup | games.
    import '../menu.gen.css';
    import '../screens.gen.css';
    import { setContext, onDestroy, createEventDispatcher } from 'svelte';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { uniquePrice, hasUniqueDiscount } from '../../donate/ui/pricing.js';
    import ShopBuyModal from './shop/ShopBuyModal.svelte';
    import ShopHome from './shop/ShopHome.svelte';
    import ShopPacks from './shop/ShopPacks.svelte';
    import ShopPremium from './shop/ShopPremium.svelte';
    import ShopNumbers from './shop/ShopNumbers.svelte';
    import ShopServices from './shop/ShopServices.svelte';
    import ShopCurrency from './shop/ShopCurrency.svelte';
    import ShopTopup from './shop/ShopTopup.svelte';
    import MiniGames from './shop/MiniGames.svelte';

    export let section = "home";

    const dispatch = createEventDispatcher();
    const SCREENS = { home: ShopHome, packs: ShopPacks, premium: ShopPremium, numbers: ShopNumbers, services: ShopServices,
        exchange: ShopCurrency, topup: ShopTopup, games: MiniGames };

    let modal = null;
    const closeModal = () => modal = null;
    const openBuy = (data) => modal = data;
    // Переходы из экранов («Все кейсы», «Пополнить», «Наборы»…) — меню само решает, какая вкладка
    const go = (id) => { modal = null; dispatch("go", id); };
    const openTopup = () => go("topup");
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
    let toasts = [];
    let prevBalance = null;
    const unsubBalance = accountRedbucks.subscribe((value) => {
        if (prevBalance !== null && value < prevBalance) {
            const t = { id: Date.now(), text: `Списано ${fmt(prevBalance - value)} ${DONATE}` };
            toasts = toasts.concat([t]).slice(-3);
            setTimeout(() => toasts = toasts.filter((x) => x.id !== t.id), 3500);
        }
        prevBalance = value;
    });
    onDestroy(unsubBalance);

    // Данные донат-магазина (VIP, наборы, кейсы) — сервер шлёт client.donate.init → donate.init
    executeClient("client.donate.load");
    addListernEvent("donate.init", () => {});
</script>

<div class="mm-scr mm-shop">
    {#key section}<svelte:component this={SCREENS[section] || ShopHome} bind:this={screen} />{/key}

    {#if modal}
        <ShopBuyModal data={modal} close={closeModal} {openTopup} />
    {/if}

    {#if toasts.length}
        <div class="atoasts" style="top: auto; bottom: calc(7.5 * var(--srv-rem)); right: calc(12.5 * var(--srv-rem));">
            {#each toasts as n (n.id)}
                <div class="ui-toast ui-toast--success" role="status"><div class="ui-toast__icon"><i class="ic ic-sm ic-circle-check" aria-hidden="true"></i></div><div class="ui-toast__main"><div class="ui-toast__title">Покупка совершена</div><div class="ui-toast__text">{n.text}</div></div></div>
            {/each}
        </div>
    {/if}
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
