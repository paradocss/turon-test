<script>
    // Вход / регистрация / восстановление пароля — макет Claude Design Auth.dc.html (стили auth-ds.scss).
    // Клиент: client:OnSignInv2(login, pass), client:OnSignUpv2(login, mail, promo, pass1, pass2), restorepass(step, value),
    // cef.authentication.restoreStep(step), isSendEmailMessage(toggled). accountLogin: -1 — на этом Social Club аккаунта нет
    // (доступна только регистрация), иначе логин аккаунта (вход + восстановление). Ошибки сервер показывает уведомлениями.
    import { executeClient } from 'api/rage'
    import { addListernEvent } from 'api/functions'
    import { onMount, onDestroy } from 'svelte'
    import { isInput, isSend } from '@/views/player/newauthentication/store.js';
    import { accountLogin, accountIsSession } from 'store/account'
    import '@/ui/ds/tokens.css';
    import './auth-icons.css';
    import './auth-ds.scss';
    import logoUrl from '@/ui/ds/brand/logo.svg';

    let view = "login";          // login | register | restore
    let canLogin = true, canRegister = false;
    let busy = false, busyTimer = 0;
    let touched = false;
    let eye = false;

    let login = "", pass = "", mail = "", pass2 = "", promo = "", rules = false;
    let restoreStep = 0, restoreValue = "", restoreSent = false;
    let loginEl, passEl;

    accountLogin.subscribe((value) => {
        if (value == -99) return;
        if (value == -1 || value == "-1") { canLogin = false; canRegister = true; view = "register"; }
        else { canLogin = true; canRegister = false; view = "login"; login = String(value || ""); setTimeout(() => passEl && passEl.focus(), 50); }
    });

    addListernEvent ("isSendEmailMessage", (toggled) => isSend.set (toggled));

    const SetStep = (step) => { restoreStep = Number(step) === 1 ? 1 : 0; restoreValue = ""; restoreSent = false; busy = false; };
    onMount(() => window.events.addEvent("cef.authentication.restoreStep", SetStep));
    onDestroy(() => { window.events.removeEvent("cef.authentication.restoreStep", SetStep); clearTimeout(busyTimer); });

    // Проверки как в макете; окончательно проверяет сервер (ответ — уведомлением)
    $: lOk = /^[A-Za-z0-9]{3,32}$/.test(login) || (view === "login" && /^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(login));
    $: pOk = pass.length >= 6 || (view === "login" && pass.length > 0);
    $: mOk = /^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(mail);
    $: p2Ok = pass2.length > 0 && pass2 === pass;
    $: promoOk = !promo || /^[A-Z0-9_]{3,24}$/i.test(promo);
    $: formOk = view === "register" ? (lOk && pass.length >= 6 && mOk && p2Ok && rules && promoOk) : (lOk && pOk);
    $: lErr = !login ? "Введите логин" : !lOk ? (view === "register" ? "От 3 до 32 символов: латиница и цифры" : "Проверьте логин") : "";
    $: pErr = !pass ? "Введите пароль" : (view === "register" && pass.length < 6) ? "Не короче 6 символов" : "";

    const setBusy = () => { busy = true; clearTimeout(busyTimer); busyTimer = setTimeout(() => busy = false, 4000); };

    const submit = () => {
        if (busy || $accountLogin === -99) return;
        if (view === "restore") return submitRestore ();
        if (!formOk) { touched = true; return; }
        if (view === "login") {
            if ($accountIsSession) return;
            executeClient ("client:OnSignInv2", login, pass);
        } else {
            executeClient ('client:OnSignUpv2', login, mail, promo, pass, pass2);
        }
        setBusy ();
    };
    const submitRestore = () => {
        const v = restoreValue.trim();
        if (!v) { touched = true; return; }
        if (restoreStep === 0) { executeClient ('restorepass', 0, v); restoreSent = true; }
        else { if (v.length !== 6) { touched = true; return; } executeClient ('restorepass', 1, v); }
        setBusy ();
    };
    const go = (v) => { view = v; touched = false; busy = false; eye = false; if (v === "restore") { restoreStep = 0; restoreValue = ""; restoreSent = false; } };

    const onKeyUp = (event) => { if (event.keyCode === 13) submit (); };
    const focusIn = () => isInput.set(true);
    const focusOut = () => isInput.set(false);

    $: title = view === "register" ? "Регистрация" : view === "restore" ? "Восстановление" : "С возвращением";
    $: subtitle = view === "register" ? "Один аккаунт — до трёх персонажей" : view === "restore" ? (restoreStep === 0 ? "Введите логин — пришлём код на почту аккаунта" : "Введите 6 цифр из письма") : "Войдите, чтобы выбрать персонажа";
    $: goText = busy ? (view === "register" ? "Создаём аккаунт…" : view === "restore" ? "Отправляем…" : "Входим…") : (view === "register" ? "Зарегистрироваться" : view === "restore" ? (restoreStep === 0 ? "Получить код" : "Войти по коду") : "Войти");
</script>

<svelte:window on:keyup={onKeyUp} />

<div class="srv-ui au-ds">
    <div class="au__city" aria-hidden="true"></div>
    <div class="au__brand">
        <img src={logoUrl} alt="TURON UZ RP">
        <div class="au__tag">O'zbek roleplay serveri. Работа, бизнес, фракции и своя история на улицах Лос-Сантоса.</div>
        <div class="au__facts"><div><b>3</b><span>персонажа на аккаунт</span></div><div><b>8</b><span>работ для старта</span></div><div><b>24/7</b><span>поддержка</span></div></div>
    </div>

    <div class="card" role="dialog" aria-label="Вход на сервер">
        {#if $isSend}
            <div class="ok">
                <div class="ok__ic"><i class="ic ic-message-square" aria-hidden="true"></i></div>
                <div class="h">Проверьте почту</div>
                <div class="sub" style="margin: 0;">Мы отправили письмо на <b>{mail || 'вашу почту'}</b>. Подтвердите адрес, чтобы перейти к созданию персонажа.</div>
                <button class="lnk" type="button" on:click={() => isSend.set (false)}>Указал не ту почту</button>
            </div>
        {:else}
            <div class="tabs" role="tablist">
                {#if canLogin}<button type="button" class:is-on={view === "login" || view === "restore"} on:click={() => go("login")} role="tab">Вход</button>{/if}
                {#if canRegister}<button type="button" class:is-on={view === "register"} on:click={() => go("register")} role="tab">Регистрация</button>{/if}
            </div>
            <div class="h">{title}</div>
            <div class="sub">{subtitle}</div>

            {#if view === "restore"}
                <div class="f"><label><span>{restoreStep === 0 ? 'Логин' : 'Код из письма'}</span></label>
                    <div class="in" class:is-bad={touched && (!restoreValue || (restoreStep === 1 && restoreValue.length !== 6))}><i class="ic ic-sm ic-{restoreStep === 0 ? 'user' : 'lock'}" aria-hidden="true"></i>
                        <input type="text" bind:value={restoreValue} on:focus={focusIn} on:blur={focusOut} maxlength={restoreStep === 0 ? 50 : 6} placeholder={restoreStep === 0 ? 'Ваш логин' : '000000'} aria-label="Логин или код"></div>
                    {#if restoreSent && restoreStep === 0}<div class="hint">Если логин верный, письмо придёт в течение минуты.</div>{/if}
                </div>
                <div class="row"><button class="lnk" type="button" on:click={() => go("login")}>← Назад ко входу</button></div>
            {:else}
                <div class="f"><label><span>Логин</span><small>{view === "register" ? 'латиница и цифры, 3–32' : ''}</small></label>
                    <div class="in" class:is-bad={touched && lErr} class:is-ok={view === "register" && lOk}><i class="ic ic-sm ic-user" aria-hidden="true"></i>
                        <input type="text" bind:value={login} bind:this={loginEl} on:focus={focusIn} on:blur={focusOut} placeholder={view === "register" ? 'Например, jasur2005' : 'Логин или почта'} maxlength="50" aria-label="Логин"></div>
                    {#if touched && lErr}<div class="err">{lErr}</div>{/if}
                </div>
                {#if view === "register"}
                    <div class="f"><label><span>Почта</span><small>для восстановления доступа</small></label>
                        <div class="in" class:is-bad={touched && !mOk} class:is-ok={mOk}><i class="ic ic-sm ic-message-square" aria-hidden="true"></i>
                            <input type="text" bind:value={mail} on:focus={focusIn} on:blur={focusOut} placeholder="name@mail.uz" aria-label="Почта"></div>
                        {#if touched && !mOk}<div class="err">{mail ? 'Проверьте адрес почты' : 'Введите почту'}</div>{/if}
                    </div>
                {/if}
                <div class="f"><label><span>Пароль</span><small>{view === "register" ? 'не короче 6' : ''}</small></label>
                    <div class="in" class:is-bad={touched && pErr}><i class="ic ic-sm ic-lock" aria-hidden="true"></i>
                        {#if eye}<input type="text" bind:value={pass} on:focus={focusIn} on:blur={focusOut} placeholder="Пароль" aria-label="Пароль">
                        {:else}<input type="password" bind:value={pass} bind:this={passEl} on:focus={focusIn} on:blur={focusOut} placeholder="Пароль" aria-label="Пароль">{/if}
                        <button class="eye" type="button" on:click={() => eye = !eye} aria-label="Показать пароль"><i class="ic ic-sm ic-eye" aria-hidden="true"></i></button></div>
                    {#if touched && pErr}<div class="err">{pErr}</div>{/if}
                </div>
                {#if view === "register"}
                    <div class="f"><label><span>Повторите пароль</span></label>
                        <div class="in" class:is-bad={pass2.length > 0 && !p2Ok} class:is-ok={p2Ok}><i class="ic ic-sm ic-lock" aria-hidden="true"></i>
                            <input type={eye ? 'text' : 'password'} value={pass2} on:input={(e) => pass2 = e.target.value} on:focus={focusIn} on:blur={focusOut} placeholder="Ещё раз" aria-label="Повтор пароля"></div>
                        {#if pass2.length > 0 && !p2Ok}<div class="err">Пароли не совпадают</div>{/if}
                    </div>
                    <div class="f"><label><span>Промокод или реф-код</span><small>необязательно</small></label>
                        <div class="in" class:is-bad={!promoOk}><i class="ic ic-sm ic-gift" aria-hidden="true"></i>
                            <input type="text" value={promo} on:input={(e) => promo = e.target.value.toUpperCase()} on:focus={focusIn} on:blur={focusOut} placeholder="Например, TURON2026" maxlength="24" aria-label="Промокод"></div>
                        <div class="hint">{!promo ? 'Бонус за промокод начислится после создания персонажа' : promoOk ? 'Код проверим при регистрации' : 'Только латиница и цифры'}</div>
                    </div>
                {/if}
                <div class="row">
                    {#if view === "login"}
                        <span></span>
                        <button class="lnk" type="button" on:click={() => go("restore")}>Забыли пароль?</button>
                    {:else}
                        <button class="chk" class:is-on={rules} type="button" on:click={() => rules = !rules}><i><i class="ic ic-sm ic-circle-check" aria-hidden="true"></i></i><span>Принимаю правила сервера</span></button>
                    {/if}
                </div>
                {#if view === "register" && touched && !rules}<div class="err" style="margin: -10px 0 12px;">Нужно принять правила сервера</div>{/if}
            {/if}

            <button class="go" type="button" disabled={busy} on:click={submit}>{#if busy}<span class="spin" aria-hidden="true"></span>{/if}<span>{goText}</span></button>
            <div class="foot">{view === "register" ? 'Нажимая «Зарегистрироваться», вы принимаете правила сервера TURON UZ RP.' : view === "restore" ? 'Код придёт на почту, указанную при регистрации.' : 'Ошибки входа показываются уведомлением сверху.'}</div>
        {/if}
    </div>
    <div class="ver">TURON UZ RP · RAGE:MP</div>
</div>
