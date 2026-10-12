<script>
    import { getContext, onMount, onDestroy } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { accountRedbucks, accountSubscribe } from 'store/account';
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
            onConfirm: () => executeClient("client.donate.buy.premium", item.id),
        });
    };

    const onReward = () => executeClient("client.donate.reward");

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
