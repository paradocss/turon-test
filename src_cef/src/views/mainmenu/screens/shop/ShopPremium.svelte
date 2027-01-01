<script>
    // Магазин · VIP и подписка (макет ShopPremium.dc.html). Данные — как у донат-магазина:
    // статусы rpc donate.vipLists, предложения VIP cef.donate.vipOffers (client.donate.status → сервер Chars/VipShop.cs:
    // type buy / extend / upgrade / lower / max, price30/90, full30/90, credit, discount90), аккаунт — store/account.
    // Покупка VIP — client.donate.buy.vip(level, days); подписка — client.donate.buy.premium(0); награда — client.donate.reward.
    import { getContext, onMount, onDestroy } from 'svelte';
    import moment from 'moment';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { GetTime } from 'api/moment';
    import { accountRedbucks, accountSubscribe, accountSubscribeEnd, accountVip, accountVipDate } from 'store/account';
    import { fmt, plural } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import CaseArt from '@/ui/ds/CaseArt.svelte';

    const ds = getContext("donate");
    const don = (n) => `${fmt(n)} ${DONATE}`;
    const dn = (n) => `${n} ${plural(n, "день", "дня", "дней")}`;

    let list = null;
    let failed = false;
    const load = () => {
        failed = false;
        executeClientAsync("donate.vipLists").then((r) => { list = r && typeof r === "string" ? JSON.parse(r) : []; }).catch(() => failed = true);
        executeClient("client.donate.status");
    };
    load();

    let offers = null;
    const onOffers = (json) => { try { offers = typeof json === "string" ? JSON.parse(json) : json; } catch (e) {} };
    window.events.addEvent("cef.donate.vipOffers", onOffers);
    onDestroy(() => window.events.removeEvent("cef.donate.vipOffers", onOffers));
    const refresh = () => setTimeout(() => executeClient("client.donate.status"), 600);
    // Ответ не пришёл — повторный запрос
    const retry = setTimeout(() => { if (!offers) executeClient("client.donate.status"); }, 2500);
    onDestroy(() => clearTimeout(retry));

    $: sub = (list || []).find((v) => v.id === 0);
    $: vips = (list || []).filter((v) => v.id !== 0);
    const cls = (v) => v ? "t-" + String(v.name).toLowerCase() : "t-none";

    // ---- Статус ----
    const isFalse = (t) => String(t).toLowerCase() === "false";
    const daysLeft = (d) => { if (!d) return 0; const ms = GetTime(d).diff(GetTime()); return ms > 0 ? Math.ceil(ms / 86400000) : 0; };
    const fmtDate = (d) => GetTime(d).format("DD.MM.YYYY HH:mm");
    $: isMedia = Number($accountVip) === 5;
    $: vipLeft = isMedia ? 999 : ($accountVip > 0 ? daysLeft($accountVipDate) : 0);
    $: vipActive = $accountVip > 0 && vipLeft > 0;
    $: myVip = vips.find((v) => v.id === (isMedia ? 4 : Number($accountVip)));
    $: subActive = !isFalse($accountSubscribe);
    $: subLeft = subActive && $accountSubscribeEnd ? daysLeft($accountSubscribeEnd) : 0;

    // Таймер награды подписки: accountSubscribe — время следующей награды
    let now = Date.now();
    const tick = setInterval(() => now = Date.now(), 1000);
    onDestroy(() => clearInterval(tick));
    $: rewardIn = (now, subActive ? Math.max(0, GetTime($accountSubscribe).diff(GetTime())) : 0);
    $: subState = !subActive ? "none" : (rewardIn > 0 ? "wait" : "ready");

    // ---- Карточки VIP ----
    let term = 30;
    const offerOf = (id) => offers && offers.offers ? offers.offers.find((o) => o.level === id) : null;
    const CTA = { buy: "Купить", extend: "Продлить", upgrade: "Повысить" };
    // offers указан явно: offerOf читает его внутри функции, и без этого Svelte не пересчитывает карточки, когда
    // приходит ответ сервера (кнопки оставались «Загрузка…»)
    $: cards = (offers, vips.map((v) => {
        const o = offerOf(v.id);
        const full = o ? (term === 90 ? o.full90 : o.full30) : v.price;
        const pay = o ? (term === 90 ? o.price90 : o.price30) : v.price;
        // Пока сервер не прислал предложения (vipOffers) — тип неизвестен: не показываем «Купить» вслепую
        const kind = o ? o.type : "loading";
        const blocked = kind === "lower" || kind === "max" || kind === "loading";
        return {
            v, o, kind, pay, full, blocked, isCurrent: myVip && myVip.id === v.id && vipActive,
            cta: kind === "loading" ? "Загрузка…" : kind === "lower" ? "Ниже вашего статуса" : kind === "max" ? (isMedia ? "У вас Media VIP" : "Максимальный срок") : `${CTA[kind] || "Купить"} · ${don(pay)}`,
            note: kind === "upgrade" ? `Зачёт ${don(o.credit)} за оставшиеся дни, срок станет ${dn(term)}` : kind === "extend" ? `${dn(term)} добавятся к текущему сроку` : "",
            noteIcon: kind === "upgrade" ? "percent" : "calendar",
        };
    }));
    $: discount90 = offers && offers.discount90 ? Math.round(offers.discount90 * 100) : 0;
    $: bar = vipActive
        ? { icon: "info", text: isMedia ? "У вас Media VIP — статус не меняется." : `У вас VIP ${myVip ? myVip.name : ""} · ещё ${dn(vipLeft)}. Продление добавит дни, более высокий уровень — с зачётом остатка.` }
        : { icon: "crown", text: "VIP включается сразу после оплаты. Чем выше уровень — тем больше бонусов к зарплате и опыту." };

    const askVip = (c) => {
        if (c.blocked) return;
        if (!c.o) {
            ds.openBuy({ title: `VIP ${c.v.name}`, icon: "crown", perks: c.v.list, price: c.v.price,
                onConfirm: () => { executeClient("client.donate.buy.premium", c.v.id); refresh(); } });
            return;
        }
        const title = c.kind === "extend" ? `Продлить VIP ${c.v.name} на ${dn(term)}` : c.kind === "upgrade" ? `Повысить до VIP ${c.v.name}` : `VIP ${c.v.name} на ${dn(term)}`;
        const rows = [{ k: "Срок", v: dn(term) }];
        if (c.kind === "extend") rows.push({ k: "Осталось сейчас", v: dn(vipLeft) });
        if (c.kind === "upgrade") rows.push({ k: `VIP ${c.v.name} на ${dn(term)}`, v: don(c.full) }, { k: "Зачёт за остаток", v: "−" + don(c.o.credit) });
        ds.openBuy({ title, icon: "crown", rows, perks: c.v.list, price: c.pay, oldPrice: c.pay < c.full ? c.full : null,
            confirmText: `${CTA[c.kind] || "Купить"} за ${don(c.pay)}`,
            onConfirm: () => { executeClient("client.donate.buy.vip", c.v.id, term); refresh(); } });
    };
    const askSub = () => {
        if (!sub) return;
        ds.openBuy({ title: "Подписка на 30 дней", icon: "gift", perks: sub.list, price: sub.price,
            desc: "Каждые 24 часа вы забираете набор: отсчёт — от момента, когда забрали прошлый. Первый — сразу после покупки.",
            onConfirm: () => { executeClient("client.donate.buy.premium", 0); refresh(); } });
    };
    const claim = () => { executeClient("client.donate.reward"); refresh(); };
</script>

<div class="mm-scr mm-scr--ShopPremium">
<div class="win-body" style="flex-direction: column; gap: calc(0.75 * var(--srv-rem)); position: relative;">
{#if failed}
    <div class="tile" style="flex: 1; display: flex; align-items: center; justify-content: center;"><div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-triangle-alert" aria-hidden="true"></i></div><p class="ui-empty__title">Не удалось загрузить VIP и подписку</p><p class="ui-empty__text">Сервер не ответил. Статус VIP и награда подписки не потеряются — попробуйте ещё раз.</p><button class="ui-btn ui-btn--secondary" type="button" style="margin-top: calc(1 * var(--srv-rem));" on:click={load}><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Повторить</span></button></div></div>
{:else if !list}
    <section style="display: grid; grid-template-columns: 1fr 1fr; gap: calc(1 * var(--srv-rem));">{#each [1, 2] as _}<div class="st"><span class="skel" style="width: calc(3 * var(--srv-rem)); height: calc(3 * var(--srv-rem));"></span><div style="flex: 1; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));"><span class="skel" style="width: 30%;"></span><span class="skel" style="width: 55%;"></span></div></div>{/each}</section>
    <section style="flex: 1; display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: calc(1 * var(--srv-rem));">{#each [1, 2, 3, 4] as _}<div class="tile"><span class="skel" style="width: 50%;"></span></div>{/each}</section>
{:else}
    <section style="display: grid; grid-template-columns: 1fr 1fr; gap: calc(1 * var(--srv-rem));">
        <div class="st {vipActive ? cls(myVip) : 't-none'}">
            <span class="st__ic"><i class="ic ic-crown" aria-hidden="true"></i></span>
            <div style="flex: 1; min-width: 0;"><div class="tile__k">Ваш статус</div>
                <div class="mid" style="color: var(--t);">{vipActive ? `VIP ${myVip ? myVip.name : $accountVip}` : "Нет VIP"}</div>
                <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{vipActive ? (isMedia ? "Media VIP · ещё 999 дней" : `до ${fmtDate($accountVipDate)} · ещё ${dn(vipLeft)}`) : "Выберите статус ниже"}</div>
            </div>
        </div>
        <div class="st {subActive ? '' : 't-none'}">
            <span class="st__ic"><i class="ic ic-calendar" aria-hidden="true"></i></span>
            <div style="flex: 1; min-width: 0;"><div class="tile__k">Подписка</div>
                <div class="mid">{subActive ? "Активна" : "Не активна"}</div>
                <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{subActive ? ($accountSubscribeEnd ? `до ${fmtDate($accountSubscribeEnd)} · ещё ${dn(subLeft)}` : "награды каждые 24 часа") : "Деньги, UZC и кейс каждые 24 часа"}</div>
            </div>
        </div>
    </section>

    {#if sub}
        <section class="sub">
            <div>
                <div class="tile__k" style="color: var(--accent);"><i class="ic ic-gift" aria-hidden="true"></i>Подписка на 30 дней</div>
                <div style="font-family: var(--font-display); font-size: calc(1.75 * var(--srv-rem)); font-weight: 800; margin-top: calc(0.375 * var(--srv-rem));">Награда каждые 24 часа</div>
                <p class="t-secondary" style="margin: calc(0.375 * var(--srv-rem)) 0 0; font-size: calc(0.875 * var(--srv-rem));">Забирайте набор сами. Следующий станет доступен через 24 часа от момента, когда вы забрали прошлый, а не в полночь. Первый набор выдаётся сразу после покупки.</p>
            </div>
            <div style="display: grid; grid-template-columns: 1fr; gap: calc(0.5 * var(--srv-rem));">
                {#each (sub.list || []).slice(0, 3) as g, i}
                    <div class="gift">
                        {#if /кейс/i.test(g)}<span style="width: calc(3 * var(--srv-rem)); height: calc(2.4375 * var(--srv-rem)); flex: none;"><CaseArt name="Особенный кейс" /></span>
                        {:else}<i class="ic ic-{/UZC/.test(g) ? 'gem' : 'banknote'}" aria-hidden="true" style="color: var({/UZC/.test(g) ? '--donate' : '--money'});"></i>{/if}
                        <b>{g}</b>
                    </div>
                {/each}
            </div>
            <div style="width: calc(16 * var(--srv-rem)); display: flex; flex-direction: column; gap: calc(0.625 * var(--srv-rem)); align-items: stretch;">
                {#if subState === "none"}
                    <div style="text-align: center;"><span class="ui-price ui-price--donate" style="font-size: calc(1.75 * var(--srv-rem)); justify-content: center;"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(sub.price)}</span><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">за 30 дней</div></div>
                    <button class="ui-btn ui-btn--donate ui-btn--l" type="button" on:click={askSub}>Купить</button>
                {:else if subState === "wait"}
                    <div style="text-align: center;"><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Награда через</div><div class="big" style="font-size: calc(2.5 * var(--srv-rem));">{moment.utc(rewardIn).format("HH:mm:ss")}</div></div>
                    <button class="ui-btn ui-btn--secondary ui-btn--l" type="button" disabled>Забрать награду</button>
                    <div class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem)); text-align: center;">Повторно купить можно после окончания</div>
                {:else}
                    <div style="text-align: center;"><div style="color: var(--accent); font-weight: 700;">Награда готова</div>{#if subLeft}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">ещё {dn(subLeft)} подписки</div>{/if}</div>
                    <button class="ui-btn ui-btn--primary ui-btn--l" type="button" on:click={claim}><i class="ic ic-gift" aria-hidden="true"></i><span>Забрать награду</span></button>
                    <div class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem)); text-align: center;">Следующая — через 24 ч после получения</div>
                {/if}
            </div>
        </section>
    {/if}

    <div class="vbar">
        <i class="ic ic-sm ic-{bar.icon}" aria-hidden="true"></i>
        <span style="flex: 1;">{bar.text}</span>
        <div class="ui-seg" role="tablist" aria-label="Срок VIP">
            <button class="ui-seg__item" class:is-selected={term === 30} type="button" on:click={() => term = 30} style="height: calc(1.875 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem)); padding: 0 calc(1 * var(--srv-rem));">30 дней</button>
            <button class="ui-seg__item" class:is-selected={term === 90} type="button" on:click={() => term = 90} style="height: calc(1.875 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem)); padding: 0 calc(1 * var(--srv-rem));">90 дней{discount90 ? ` · −${discount90}%` : ""}</button>
        </div>
    </div>

    <section style="flex: 1; min-height: 0; display: grid; grid-template-columns: repeat({Math.max(1, cards.length)}, minmax(0, 1fr)); gap: calc(1 * var(--srv-rem));">
        {#each cards as c (c.v.id)}
            <article class="vip {cls(c.v)}" class:is-cur={c.isCurrent}>
                <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(0.5 * var(--srv-rem));"><span class="vip__name">{c.v.name}</span>
                    {#if c.isCurrent}<span class="ui-badge" style="background: var(--t-soft); color: var(--t);">У вас</span>{/if}
                    {#if c.kind === "upgrade" && c.o.credit}<span class="vip__credit">зачёт −{don(c.o.credit)}</span>{/if}
                </div>
                <div class="vip__price" style="display: flex; align-items: baseline; gap: calc(0.5 * var(--srv-rem));"><span class="ui-price ui-price--donate" style="font-size: calc(1.375 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(c.pay)}</span>{#if c.pay < c.full}<s class="vip__old">{fmt(c.full)}</s>{/if}<span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">за {dn(term)}</span></div>
                <div style="flex: none; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
                    {#if c.note}<div class="vip__note"><i class="ic ic-{c.noteIcon}" aria-hidden="true"></i><span>{c.note}</span></div>{/if}
                    <button class="tbtn" type="button" disabled={c.blocked} on:click={() => askVip(c)}>{c.cta}</button>
                </div>
                <div class="ui-scroll--compact" style="flex: 1; min-height: 0; overflow-y: auto; margin-right: calc(-0.375 * var(--srv-rem)); padding-right: calc(0.375 * var(--srv-rem));">
                    {#each (c.v.list || []) as p}<div class="perk"><span>{p}</span></div>{/each}
                </div>
            </article>
        {/each}
    </section>
{/if}
</div>
</div>
