<script>
    // Магазин · Номера (макет ShopNumbers.dc.html): номер юрлица «01 | 899 UZB» за UZC в 2 шага + SIM-номер.
    // Номер авто: сервер → cef.donate.plate(json {draft, regions, letterSets[{code, price}], prices{spinDigits}, redbucks});
    //   действия → client.donate.plate.<state|start|region|spin|save> (src_client/vehicle/plates.js, сервер Donate.cs).
    // SIM: донатный код 99/88/77/66/55 + 7 цифр, цена — SimNumbers[simBeautyTier] из settings/donatePrices.json
    //   (тот же расчёт на сервере, Sim.Repository.BeautyTier); покупка — client.donate.buySim(number).
    import '../../../plates/plates.scss';
    import { getContext, onMount, onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import { accountRedbucks } from 'store/account';
    import { serverDonatePrices } from 'store/server';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { REGIONS } from '@/ui/ds/plate.js';
    import SrvDropdown from '@/ui/ds/SrvDropdown.svelte';
    import { simBeautyTier, formatPhone, SIM_DONATE_CODES, SIM_OPERATORS } from 'api/phone';
    import Plate from '../../../plates/Plate.svelte';

    const ds = getContext("donate");
    const don = (n) => `${fmt(n)} ${DONATE}`;
    $: balance = $accountRedbucks || 0;

    // ───────── Номер авто ─────────
    let st = null;
    let busy = false;
    let busyTimer = null;
    const setBusy = () => { busy = true; clearTimeout(busyTimer); busyTimer = setTimeout(() => busy = false, 3000); };
    const onPlate = (json) => {
        try { st = typeof json === "string" ? JSON.parse(json) : json; } catch (e) { st = null; }
        busy = false;
        clearTimeout(busyTimer);
    };
    onMount(() => {
        window.events.addEvent("cef.donate.plate", onPlate);
        executeClient("client.donate.plate.state");
    });
    onDestroy(() => { window.events.removeEvent("cef.donate.plate", onPlate); clearTimeout(busyTimer); });

    $: draft = st && st.draft;
    $: letterSets = (st && st.letterSets) || [];
    $: regions = (st && st.regions && st.regions.length) ? st.regions : REGIONS;
    $: spinPrice = Number(st && st.prices && st.prices.spinDigits) || 0;
    $: niceFrom = letterSets.length > 1 ? Math.max.apply(null, letterSets.map((l) => Number(l.price) || 0)) : Infinity;
    $: isNice = (l) => (Number(l.price) || 0) >= niceFrom;
    $: commonPrice = letterSets.filter((l) => !isNice(l)).reduce((m, l) => Math.min(m, l.price), Infinity);
    $: sorted = letterSets.slice().sort((a, b) => (isNice(b) ? 1 : 0) - (isNice(a) ? 1 : 0));
    let sel = null;
    $: if (!sel && sorted.length) sel = sorted[0].code;
    $: selSet = letterSets.find((l) => l.code === sel);
    $: selPrice = selSet ? Number(selSet.price) || 0 : 0;
    $: lackL = selPrice - balance;
    $: regionOptions = regions.map((r) => ({ value: r.code, label: `${r.code} · ${r.name}` }));

    // Анимация прокрутки цифр (0,5 с), пока сервер не прислал новый черновик
    let spinText = null, spinTimer = null;
    let lastDigits = null;
    $: if (draft) {
        if (lastDigits !== null && draft.digits !== lastDigits) {
            clearInterval(spinTimer);
            const t0 = Date.now();
            spinTimer = setInterval(() => {
                if (Date.now() - t0 > 500) { clearInterval(spinTimer); spinText = null; return; }
                spinText = String(Math.floor(Math.random() * 1000)).padStart(3, "0") + " " + draft.letters;
            }, 60);
        }
        lastDigits = draft.digits;
    } else lastDigits = null;
    onDestroy(() => clearInterval(spinTimer));

    let modal = null;   // { kind: "letters" | "sim" | "lack", ... }
    const buyLetters = () => {
        if (!selSet || draft) return;
        if (lackL > 0) { modal = { kind: "lack", what: `Буквы ${sel}`, n: lackL }; return; }
        modal = { kind: "letters" };
    };
    const confirmLetters = () => { modal = null; setBusy(); executeClient("client.donate.plate.start", sel); };
    const spin = () => {
        if (!draft || busy || spinText) return;
        if (balance < spinPrice) { modal = { kind: "lack", what: "Прокрутка цифр", n: spinPrice - balance }; return; }
        setBusy();
        executeClient("client.donate.plate.spin");
    };
    const onRegion = (e) => { if (draft && e.detail !== draft.region) { setBusy(); executeClient("client.donate.plate.region", e.detail); } };
    const save = () => { if (draft && !busy && !spinText) { setBusy(); executeClient("client.donate.plate.save"); } };

    // ───────── SIM ─────────
    const TIERS = [
        { label: "Все цифры одинаковые", ex: "7777777" },
        { label: "Цифры подряд", ex: "1234567" },
        { label: "5 одинаковых подряд", ex: "3000007" },
        { label: "Зеркальный / из двух цифр", ex: "1234321" },
        { label: "4 одинаковых подряд", ex: "2455551" },
        { label: "В конце ХХ-YY или XY-XY", ex: "3814477" },
        { label: "3 одинаковых подряд", ex: "3900015" },
        { label: "Две одинаковые в конце", ex: "3815244" },
        { label: "Обычный", ex: "3815246" },
    ];
    const tierR = (i) => i <= 1 ? "r-legendary" : i <= 3 ? "r-epic" : i <= 5 ? "r-rare" : "r-common";
    $: simPrices = ($serverDonatePrices && $serverDonatePrices.SimNumbers) || [];
    const tierPrice = (i, list) => { const t = list[Math.min(i, list.length - 1)]; return t ? Number(t.Price) || 0 : null; };
    const mask = (d) => d.length <= 3 ? d : (d.length <= 5 ? d.slice(0, 3) + "-" + d.slice(3) : d.slice(0, 3) + "-" + d.slice(3, 5) + "-" + d.slice(5));
    const full7 = (d) => { const x = (d + "ХХХХХХХ").slice(0, 7); return x.slice(0, 3) + "-" + x.slice(3, 5) + "-" + x.slice(5, 7); };
    let simCode = SIM_DONATE_CODES[0];
    let simD = "";
    let simBad = false;
    $: simState = simBad ? "format" : (!simD ? "empty" : (simD.length < 7 ? "partial" : "ok"));
    $: tI = simD.length === 7 ? simBeautyTier(Number(simD)) : -1;
    $: simPriceN = tI >= 0 ? tierPrice(tI, simPrices) : null;
    $: simLack = simPriceN != null ? simPriceN - balance : 0;
    $: simNumber = Number(String(simCode) + simD);
    $: shown = full7(simD);
    $: typed = mask(simD);
    const onSim = (e) => {
        const raw = String(e.target.value || "");
        simD = raw.replace(/\D/g, "").slice(0, 7);
        simBad = /[^\d\s-]/.test(raw);
        e.target.value = mask(simD);
    };
    const buySim = () => {
        if (simState !== "ok" || simPriceN == null) return;
        if (simLack > 0) { modal = { kind: "lack", what: `SIM-номер ${formatPhone(simNumber)}`, n: simLack }; return; }
        modal = { kind: "sim" };
    };
    const confirmSim = () => {
        modal = null;
        if (!window.loaderData || window.loaderData.delay("donate.onBuy", 1.5)) executeClient("client.donate.buySim", simNumber);
    };

    // Esc из меню (Shop.handleEsc): сначала закрывается окно этого экрана
    export const handleEsc = () => { if (!modal) return false; modal = null; return true; };
</script>

<div class="mm-scr mm-scr--ShopNumbers">
<div class="win-body" style="flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
    <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
        <div><h2 class="mm-h2" style="font-size: calc(1.375 * var(--srv-rem));">Номера</h2><div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem)); margin-top: calc(0.125 * var(--srv-rem));">Номер юрлица «01 | 899 UZB»: купите буквы, прокрутите цифры и сохраните номер в инвентарь. Номер физлица оформляется в полиции за $.</div></div>
        <div style="display: flex; gap: calc(0.5 * var(--srv-rem));"><span class="ui-balance ui-balance--donate"><span class="ui-price ui-price--donate"><i class="ic ic-sm ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{don(balance)}</span></span><button class="ui-btn ui-btn--donate ui-btn--s" type="button" on:click={ds.openTopup}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Пополнить</span></button></div>
    </div>

    <div style="flex: 1; min-height: 0; display: grid; grid-template-columns: 1.1fr 1fr 0.9fr; gap: calc(1 * var(--srv-rem));">

        <section class="tile nc">
            <div class="nc__head"><span class="nc__ic" class:is-done={!!draft}>{draft ? "✓" : "1"}</span><div style="flex: 1;"><div style="font-weight: 700; font-size: calc(1.0625 * var(--srv-rem));">Шаг 1 · Выберите буквы</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">{draft ? "Буквы зафиксированы — выбор других недоступен" : "Красивые буквосочетания дороже"}</div></div></div>
            {#if letterSets.length}
                <div class="lgnd">{#if isFinite(commonPrice)}<span class="r-common"><i></i><span>Обычные · {don(commonPrice)}</span></span>{/if}{#if isFinite(niceFrom)}<span class="r-legendary"><i></i><span>Красивые · {don(niceFrom)}</span></span>{/if}</div>
                <div class="lg">
                    {#each sorted as l (l.code)}
                        {@const bought = draft && draft.letters === l.code}
                        <button class="lc {isNice(l) ? 'r-legendary' : 'r-common'}" class:is-bought={bought} class:is-selected={!draft && sel === l.code} type="button" disabled={!!draft} aria-pressed={!draft && sel === l.code} on:click={() => sel = l.code}>
                            <span class="lc__l">{l.code}</span><span class="lc__p">{don(l.price)}</span>
                            {#if bought}<span class="lc__tag is-ok">куплено</span>{/if}
                        </button>
                    {/each}
                </div>
            {:else}
                <div class="t-muted" style="font-size: calc(0.875 * var(--srv-rem));">{st ? "Список буквосочетаний пуст" : "Загружаем…"}</div>
            {/if}
            {#if !draft}
                <button class="ui-btn ui-btn--{lackL > 0 ? 'secondary' : 'donate'} ui-btn--l" type="button" disabled={!selSet || busy} on:click={buyLetters} style="width: 100%; margin-top: auto;">{lackL > 0 ? `Не хватает ${don(lackL)} · буквы ${sel}` : selSet ? `Купить ${sel} за ${don(selPrice)}` : "Выберите буквы"}</button>
            {:else}
                <div class="res is-ok" style="margin-top: auto;"><i class="ic ic-circle-check" aria-hidden="true"></i><span style="flex: 1; font-weight: 600;">Буквы {draft.letters} куплены · переходите к цифрам</span></div>
            {/if}
        </section>

        <section class="tile nc" class:is-off={!draft}>
            <div class="nc__head"><span class="nc__ic">2</span><div style="flex: 1;"><div style="font-weight: 700; font-size: calc(1.0625 * var(--srv-rem));">Шаг 2 · Цифры и регион</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">{draft ? "Цифры случайные · регион меняется бесплатно" : "Станет доступен после покупки букв"}</div></div></div>
            <div class="pv" class:is-spin={!!spinText}>
                <Plate size="l" region={draft ? draft.region : "01"} main={spinText != null ? spinText : (draft ? `${draft.digits} ${draft.letters}` : `··· ${sel || "UZB"}`)} />
            </div>
            <div class="drow">
                <div class="fl"><span class="fl__k">Регион · бесплатно</span><SrvDropdown value={draft ? draft.region : "01"} options={regionOptions} disabled={!draft || busy || !!spinText} on:change={onRegion} /></div>
                <button class="ui-btn ui-btn--{balance < spinPrice ? 'secondary' : 'donate'}" type="button" disabled={!draft || busy || !!spinText} on:click={spin}><i class="ic ic-sm ic-dices" aria-hidden="true"></i><span>{spinText ? "Крутим…" : `Крутить цифры · ${don(spinPrice)}`}</span></button>
            </div>
            <div class="res" class:is-ok={false}>
                <i class="ic ic-sm ic-{!draft ? 'lock' : (spinText ? 'refresh-cw' : 'info')}" aria-hidden="true"></i>
                <span style="flex: 1; font-weight: 600;">{!draft ? "Сначала купите буквы на шаге 1" : spinText ? "Подбираем цифры…" : `Номер ${draft.region} ${draft.digits} ${draft.letters} · потрачено ${don(draft.paid || 0)}`}</span>
            </div>
            <div class="warnh"><i class="ic ic-sm ic-triangle-alert" aria-hidden="true"></i><span>Незавершённый номер при закрытии не возвращает {DONATE}.</span></div>
            <button class="ui-btn ui-btn--primary ui-btn--l" type="button" disabled={!draft || busy || !!spinText} on:click={save} style="width: 100%; margin-top: auto;"><i class="ic ic-sm ic-package" aria-hidden="true"></i><span>Сохранить в инвентарь</span></button>
        </section>

        <section class="tile ncs">
            <div class="ncs__head"><span class="nc__ic"><i class="ic ic-smartphone" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div style="font-weight: 700; font-size: calc(1.0625 * var(--srv-rem));">SIM-номер</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Донатный код и 7 цифр · цена по красоте номера</div></div></div>
            <div class="cbs"><span class="cbs__k">+998</span>{#each SIM_DONATE_CODES as k}<button class="cb" class:is-selected={k === simCode} type="button" aria-pressed={k === simCode} on:click={() => simCode = k}>{k}</button>{/each}</div>
            <div class="sim2" class:is-bad={simState === "format"}><i class="ic ic-lg ic-phone" aria-hidden="true"></i><span><span>+998 </span><span class="sim2__c">{simCode}</span><span> {shown.slice(0, typed.length)}</span><span class="sim2__x">{shown.slice(typed.length)}</span></span></div>
            <label class="ui-input-wrap"><i class="ic ic-sm ic-square-pen ui-icon" aria-hidden="true"></i><input class="ui-input" type="text" autocomplete="off" maxlength="9" placeholder="ХХХ-ХХ-ХХ" aria-label="7 цифр номера" value={typed} on:input={onSim} style="letter-spacing: 0.08em; font-weight: 700;"></label>
            <div class="sres" class:is-error={simState === "format"}>
                {#if simState === "ok" && tI >= 0}
                    <span class="rbadge {tierR(tI)}">Уровень {tI + 1}</span><span class="t-secondary" style="flex: 1; min-width: 0;">{TIERS[tI].label}</span><span class="mid" style="color: var(--donate); font-size: calc(1 * var(--srv-rem));">{simPriceN != null ? don(simPriceN) : "—"}</span>
                {:else}
                    <i class="ic ic-sm ic-{simState === 'format' ? 'triangle-alert' : 'info'}" aria-hidden="true"></i><span style="flex: 1; font-weight: 600;">{simState === "empty" ? "Введите 7 цифр номера — ХХХ-ХХ-ХХ" : simState === "partial" ? `Введено ${simD.length} из 7 цифр` : "Неверный формат: только цифры, 7 знаков ХХХ-ХХ-ХХ"}</span>
                {/if}
            </div>
            <div class="tt">
                <div class="tt__r is-h"><span>#</span><span>Тариф</span><span>Пример</span><span style="text-align: right;">Цена</span></div>
                {#each TIERS as q, i}
                    <button class="tt__r" class:is-on={tI === i} type="button" on:click={() => { simD = q.ex; simBad = false; }} title={"Например: " + mask(q.ex)}><span class="tt__n {tierR(i)}">{i + 1}</span><span class="tt__l">{q.label}</span><span class="tt__e">{mask(q.ex)}</span><span class="tt__p">{tierPrice(i, simPrices) != null ? don(tierPrice(i, simPrices)) : "—"}</span></button>
                {/each}
            </div>
            <button class="ui-btn ui-btn--{simState === 'ok' && simLack <= 0 ? 'donate' : 'secondary'} ui-btn--l" type="button" disabled={simState !== "ok" || simPriceN == null} on:click={buySim} style="width: 100%; margin-top: auto;">{simState === "ok" ? (simLack > 0 ? `Не хватает ${don(simLack)}` : `Купить за ${don(simPriceN || 0)}`) : "Введите 7 цифр"}</button>
            <div class="ops"><i class="ic ic-sm ic-info" aria-hidden="true"></i><span>Обычные операторы — за $ в магазине 24/7: {SIM_OPERATORS.map((o) => `${o.code} ${o.name}`).join(", ")}</span></div>
        </section>
    </div>
</div>

{#if modal && modal.kind === "letters"}
    <div class="amodal-wrap" style="z-index: 1000;" on:click|self={() => modal = null}><div class="ui-modal" role="dialog" style="width: calc(30 * var(--srv-rem));">
        <div class="ui-modal__icon"><i class="ic ic-gem" aria-hidden="true"></i></div>
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Купить буквы {sel}?</h2>
        <div class="ui-modal__body">
            <div style="display: flex; justify-content: center; margin-bottom: calc(0.75 * var(--srv-rem));"><Plate size="m" region="01" main={`··· ${sel}`} /></div>
            <div class="kv"><span>Буквы</span><span>{sel} · {selSet && isNice(selSet) ? "красивые" : "обычные"}</span></div>
            <div class="kv"><span>Цена</span><span style="color: var(--donate);">{don(selPrice)}</span></div>
            <div class="kv"><span>После покупки</span><span class="t-secondary">останется {don(balance - selPrice)}</span></div>
            <p class="t-muted" style="margin: calc(0.75 * var(--srv-rem)) 0 0; font-size: calc(0.8125 * var(--srv-rem));">Буквы зафиксируются за этим номером, сменить их будет нельзя. Незавершённый номер при закрытии не возвращает {DONATE}.</p>
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}><span>Отмена</span> <span class="ui-kbd">Esc</span></button><button class="ui-btn ui-btn--donate" type="button" on:click={confirmLetters}>Купить за {don(selPrice)}</button></div>
    </div></div>
{:else if modal && modal.kind === "sim"}
    <div class="amodal-wrap" style="z-index: 1000;" on:click|self={() => modal = null}><div class="ui-modal" role="dialog" style="width: calc(30 * var(--srv-rem));">
        <div class="ui-modal__icon"><i class="ic ic-smartphone" aria-hidden="true"></i></div>
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Купить SIM-номер?</h2>
        <div class="ui-modal__body">
            <div class="kv"><span>Номер</span><span>{formatPhone(simNumber)}</span></div>
            <div class="kv"><span>Тариф</span><span>Уровень {tI + 1} · {TIERS[tI].label}</span></div>
            <div class="kv"><span>Цена</span><span style="color: var(--donate);">{don(simPriceN || 0)}</span></div>
            <div class="kv"><span>После покупки</span><span class="t-secondary">останется {don(balance - (simPriceN || 0))}</span></div>
            <p class="t-muted" style="margin: calc(0.75 * var(--srv-rem)) 0 0; font-size: calc(0.8125 * var(--srv-rem));">SIM-карта придёт предметом в инвентарь персонажа. Если номер уже занят, сервер откажет и {DONATE} не спишутся.</p>
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}><span>Отмена</span> <span class="ui-kbd">Esc</span></button><button class="ui-btn ui-btn--donate" type="button" on:click={confirmSim}>Купить за {don(simPriceN || 0)}</button></div>
    </div></div>
{:else if modal && modal.kind === "lack"}
    <div class="amodal-wrap" style="z-index: 1000;" on:click|self={() => modal = null}><div class="ui-modal" role="alertdialog" style="width: calc(28 * var(--srv-rem));">
        <div class="ui-modal__icon ui-modal__icon--danger"><i class="ic ic-gem" aria-hidden="true"></i></div>
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Не хватает {DONATE}</h2>
        <div class="ui-modal__body"><p style="margin: 0;">{modal.what}: не хватает {don(modal.n)}, на счёте {don(balance)}. 1 {DONATE} = 1 000 сум.</p></div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => modal = null}>Закрыть</button><button class="ui-btn ui-btn--donate" type="button" on:click={() => { modal = null; ds.openTopup(); }}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Пополнить</span></button></div>
    </div></div>
{/if}
</div>
