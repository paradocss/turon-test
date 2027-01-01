<script>
    // Персонаж → Имущество (макет CharProperty.dc.html), под реальную экономику сервера:
    // налог списывается КАЖДЫЙ ЧАС со счёта дома/бизнеса (Main.cs payDayTrigger), долга нет — при минусе имущество изымается.
    // Пополнить можно не больше, чем на 7/14/21/28 дней по VIP (как банкомат). Продажа — диалог сервера (HOUSE/BIZ_SELL_TOGOV).
    // Данные: client.mainmenu.propLoad → server.mainmenu.prop → mm.prop(json {list, days, cash, bank}).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { charMoney, charBankMoney } from 'store/chars';
    import { fmt } from '@/ui/ds/fmt.js';
    import CharRail from '../../parts/CharRail.svelte';
    import Plate from '../../../plates/Plate.svelte';
    import { profile } from '../../data.js';

    let data = null;
    addListernEvent("mm.prop", (j) => { try { data = JSON.parse(j); } catch (e) { data = { list: [] }; } });
    executeClient("client.mainmenu.propLoad");

    const usd = (n) => fmt(Math.round(Number(n) || 0)) + " $";
    const plural = (n, f) => { const a = n % 10, b = n % 100; return (a === 1 && b !== 11) ? f[0] : (a >= 2 && a <= 4 && (b < 12 || b > 14)) ? f[1] : f[2]; };
    const DAYS = ["день", "дня", "дней"], HOURS = ["час", "часа", "часов"];
    const left = (h) => h >= 48 ? `${Math.floor(h / 24)} ${plural(Math.floor(h / 24), DAYS)}` : `${h} ${plural(h, HOURS)}`;
    const carName = (c) => c.name || (c.m ? c.m.charAt(0).toUpperCase() + c.m.slice(1) : "");

    $: list = (data && data.list) || [];
    $: cash = Number($charMoney) || (data ? data.cash : 0);
    $: bank = Number($charBankMoney) || (data ? data.bank : 0);
    $: props = list.map((p) => {
        const isBiz = p.kind === "biz";
        const hours = p.tax > 0 ? Math.floor(p.balance / p.tax) : 0;
        const title = isBiz ? `${p.type || "Бизнес"} № ${p.id}` : p.park ? `Парковка № ${p.id}` : `Дом № ${p.id}`;
        let st;
        if (!p.own) st = ["", "house", "Вы живёте здесь · налог платит владелец"];
        else if (hours <= 6) st = ["is-debt", "triangle-alert", `Налога хватит на ${left(hours)} — при нуле имущество изымут`];
        else if (hours <= 48) st = ["is-warn", "clock-3", `Налог оплачен ещё на ${left(hours)} — пополните заранее`];
        else st = ["is-ok", "circle-check", `Налог оплачен на ${left(hours)} вперёд`];
        const cells = isBiz ? [
            ["Тип", p.type || "—", ""],
            ["Налог в день", usd(p.tax * 24), "var(--money)"],
            ["На счёте налога", usd(p.balance), ""],
            ["Доход (статистика)", "+" + usd(p.income), "var(--money)"],
            ["Расходы (статистика)", usd(p.costs), ""],
            ["Цена покупки", usd(p.price), ""],
        ] : [
            ["Класс", p.type || "—", ""],
            ["Жильцы", String(p.mates || 0), ""],
            ["Налог в день", usd(p.tax * 24), "var(--money)"],
            ["На счёте налога", p.own ? usd(p.balance) : "—", ""],
            ["Мест в гараже", p.slots ? `${(p.cars || []).length} / ${p.slots}` : "нет гаража", ""],
            ["Цена покупки", usd(p.price), ""],
        ];
        return { ...p, isBiz, hours, title, st, cells, addr: [p.where, isBiz ? p.addr : ""].filter(Boolean).join(" · ") || "—",
            icon: isBiz ? "briefcase" : p.park ? "car" : "house", kindLabel: isBiz ? "Бизнес" : p.park ? "Парковка" : "Дом",
            free: Array.from({ length: Math.max(0, (p.slots || 0) - (p.cars || []).length) }) };
    });
    $: owned = props.filter((p) => p.own);
    $: sum = [
        ["house", "Объектов", String(props.length), ""],
        ["receipt", "Налог в день", owned.length ? usd(owned.reduce((s, p) => s + p.tax * 24, 0)) : "—", "var(--money)"],
        ["clock-3", "Налога хватит на", owned.length ? left(Math.min(...owned.map((p) => p.hours))) : "—", owned.some((p) => p.hours <= 6) ? "var(--danger)" : ""],
        ["trending-up", "Доход бизнеса", props.some((p) => p.isBiz) ? "+" + usd(props.filter((p) => p.isBiz).reduce((s, p) => s + p.income, 0)) : "—", "var(--money)"],
    ];

    let toasts = [];
    const toast = (icon, t, text) => { const n = { id: Date.now() + Math.random(), icon, t, text }; toasts = toasts.concat([n]).slice(-3); setTimeout(() => toasts = toasts.filter((x) => x.id !== n.id), 3500); };
    const mark = (p) => { executeClient("client.mainmenu.waypoint", p.pos[0], p.pos[1]); toast("map-pin", "Метка поставлена", `${p.title} · ${p.addr}`); };

    // ---- Оплата налога ----
    let modal = null, mp = null, payOpt = "d1", paySrc = "cash";
    const openPay = (p) => { mp = p; modal = "pay"; payOpt = p.hours < 24 ? "d1" : "d7"; paySrc = "cash"; };
    $: room = mp ? Math.max(0, mp.max - mp.balance) : 0;
    $: opts = mp ? [["d1", "+1 день", Math.min(room, mp.tax * 24)], ["d7", "+7 дней", Math.min(room, mp.tax * 24 * 7)], ["max", `До максимума · ${data.days} дн.`, room]].filter((o, i, a) => o[2] > 0 && (i === 0 || o[2] !== a[i - 1][2])) : [];
    $: amount = (opts.find((o) => o[0] === payOpt) || opts[0] || [0, 0, 0])[2];
    $: have = paySrc === "cash" ? cash : bank;
    $: lack = amount - have;
    const pay = () => {
        if (!mp || amount <= 0 || lack > 0) return;
        executeClient("client.mainmenu.propPay", mp.kind, mp.id, amount, paySrc);
        toast("receipt", "Платёж отправлен", `${mp.title} · ${usd(amount)} ${paySrc === "cash" ? "наличными" : "с банковского счёта"}`);
        modal = null;
    };

    // ---- Продажа: сервер покажет свой диалог подтверждения — меню закрываем ----
    const sell = () => { if (!mp) return; const { kind, id } = mp; modal = null; executeClient("client.mainmenu.close"); executeClient("client.mainmenu.propSell", kind, id); };
    const NOTE = {
        house: "Жильцы будут выписаны, вещи из шкафа и склада пропадут — заберите их заранее.",
        biz: "Касса бизнеса не переносится — заберите её заранее.",
    };

    export const handleEsc = () => { if (modal) { modal = null; return true; } return false; };
</script>

<div class="mm-scr mm-scr--CharProperty">
<div class="win-body" style="gap: 0;">
    <CharRail p={$profile} />

    {#if !data}
        <div class="pcol" style="grid-template-rows: auto; align-content: start;">
            <div class="psum">{#each Array(4) as _}<div class="tile"><span class="skel" style="width: 60%;"></span><span class="skel" style="width: 40%; margin-top: calc(0.5 * var(--srv-rem));"></span></div>{/each}</div>
        </div>
    {:else if !props.length}
        <div class="pcol" style="grid-template-rows: auto auto auto; align-content: start;">
            <div class="tile pempty">
                <span style="display: flex; align-items: center; justify-content: center; width: calc(4 * var(--srv-rem)); height: calc(4 * var(--srv-rem)); border-radius: 50%; background: var(--surface-2); color: var(--text-muted); flex: none;"><i class="ic ic-house ic-lg" aria-hidden="true"></i></span>
                <div style="flex: 1;"><div class="mid">Имущества пока нет</div><div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem));">Купленные дома и бизнесы появятся здесь вместе с налогом, гаражом и доходом. Свободные дома видны значком «Дом» на мини-карте, список — у риелтора.</div></div>
                <!-- Риелтор «Илон Таск» (Houses/Rieltagency/Repository.cs) -->
                <button class="ui-btn ui-btn--primary" type="button" style="flex: none;" on:click={() => { executeClient("client.mainmenu.waypoint", -710.49, 267.87); toast("map-pin", "Метка поставлена", "Риелтор — агентство недвижимости"); }}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Метка на риелтора</span></button>
            </div>
            <h2 class="mm-h2">С чего начать</h2>
            <div class="pkinds">
                {#each [["house", "Дом или квартира", "Точка появления, шкаф, жильцы и гараж для машин. Налог платится каждый час со счёта дома."], ["briefcase", "Бизнес", "Магазин, заправка или СТО с доходом от продаж. Налог зависит от цены бизнеса."], ["landmark", "Аукцион", "Дома и бизнесы, изъятые за неуплату налога, выставляются на аукцион в телефоне."]] as k}
                    <article class="tile pkind">
                        <span class="li__icon" style="width: calc(3.5 * var(--srv-rem)); height: calc(3.5 * var(--srv-rem));"><i class="ic ic-{k[0]} ic-lg" aria-hidden="true"></i></span>
                        <div class="mid">{k[1]}</div>
                        <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{k[2]}</div>
                    </article>
                {/each}
            </div>
        </div>
    {:else}
        <div class="pcol">
            <div class="psum">
                {#each sum as s}<div class="tile"><div class="tile__k"><i class="ic ic-{s[0]}" aria-hidden="true"></i><span>{s[1]}</span></div><div class="psum__v" style="color: {s[3] || 'inherit'};"><span>{s[2]}</span></div></div>{/each}
            </div>
            <div class="pgrid" style="overflow: auto;">
                {#each props as p (p.kind + p.id)}
                    <article class="tile pc {p.st[0] === 'is-debt' ? 'is-debt' : ''}">
                        <div class="pc__head">
                            <span class="pc__ic"><i class="ic ic-{p.icon}" aria-hidden="true"></i></span>
                            <div style="flex: 1; min-width: 0;"><div class="pc__t">{p.title}</div><div class="pc__a"><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>{p.addr}</span></div></div>
                            <span class="pc__kind">{p.kindLabel}</span>
                        </div>
                        <div class="pc__cells">{#each p.cells as c}<div class="pc__cell"><div class="pc__k">{c[0]}</div><div class="pc__v" style="color: {c[2] || 'inherit'};"><span>{c[1]}</span></div></div>{/each}</div>
                        {#if !p.isBiz && p.slots}
                            <div class="pc__cars">
                                {#each p.cars || [] as v}<div class="gcar"><Plate number={v.n} size="s" /><span>{carName(v)}</span></div>{/each}
                                {#each p.free as _}<div class="gcar is-free"><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Свободное место</span></div>{/each}
                            </div>
                        {/if}
                        <div class="pc__st {p.st[0]}"><i class="ic ic-sm ic-{p.st[1]}" aria-hidden="true"></i><span>{p.st[2]}</span></div>
                        <div class="pc__btns">
                            <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => mark(p)}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Показать на карте</span></button>
                            {#if p.own}
                                <button class="ui-btn ui-btn--{p.hours <= 6 ? 'danger' : 'primary'} ui-btn--s" type="button" disabled={p.balance >= p.max} title={p.balance >= p.max ? "Оплачено на максимум" : ""} on:click={() => openPay(p)}><i class="ic ic-sm ic-receipt" aria-hidden="true"></i><span>{p.balance >= p.max ? "Оплачено на максимум" : "Оплатить налог"}</span></button>
                                {#if p.sell}<button class="ui-btn ui-btn--ghost ui-btn--s is-push" type="button" on:click={() => { mp = p; modal = "sell"; }}><i class="ic ic-sm ic-landmark" aria-hidden="true"></i><span>Продать государству</span></button>{/if}
                            {/if}
                        </div>
                    </article>
                {/each}
            </div>
        </div>
    {/if}
</div>

{#if modal === "pay" && mp}
    <div class="amodal-wrap" style="z-index: 1000;"><div class="ui-modal" role="dialog" style="width: calc(32 * var(--srv-rem));">
        <div class="ui-modal__icon"><i class="ic ic-receipt" aria-hidden="true"></i></div>
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Налог · {mp.title}</h2>
        <div class="ui-modal__body">
            <p class="t-secondary" style="margin: 0;">{mp.addr}</p>
            <div class="mrow"><div class="mrow__k">Сумма</div><div class="mseg"><div class="ui-seg">{#each opts as o}<button class="ui-seg__item" class:is-selected={o[0] === payOpt || (opts.length === 1)} type="button" on:click={() => payOpt = o[0]} style="flex: 1;"><span>{o[1]}</span></button>{/each}</div></div></div>
            <div class="mrow"><div class="mrow__k">Списать с</div><div class="mseg"><div class="ui-seg">{#each [["cash", `Наличные · ${usd(cash)}`], ["bank", `Банк · ${usd(bank)}`]] as s}<button class="ui-seg__item" class:is-selected={s[0] === paySrc} type="button" on:click={() => paySrc = s[0]} style="flex: 1;"><span>{s[1]}</span></button>{/each}</div></div></div>
            <div class="mrow">
                <div class="kv"><span>Налог в час</span><span>{usd(mp.tax)}</span></div>
                <div class="kv"><span>Сейчас на счёте</span><span>{usd(mp.balance)} · хватит на {left(mp.hours)}</span></div>
                <div class="kv"><span>Лимит по вашему VIP</span><span>{usd(mp.max)} · {data.days} дн.</span></div>
                <div class="kv"><span>К оплате</span><span style="color: var(--money);">{usd(amount)}</span></div>
                <div class="kv"><span>{lack > 0 ? "Не хватает" : "Останется"}</span><span style="color: {lack > 0 ? 'var(--danger)' : 'var(--text-secondary)'};">{usd(Math.abs(have - amount))}</span></div>
            </div>
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}><span>Отмена</span> <span class="ui-kbd">Esc</span></button><button class="ui-btn ui-btn--primary" type="button" disabled={lack > 0 || amount <= 0} on:click={pay}><span>{lack > 0 ? "Недостаточно средств" : `Оплатить ${usd(amount)}`}</span></button></div>
    </div></div>
{/if}

{#if modal === "sell" && mp}
    <div class="amodal-wrap" style="z-index: 1000;"><div class="ui-modal" role="alertdialog" style="width: calc(32 * var(--srv-rem));">
        <div class="ui-modal__icon ui-modal__icon--danger"><i class="ic ic-landmark" aria-hidden="true"></i></div>
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Продать государству · {mp.title}</h2>
        <div class="ui-modal__body">
            <p class="t-secondary" style="margin: 0 0 calc(0.5 * var(--srv-rem));">{mp.addr}</p>
            <div class="kv"><span>Цена покупки</span><span>{usd(mp.price)}</span></div>
            <div class="kv"><span>Государство платит</span><span>{mp.price ? Math.round(mp.sell / mp.price * 100) : 0}% цены (зависит от VIP)</span></div>
            <div class="kv"><span>Получите наличными</span><span style="color: var(--money);">{usd(mp.sell)}</span></div>
            <p class="t-muted" style="margin: calc(0.75 * var(--srv-rem)) 0 0; font-size: calc(0.8125 * var(--srv-rem));">{NOTE[mp.kind]} Меню закроется — подтвердите продажу в окне сервера. Отменить продажу будет нельзя.</p>
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}><span>Отмена</span> <span class="ui-kbd">Esc</span></button><button class="ui-btn ui-btn--danger" type="button" on:click={sell}><span>Продать за {usd(mp.sell)}</span></button></div>
    </div></div>
{/if}

{#if toasts.length}
    <div class="atoasts" style="top: auto; bottom: calc(7.5 * var(--srv-rem)); right: calc(12.5 * var(--srv-rem));">
        {#each toasts as n (n.id)}
            <div class="ui-toast ui-toast--success" role="status"><div class="ui-toast__icon"><i class="ic ic-sm ic-{n.icon}" aria-hidden="true"></i></div><div class="ui-toast__main"><div class="ui-toast__title">{n.t}</div><div class="ui-toast__text">{n.text}</div></div></div>
        {/each}
    </div>
{/if}
</div>
