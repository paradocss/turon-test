<script>
    import { getContext, onMount, onDestroy } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { accountRedbucks, accountSubscribe, accountSubscribeEnd, accountVip, accountVipDate } from 'store/account';
    import Icon from '../../ui/Icon.svelte';
    import { GetTime } from 'api/moment';
    import moment from 'moment';
    import ProductCard from '../../ui/ProductCard.svelte';
    import Skeleton from '../../ui/Skeleton.svelte';
    import Empty from '../../ui/Empty.svelte';
    import { toast } from '../../ui/toast.js';

    const ds = getContext("donate");

    // "false" (строкой) — подписки нет
    const Bool = (text) => String(text).toLowerCase() === "false";

    // Картинка подписки на CDN — логотип старого проекта, поэтому показываем нейтральную заглушку
    const imgOf = (item) => item.img === "subscripte" ? "" : document.cloud + `donate/premium/${item.img}.svg`;

    const TONE = {
        subscripte: "255, 45, 85",
        silver: "190, 200, 214",
        gold: "255, 196, 64",
        platinum: "110, 205, 255",
        bronze: "175, 110, 255",
    };

    // Скидка из прежнего popup премиума (сохранена 1:1)
    const getPrice = (price, index, unique) => (!unique && index === 0) ? Math.round(price * 0.7) : price;

    // Предложения VIP с сервера: тип (buy / extend / upgrade / lower / max), цены 30 и 90 дней, зачёт
    let vipData = null;
    let days = 30;
    const onVipOffers = (json) => {
        try { vipData = typeof json === "string" ? JSON.parse(json) : json; } catch (e) {}
    };
    window.events.addEvent("cef.donate.vipOffers", onVipOffers);
    onDestroy(() => window.events.removeEvent("cef.donate.vipOffers", onVipOffers));

    const offerOf = (level) => vipData && vipData.offers ? vipData.offers.find(o => o.level === level) : null;
    const CTA = { buy: "Купить", extend: "Продлить", upgrade: "Повысить" };
    const cardProps = (item, d, data) => {
        const o = offerOf(item.id);
        if (!o) return { price: item.price, oldPrice: null, cta: "Купить", ctaDisabled: false, badges: [] };
        const price = d === 90 ? o.price90 : o.price30;
        const full = d === 90 ? o.full90 : o.full30;
        if (o.type === "lower") return { price: full, oldPrice: null, cta: "Ниже вашего статуса", ctaDisabled: true, badges: [] };
        if (o.type === "max") return { price: full, oldPrice: null, cta: "У вас Media VIP", ctaDisabled: true, badges: [] };
        const badges = [];
        if (o.type === "extend") badges.push({ text: "Ваш статус", kind: "ok" });
        if (o.type === "upgrade") badges.push({ text: `Зачёт ${o.credit}`, kind: "sale" });
        if (d === 90 && data) badges.push({ text: `90 дней −${Math.round(data.discount90 * 100)}%`, kind: "hot" });
        return { price, oldPrice: price < full ? full : null, cta: CTA[o.type] || "Купить", ctaDisabled: false, badges };
    };

    const buyVip = (item) => {
        const o = offerOf(item.id);
        if (!o) return showPopup(item);
        if (o.type === "lower" || o.type === "max") return;
        const price = days === 90 ? o.price90 : o.price30;
        const full = days === 90 ? o.full90 : o.full30;
        if ($accountRedbucks < price) return toast.error("Недостаточно UZC на балансе");
        const what = o.type === "extend" ? `Продление VIP ${item.name} на ${days} дней`
            : o.type === "upgrade" ? `Повышение до VIP ${item.name} на ${days} дней`
            : `VIP ${item.name} на ${days} дней`;
        const perks = [...item.list];
        if (o.type === "upgrade") perks.unshift(`Цена ${full} − зачёт ${o.credit} за оставшиеся дни текущего VIP. Срок станет ${days} дней.`);
        if (o.type === "extend") perks.unshift(`${days} дней добавятся к текущему сроку.`);
        ds.openBuy({
            title: what,
            img: imgOf(item),
            icon: "crown",
            tone: TONE[item.img],
            perks,
            price,
            oldPrice: price < full ? full : null,
            confirmText: CTA[o.type] || "Купить",
            onConfirm: () => {
                executeClient("client.donate.buy.vip", item.id, days);
                refreshStatus();
            },
        });
    };

    const showPopup = (item) => {
        if (item.id === 0) {
            if (Bool($accountSubscribe) && $accountRedbucks < item.price)
                return toast.error("Недостаточно UZC на балансе");
        } else if ($accountRedbucks < item.price)
            return toast.error("Недостаточно UZC на балансе");

        const price = getPrice(item.price, item.id, $accountSubscribe);
        ds.openBuy({
            title: item.id === 0 ? item.name : `VIP ${item.name}`,
            img: imgOf(item),
            icon: "crown",
            tone: TONE[item.img],
            perks: item.list,
            price,
            oldPrice: price < item.price ? item.price : null,
            onConfirm: () => {
                executeClient("client.donate.buy.premium", item.id);
                refreshStatus();
            },
        });
    };

    const onReward = () => {
        executeClient("client.donate.reward");
        setTimeout(() => executeClient("client.donate.status"), 600);
    };

    // «Ваш статус»: актуальные VIP и подписка с сервера (после покупки - обновляем)
    executeClient("client.donate.status");
    const refreshStatus = () => setTimeout(() => executeClient("client.donate.status"), 600);

    const daysLeft = (date) => {
        if (!date) return 0;
        const ms = GetTime(date).diff(GetTime());
        return ms > 0 ? Math.ceil(ms / 86400000) : 0;
    };
    const fmtDate = (date) => GetTime(date).format("DD.MM.YYYY HH:mm");
    const dayWord = (n) => {
        const a = n % 10, b = n % 100;
        if (a === 1 && b !== 11) return "день";
        if (a >= 2 && a <= 4 && (b < 12 || b > 14)) return "дня";
        return "дней";
    };

    $: isMedia = Number($accountVip) === 5;
    $: vipLeft = isMedia ? 999 : ($accountVip > 0 ? daysLeft($accountVipDate) : 0);
    $: vipActive = $accountVip > 0 && vipLeft > 0;
    $: vipItem = vipLists.find(v => v.id === (isMedia ? 4 : Number($accountVip)));
    $: subActive = !Bool($accountSubscribe);
    $: subLeft = subActive && $accountSubscribeEnd ? daysLeft($accountSubscribeEnd) : 0;

    let unixTime = 0;
    let unixInterval = null;
    const unsub = accountSubscribe.subscribe(value => {
        if (Bool(value)) return;
        unixTime = (value !== false ? GetTime(value).diff(GetTime()) : 0);
        if (unixTime > (86500 - (1000 * 60))) unixTime -= (1000 * 60);
    });
    onMount(() => {
        unixInterval = setInterval(() => {
            if (unixTime > 0) {
                unixTime = GetTime($accountSubscribe).diff(GetTime());
                if (unixTime > (86500 - (1000 * 60))) unixTime -= (1000 * 60);
            }
        }, 1000);
    });
    onDestroy(() => {
        clearInterval(unixInterval);
        unsub();
    });

    let isLoad = false;
    let vipLists = [];
    executeClientAsync("donate.vipLists").then((result) => {
        if (result && typeof result === "string") {
            vipLists = JSON.parse(result);
            isLoad = true;
        }
    });

    $: sub = vipLists.find(v => v.id === 0);
    $: vips = vipLists.filter(v => v.id !== 0);
</script>

{#if !isLoad}
    <Skeleton count={5} />
{:else if !vipLists.length}
    <Empty icon="crown" title="Статусы пока недоступны" />
{:else}
    <div class="ds-section-title">Ваш статус</div>
    <div class="ds-status">
        <div class="ds-status__card" class:active={vipActive} style={vipActive && vipItem ? `--tone:${TONE[vipItem.img]}` : ""}>
            <div class="ds-status__icon"><Icon name="crown" /></div>
            <div class="ds-status__body">
                <div class="ds-status__label">VIP-статус</div>
                {#if vipActive}
                    <div class="ds-status__title">VIP {vipItem ? vipItem.name : $accountVip}</div>
                    {#if isMedia}
                        <div class="ds-status__sub">ещё <b>999</b> дней</div>
                    {:else}
                        <div class="ds-status__sub">до <b>{fmtDate($accountVipDate)}</b> · ещё {vipLeft} {dayWord(vipLeft)}</div>
                    {/if}
                {:else}
                    <div class="ds-status__title">Нет VIP</div>
                    <div class="ds-status__sub">Выберите статус ниже</div>
                {/if}
            </div>
        </div>
        <div class="ds-status__card" class:active={subActive}>
            <div class="ds-status__icon"><Icon name="clock" /></div>
            <div class="ds-status__body">
                <div class="ds-status__label">Подписка</div>
                {#if subActive}
                    <div class="ds-status__title">Активна</div>
                    <div class="ds-status__sub">
                        {#if $accountSubscribeEnd}до <b>{fmtDate($accountSubscribeEnd)}</b> · ещё {subLeft} {dayWord(subLeft)} · {/if}
                        {#if unixTime > 0}награда через <b>{moment.utc(unixTime).format("HH:mm")}</b>{:else}<span class="ok">награда готова</span>{/if}
                    </div>
                {:else}
                    <div class="ds-status__title">Не активна</div>
                    <div class="ds-status__sub">Ежедневно деньги, UZC и кейс — оформите ниже</div>
                {/if}
            </div>
        </div>
    </div>

    {#if sub}
        <div class="ds-section-title">Подписка</div>
        <div class="ds-grid one">
            {#if Bool($accountSubscribe)}
                <ProductCard img={imgOf(sub)} icon="crown" title={sub.name}
                    perks={sub.list} maxPerks={6} price={sub.price} priceLabel="30 дней" tone={TONE[sub.img]}
                    badges={[{ text: "Ежедневные награды", kind: "hot" }]}
                    on:open={() => showPopup(sub)} on:buy={() => showPopup(sub)} />
            {:else if unixTime > 0}
                <ProductCard img={imgOf(sub)} icon="crown" title={sub.name}
                    perks={sub.list} maxPerks={6} tone={TONE[sub.img]} active={true}
                    badges={[{ text: "Активна", kind: "ok" }]}
                    cta={`Награда через ${moment.utc(unixTime).format("HH:mm")}`} ctaKind="ghost" ctaDisabled={true}
                    on:buy={onReward}>
                    <span slot="price" class="ds-muted">Следующая награда скоро</span>
                </ProductCard>
            {:else}
                <ProductCard img={imgOf(sub)} icon="crown" title={sub.name}
                    perks={sub.list} maxPerks={6} tone={TONE[sub.img]} active={true}
                    badges={[{ text: "Награда готова", kind: "ok" }]}
                    cta="Забрать награду" on:buy={onReward} on:open={onReward}>
                    <span slot="price" class="ds-muted">Подписка активна</span>
                </ProductCard>
            {/if}
        </div>
    {/if}

    <div class="ds-section-title">VIP-статусы
        <span class="ds-counts" style="display:inline-flex; margin-left: 12px; vertical-align: middle;">
            <button class="ds-count" class:active={days === 30} on:click={() => days = 30}>30 дней</button>
            <button class="ds-count" class:active={days === 90} on:click={() => days = 90}>90 дней{vipData ? ` · −${Math.round(vipData.discount90 * 100)}%` : ""}</button>
        </span>
    </div>
    <div class="ds-grid">
        {#each vips as item (item.id)}
            {@const cp = cardProps(item, days, vipData)}
            <ProductCard img={imgOf(item)} icon="crown" title={`VIP ${item.name}`}
                perks={item.list} maxPerks={7} price={cp.price} oldPrice={cp.oldPrice} tone={TONE[item.img]}
                priceLabel={`${days} дней`} badges={cp.badges} cta={cp.cta} ctaDisabled={cp.ctaDisabled}
                on:open={() => buyVip(item)} on:buy={() => buyVip(item)} />
        {/each}
    </div>
{/if}
