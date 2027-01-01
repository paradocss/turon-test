<script>
    // Заправка — карточка в стиле дизайн-системы (как банкомат / магазины). События клиента прежние:
    // petrol(литры), petrol.full — полный бак, petrol.gov — за счёт государства (только служебный транспорт), closePetrol.
    // Цена за литр — у владельца АЗС (1–10 $), списывается наличными; итог и ошибки сервер показывает уведомлением.
    import { executeClient } from 'api/rage'
    import '@/ui/ds/tokens.css';
    import './petrol-icons.css';
    import './petrol-ds.scss';

    let input = "";
    let touched = false;

    window.petrol = {
        reset: () => { input = ""; touched = false; }
    }

    $: liters = parseInt (String (input).replace (/\D/g, "")) || 0;

    const setL = (n) => { input = String (n); };
    const onInput = (e) => { input = e.target.value.replace (/\D/g, "").slice (0, 3); };
    const gov = () => executeClient ('petrol.gov');
    const full = () => executeClient ('petrol.full');
    const yes = () => { touched = true; if (liters > 0) executeClient ('petrol', liters); };
    const no = () => executeClient ('closePetrol');

    const onKeyUp = (e) => { if (e.keyCode === 13) yes (); else if (e.keyCode === 27) no (); };
</script>

<svelte:window on:keyup={onKeyUp} />

<div class="srv-ui pt-ds">
    <div class="pt" role="dialog" aria-label="Заправка">
        <div class="pt__h">
            <span class="pt__i"><i class="ic ic-fuel" aria-hidden="true"></i></span>
            <div class="pt__t"><b>Заправка</b><small>Оплата наличными · цена за литр — у владельца АЗС</small></div>
            <button class="pt__x" type="button" on:click={no} aria-label="Закрыть (Esc)"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button>
        </div>
        <div class="pt__b">
            <div class="pt__lbl"><span>Сколько литров</span></div>
            <div class="pt__amt" class:is-bad={touched && !liters}><input type="text" value={input} on:input={onInput} placeholder="0" maxlength="3" aria-label="Литры"><span>л</span></div>
            {#if touched && !liters}<div class="pt__err">Введите количество литров</div>{/if}
            <div class="pt__qk">{#each [10, 20, 30, 50] as q}<button type="button" class:is-on={liters === q} on:click={() => setL (q)}>{q} л</button>{/each}</div>
            <button class="pt__full" type="button" on:click={full}><i class="ic ic-sm ic-fuel" aria-hidden="true"></i><span>Полный бак</span></button>
        </div>
        <div class="pt__f">
            <button class="pt__btn" type="button" on:click={gov} title="Только для служебного транспорта фракций"><i class="ic ic-sm ic-landmark" aria-hidden="true"></i><span>Гос. счёт</span></button>
            <button class="pt__btn pt__btn--pri" type="button" on:click={yes}><span>{liters ? `Заправить ${liters} л` : 'Заправить'}</span></button>
        </div>
        <div class="pt__k"><span><kbd>Enter</kbd>заправить</span><span><kbd>Esc</kbd>отмена</span><span>«Гос. счёт» — только служебный транспорт</span></div>
    </div>
</div>
