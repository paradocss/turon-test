<script>
    // Подтверждение покупки. Для дорогих позиций (>= 140 UZC) — второй шаг «Точно купить?» с задержкой 2 сек.
    import { onDestroy } from 'svelte';
    import { accountRedbucks } from 'store/account';
    import { charMoney } from 'store/chars';
    import Modal from './Modal.svelte';
    import Img from './Img.svelte';
    import Icon from './Icon.svelte';
    import Price from './Price.svelte';
    import { toast, trackPurchase } from './toast.js';
    import { DONATE, isDonateCurrency } from '@/ui/ds/currency.js';

    export let data;
    export let close;
    export let openTopup = null;

    const BIG = 140;
    let step = 1;
    let wait = 0;
    let timer = null;

    $: currency = data.currency || DONATE;
    $: balance = currency === "$" ? $charMoney : $accountRedbucks;
    $: insufficient = Number(balance) < Number(data.price);
    $: isBig = isDonateCurrency(currency) && data.price >= BIG;

    const proceed = () => {
        if (insufficient)
            return toast.error(currency === "$" ? "Недостаточно денег" : `Недостаточно ${DONATE} на балансе`);
        if (step === 1 && isBig) {
            step = 2;
            wait = 2;
            clearInterval(timer);
            timer = setInterval(() => { if (--wait <= 0) { wait = 0; clearInterval(timer); } }, 1000);
            return;
        }
        if (wait > 0) return;
        const res = data.onConfirm();
        if (res === false) return;
        if (isDonateCurrency(currency)) trackPurchase(data.title);
        toast.info("Запрос на покупку отправлен");
        close();
    };

    onDestroy(() => clearInterval(timer));
</script>

<Modal {close} width="calc(var(--u) * 760)">
    <div class="ds-buy" style="--tone:{data.tone || '255, 45, 85'}">
        <div class="ds-buy__media">
            <div class="ds-card__glow"></div>
            <Img src={data.img} alt={data.title} icon={data.icon || "image"} />
        </div>
        <div class="ds-buy__info">
            <div class="ds-eyebrow">{step === 1 ? "Подтверждение покупки" : "Последний шаг"}</div>
            <div class="ds-buy__title">{data.title}</div>
            {#if data.desc}<div class="ds-buy__desc">{data.desc}</div>{/if}
            {#if data.perks && data.perks.length}
                <div class="ds-buy__label">Что вы получите</div>
                <ul class="ds-perks scroll">
                    {#each data.perks as p}<li><Icon name="check" /><span>{p}</span></li>{/each}
                </ul>
            {/if}
            <div class="ds-buy__total">
                <span>Итого</span>
                <Price price={data.price} oldPrice={data.oldPrice} {currency} size="lg" />
            </div>
            {#if insufficient}
                <div class="ds-note error"><Icon name="alert" />Недостаточно средств: на балансе {balance || 0} {currency}</div>
            {:else if step === 2}
                <div class="ds-note warn"><Icon name="alert" />Точно купить? Покупка дорогая, отменить её будет нельзя.</div>
            {/if}
            <div class="ds-buy__actions">
                <button class="ds-btn ghost" on:click={close}>Отмена</button>
                {#if insufficient && isDonateCurrency(currency) && openTopup}
                    <button class="ds-btn primary" on:click={openTopup}>Пополнить</button>
                {:else}
                    <button class="ds-btn primary" class:confirm={step === 2} disabled={insufficient || wait > 0} on:click={proceed}>
                        {#if step === 2}
                            {wait > 0 ? `Точно купить? (${wait})` : "Да, купить"}
                        {:else}
                            {data.confirmText || "Купить"}
                        {/if}
                    </button>
                {/if}
            </div>
        </div>
    </div>
</Modal>
