<script>
    import { getContext } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { selectCase } from '../state.js';
    import Img from '../../ui/Img.svelte';
    import Icon from '../../ui/Icon.svelte';
    import Price from '../../ui/Price.svelte';
    import Empty from '../../ui/Empty.svelte';
    import { toast } from '../../ui/toast.js';
    import { uniquePrice, hasUniqueDiscount } from '../../ui/pricing.js';

    const ds = getContext("donate");

    let isLoad = false;
    let failed = false;
    let caseData = {};
    executeClientAsync("donate.roulette.getCase", $selectCase).then((result) => {
        if (result && typeof result === "string") {
            caseData = JSON.parse(result) || {};
            if (!caseData.items) caseData.items = [];
            isLoad = true;
        } else failed = true;
    });

    // Сервер продаёт кейсы по 1 или по 10 (×10 со скидкой 10%), сразу после покупки открывается рулетка
    const COUNTS = [1, 10];
    const X10_DISCOUNT = 0.1;
    const basePrice = (price, count) => count === 10 ? Math.round(price * count * (1 - X10_DISCOUNT)) : price * count;

    const openRoulette = (count) => {
        // даём серверу обработать покупку, затем открываем окно рулетки с автопрокрутом
        setTimeout(() => window.router.setPopUp("PopupRoulette", { caseId: caseData.index, open: count }), 400);
    };

    let antiFlud = 0;
    let currentCount = 1;

    $: total = uniquePrice(basePrice(caseData.price, currentCount), "cases", caseData.index, $accountUnique);
    $: discount = hasUniqueDiscount($accountUnique, "cases", caseData.index);

    const onOpen = () => {
        if (antiFlud > new Date().getTime()) return;
        if ($accountRedbucks < total) return toast.error("Недостаточно RB на балансе");
        const count = currentCount;
        ds.openBuy({
            title: count > 1 ? `${caseData.name} × ${count}` : caseData.name,
            img: document.cloud + `img/roulette/${caseData.image}.png`,
            icon: "gift",
            desc: caseData.desc,
            price: total,
            oldPrice: (discount || count === 10) ? caseData.price * count : null,
            confirmText: "Купить и открыть",
            onConfirm: () => {
                if (antiFlud > new Date().getTime()) return false;
                antiFlud = new Date().getTime() + 2500;
                executeClient("client.roullete.buy", caseData.index, count);
                openRoulette(count);
            },
        });
    };

    const onCurrentCount = (count) => {
        if (antiFlud > new Date().getTime()) return;
        currentCount = count;
    };
</script>

<button class="ds-backlink" on:click={() => ds.go("cases")}><Icon name="back" />Все кейсы</button>

{#if failed}
    <Empty icon="gift" title="Не удалось загрузить кейс" text="Попробуйте открыть его снова" />
{:else if !isLoad}
    <div class="ds-case ds-skel"><div class="ds-skel__media"></div></div>
{:else}
    <div class="ds-case">
        <div class="ds-case__main" style="--tone:255, 45, 85">
            <div class="ds-case__media">
                <div class="ds-card__glow big"></div>
                <Img src={document.cloud + `img/roulette/${caseData.image}.png`} alt={caseData.name} icon="gift" />
                {#if caseData.price <= 0}<div class="ds-badges"><span class="ds-badge ok">Бесплатно</span></div>
                {:else if discount}<div class="ds-badges"><span class="ds-badge sale">−30%</span></div>{/if}
            </div>
            <div class="ds-case__title">{caseData.name}</div>
            {#if caseData.desc}<div class="ds-case__desc">{caseData.desc}</div>{/if}

            {#if caseData.price > 0}
                <div class="ds-buy__label">Количество</div>
                <div class="ds-counts">
                    {#each COUNTS as c}
                        <button class="ds-count" class:active={currentCount === c} on:click={() => onCurrentCount(c)}>{c === 10 ? "×10 · −10%" : "×1"}</button>
                    {/each}
                </div>
                <div class="ds-case__foot">
                    <Price price={total} oldPrice={(discount || currentCount === 10) ? caseData.price * currentCount : null} size="lg" />
                    <button class="ds-btn primary lg" on:click={onOpen}>Купить и открыть</button>
                </div>
            {:else}
                <div class="ds-note"><Icon name="clock" />Этот кейс выдаётся бесплатно за каждые 4 часа игры без АФК.</div>
                <div class="ds-case__foot">
                    <span></span>
                    <button class="ds-btn primary lg" on:click={() => openRoulette(1)}>Открыть</button>
                </div>
            {/if}
        </div>

        <div class="ds-case__items">
            <div class="ds-section-title flat">Что может выпасть <span class="ds-muted">· {caseData.items.length}</span></div>
            {#if caseData.items.length}
                <div class="ds-loot">
                    {#each caseData.items as value}
                        <div class="ds-loot__item {value.color}" title={value.title}>
                            <div class="ds-loot__img"><Img src={document.cloud + `img/roulette/${value.image}.png`} alt={value.title} icon="gift" /></div>
                            <div class="ds-loot__name">{value.title}</div>
                        </div>
                    {/each}
                </div>
            {:else}
                <Empty icon="gift" title="Содержимое кейса уточняется" />
            {/if}
        </div>
    </div>
{/if}
