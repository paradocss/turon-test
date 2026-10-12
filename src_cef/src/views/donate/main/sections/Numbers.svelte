<script>
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { validate } from 'api/validation';
    import { accountRedbucks } from 'store/account';
    import { charMoney } from 'store/chars';
    import Icon from '../../ui/Icon.svelte';
    import Price from '../../ui/Price.svelte';
    import { toast } from '../../ui/toast.js';

    const ds = getContext("donate");

    // ---- Номер для транспорта (логика цены 1:1 с прежней) ----
    let plate = "";
    const getPlatePrice = (text) => {
        text = text.toLowerCase();
        if (text.match(/^([A-Za-z]{1,1})([0-9]{1,1})([0-9]{1,1})([0-9]{1,1})([A-Za-z]{1,1})$/)) {
            let coincidence = 0;
            for (let i = 1; i < 4; i++)
                for (let x = i + 1; x < 4; x++)
                    if (text[i] == text[x]) coincidence++;

            if (text[0] != text[4]) {
                if (coincidence == 0) return [500000, "$", "Обычный"];
                else if (coincidence == 1 && text[1] != text[3]) return [3000, "RB", "Редкий"];
                else if (coincidence == 1 && text[1] == text[3]) return [5000, "RB", "Уникальный"];
                else if (coincidence == 3) return [7500, "RB", "Уникальный"];
            } else if (text[0] == text[4]) {
                if (coincidence == 0) return [3000, "RB", "Редкий"];
                else if (coincidence == 1 && text[1] != text[3]) return [5000, "RB", "Уникальный"];
                else if (coincidence == 1 && text[1] == text[3]) return [7500, "RB", "Уникальный"];
                else if (coincidence == 3) return [10000, "RB", "Люкс"];
            }
        }
        return [30000, "RB", "Люкс"];
    };
    $: plateData = getPlatePrice(plate);

    const onBuyPlate = () => {
        const check = validate("vehicleNumber", plate);
        if (!check.valid) return toast.error(check.text);
        const data = getPlatePrice(plate);
        if (data[1] === "RB" && $accountRedbucks < data[0]) return toast.error("Недостаточно RB на балансе");
        if (data[1] === "$" && $charMoney < data[0]) return toast.error("Недостаточно денег");
        const number = plate;
        ds.openBuy({
            title: `Номер «${number.toUpperCase()}»`,
            icon: "car",
            tone: "64, 156, 255",
            desc: "Номер выдаётся как предмет в инвентарь.",
            perks: [`Редкость: ${data[2]}`],
            price: data[0],
            currency: data[1],
            onConfirm: () => {
                if (!window.loaderData.delay("donate.onBuy", 1.5)) return false;
                executeClient("client.donate.buyVehNumber", number);
            },
        });
    };

    // ---- Номер SIM (логика цены 1:1 с прежней) ----
    let sim = "";
    const getSimPrice = (text) => {
        text = Number(text);
        const length = text.toString().length;
        if (length == 1) return [50000, "RB", "Люкс"];
        else if (length == 2) return [40000, "RB", "Люкс"];
        else if (length == 3) return [30000, "RB", "Люкс"];
        else if (length == 4) return [20000, "RB", "Редкий"];
        else if (length == 5) return [15000, "RB", "Редкий"];
        else if (length == 6) return [10000, "RB", "Уникальный"];
        else if (length == 7) return [7500, "RB", "Уникальный"];
        else if (length == 8) return [5000, "RB", "Уникальный"];
        else if (length == 9) return [2500, "RB", "Обычный"];
        return [0, "RB", "Обычный"];
    };
    $: simData = getSimPrice(sim);

    const onBuySim = () => {
        const number = Number(sim);
        const check = validate("phonenumber", number);
        if (!check.valid) return toast.error(check.text);
        const data = getSimPrice(number);
        if (data[1] === "RB" && $accountRedbucks < data[0]) return toast.error("Недостаточно RB на балансе");
        ds.openBuy({
            title: `SIM-номер ${number}`,
            icon: "phone",
            tone: "52, 199, 120",
            desc: "Номер телефона выдаётся как предмет в инвентарь.",
            perks: [`Редкость: ${data[2]}`],
            price: data[0],
            onConfirm: () => {
                if (!window.loaderData.delay("donate.onBuy", 1.5)) return false;
                executeClient("client.donate.buySim", number);
            },
        });
    };

    const RARITY = { "Обычный": "", "Редкий": "blue", "Уникальный": "purple", "Люкс": "gold" };
</script>

<div class="ds-grid two">
    <div class="ds-panel" style="--tone:64, 156, 255">
        <div class="ds-panel__head">
            <div class="ds-tile__icon"><Icon name="car" /></div>
            <div>
                <div class="ds-panel__title">Номер для транспорта</div>
                <div class="ds-panel__sub">Соберите свой номер из латинских букв и цифр</div>
            </div>
        </div>
        <div class="ds-plate">
            <span class="ds-plate__tag">SA</span>
            <input class="ds-plate__input" type="text" placeholder="A777AA" bind:value={plate} maxlength="8" spellcheck="false" />
        </div>
        <div class="ds-panel__meta">
            {#if plate}<span class="ds-badge {RARITY[plateData[2]]}">{plateData[2]}</span>{/if}
            <span class="ds-muted">Цена зависит от количества символов и формата номера</span>
        </div>
        <div class="ds-card__foot">
            {#if plate}<Price price={plateData[0]} currency={plateData[1]} size="lg" />{:else}<span class="ds-muted">Введите номер, чтобы узнать цену</span>{/if}
            <button class="ds-btn primary" disabled={!plate} on:click={onBuyPlate}>Купить</button>
        </div>
    </div>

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
            {#if sim}<Price price={simData[0]} size="lg" />{:else}<span class="ds-muted">Введите номер, чтобы узнать цену</span>{/if}
            <button class="ds-btn primary" disabled={!sim} on:click={onBuySim}>Купить</button>
        </div>
    </div>
</div>
