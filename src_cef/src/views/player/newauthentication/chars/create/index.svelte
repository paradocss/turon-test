<script>
    // Создание персонажа — оболочка по макету Claude Design CharCreate.dc.html (стили create-ds.scss):
    // шаги слева, панель настроек справа, «Назад / Далее», последний шаг — имя и «Создать персонажа».
    // Внутри шагов — прежние блоки (Info / Characteristics / Appearance / Clothes) и прежний store/customization.
    // Клиент: client.characters.customization.create(slot, имя, фамилия, пол); ошибка — cef.customization.error(text).
    export let isSendCreator = false;
    import { executeClient } from 'api/rage'
    import { gender, FirstName, LastName, updateGender, updateFirstName, updateLastName } from 'store/customization';
    import { selectIndex } from './../store.js';
    import Appearance from './elements/appearance/index.svelte';
    import Characteristics from './elements/characteristics/index.svelte';
    import Info from './elements/info/index.svelte';
    import Clothes from './elements/clothes/index.svelte';
    import CreateNewCustomization from 'store/random/index.js'
    import { validate } from 'api/validation';
    import { onDestroy } from 'svelte'
    import './create-ds.scss';

    const STEPS = [
        { k: "sex", t: "Пол и родители", el: Info, tip: "Сходство сдвигает лицо к матери или отцу, тон кожи — отдельно." },
        { k: "face", t: "Лицо", el: Characteristics, tip: "Небольшие отклонения от середины выглядят естественнее крайних значений." },
        { k: "look", t: "Волосы и черты", el: Appearance, tip: "Причёску и цвет волос потом можно поменять в барбершопе." },
        { k: "cloth", t: "Одежда", el: Clothes, tip: "Стартовый комплект. Новую одежду купите в магазинах Binco и Suburban." },
        { k: "name", t: "Имя", el: null, tip: "Имя и фамилия — латиницей, с заглавной буквы. Сменить их потом можно только за UZC." },
    ];
    let si = 0;
    $: step = STEPS[si];
    const go = (i) => { si = i; executeClient ("client.characters.customization.updateCam", "hat"); };

    const MouseUse = (toggled) => executeClient ("client.camera.toggled", toggled);

    // ── Имя ──
    let fn = "", ln = "", touched = false;
    FirstName.subscribe ((v) => fn = v || "");
    LastName.subscribe ((v) => ln = v || "");
    const onFn = (e) => { fn = e.target.value; updateFirstName (fn); };
    const onLn = (e) => { ln = e.target.value; updateLastName (ln); };
    $: fCheck = validate ("name", fn);
    $: lCheck = validate ("surname", ln);

    let isCreate = false, serverErr = "";
    const onCreate = () => {
        if (isCreate) return;
        if (!isSendCreator) {
            if (!fCheck.valid || !lCheck.valid) { touched = true; si = STEPS.length - 1; return; }
        }
        isCreate = true; serverErr = "";
        executeClient ('client.characters.customization.create', $selectIndex, fn, ln, $gender);
    };
    const onError = (text) => { isCreate = false; serverErr = text; si = STEPS.length - 1; window.notificationAdd (4, 9, text, 3000); };
    window.events.addEvent ("cef.customization.error", onError);
    onDestroy (() => window.events.removeEvent ("cef.customization.error", onError));

    const next = () => { if (si < STEPS.length - 1) go (si + 1); else onCreate (); };
    const back = () => { if (si > 0) go (si - 1); };

    let randomAsk = false;
    const doRandom = () => { CreateNewCustomization ($gender); randomAsk = false; };

    const onKeyUp = (event) => {
        if (event.target && event.target.tagName === "INPUT" && event.keyCode !== 13) return;
        if (event.keyCode === 13) next ();
    };
</script>

<svelte:window on:keyup={onKeyUp} />

<div class="srv-ui cc-ds">
    <!-- Шаги -->
    <nav class="cc-steps" on:mouseenter={() => MouseUse (false)} on:mouseleave={() => MouseUse (true)}>
        <div class="cc-steps__h">Создание персонажа</div>
        {#each STEPS as s, i}
            <button class="cc-step" class:is-on={i === si} class:is-done={i < si} type="button" on:click={() => go (i)}>
                <b>{i < si ? '✓' : i + 1}</b><span>{s.t}</span>
            </button>
        {/each}
        <button class="cc-rand" type="button" on:click={() => randomAsk = true}>Случайная внешность</button>
    </nav>

    <!-- Панель шага -->
    <section class="cc-pan" on:mouseenter={() => MouseUse (false)} on:mouseleave={() => MouseUse (true)}>
        <div class="cc-pan__h"><span class="cc-pan__n">Шаг {si + 1} из {STEPS.length}</span><span class="cc-pan__t">{step.t}</span></div>
        <div class="cc-pan__b">
            {#if step.k === "sex"}
                <div class="cc-sex">
                    <button type="button" class:is-on={$gender} on:click={() => updateGender ($selectIndex, true)}>Мужчина</button>
                    <button type="button" class:is-on={!$gender} on:click={() => updateGender ($selectIndex, false)}>Женщина</button>
                </div>
            {/if}
            {#if step.el}
                <svelte:component this={step.el} />
            {:else}
                <div class="cc-f">
                    <label>Имя</label>
                    <input class:is-bad={touched && !fCheck.valid} class:is-ok={fn && fCheck.valid} type="text" value={fn} on:input={onFn} placeholder="Например, Jasur" maxlength="25" aria-label="Имя">
                    {#if touched && !fCheck.valid}<div class="cc-err">{fCheck.text}</div>{/if}
                </div>
                <div class="cc-f">
                    <label>Фамилия</label>
                    <input class:is-bad={touched && !lCheck.valid} class:is-ok={ln && lCheck.valid} type="text" value={ln} on:input={onLn} placeholder="Например, Tursunov" maxlength="25" aria-label="Фамилия">
                    {#if touched && !lCheck.valid}<div class="cc-err">{lCheck.text}</div>{/if}
                </div>
                <div class="cc-sum"><span>В игре вас будут звать</span><b>{fn || 'Имя'}_{ln || 'Фамилия'}</b><small>{$gender ? 'Мужчина' : 'Женщина'}</small></div>
                {#if serverErr}<div class="cc-err cc-err--box">{serverErr}</div>{/if}
            {/if}
        </div>
        <div class="cc-tip">{step.tip}</div>
        <div class="cc-pan__f">
            <button class="cc-btn" type="button" disabled={si === 0 || isCreate} on:click={back}>Назад</button>
            <button class="cc-btn cc-btn--pri" type="button" disabled={isCreate} on:click={next}>
                {#if isCreate}<span class="cc-spin" aria-hidden="true"></span>{/if}
                <span>{isCreate ? 'Создаём персонажа…' : si === STEPS.length - 1 ? 'Создать персонажа' : 'Далее · ' + STEPS[si + 1].t}</span>
            </button>
        </div>
    </section>

    {#if randomAsk}
        <div class="cc-ov" on:mouseenter={() => MouseUse (false)}>
            <div class="cc-md" role="dialog" aria-label="Случайная внешность">
                <h2>Случайная внешность?</h2>
                <p>Родители, лицо, причёска и одежда будут выбраны случайно. Текущие настройки пропадут.</p>
                <div class="cc-md__f"><button class="cc-btn" type="button" on:click={() => randomAsk = false}>Отмена</button><button class="cc-btn cc-btn--pri" type="button" on:click={doRandom}>Сгенерировать</button></div>
            </div>
        </div>
    {/if}
</div>
