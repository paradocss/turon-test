<script>
    // Магазин · Услуги (макет ShopServices.dc.html). Цены — settings/donatePrices.json (ChangeName, ChangeAppearance, Unwarn,
    // CharSlot); покупка — client.donate.buy.char(id, newName): 0 — имя, 1 — внешность, 2 — снять warn (сервер Donate.cs).
    // Слот персонажа покупается на экране выбора персонажа — здесь только цена и подсказка.
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { validate } from 'api/validation';
    import { serverDonatePrices } from 'store/server';
    import { accountRedbucks } from 'store/account';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';
    import { profile } from '../../data.js';

    const ds = getContext("donate");
    const don = (n) => `${fmt(n)} ${DONATE}`;
    const price = (key, def) => Number($serverDonatePrices && $serverDonatePrices[key]) > 0 ? Number($serverDonatePrices[key]) : def;
    $: pName = ($serverDonatePrices, price("ChangeName", 109));
    $: pLook = ($serverDonatePrices, price("ChangeAppearance", 139));
    $: pWarn = ($serverDonatePrices, price("Unwarn", 139));
    $: pSlot = ($serverDonatePrices, price("CharSlot", 139));
    $: balance = $accountRedbucks || 0;

    let first = "";
    let last = "";
    $: firstCheck = first ? validate("name", first) : null;
    $: lastCheck = last ? validate("surname", last) : null;
    $: nameOk = firstCheck && firstCheck.valid && lastCheck && lastCheck.valid;
    $: nameNote = !first && !last ? { cls: "", icon: "info", text: "Введите новое имя и фамилию" }
        : (firstCheck && !firstCheck.valid) ? { cls: "note--err", icon: "triangle-alert", text: firstCheck.text }
        : (lastCheck && !lastCheck.valid) ? { cls: "note--err", icon: "triangle-alert", text: lastCheck.text }
        : !last ? { cls: "", icon: "info", text: "Введите фамилию" }
        : { cls: "note--ok", icon: "circle-check", text: `Новое имя: ${first}_${last}` };

    $: warns = Number($profile.warns) || 0;

    const buy = (id, title, lead, cost, icon, newName = "") => {
        ds.openBuy({ title, icon, desc: lead, price: cost, onConfirm: () => executeClient("client.donate.buy.char", id, newName) });
    };
    const askName = () => { if (nameOk) buy(0, "Смена имени", `Персонаж станет ${first}_${last}. Знакомства сбросятся, инвентарь и статистика не изменятся.`, pName, "file-text", `${first}_${last}`); };
    const askLook = () => buy(1, "Смена внешности", "Сразу после покупки меню закроется и откроется редактор внешности. Инвентарь и татуировки сохранятся.", pLook, "user");
    const askWarn = () => { if (warns > 0) buy(2, "Снять предупреждение", `Будет снят 1 warn из ${warns}.`, pWarn, "shield"); };
</script>

<div class="mm-scr mm-scr--ShopServices">
<div class="win-body" style="flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
    <div style="flex: 1; min-height: 0; display: grid; grid-template-columns: 1fr 1fr; grid-template-rows: 1fr 1fr; gap: calc(1 * var(--srv-rem));">

        <section class="tile sv">
            <div class="sv__head"><span class="sv__ic"><i class="ic ic-file-text" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div class="sv__title">Смена имени</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Сейчас: {$profile.name || "—"}</div></div><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(pName)}</span></div>
            <div style="display: flex; gap: calc(0.75 * var(--srv-rem));">
                <label class="fld"><span class="fld__l">Имя</span><span class="ui-input-wrap" class:is-error={firstCheck && !firstCheck.valid}><input class="ui-input" type="text" maxlength="16" placeholder="Aziz" aria-label="Имя" bind:value={first}></span></label>
                <label class="fld"><span class="fld__l">Фамилия</span><span class="ui-input-wrap" class:is-error={lastCheck && !lastCheck.valid}><input class="ui-input" type="text" maxlength="16" placeholder="Rahimov" aria-label="Фамилия" bind:value={last}></span></label>
            </div>
            <div class="note {nameNote.cls}"><i class="ic ic-{nameNote.icon}" aria-hidden="true"></i><span>{nameNote.text}</span></div>
            <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Формат Имя_Фамилия: латиница, с заглавной буквы. После смены знакомства сбросятся — рукопожатия придётся собрать заново.</div>
            <div class="sv__foot"><span></span><button class="ui-btn ui-btn--{nameOk && balance >= pName ? 'donate' : 'secondary'}" type="button" disabled={!nameOk} on:click={askName}>{nameOk ? `Сменить за ${don(pName)}` : "Введите имя"}</button></div>
        </section>

        <section class="tile sv">
            <div class="sv__head"><span class="sv__ic"><i class="ic ic-user" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div class="sv__title">Смена внешности</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Лицо, причёска, черты — заново в редакторе персонажа</div></div><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(pLook)}</span></div>
            <div class="note"><i class="ic ic-scan-eye" aria-hidden="true" style="color: var(--accent);"></i><span>Сразу после покупки меню закроется и откроется редактор внешности.</span></div>
            <div class="note"><i class="ic ic-info" aria-hidden="true"></i><span>Недоступно в наручниках, в состоянии смерти, в тюрьме и в деморгане.</span></div>
            <div class="sv__foot"><span></span><button class="ui-btn ui-btn--{balance >= pLook ? 'donate' : 'secondary'}" type="button" on:click={askLook}>Открыть редактор за {don(pLook)}</button></div>
        </section>

        <section class="tile sv">
            <div class="sv__head"><span class="sv__ic"><i class="ic ic-shield-alert" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div class="sv__title">Снять предупреждение</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Один warn за покупку</div></div><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(pWarn)}</span></div>
            {#if warns > 0}
                <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(0.75 * var(--srv-rem)); padding: calc(0.75 * var(--srv-rem)) calc(0.875 * var(--srv-rem)); border-radius: var(--radius-md); background: var(--surface-2);"><span>У вас {warns} из 3 предупреждений</span><span class="pips">{#each [0, 1, 2] as i}<span class="pip" class:is-on={i < warns}></span>{/each}</span></div>
            {:else}
                <div class="note note--ok"><i class="ic ic-shield-check" aria-hidden="true"></i><span>{$profile.hasStats ? "У вас нет предупреждений — снимать нечего." : "Загружаем статистику…"}</span></div>
            {/if}
            <div class="note note--warn"><i class="ic ic-triangle-alert" aria-hidden="true"></i><span>3 warn — блокировка на 30 дней.</span></div>
            <div class="sv__foot"><span></span><button class="ui-btn ui-btn--{warns > 0 && balance >= pWarn ? 'donate' : 'secondary'}" type="button" disabled={warns < 1} on:click={askWarn}>{warns > 0 ? `Снять 1 warn за ${don(pWarn)}` : "Нет предупреждений"}</button></div>
        </section>

        <section class="tile sv">
            <div class="sv__head"><span class="sv__ic"><i class="ic ic-user-plus" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div class="sv__title">Слот персонажа</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Ещё один персонаж на аккаунте</div></div><span class="ui-price ui-price--donate" style="font-size: calc(1.25 * var(--srv-rem));"><i class="ic ic-gem" aria-hidden="true" style="margin-right: calc(0.375 * var(--srv-rem));"></i>{fmt(pSlot)}</span></div>
            <div class="note"><i class="ic ic-info" aria-hidden="true"></i><span>Слот покупается на экране выбора персонажа: выйдите из игры в меню персонажей и нажмите на закрытый слот.</span></div>
            <div class="sv__foot"><span></span><button class="ui-btn ui-btn--secondary" type="button" disabled>Покупка на экране персонажей</button></div>
        </section>
    </div>

    <div class="garage"><i class="ic ic-house" aria-hidden="true" style="color: var(--accent);"></i><span style="flex: 1;"><b>Улучшить гараж — в меню дома</b><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem)); display: block;">Места в гараже покупаются за {DONATE} в меню вашего дома («Улучшение гаража»), а не в магазине.</span></span></div>
</div>
</div>
