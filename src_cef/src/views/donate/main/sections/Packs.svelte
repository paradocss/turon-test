<script>
    import { getContext } from 'svelte';
    import { executeClientAsync } from 'api/rage';
    import { accountUnique } from 'store/account';
    import ProductCard from '../../ui/ProductCard.svelte';
    import Skeleton from '../../ui/Skeleton.svelte';
    import Empty from '../../ui/Empty.svelte';
    import { uniquePrice, hasUniqueDiscount, tone } from '../../ui/pricing.js';

    const ds = getContext("donate");

    let isLoad = false;
    let shopList = [];
    executeClientAsync("donate.getPack").then((result) => {
        if (result && typeof result === "string") {
            shopList = JSON.parse(result);
            isLoad = true;
        }
    });
</script>

{#if !isLoad}
    <Skeleton count={6} />
{:else if !shopList.length}
    <Empty icon="box" title="Наборы пока недоступны" text="Загляните чуть позже" />
{:else}
    <div class="ds-grid">
        {#each shopList as item, index}
            <ProductCard
                img={document.cloud + `donate/personal/${item.id + 1}.png`}
                icon="box"
                title={item.name}
                desc={item.desc}
                perks={item.list}
                maxPerks={5}
                price={uniquePrice(item.price, "packages", item.id, $accountUnique)}
                oldPrice={hasUniqueDiscount($accountUnique, "packages", item.id) ? item.price : null}
                badges={hasUniqueDiscount($accountUnique, "packages", item.id) ? [{ text: "−30%", kind: "sale" }] : []}
                tone={tone(index)}
                on:open={() => ds.buyPack(item)}
                on:buy={() => ds.buyPack(item)} />
        {/each}
    </div>
{/if}
