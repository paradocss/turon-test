<script>
    // Магазин · Пополнить (макет ShopTopup.dc.html, состояние «пополнение пока недоступно»): платёжный шлюз не подключён,
    // показываем баланс и способы получить UZC в игре. Цифры — из settings/donatePrices.json.
    import { getContext } from 'svelte';
    import { accountRedbucks } from 'store/account';
    import { serverDonatMultiplier, serverDonatePrices } from 'store/server';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';

    const ds = getContext("donate");
    $: P = $serverDonatePrices || {};
    $: online = (P.OnlineRewards || []).reduce((s, v) => s + (Number(v) || 0), 0);
    $: ways = [
        { icon: "calendar", title: "Подписка", gain: `${DONATE} каждые 24 часа`, text: "Деньги, донат-валюта и Особенный кейс — забирайте награду раз в сутки.", go: "К подписке", to: "premium" },
        { icon: "crown", title: "VIP Platinum и Diamond", gain: `+${P.PlatinumPaydayAmount || 1} ${DONATE} за PayDay`, text: `Platinum — каждый ${P.PlatinumPaydayEvery || 4}-й PayDay, Diamond — каждый ${P.DiamondPaydayEvery || 2}-й.`, go: "К VIP", to: "premium" },
        { icon: "clock-3", title: "Онлайн-награды", gain: online ? `до ${fmt(online)} ${DONATE} в день` : `${DONATE} за время в игре`, text: `Начисляются сами за 2, 4 и 8 часов в игре за день${P.MonthlyOnlineReward ? `; за 300 ч в месяц — ещё ${fmt(P.MonthlyOnlineReward)} ${DONATE}` : ""}.`, go: "Играть", to: null },
        { icon: "package", title: "Кейсы и мини-игры", gain: "выигрыши в UZC", text: "В кейсах встречаются призы в донат-валюте, в Сапёре можно умножить ставку.", go: "К кейсам", to: "cases" },
    ];
</script>

<div class="mm-scr mm-scr--ShopTopup">
<div class="win-body" style="flex-direction: column; gap: calc(1.25 * var(--srv-rem));">
    <section class="hero">
        <span class="hero__ic"><i class="ic ic-clock-3" aria-hidden="true"></i></span>
        <div style="flex: 1; min-width: 0; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
            <div class="tile__k" style="color: var(--donate);"><i class="ic ic-gem" aria-hidden="true"></i><span>Пополнение {DONATE} · 1 {DONATE} = 1 000 сум</span></div>
            <div style="font-family: var(--font-display); font-size: calc(2.25 * var(--srv-rem)); font-weight: 800; line-height: 1.1; text-transform: uppercase;">Пополнение пока недоступно</div>
            <p class="t-secondary" style="margin: 0; font-size: calc(1 * var(--srv-rem));">Пополнение через администрацию / сайт проекта — скоро. Как только оплата заработает, кнопка «Пополнить» откроет здесь выбор суммы.</p>
            {#if $serverDonatMultiplier > 1}<span class="bonus" style="align-self: flex-start; margin-top: calc(0.25 * var(--srv-rem));"><i class="ic ic-sm ic-percent" aria-hidden="true"></i><span>Сейчас бонус ×{$serverDonatMultiplier} к пополнению</span></span>{/if}
        </div>
        <div style="width: calc(18 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.625 * var(--srv-rem));">
            <div class="tile" style="padding: calc(0.875 * var(--srv-rem)) calc(1 * var(--srv-rem)); background: var(--overlay);"><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">На счёте</div><div class="ui-price ui-price--donate" style="font-size: calc(1.5 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt($accountRedbucks || 0)} {DONATE}</div></div>
        </div>
    </section>

    <section style="flex: 1; min-height: 0; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
        <div style="display: flex; align-items: baseline; justify-content: space-between;"><h2 class="mm-h2">Как получить {DONATE} уже сейчас</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">без пополнения</span></div>
        <div style="flex: 1; min-height: 0; display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: calc(0.875 * var(--srv-rem));">
            {#each ways as w}
                <button class="way" type="button" disabled={!w.to} on:click={() => w.to && ds.go(w.to)} style="text-align: left; font: inherit;">
                    <span class="way__ic"><i class="ic ic-{w.icon}" aria-hidden="true"></i></span>
                    <div style="font-weight: 700; font-size: calc(1 * var(--srv-rem));">{w.title}</div>
                    <div class="way__gain">{w.gain}</div>
                    <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{w.text}</div>
                    {#if w.to}<span class="way__go"><span>{w.go}</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></span>{/if}
                </button>
            {/each}
        </div>
    </section>
</div>
</div>
