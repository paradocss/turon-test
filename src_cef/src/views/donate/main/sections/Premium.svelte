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

    const showPopup = (item) => {
        if (item.id === 0) {
            if (Bool($accountSubscribe) && $accountRedbucks < item.price)
                return toast.error("Недостаточно RB на балансе");
        } else if ($accountRedbucks < item.price)
            return toast.error("Недостаточно RB на балансе");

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

    $: vipLeft = $accountVip > 0 ? daysLeft($accountVipDate) : 0;
    $: vipActive = $accountVip > 0 && vipLeft > 0;
    $: vipItem = vipLists.find(v => v.id === Number($accountVip));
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
                    <div class="ds-status__sub">до <b>{fmtDate($accountVipDate)}</b> · ещё {vipLeft} {dayWord(vipLeft)}</div>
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
                    <div class="ds-status__sub">Ежедневно деньги, RB и кейс — оформите ниже</div>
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

    <div class="ds-section-title">VIP-статусы</div>
    <div class="ds-grid">
        {#each vips as item}
            <ProductCard img={imgOf(item)} icon="crown" title={`VIP ${item.name}`}
                perks={item.list} maxPerks={7} price={item.price} tone={TONE[item.img]}
                on:open={() => showPopup(item)} on:buy={() => showPopup(item)} />
        {/each}
    </div>
{/if}
