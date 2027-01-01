<script>
    // Банкомат — макет Claude Design Atm.dc.html (стили atm-ds.scss). Сервер ведёт сценарий по шагам (MoneySystem/Bank.cs):
    //   atmCB(1, n): 0 внести, 1 снять, 2 налог дома, 3 налог бизнеса (→ atmOpenBiz: список), 4 перевод; atmCB(1, -1) — выйти;
    //   atmCB(2, 0) — назад в меню (сервер заново шлёт setatm со счётом игрока); atmCB(3, i) — выбран бизнес i;
    //   window.atm.open([type, subdata, placeholder]): 1 меню, 2 ввод (subdata «баланс/максимум$» для налога), 3 список бизнесов;
    //   atmVal(число) — сумма или номер счёта. Перевод: счёт → atmOpen «Сумма для перевода» → сумма → окно подтверждения.
    // Клиент пропускает atmVal чаще раза в секунду — второй шаг перевода отправляется с задержкой.
    import { executeClient } from 'api/rage'
    import { format } from 'api/formatter'
    import { charBankMoney, charMoney } from 'store/chars';
    import { accountVip } from 'store/account';
    import { onDestroy } from 'svelte';
    import '@/ui/ds/tokens.css';
    import './atm-icons.css';
    import './atm-ds.scss';

    export let viewData;

    let tab = "balance";     // balance | deposit | withdraw | transfer | tax
    let taxKind = "";        // house | biz
    let bizList = [];        // названия бизнесов игрока
    let bizIdx = -1;
    let step = "";           // input — сервер ждёт сумму
    let placeholder = "";
    let taxBal = 0, taxMax = 0;
    let amount = "", account = "";
    let touched = false, sent = "", sentN = 0;
    let pendingTransfer = 0, transferTimer = 0;

    $: number = viewData && viewData.number;
    $: holder = viewData && viewData.holder;
    const D = (n) => `${format ("money", Math.round (Number (n) || 0))} $`;

    window.atm = {
        open: (data) => {
            const type = Number (data[0]);
            if (type === 1) { step = ""; return; }
            if (type === 3) { bizList = Array.isArray (data[1]) ? data[1] : []; step = "biz"; return; }
            // type 2 — ввод
            placeholder = String (data[2] || "");
            const sub = String (data[1] || "");
            if (sub.indexOf ("/") > 0) { const [b, m] = sub.replace ("$", "").split ("/"); taxBal = Number (b) || 0; taxMax = Number (m) || 0; }
            step = "input";
            if (placeholder === "Сумма для перевода" && pendingTransfer > 0) {
                const n = pendingTransfer; pendingTransfer = 0;
                clearTimeout (transferTimer);
                transferTimer = setTimeout (() => executeClient ('atmVal', n), 1100);
            }
        },
        reset: () => { step = ""; },
    };
    onDestroy (() => clearTimeout (transferTimer));

    const MENU = { deposit: 0, withdraw: 1, transfer: 4 };
    const go = (t, kind = "") => {
        // уходим из налога — вернуть сервер в меню (он заменил заголовок на счёт имущества)
        if (tab === "tax" && taxKind && (t !== "tax" || kind !== taxKind)) executeClient ("atmCB", 2, 0);
        tab = t; taxKind = kind; amount = ""; account = ""; touched = false; sent = ""; step = ""; bizIdx = -1; taxBal = 0; taxMax = 0;
        if (MENU[t] !== undefined) executeClient ("atmCB", 1, MENU[t]);
        else if (t === "tax" && kind === "house") executeClient ("atmCB", 1, 2);
        else if (t === "tax" && kind === "biz") executeClient ("atmCB", 1, 3);
    };
    const pickBiz = (i) => { bizIdx = i; executeClient ("atmCB", 3, i); };
    const close = () => executeClient ("atmCB", 1, -1);

    $: n = Number (String (amount).replace (/\D/g, "")) || 0;
    $: src = tab === "withdraw" || tab === "transfer" ? $charBankMoney : $charMoney;
    $: aErr = !n ? "Введите сумму" : n > src ? (tab === "withdraw" || tab === "transfer" ? `На счёте только ${D ($charBankMoney)}` : `При себе только ${D ($charMoney)}`) : (tab === "tax" && taxMax && n > Math.max (0, taxMax - taxBal)) ? `Можно внести не больше ${D (Math.max (0, taxMax - taxBal))}` : "";
    $: accOk = /^\d+$/.test (account) && Number (account) > 0;

    // Налог: максимум = налог за 7/14/21/28 дней по VIP; в час = максимум / (24 × дней)
    $: maxDays = [7, 7, 14, 21, 28, 28][Number ($accountVip) || 0] || 7;
    $: perHour = taxMax ? taxMax / (24 * maxDays) : 0;
    $: hoursLeft = perHour ? Math.floor (taxBal / perHour) : 0;
    $: leftText = !perHour ? "" : hoursLeft >= 24 ? `хватит на ${Math.floor (hoursLeft / 24)} дн ${hoursLeft % 24} ч` : `хватит на ${hoursLeft} ч`;
    const topTo = (d) => Math.max (0, Math.ceil (perHour * 24 * d - taxBal));

    const setAmt = (v) => { amount = v ? format ("money", v) : ""; };
    const onAmt = (e) => { const v = e.target.value.replace (/\D/g, "").slice (0, 9); setAmt (Number (v)); };
    const onAcc = (e) => { account = e.target.value.replace (/\D/g, "").slice (0, 10); };

    const submit = () => {
        touched = true;
        if (step !== "input") return;
        if (tab === "transfer") {
            if (!accOk || aErr) return;
            pendingTransfer = n;
            executeClient ('atmVal', Number (account));
            sent = "transfer"; sentN = n;
            return;
        }
        if (aErr) return;
        executeClient ('atmVal', n);
        sent = tab; sentN = n; amount = ""; touched = false;
    };
    const onKeyUp = (e) => { if (e.keyCode === 13) submit (); else if (e.keyCode === 27) close (); };

    const TITLE = { balance: "Баланс счёта", deposit: "Положить на счёт", withdraw: "Снять наличные", transfer: "Перевод на счёт игрока", tax: "Оплата налога" };
    const NAV = [["balance", "Баланс", "banknote"], ["withdraw", "Снять", "arrow-up-right"], ["deposit", "Положить", "hand-coins"], ["transfer", "Перевод", "users"], ["tax", "Налоги", "landmark"]];
</script>

<svelte:window on:keyup={onKeyUp} />

<div class="srv-ui atm-ds">
    <div class="aw" role="dialog" aria-label="Банкомат">
        <div class="as">
            <div class="abank"><span class="abank__i"><i class="ic ic-landmark" aria-hidden="true"></i></span><span><b>Банкомат</b><small>Fleeca · без комиссии</small></span></div>
            <div class="acard"><small>{tab === "tax" && taxKind ? 'Счёт налога' : 'Баланс счёта'}</small><b>{D (tab === "tax" && taxMax ? taxBal : $charBankMoney)}</b><span>{tab === "tax" && taxKind ? holder : `Счёт ${number} · ${holder}`}</span></div>
            <div class="anav2" role="tablist">
                {#each NAV as x}
                    <button type="button" class:is-on={tab === x[0]} on:click={() => x[0] === "tax" ? go ("tax", "") : go (x[0])} role="tab"><i class="ic ic-sm ic-{x[2]}" aria-hidden="true"></i><span>{x[1]}</span></button>
                {/each}
            </div>
            <div class="acash"><span>Наличные при себе</span><b>{D ($charMoney)}</b></div>
        </div>
        <div class="am">
            <div class="mh"><h2>{TITLE[tab]}</h2><button class="ax" type="button" on:click={close} aria-label="Закрыть (Esc)"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button></div>
            <div class="mb">
                {#if tab === "balance"}
                    <div class="akv"><span>На счёте</span><b class="m">{D ($charBankMoney)}</b><span>Наличные</span><b class="m">{D ($charMoney)}</b><span>Номер счёта</span><b>{number}</b><span>Владелец</span><b>{holder}</b></div>
                    <div class="hint">Переводы — без комиссии, только на личный счёт игрока и не чаще раза в 10 секунд. Налог за дом и бизнес — во вкладке «Налоги».</div>
                {:else if tab === "tax" && !taxKind}
                    <div class="hint" style="margin-bottom: 14px;">Налог списывается каждый час со счёта дома или бизнеса. Если деньги на счёте налога закончатся, имущество изымается. Пополнить можно вперёд: без VIP и Silver — до 7 дней, Gold — 14, Platinum — 21, Diamond — 28.</div>
                    <div class="apick">
                        <button type="button" on:click={() => go ("tax", "house")}><i class="ic ic-landmark" aria-hidden="true"></i><span><b>Дом</b><small>налог за недвижимость</small></span></button>
                        <button type="button" on:click={() => go ("tax", "biz")}><i class="ic ic-shopping-bag" aria-hidden="true"></i><span><b>Бизнес</b><small>налог за бизнес</small></span></button>
                    </div>
                {:else if tab === "tax" && taxKind === "biz" && step === "biz"}
                    <div class="lbl"><span>Выберите бизнес</span></div>
                    {#each bizList as b, i}<button class="aop aop--btn" type="button" on:click={() => pickBiz (i)}><i class="ic ic-sm ic-shopping-bag" aria-hidden="true"></i><span class="aop__m">{b}</span></button>{/each}
                {:else if step !== "input"}
                    <div class="sk"></div><div class="sk"></div><div class="sk" style="height: 120px;"></div>
                {:else}
                    {#if sent && tab !== "transfer"}
                        <div class="aok"><i class="ic ic-sm ic-circle-check" aria-hidden="true"></i><span>{sent === "withdraw" ? `Снято ${D (sentN)}` : sent === "deposit" ? `Зачислено ${D (sentN)}` : `Счёт налога пополнен на ${D (sentN)}`}</span></div>
                    {/if}
                    {#if tab === "tax"}
                        <div class="aprop">
                            <div class="aprop__h"><i class="ic ic-{taxKind === 'house' ? 'landmark' : 'shopping-bag'}" aria-hidden="true"></i><b>{holder}</b><span class="left" class:ok={hoursLeft >= 24} class:warn={hoursLeft < 24 && hoursLeft >= 3} class:bad={hoursLeft < 3}>{leftText}</span></div>
                            <div class="adays">{#each [7, 14, 21, 28] as d}<button type="button" disabled={d > maxDays || topTo (d) <= 0} on:click={() => setAmt (topTo (d))}>{#if d > maxDays}<i class="ic ic-sm ic-lock" aria-hidden="true"></i>{/if}<span>{d} дн{topTo (d) > 0 && d <= maxDays ? ` · ${D (topTo (d))}` : ''}</span></button>{/each}</div>
                        </div>
                    {/if}
                    {#if tab === "transfer"}
                        <div class="lbl"><span>Счёт получателя</span><small>только личный счёт игрока</small></div>
                        <input class="inp" class:is-bad={touched && !accOk} type="text" value={account} on:input={onAcc} placeholder="Например, 248163" aria-label="Счёт получателя">
                        {#if touched && !accOk}<div class="err">Введите номер счёта цифрами</div>{/if}
                    {/if}
                    <div class="lbl"><span>Сумма{tab === "tax" || tab === "deposit" ? ' наличными' : ''}</span><small>{tab === "withdraw" || tab === "transfer" ? `на счёте: ${D ($charBankMoney)}` : `при себе: ${D ($charMoney)}`}</small></div>
                    <div class="amt"><input type="text" class:is-bad={touched && aErr} value={amount} on:input={onAmt} placeholder="0" aria-label="Сумма"><span>$</span></div>
                    {#if touched && aErr}<div class="err">{aErr}</div>{/if}
                    {#if tab !== "tax"}
                        <div class="qk">{#each [1000, 5000, 10000, 50000] as q}<button type="button" on:click={() => setAmt (q)}>{format ("money", q)}</button>{/each}<button type="button" on:click={() => setAmt (src)}>Всё</button></div>
                    {/if}
                    <div class="akv"><span>{tab === "deposit" ? 'На счёте после операции' : tab === "tax" ? 'Наличных останется' : 'Останется на счёте'}</span><b class="m">{D (Math.max (0, tab === "deposit" ? $charBankMoney + n : tab === "tax" ? $charMoney - n : $charBankMoney - n))}</b></div>
                {/if}
            </div>
            {#if step === "input"}
                <div class="mf">
                    <span class="hint">{tab === "transfer" ? 'Без комиссии · не чаще раза в 10 секунд · перед переводом попросим подтвердить' : tab === "tax" ? 'Вносится наличными на счёт налога' : 'Банкомат Fleeca · без комиссии'}</span>
                    <button class="abtn2 abtn2--pri" type="button" on:click={submit}>{tab === "withdraw" ? 'Снять' : tab === "deposit" ? 'Положить' : tab === "transfer" ? (sent === "transfer" ? 'Ждём подтверждения…' : 'Перевести') : 'Пополнить счёт налога'}</button>
                </div>
            {/if}
        </div>
    </div>
</div>
