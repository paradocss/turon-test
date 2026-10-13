<script>
    // Магазин · Обмен UZC на $ (макет ShopCurrency.dc.html). Курс с сервера (serverDonateDoubleConvert × 10,
    // settings/donationsSettings.json → Convert), обмен — client.donate.change(amount), деньги наличными.
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { accountRedbucks } from 'store/account';
    import { serverDonateDoubleConvert } from 'store/server';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';

    const ds = getContext("donate");

    $: rate = Math.round(10 * ($serverDonateDoubleConvert || 0));
    $: balance = $accountRedbucks || 0;

    const digits = (v, max) => String(v == null ? "" : v).replace(/[^0-9]/g, "").replace(/^0+(?=\d)/, "").slice(0, max);
    let src = "rb";
    let rbRaw = "100";
    let usdRaw = "";
    let confirming = false;
    $: rb = src === "usd" ? (rate ? Math.ceil((parseInt(usdRaw, 10) || 0) / rate) : 0) : (parseInt(rbRaw, 10) || 0);
    $: rbShown = src === "usd" ? (rb ? String(rb) : "") : rbRaw;
    $: usdShown = src === "usd" ? usdRaw : (rb ? String(rb * rate) : "");
    $: get = rb * rate;
    $: left = balance - rb;
    $: lack = rb > 0 && left < 0;
    $: typed = src === "usd" ? (parseInt(usdRaw, 10) || 0) : 0;
    $: hint = src === "usd" && typed && get !== typed ? `Обмен идёт в целых ${DONATE}: за ${fmt(rb)} ${DONATE} вы получите ${fmt(get)} $` : "";
    $: if (lack || rb < 1) confirming = false;

    const PRESETS = [10, 50, 100, 500];
    const buy = () => {
        if (rb < 1 || lack || !rate) return;
        if (!confirming) { confirming = true; return; }
        confirming = false;
        executeClient("client.donate.change", rb);
    };
</script>

<div class="mm-scr mm-scr--ShopCurrency">
<div class="win-body">
    {#if !rate}
        <div style="flex: 1; display: flex; align-items: center; justify-content: center;">
            <div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-triangle-alert" aria-hidden="true"></i></div><p class="ui-empty__title">Курс ещё не получен</p><p class="ui-empty__text">Курс обмена приходит с сервера. Без него обмен недоступен — откройте раздел чуть позже.</p></div>
        </div>
    {:else}
        <section class="win-col" style="gap: calc(1 * var(--srv-rem));">
            <div><h2 class="mm-h2" style="font-size: calc(1.375 * var(--srv-rem));">Обмен {DONATE} на игровые $</h2><div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem)); margin-top: calc(0.125 * var(--srv-rem));">Любая сумма от 1 {DONATE}. Деньги выдаются наличными на руки сразу после обмена.</div></div>

            <div class="tile xc">
                <div class="xrow">
                    <label class="xf"><span class="xf__label">Отдаёте</span><span class="xin is-rb" class:is-bad={lack}><i class="ic ic-lg ic-gem" aria-hidden="true"></i><input type="text" placeholder="0" aria-label={"Сумма в " + DONATE} value={rbShown} on:input={(e) => { src = "rb"; rbRaw = digits(e.target.value, 7); confirming = false; }}><span class="xin__cur">{DONATE}</span></span></label>
                    <span class="xmid"><i class="ic ic-lg ic-chevron-right" aria-hidden="true"></i></span>
                    <label class="xf"><span class="xf__label">Получите наличными</span><span class="xin is-usd"><i class="ic ic-lg ic-banknote" aria-hidden="true"></i><input type="text" placeholder="0" aria-label="Сумма в $" value={usdShown} on:input={(e) => { src = "usd"; usdRaw = digits(e.target.value, 10); confirming = false; }}><span class="xin__cur">$</span></span></label>
                </div>
                <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
                    <div class="pre">
                        {#each PRESETS as v}<button class="chip" class:is-selected={rb === v} type="button" on:click={() => { src = "rb"; rbRaw = String(v); confirming = false; }}><i class="ic ic-sm ic-gem" aria-hidden="true"></i><span>{fmt(v)}</span></button>{/each}
                        <button class="chip" class:is-selected={rb === balance && balance > 0} type="button" on:click={() => { src = "rb"; rbRaw = String(balance); confirming = false; }}><span>Всё</span></button>
                    </div>
                    <div class="rate"><i class="ic ic-sm ic-refresh-cw" aria-hidden="true" style="color: var(--text-muted);"></i><b>1 {DONATE} = {fmt(rate)} $</b></div>
                </div>
                {#if hint}<div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">{hint}</div>{/if}
                {#if lack}<div class="err"><i class="ic ic-sm ic-triangle-alert" aria-hidden="true"></i><span style="flex: 1;">Недостаточно {DONATE}: на счёте {fmt(balance)} {DONATE}, не хватает {fmt(-left)} {DONATE}</span><button class="ui-btn ui-btn--donate ui-btn--s" type="button" on:click={ds.openTopup}>Пополнить {DONATE}</button></div>{/if}
            </div>

            <div class="facts">
                <div class="fact"><i class="ic ic-wallet" aria-hidden="true"></i><span><b>Наличными на руки</b>Деньги не идут на банковский счёт — они сразу у персонажа.</span></div>
                <div class="fact"><i class="ic ic-message-square" aria-hidden="true"></i><span><b>SMS о зачислении</b>После обмена на телефон придёт сообщение с суммой.</span></div>
                <div class="fact"><i class="ic ic-info" aria-hidden="true"></i><span><b>Курс задаёт сервер</b>Бонусов за объём нет: курс одинаковый для любой суммы.</span></div>
            </div>
        </section>

        <aside class="tile" style="width: calc(26 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem)); padding: calc(1.5 * var(--srv-rem));">
            <div class="tile__k"><i class="ic ic-receipt" aria-hidden="true"></i>Ваш обмен</div>
            <div class="kv" style="margin-top: calc(0.5 * var(--srv-rem));"><span>На счёте</span><span>{fmt(balance)} {DONATE}</span></div>
            <div style="display: flex; justify-content: space-between; align-items: baseline; padding: calc(0.75 * var(--srv-rem)) 0 calc(0.25 * var(--srv-rem));"><span class="t-secondary">Отдаёте</span><span class="mid" style="color: var(--donate);">{fmt(rb)} {DONATE}</span></div>
            <div class="kv"><span>По курсу</span><span>1 {DONATE} = {fmt(rate)} $</span></div>
            <div style="padding: calc(0.875 * var(--srv-rem)) 0 calc(0.25 * var(--srv-rem));"><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Получите наличными</div><div class="big" style="font-size: calc(2.25 * var(--srv-rem)); color: var(--money);">{fmt(get)} $</div></div>
            <div class="kv"><span>Останется {DONATE}</span><span style="color: {lack ? 'var(--danger)' : 'var(--text-primary)'};">{lack ? "не хватает " + fmt(-left) + " " + DONATE : fmt(left) + " " + DONATE}</span></div>
            <span style="flex: 1;"></span>
            {#if confirming}<div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem)); text-align: center;">Спишем {fmt(rb)} {DONATE} и выдадим {fmt(get)} $ наличными. Отменить обмен нельзя.</div>{/if}
            <button class="ui-btn ui-btn--{lack || rb < 1 ? 'secondary' : (confirming ? 'donate' : 'primary')} ui-btn--l" type="button" disabled={rb < 1 || lack} on:click={buy} style="width: 100%;">
                {rb < 1 ? `Введите сумму от 1 ${DONATE}` : lack ? `Недостаточно ${DONATE}` : confirming ? `Точно? Обменять ${fmt(rb)} ${DONATE}` : `Обменять ${fmt(rb)} ${DONATE}`}
            </button>
            {#if confirming}<button class="ui-btn ui-btn--ghost" type="button" on:click={() => confirming = false} style="width: 100%;">Отмена</button>{/if}
            <button class="ui-btn ui-btn--ghost" type="button" on:click={ds.openTopup} style="width: 100%;"><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Пополнить {DONATE}</span></button>
        </aside>
    {/if}
</div>
</div>
