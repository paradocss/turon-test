<script>
    // Подтверждение покупки (макеты Магазина: ShopPacks/ShopPremium, .ui-modal). Те же данные, что у старого
    // donate/ui/BuyModal: { title, icon, desc, perks[], rows[{k,v}], price, oldPrice, currency, confirmText, onConfirm }.
    // Не хватает UZC — окно «Недостаточно UZC» с переходом к пополнению.
    import { accountRedbucks } from 'store/account';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE, isDonateCurrency } from '@/ui/ds/currency.js';

    export let data;
    export let close;
    export let openTopup;

    $: currency = data.currency || DONATE;
    $: donate = isDonateCurrency(currency);
    $: lack = donate && Number(data.price) > ($accountRedbucks || 0);
    let busy = false;

    const confirm = () => {
        if (busy || lack) return;
        busy = true;
        const r = data.onConfirm && data.onConfirm();
        if (r === false) { busy = false; return; }
        close();
    };
</script>

<div class="amodal-wrap" style="z-index: 1000;" on:click|self={close}>
    {#if lack}
        <div class="ui-modal" role="alertdialog" style="width: calc(28 * var(--srv-rem));">
            <div class="ui-modal__icon ui-modal__icon--danger"><i class="ic ic-gem" aria-hidden="true"></i></div>
            <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Недостаточно {DONATE}</h2>
            <div class="ui-modal__body"><p style="margin: 0;">«{data.title}» стоит {fmt(data.price)} {DONATE}, на счёте {fmt($accountRedbucks || 0)} {DONATE}. Не хватает {fmt(data.price - ($accountRedbucks || 0))} {DONATE}.</p></div>
            <div class="ui-modal__foot">
                <button class="ui-btn ui-btn--ghost" type="button" on:click={close}>Закрыть</button>
                <button class="ui-btn ui-btn--donate" type="button" on:click={() => { close(); openTopup(); }}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Пополнить</span></button>
            </div>
        </div>
    {:else}
        <div class="ui-modal" role="dialog" style="width: calc(32 * var(--srv-rem));">
            <div class="ui-modal__icon"><i class="ic ic-{data.icon || 'gift'}" aria-hidden="true"></i></div>
            <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">{data.title}</h2>
            <div class="ui-modal__body">
                {#if data.desc}<p class="t-secondary" style="margin: 0 0 calc(0.75 * var(--srv-rem));">{data.desc}</p>{/if}
                {#each (data.rows || []) as r}<div class="kv"><span>{r.k}</span><span>{r.v}</span></div>{/each}
                {#each (data.perks || []) as p}<div class="kv"><span><i class="ic ic-sm ic-check" aria-hidden="true" style="color: var(--success); margin-right: calc(0.375 * var(--srv-rem));"></i>{p}</span><span></span></div>{/each}
                <div style="display: flex; justify-content: space-between; align-items: center; margin-top: calc(0.875 * var(--srv-rem)); padding: calc(0.75 * var(--srv-rem)) calc(0.875 * var(--srv-rem)); border-radius: var(--radius-md); background: var(--surface-1);">
                    <span>К оплате</span>
                    <span style="display: flex; align-items: baseline; gap: calc(0.5 * var(--srv-rem));">
                        {#if data.oldPrice}<s class="t-muted" style="font-weight: 600;">{fmt(data.oldPrice)}</s>{/if}
                        <span class="ui-price {donate ? 'ui-price--donate' : 'ui-price--money'}" style="font-size: calc(1.25 * var(--srv-rem));">{#if donate}<i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{/if}{fmt(data.price)} {donate ? DONATE : currency}</span>
                    </span>
                </div>
                {#if donate}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">На счёте {fmt($accountRedbucks || 0)} {DONATE} · останется {fmt(($accountRedbucks || 0) - data.price)} {DONATE}.</div>{/if}
            </div>
            <div class="ui-modal__foot">
                <button class="ui-btn ui-btn--ghost" type="button" on:click={close}>Отмена</button>
                <button class="ui-btn ui-btn--donate" type="button" disabled={busy} on:click={confirm}><span>{data.confirmText || `Купить за ${fmt(data.price)} ${donate ? DONATE : currency}`}</span></button>
            </div>
        </div>
    {/if}
</div>
