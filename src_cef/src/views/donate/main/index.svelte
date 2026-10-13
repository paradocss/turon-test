<script>
    import '../ui/donate.scss';
    import { setContext, onDestroy } from 'svelte';
    import { fade } from 'svelte/transition';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { serverDateTime, serverDonatMultiplier } from 'store/server';
    import { format } from 'api/formatter';
    import { executeClient } from 'api/rage';
    import { TimeFormat } from 'api/moment';
    import { addListernEvent } from 'api/functions';

    import Icon from '../ui/Icon.svelte';
    import Coin from '../ui/Coin.svelte';
    import Toasts from '../ui/Toasts.svelte';
    import BuyModal from '../ui/BuyModal.svelte';
    import { onBalanceChange } from '../ui/toast.js';
    import { uniquePrice, hasUniqueDiscount } from '../ui/pricing.js';
    import CasesRoot from '../../cases/CasesRoot.svelte';
    import { go as casesGo, handleEsc as casesEsc } from '../../cases/nav.js';
    import TopupModal from './TopupModal.svelte';

    import Home from './sections/Home.svelte';
    import Packs from './sections/Packs.svelte';
    import Premium from './sections/Premium.svelte';
    import Services from './sections/Services.svelte';
    import Numbers from './sections/Numbers.svelte';
    import Exchange from './sections/Exchange.svelte';
    import Games from './sections/Games.svelte';

    const NAV = [
        { id: "home", label: "Главная", icon: "home", title: "Главная", sub: "Предложения дня и новинки магазина", view: Home },
        { id: "packs", label: "Наборы", icon: "box", title: "Наборы", sub: "Готовые пакеты: деньги, транспорт, VIP и кейсы", view: Packs },
        { id: "premium", label: "VIP и подписка", icon: "crown", title: "VIP и подписка", sub: "Бонусы к зарплате, опыту и ежедневные награды", view: Premium },
        { id: "cases", label: "Кейсы", icon: "gift", title: "Кейсы", sub: "Автомобили, одежда, оружие и редкие предметы", view: CasesRoot },
        { id: "services", label: "Персонаж", icon: "user", title: "Услуги персонажа", sub: "Имя, внешность и снятие предупреждений", view: Services },
        { id: "numbers", label: "Номера", icon: "car", title: "Номера", sub: "Уникальные номера для транспорта и телефона", view: Numbers },
        { id: "exchange", label: "Обмен валюты", icon: "exchange", title: "Обмен валюты", sub: "Конвертация UZC в игровые деньги", view: Exchange },
        { id: "games", label: "Мини-игры", icon: "gamepad", title: "Мини-игры", sub: "Испытайте удачу на UZC", view: Games },
    ];

    let section = "home";
    $: page = NAV.find(n => n.id === section) || NAV[0];
    $: navActive = page.nav || page.id;

    let content;
    const go = (id) => {
        section = id;
        if (content) content.scrollTop = 0;
    };

    // modal: { type: "buy", data } | { type: "topup" }
    let modal = null;
    const closeModal = () => modal = null;
    const openBuy = (data) => modal = { type: "buy", data };
    const openTopup = () => modal = { type: "topup" };

    // Раздел «Кейсы» — новый экран views/cases (дизайн-система .srv-ui), у него своя навигация
    const openCase = (index) => {
        casesGo("case", index);
        go("cases");
    };
    const navClick = (id) => {
        if (id === "cases") casesGo("list");
        go(id);
    };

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

    const close = () => executeClient("client.donate.close");

    const HandleKeyDown = (event) => {
        if (event.keyCode !== 27) return;
        if (modal) modal = null;
        else if (section === "cases" && casesEsc()) return;
        else if (section !== "home") go("home");
        else close();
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

<svelte:window on:keyup={HandleKeyDown} />

<div class="ds-root">
<div id="dshop" class:blurred={!!modal}>
    <aside class="ds-side">
        <div class="ds-brand">
            <div class="ds-brand__mark"><Icon name="bag" /></div>
            <div>
                <div class="ds-brand__name">Донат-магазин</div>
                <div class="ds-brand__sub">Покупки за UZC</div>
            </div>
        </div>
        <nav class="ds-nav">
            {#each NAV as n}
                <button class="ds-nav__item" class:active={navActive === n.id} on:click={() => navClick(n.id)}>
                    <Icon name={n.icon} /><span>{n.label}</span>
                </button>
            {/each}
        </nav>
        <div class="ds-side__foot">
            <div class="ds-side__time"><Icon name="clock" />{TimeFormat($serverDateTime, "H:mm")} · {TimeFormat($serverDateTime, "DD.MM.YYYY")}</div>
            <div class="ds-side__hint"><span class="ds-kbd">ESC</span>назад / закрыть</div>
        </div>
    </aside>

    <main class="ds-main">
        <header class="ds-header">
            <div class="ds-header__title">
                <h1>{page.title}</h1>
                <p>{page.sub}</p>
            </div>
            <div class="ds-header__right">
                <button class="ds-balance" on:click={openTopup} title="Баланс UZC">
                    <Coin />
                    <span class="ds-balance__num">{format("money", $accountRedbucks) || 0}</span>
                    <span class="ds-balance__cur">UZC</span>
                </button>
                <button class="ds-btn primary" on:click={openTopup}>
                    <Icon name="plus" />Пополнить
                    {#if $serverDonatMultiplier > 1}<span class="ds-btn__chip">×{$serverDonatMultiplier}</span>{/if}
                </button>
                <button class="ds-iconbtn" on:click={close} title="Закрыть (ESC)"><Icon name="close" /></button>
            </div>
        </header>

        <section class="ds-content" bind:this={content}>
            {#if isLoad}
                {#key section}
                    <div class="ds-page" in:fade={{ duration: 160 }}>
                        <svelte:component this={page.view} />
                    </div>
                {/key}
            {:else}
                <div class="ds-loading"><span class="ds-spinner"></span>Загружаем магазин…</div>
            {/if}
        </section>
    </main>
</div>

{#if modal && modal.type === "buy"}
    <BuyModal data={modal.data} close={closeModal} {openTopup} />
{:else if modal && modal.type === "topup"}
    <TopupModal close={closeModal} />
{/if}

<Toasts />
</div>
