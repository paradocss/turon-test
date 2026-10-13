<script>
    // Магазин · Наборы (макет ShopPacks.dc.html). Состав — строки list из donatePack.json (rpc donate.getPack);
    // покупка — ds.buyPack (client.donate.buy.set), скидка «Предложения дня» — uniquePrice.
    import { getContext } from 'svelte';
    import { executeClientAsync } from 'api/rage';
    import { accountRedbucks, accountUnique } from 'store/account';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { uniquePrice, hasUniqueDiscount } from '../../../donate/ui/pricing.js';

    const ds = getContext("donate");

    let packs = null;
    let failed = false;
    const load = () => {
        failed = false;
        packs = null;
        executeClientAsync("donate.getPack").then((r) => { packs = r && typeof r === "string" ? JSON.parse(r) : []; }).catch(() => failed = true);
    };
    load();

    const TONES = ["pk-a", "pk-a", "pk-b", "pk-b", "pk-c", "pk-c", "pk-d"];
    const ICONS = ["zap", "star", "trending-up", "zap", "banknote", "crown", "crown"];
    const rowOf = (text) => {
        const t = String(text);
        if (/\$/.test(t)) return { cls: "is-money", icon: "banknote" };
        if (/vip|вип/i.test(t)) return { cls: "is-vip", icon: "crown" };
        if (/кейс/i.test(t)) return { cls: "", icon: "package" };
        if (/машин|авто|транспорт/i.test(t)) return { cls: "", icon: "car" };
        if (/лиценз/i.test(t)) return { cls: "", icon: "file-text" };
        if (/номер/i.test(t)) return { cls: "", icon: "smartphone" };
        return { cls: "", icon: "check" };
    };
    $: list = (packs || []).map((p, i) => {
        const price = uniquePrice(p.price, "packages", p.id, $accountUnique);
        const lack = price > ($accountRedbucks || 0);
        return { p, price, lack, sale: hasUniqueDiscount($accountUnique, "packages", p.id), tone: TONES[Math.min(i, TONES.length - 1)], icon: ICONS[i % ICONS.length], top: i === packs.length - 1 };
    });
</script>

<div class="mm-scr mm-scr--ShopPacks">
<div class="win-body" style="flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
    <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
        <div><h2 class="mm-h2" style="font-size: calc(1.375 * var(--srv-rem));">Наборы</h2><div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem)); margin-top: calc(0.125 * var(--srv-rem));">Деньги, VIP, кейс, лицензии и вещи одной покупкой. Предметы кладутся в инвентарь персонажа.</div></div>
        <span class="ui-balance ui-balance--donate"><span class="ui-price ui-price--donate"><i class="ic ic-sm ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt($accountRedbucks || 0)} {DONATE}</span></span>
    </div>

    {#if failed}
        <div class="ui-empty" style="margin: calc(5 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-triangle-alert" aria-hidden="true"></i></div><p class="ui-empty__title">Не удалось загрузить наборы</p><p class="ui-empty__text">Сервер не ответил. {DONATE} не списывались — попробуйте ещё раз.</p><button class="ui-btn ui-btn--primary" type="button" on:click={load} style="margin-top: calc(1 * var(--srv-rem));"><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Повторить</span></button></div>
    {:else if !packs}
        <div class="grid">{#each Array(8) as _}<div class="sk"><span class="skel" style="width: 55%;"></span><span class="skel" style="width: 35%;"></span><span class="skel" style="width: 80%;"></span><span class="skel" style="width: 70%;"></span><span class="skel" style="margin-top: auto;"></span></div>{/each}</div>
    {:else if !packs.length}
        <div class="ui-empty" style="margin: calc(5 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-gift" aria-hidden="true"></i></div><p class="ui-empty__title">Наборы пока недоступны</p><p class="ui-empty__text">Загляните чуть позже.</p></div>
    {:else}
        <div class="grid">
            {#each list as x}
                <article class="pk {x.tone}" class:is-top={x.top} class:is-lack={x.lack}>
                    <div style="display: flex; align-items: flex-start; justify-content: space-between; gap: calc(0.5 * var(--srv-rem));"><span class="pk__name">{x.p.name}</span><i class="ic ic-{x.icon}" aria-hidden="true" style="color: var(--pk);"></i></div>
                    {#each (x.p.list || []) as row}
                        <div class="pk__row {rowOf(row).cls}"><i class="ic ic-{rowOf(row).icon}" aria-hidden="true"></i><span><b>{row}</b></span></div>
                    {/each}
                    <div class="pk__foot">
                        <span style="display: flex; align-items: baseline; gap: calc(0.5 * var(--srv-rem));">
                            <span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(x.price)}</span>
                            {#if x.sale}<s class="t-muted" style="font-weight: 600;">{fmt(x.p.price)}</s>{/if}
                        </span>
                        <button class="ui-btn ui-btn--{x.lack ? 'secondary' : 'donate'} ui-btn--s" type="button" on:click={() => ds.buyPack(x.p)}>{x.lack ? "Не хватает " + fmt(x.price - ($accountRedbucks || 0)) : "Купить"}</button>
                    </div>
                </article>
            {/each}
            <div class="info">
                <div class="tile__k" style="color: var(--text-primary);"><i class="ic ic-info" aria-hidden="true"></i>Как выдаётся набор</div>
                <div class="info__row"><i class="ic ic-package" aria-hidden="true"></i><span>Предметы, лицензии и номера кладутся в инвентарь персонажа. Если места нет — покупка не пройдёт, {DONATE} не спишутся.</span></div>
                <div class="info__row"><i class="ic ic-crown" aria-hidden="true"></i><span>VIP из набора включается сразу после покупки.</span></div>
                <div class="info__row"><i class="ic ic-banknote" aria-hidden="true"></i><span>Покупка одна на всё: деньги, кейс, VIP и предметы выдаются вместе.</span></div>
            </div>
        </div>
    {/if}
</div>
</div>
