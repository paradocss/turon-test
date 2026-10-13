<script>
    import { getContext, onMount, onDestroy } from 'svelte';
    import 'api/events';
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import '../../../plates/plates.scss';
    import PlateEditor from '../../../plates/PlateEditor.svelte';
    import { executeClient } from 'api/rage';
    import { validate } from 'api/validation';
    import { accountRedbucks } from 'store/account';
    import { charMoney } from 'store/chars';
    import { serverDonatePrices } from 'store/server';
    import { DONATE, isDonateCurrency } from '@/ui/ds/currency.js';
    import Icon from '../../ui/Icon.svelte';
    import Price from '../../ui/Price.svelte';
    import { toast } from '../../ui/toast.js';

    const ds = getContext("donate");

    // ---- Номер для транспорта: номер ЮРЛИЦА (01 899 UZB) за UZC — общий редактор views/plates/PlateEditor (mode="legal") ----
    // Сервер → cef.donate.plate(json {draft, regions, letterSets, prices{spinDigits}, redbucks}); действия → client.donate.plate.<start|region|spin|save>
    let plateState = null;
    let plateBusy = false;
    let plateTimer = null;
    const plateSetBusy = () => { plateBusy = true; clearTimeout(plateTimer); plateTimer = setTimeout(() => plateBusy = false, 3000); };
    onMount(() => {
        window.events.addEvent("cef.donate.plate", (json) => {
            try { plateState = typeof json === "string" ? JSON.parse(json) : json; } catch (e) { plateState = null; }
            plateBusy = false;
            clearTimeout(plateTimer);
        });
        executeClient("client.donate.plate.state");
    });
    onDestroy(() => { window.events.removeEvent("cef.donate.plate"); clearTimeout(plateTimer); });
    // Баланс — из стора (обновляется сервером сразу после списания)
    $: plateView = plateState ? { ...plateState, redbucks: $accountRedbucks } : null;

    const onPlateStart = (e) => {
        const set = ((plateState && plateState.letterSets) || []).find(l => l.code === e.detail);
        if (!set) return;
        if ($accountRedbucks < set.price) return toast.error(`Недостаточно ${DONATE} на балансе`);
        ds.openBuy({
            title: `Буквы «${set.code}» для номера`,
            icon: "car",
            tone: "64, 156, 255",
            desc: "После покупки буквы фиксируются, цифры — случайные: их можно крутить. Незавершённый номер при закрытии не возвращает " + DONATE + ".",
            perks: ["Номер юрлица 01 899 " + set.code, `Прокрутка цифр · ${(plateState.prices && plateState.prices.spinDigits) || 0} ${DONATE}`],
            price: set.price,
            currency: DONATE,
            onConfirm: () => {
                if (!window.loaderData.delay("donate.onBuy", 1.5)) return false;
                plateSetBusy();
                executeClient("client.donate.plate.start", set.code);
            },
        });
    };
    const onPlateRegion = (e) => { plateSetBusy(); executeClient("client.donate.plate.region", e.detail); };
    const onPlateSpin = () => { plateSetBusy(); executeClient("client.donate.plate.spin"); };
    const onPlateSave = () => { plateSetBusy(); executeClient("client.donate.plate.save"); };

    // ---- Номер SIM: цены по длине номера из settings/donatePrices.json (SimNumbers[len-1]) — те же, что списывает сервер ----
    let sim = "";
    const getSimPrice = (text, prices) => {
        const length = String(Number(text) || "").length;
        const tiers = (prices && prices.SimNumbers) || [];
        if (!length || !tiers.length) return [0, DONATE, "—"];
        const tier = tiers[Math.min(length, tiers.length) - 1];
        return [Number(tier.Price) || 0, tier.Currency || DONATE, tier.Rarity || ""];
    };
    $: simData = getSimPrice(sim, $serverDonatePrices);

    const onBuySim = () => {
        const number = Number(sim);
        const check = validate("phonenumber", number);
        if (!check.valid) return toast.error(check.text);
        const data = getSimPrice(number, $serverDonatePrices);
        if (!data[0]) return toast.error("Цены ещё не загружены");
        if (isDonateCurrency(data[1]) && $accountRedbucks < data[0]) return toast.error(`Недостаточно ${DONATE} на балансе`);
        ds.openBuy({
            title: `SIM-номер ${number}`,
            icon: "phone",
            tone: "52, 199, 120",
            desc: "Номер телефона выдаётся как предмет в инвентарь.",
            perks: [`Редкость: ${data[2]}`],
            price: data[0],
            currency: data[1],
            onConfirm: () => {
                if (!window.loaderData.delay("donate.onBuy", 1.5)) return false;
                executeClient("client.donate.buySim", number);
            },
        });
    };

    const RARITY = { "Обычный": "", "Редкий": "blue", "Уникальный": "purple", "Люкс": "gold" };
</script>

<div class="ds-panel" style="--tone:64, 156, 255; margin-bottom: 1.25em">
    <div class="ds-panel__head">
        <div class="ds-tile__icon"><Icon name="car" /></div>
        <div>
            <div class="ds-panel__title">Номер для транспорта</div>
            <div class="ds-panel__sub">Номер юрлица: буквы из списка, цифры крутятся отдельно, регион — бесплатно. Выдаётся предметом в инвентарь</div>
        </div>
    </div>
    <div class="srv-ui pl-embed">
        <PlateEditor mode="legal" state={plateView} busy={plateBusy} on:start={onPlateStart} on:region={onPlateRegion} on:spin={onPlateSpin} on:save={onPlateSave} />
    </div>
</div>

<div class="ds-grid two">
    <div class="ds-panel" style="--tone:52, 199, 120">
        <div class="ds-panel__head">
            <div class="ds-tile__icon"><Icon name="phone" /></div>
            <div>
                <div class="ds-panel__title">Номер SIM-карты</div>
                <div class="ds-panel__sub">Чем короче номер — тем он эксклюзивнее</div>
            </div>
        </div>
        <div class="ds-plate phone">
            <span class="ds-plate__tag"><Icon name="phone" /></span>
            <input class="ds-plate__input" type="text" placeholder="777" bind:value={sim} maxlength="9" spellcheck="false"
                on:input={() => sim = String(sim).replace(/\D+/g, "")} />
        </div>
        <div class="ds-panel__meta">
            {#if sim}<span class="ds-badge {RARITY[simData[2]]}">{simData[2]}</span>{/if}
            <span class="ds-muted">Номер не должен начинаться с 0</span>
        </div>
        <div class="ds-card__foot">
            {#if sim}<Price price={simData[0]} currency={simData[1]} size="lg" />{:else}<span class="ds-muted">Введите номер, чтобы узнать цену</span>{/if}
            <button class="ds-btn primary" disabled={!sim} on:click={onBuySim}>Купить</button>
        </div>
    </div>
</div>
