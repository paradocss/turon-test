<script>
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { format } from 'api/formatter';
    import { accountRedbucks } from 'store/account';
    import { serverDonateDoubleConvert } from 'store/server';
    import Icon from '../../ui/Icon.svelte';
    import Coin from '../../ui/Coin.svelte';
    import { toast } from '../../ui/toast.js';

    const ds = getContext("donate");

    $: rate = Math.round(10 * $serverDonateDoubleConvert);

    let changeRbBtn = 10;
    let changeCashBtn = Math.round(changeRbBtn * Math.round(10 * $serverDonateDoubleConvert));

    const onHandleInputTransfer = (value, isRb = false) => {
        value = Math.round(String(value).replace(/\D+/g, ""));
        if (value < 0) value = 0;
        else if (!isRb && value > Math.round(999999 * rate)) value = Math.round(999999 * rate);
        else if (isRb && value > 999999) value = 999999;

        if (!isRb) {
            changeCashBtn = value;
            changeRbBtn = Math.round(value / rate);
            if (changeRbBtn < 0) changeRbBtn = 0;
        } else {
            changeCashBtn = Math.round(value * rate);
            changeRbBtn = value;
        }
    };

    const PRESETS = [100, 500, 1000, 5000];

    const onChange = () => {
        const amount = Number(changeRbBtn);
        if (!amount || amount <= 0) return toast.error("Укажите сумму обмена");
        if ($accountRedbucks < amount) return toast.error("Недостаточно UZC на балансе");
        ds.openBuy({
            title: "Обмен валюты",
            icon: "exchange",
            tone: "52, 199, 120",
            perks: [`${format("money", Math.round(amount * rate))} $ на руки`],
            price: amount,
            confirmText: "Обменять",
            onConfirm: () => executeClient("client.donate.change", amount),
        });
    };
</script>

<div class="ds-exchange" style="--tone:52, 199, 120">
    <div class="ds-exchange__row">
        <label class="ds-exfield">
            <span class="ds-exfield__label">Отдаёте</span>
            <span class="ds-exfield__box">
                <Coin />
                <input value={changeRbBtn} on:input={(e) => onHandleInputTransfer(e.target.value, true)} placeholder="10" />
                <span class="ds-exfield__cur">UZC</span>
            </span>
        </label>
        <div class="ds-exchange__swap"><Icon name="exchange" /></div>
        <label class="ds-exfield">
            <span class="ds-exfield__label">Получаете</span>
            <span class="ds-exfield__box">
                <span class="ds-dollar">$</span>
                <input value={changeCashBtn} on:input={(e) => onHandleInputTransfer(e.target.value)} placeholder="10" />
                <span class="ds-exfield__cur">USD</span>
            </span>
        </label>
    </div>
    <div class="ds-exchange__presets">
        {#each PRESETS as p}
            <button class="ds-count" class:active={Number(changeRbBtn) === p} on:click={() => onHandleInputTransfer(String(p), true)}>{format("money", p)} UZC</button>
        {/each}
        <button class="ds-count" on:click={() => onHandleInputTransfer(String($accountRedbucks || 0), true)}>Всё</button>
    </div>
    <div class="ds-exchange__foot">
        <div class="ds-exchange__rate"><Icon name="info" />Курс: 1 UZC = {rate} $</div>
        <button class="ds-btn primary lg" on:click={onChange}>Обменять</button>
    </div>
</div>
