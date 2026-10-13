<script>
    import { translateText } from 'lang'
    import { executeClient } from 'api/rage'
    import { format } from 'api/formatter'
    import { accountRedbucks } from 'store/account'
    import { serverDonatePrices } from 'store/server'
    import './main.scss'
    import logo from './images/logo-sapper.png'

    // Лимиты ставки (UZC) — из settings/donatePrices.json
    $: betMin = Number($serverDonatePrices.SapperBetMin) || 1;
    $: betMax = Number($serverDonatePrices.SapperBetMax) || 699;
    let inputCash = "10";


    let SlotListToggled = [
        [false, false, false, false, false], //0,
        [false, false, false, false, false], //1,
        [false, false, false, false, false], //2,
        [false, false, false, false, false], //3,
        [false, false, false, false, false], //4,
        [false, false, false, false, false], //5,
        [false, false, false, false, false], //6,
    ];

    let SlotToggled = [
        -1, //0,
        -1, //0,
        -1, //0,
        -1, //0,
        -1, //0,
        -1, //0,
        -1, //0,
    ];

    let SelectSlot = -1;
    
    // только для отображения, должно совпадать с SappeCoef на сервере
    const SlotListCoef = [
        1.1,
        1.2,
        1.4,
        1.6,
        2,
        2.5,
        3,
    ]

    // Поле и выигрыш считает сервер: здесь только отрисовка того, что он прислал
    const Rows = SlotListToggled.length;
    const Columns = 5;
    let IsGame = false;
    let IsPending = false;
    let CurrentWin = 0;
    let pendingTimer = null;

    const resetBoard = () => {
        SlotListToggled = SlotListToggled.map(items => items.map(() => false));
        SlotToggled = SlotToggled.map(() => -1);
    }

    const fillRow = (row, mineCol) => {
        SlotListToggled[row] = SlotListToggled[row].map((_, i) => i === mineCol ? 9 : true);
    }

    const onSlotUse = (sSlot, index) => {
        if (IsGame !== true || IsPending) return;
        else if (sSlot !== SelectSlot)
            return;
        IsPending = true;
        // сервер может отбросить клик (антифлуд) — не блокируем поле навсегда
        clearTimeout (pendingTimer);
        pendingTimer = setTimeout (() => IsPending = false, 1000);
        executeClient ("client.sapper.open", sSlot * Columns + index);
    }

	const onHandleInput = (value, num) => {
        value = Math.round(value.replace(/\D+/g, ""));
        if (value < 0) value = 0;
        else if (value > betMax) value = betMax;
        inputCash = value;
    }

    const onStartGame = () => {
        if (IsGame !== false || IsPending) return;
        else if (Number (inputCash) > Number ($accountRedbucks)) {
            inputCash = $accountRedbucks;
            window.notificationAdd(4, 9, `У Вас нет столько UZC!`, 3000);
            return;
        } else if (Number (inputCash) < betMin) {
            inputCash = betMin;
            window.notificationAdd(4, 9, `Минимальная ставка составляет ${format("money", betMin)} UZC`, 3000);
            return;
        } else if (Number (inputCash) > Number (betMax)) {
            inputCash = betMax;
            window.notificationAdd(4, 9, `Максимальная ставка составляет ${format("money", betMax)} UZC`, 3000);
            return;
        }
        executeClient ("client.sapper.start", Number (inputCash));
    }

    const startGame = (bet) => {
        resetBoard ();
        inputCash = bet;
        CurrentWin = 0;
        IsPending = false;
        IsGame = true;
        SelectSlot = 0;
        window.notificationAdd(4, 9, `Игра началась`, 3000);
    }

    const onSafe = (row, col, mineCol, opened, win) => {
        IsPending = false;
        if (row < 0 || row >= Rows) return;
        fillRow (row, mineCol);
        SlotToggled[row] = true;
        SelectSlot = opened;
        CurrentWin = win;
    }

    const onEnd = (result, win, mines, row, col) => {
        const mineList = String (mines).split(",").map(Number);
        for (let r = 0; r < Rows; r++) {
            if (SlotToggled[r] === -1 && mineList[r] >= 0)
                fillRow (r, mineList[r]);
        }
        if (result === 0 && row >= 0 && row < Rows) SlotToggled[row] = false;

        if (result === 0) window.notificationAdd(4, 9, `К сожалению, вы проиграли.`, 3000);
        else if (result === 1) window.notificationAdd(4, 9, `Игра закончилась, вы выиграли ${format("money", win)} UZC`, 3000);
        else window.notificationAdd(4, 9, `Ставка возвращена`, 3000);

        CurrentWin = result === 1 ? win : 0;
        IsGame = false;
        IsPending = false;
        SelectSlot = -1;
    }

    const onCashout = () => {
        if (IsGame !== true) return;
        executeClient ("client.sapper.cashout");
    }

    window.events.addEvent("cef.sapper.game", startGame);
    window.events.addEvent("cef.sapper.safe", onSafe);
    window.events.addEvent("cef.sapper.end", onEnd);
    import { onDestroy } from 'svelte'
    onDestroy(() => {
        clearTimeout (pendingTimer);
        // выход из окна с активной игрой = «Забрать» (сервер сам решит: выплата или возврат ставки)
        if (IsGame === true) executeClient ("client.sapper.cashout");
        window.events.removeEvent("cef.sapper.game", startGame);
        window.events.removeEvent("cef.sapper.safe", onSafe);
        window.events.removeEvent("cef.sapper.end", onEnd);
    });

    // Назад — во вкладку «Мини-игры» главного меню (меню на клиенте остаётся открытым)
    const onExit = () => {
        window.router.setView('MainMenu', { tab: "mini", sub: "" });
    }
</script>

<div id="sapper">
    <div class="game">
        <div class="box">

            <div class="content">
                <img src={logo} alt="" class="logoSapper" />

                <div class="title">{translateText('donate', 'Игра')} -<span>{translateText('donate', 'Сапёр')}</span></div>
                <p class="desc">{translateText('donate', 'Игра "Сапёр" - проверьте свою удачу, с каждым шагом двигаясь ко всё более крупному призу')}!</p>
                <div class="title rb">{translateText('donate', 'Ваш баланс')}: <span>{format("money", $accountRedbucks)} UZC</span></div>
                

                <div class="win">
                    <div class="n">{format("money", CurrentWin)} UZC</div>
                    <p>{translateText('donate', 'твой выигрыш')}</p>
                </div>

                <ul class="playZone">

                    {#each SlotListToggled as items, index}
                        <li class="group">
                            <div class="info" class:success={SlotToggled[index] === true} class:fail={SlotToggled[index] === false} class:half={SelectSlot === index}>
                                {SlotListCoef [index]}X
                            </div>
                            <ul class="items">
                                {#each items as slot, indexSlot}
                                    <li class:checked={slot === false}
                                        class:success={slot === true}
                                        class:mine={slot === 9} 
                                        on:click={() => onSlotUse (index, indexSlot)} />
                                {/each}
                            </ul>
                        </li>
                    {/each}             
                </ul>
                <div class="input">
                    <input disabled={IsGame !== false} class="rate" bind:value={inputCash} type="text" on:input={(event) => onHandleInput (event.target.value, 10)}>

                    {#if IsGame == false}
                    <div class="btn" on:click={onStartGame}>{translateText('donate', 'Играть')}</div>
                    {:else}                    
                    <div class="btn" on:click={onCashout}>{translateText('donate', 'Забрать')}</div>
                    {/if}
                    <div class="exit" on:click={onExit}>{translateText('donate', 'Выйти')}</div>
                </div>
            </div>

        </div>
    </div>
</div>