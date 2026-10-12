<script>
    import { getContext } from 'svelte';
    import { executeClientAsync } from 'api/rage';
    import { accountUnique } from 'store/account';
    import ProductCard from '../../ui/ProductCard.svelte';
    import Img from '../../ui/Img.svelte';
    import Skeleton from '../../ui/Skeleton.svelte';
    import Empty from '../../ui/Empty.svelte';
    import { uniquePrice, hasUniqueDiscount, tone } from '../../ui/pricing.js';
    import { caseCategory } from '../state.js';

    const ds = getContext("donate");

    let selectIndex = $caseCategory || 0;
    let caseData = [];
    let shopList = [];
    let casesData = [];
    let isLoad = false;

    const onSelectCases = (index) => {
        selectIndex = index;
        caseCategory.set(index);
        const list = [];
        ((shopList[selectIndex] && shopList[selectIndex].cases) || []).forEach((idx) => {
            const cs = casesData.find(c => c.index === idx);
            if (cs) list.push(cs);
        });
        caseData = list;
    };

    executeClientAsync("donate.roulette.getList").then((result) => {
        if (result && typeof result === "string") {
            result = JSON.parse(result);
            shopList = result.shopList || [];
            casesData = result.caseData || [];
            onSelectCases(selectIndex < shopList.length ? selectIndex : 0);
            isLoad = true;
        }
    });
</script>

{#if isLoad && shopList.length > 1}
    <div class="ds-chips">
        {#each shopList as item, index}
            <button class="ds-chip" class:active={selectIndex === index} on:click={() => onSelectCases(index)}>
                <span class="ds-chip__img"><Img src={document.cloud + `img/roulette/${item.image}.png`} icon="gift" /></span>
                {item.title}
            </button>
        {/each}
    </div>
{/if}

{#if !isLoad}
    <Skeleton count={8} />
{:else if !caseData.length}
    <Empty icon="gift" title="В этой категории пока нет кейсов" />
{:else}
    <div class="ds-grid">
        {#each caseData as item, i (item.index)}
            <ProductCard
                img={document.cloud + `img/roulette/${item.image}.png`}
                icon="gift"
                title={item.name}
                desc={item.desc}
                price={item.price > 0 ? uniquePrice(item.price, "cases", item.index, $accountUnique) : null}
                oldPrice={hasUniqueDiscount($accountUnique, "cases", item.index) ? item.price : null}
                badges={item.price <= 0 ? [{ text: "Бесплатно", kind: "ok" }] : hasUniqueDiscount($accountUnique, "cases", item.index) ? [{ text: "−30%", kind: "sale" }] : []}
                cta={item.price > 0 ? "Купить" : "Подробнее"}
                ctaKind={item.price > 0 ? "primary" : "secondary"}
                tone={tone(i + selectIndex)}
                on:open={() => ds.openCase(item.index)}
                on:buy={() => ds.openCase(item.index)}>
                <span slot="price" class="ds-muted">За время в игре</span>
            </ProductCard>
        {/each}
    </div>
{/if}
