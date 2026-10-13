<script>
    // Мини-игры · Сапёр 7×5 (макет MiniGames.dc.html). Поле и выигрыш считает сервер (server.sapper.*), здесь — отрисовка
    // того, что он прислал: cef.sapper.game(bet) / cef.sapper.safe(row, col, mineCol, opened, win) / cef.sapper.end(...).
    // Логика та же, что в старом окне views/donate/sapper. Множители — только для показа, должны совпадать с SappeCoef.
    import { onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import { accountRedbucks } from 'store/account';
    import { serverDonatePrices } from 'store/server';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE } from '@/ui/ds/currency.js';

    const ROWS = 7, COLS = 5;
    const COEF = [1.1, 1.2, 1.4, 1.6, 2, 2.5, 3];
    const don = (n) => `${fmt(n)} ${DONATE}`;

    $: betMin = Number($serverDonatePrices && $serverDonatePrices.SapperBetMin) || 1;
    $: betMax = Number($serverDonatePrices && $serverDonatePrices.SapperBetMax) || 699;
    $: cap = Number($serverDonatePrices && $serverDonatePrices.SapperMaxPayout) || 0;
    $: balance = $accountRedbucks || 0;

    let bet = 10;
    let game = false;
    let pending = false;
    let pendingTimer = null;
    let cur = -1;            // ряд, который можно открыть
    let win = 0;
    let stake = 0;
    let result = null;       // null | 0 проигрыш | 1 выигрыш | 2 возврат
    let cells = [];          // [row][col]: "" | "open" | "mine" | "hit"
    let passed = [];         // [row]: true — ряд пройден
    let history = [];
    const reset = () => { cells = Array.from({ length: ROWS }, () => Array(COLS).fill("")); passed = Array(ROWS).fill(false); };
    reset();

    const fillRow = (row, mineCol, hit = -1) => {
        cells[row] = cells[row].map((_, i) => i === mineCol ? (i === hit ? "hit" : "mine") : (cells[row][i] || "open"));
    };

    const start = () => {
        if (game || pending) return;
        const b = Number(bet) || 0;
        if (b > balance) return window.notificationAdd && window.notificationAdd(4, 9, `У вас нет столько ${DONATE}`, 3000);
        if (b < betMin) { bet = betMin; return window.notificationAdd && window.notificationAdd(4, 9, `Минимальная ставка — ${don(betMin)}`, 3000); }
        if (b > betMax) { bet = betMax; return window.notificationAdd && window.notificationAdd(4, 9, `Максимальная ставка — ${don(betMax)}`, 3000); }
        executeClient("client.sapper.start", b);
    };
    const open = (row, col) => {
        if (!game || pending || row !== cur) return;
        pending = true;
        clearTimeout(pendingTimer);
        pendingTimer = setTimeout(() => pending = false, 1000);   // сервер может отбросить клик (антифлуд)
        executeClient("client.sapper.open", row * COLS + col);
    };
    const cashout = () => { if (game) executeClient("client.sapper.cashout"); };

    const onGame = (b) => { reset(); stake = Number(b) || 0; bet = stake; win = 0; result = null; pending = false; game = true; cur = 0; };
    const onSafe = (row, col, mineCol, opened, w) => {
        pending = false;
        if (row < 0 || row >= ROWS) return;
        fillRow(row, mineCol);
        passed[row] = true;
        cur = opened;
        win = w;
    };
    const onEnd = (res, w, mines, row, col) => {
        const list = String(mines).split(",").map(Number);
        for (let r = 0; r < ROWS; r++) if (!passed[r] && list[r] >= 0) fillRow(r, list[r], res === 0 && r === row ? list[r] : -1);
        result = res;
        win = res === 1 ? w : 0;
        history = [{ res, win: w, stake, rows: passed.filter(Boolean).length }].concat(history).slice(0, 12);
        game = false;
        pending = false;
        cur = -1;
    };
    window.events.addEvent("cef.sapper.game", onGame);
    window.events.addEvent("cef.sapper.safe", onSafe);
    window.events.addEvent("cef.sapper.end", onEnd);
    onDestroy(() => {
        clearTimeout(pendingTimer);
        if (game) executeClient("client.sapper.cashout");   // выход с активной игрой = «Забрать»
        window.events.removeEvent("cef.sapper.game", onGame);
        window.events.removeEvent("cef.sapper.safe", onSafe);
        window.events.removeEvent("cef.sapper.end", onEnd);
    });

    $: rowsDone = passed.filter(Boolean).length;
    $: mult = rowsDone ? COEF[rowsDone - 1] : 1;
    $: payOf = (i) => { const p = Math.floor((game ? stake : (Number(bet) || 0)) * COEF[i]); return cap ? Math.min(cap, p) : p; };
    const BETS = [10, 50, 100, 300];
</script>

<div class="mm-scr mm-scr--MiniGames">
<div class="win-body">
    <aside style="width: calc(17.5 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
        <div class="tile" style="padding: calc(1.125 * var(--srv-rem)); display: flex; flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
            <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><span class="li__icon" style="width: calc(3 * var(--srv-rem)); height: calc(3 * var(--srv-rem));"><i class="ic ic-lg ic-gem" aria-hidden="true"></i></span><div><h2 class="mm-h2" style="font-size: calc(1.25 * var(--srv-rem));">Сапёр</h2><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Ставка в {DONATE} · поле {ROWS}×{COLS}</div></div></div>
            <div><div class="tile__k" style="margin-bottom: calc(0.625 * var(--srv-rem));">Правила</div>
                <ul class="rules">
                    <li><span>В каждом ряду одна мина из {COLS} клеток.</span></li>
                    <li><span>Открывайте ряды снизу вверх — каждый пройденный повышает множитель.</span></li>
                    <li><span>Забрать выигрыш можно после любого пройденного ряда.</span></li>
                    <li><span>Мина — ставка сгорает.</span></li>
                    <li><span>Поле и выигрыш считает сервер.</span></li>
                </ul>
            </div>
        </div>
        <div class="tile" style="padding: calc(1 * var(--srv-rem));">
            <div class="kv"><span>На счёте</span><span class="ui-price ui-price--donate">{don(balance)}</span></div>
            <div class="kv"><span>Ставка</span><span>{fmt(betMin)}–{don(betMax)}</span></div>
            {#if cap}<div class="kv"><span>Максимальная выплата</span><span>{don(cap)}</span></div>{/if}
        </div>
    </aside>

    <section class="win-col" style="min-height: 0;">
        <div class="tile" style="flex: 1; padding: calc(1.25 * var(--srv-rem)); display: flex; gap: calc(1.25 * var(--srv-rem)); min-height: 0;">
            <div style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
                <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));"><h2 class="mm-h2" style="flex: 1;">{game ? "Идёт партия" : "Поле"}</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">{game ? `ряд ${cur + 1} из ${ROWS}` : `${ROWS} рядов · ×${COEF[ROWS - 1]}`}</span></div>
                <div class="board">
                    {#each Array(ROWS) as _, k}
                        {@const r = ROWS - 1 - k}
                        <div class="brow">
                            <span class="brow__n">{r + 1}</span>
                            {#each cells[r] as c, col}
                                <button class="mcell" class:is-cur={game && r === cur} class:is-lock={game && r > cur} class:is-pass={passed[r] && c === ""}
                                    class:is-open={c === "open"} class:is-mine={c === "mine"} class:is-mine-hit={c === "hit"}
                                    type="button" on:click={() => open(r, col)} aria-label={`Ряд ${r + 1}, клетка ${col + 1}`}>
                                    {#if c === "open"}<i class="ic ic-check" aria-hidden="true"></i>{:else if c === "mine" || c === "hit"}<i class="ic ic-bomb" aria-hidden="true"></i>{/if}
                                </button>
                            {/each}
                            <div class="mscale" class:is-done={passed[r]} class:is-now={game && r === cur}><span class="mscale__x">×{COEF[r]}</span><span class="mscale__p">{don(payOf(r))}</span></div>
                        </div>
                    {/each}
                </div>
                {#if cap}<div class="cap"><i class="ic ic-sm ic-info" aria-hidden="true"></i><span>Выплата не больше {don(cap)} за партию</span></div>{/if}
            </div>

            <div style="flex: 1; min-width: calc(15 * var(--srv-rem)); display: flex; flex-direction: column; gap: calc(0.25 * var(--srv-rem));">
                {#if !game}
                    <div class="tile__k" style="margin-bottom: calc(0.625 * var(--srv-rem));">Ставка</div>
                    <div style="display: flex; align-items: center; gap: calc(0.5 * var(--srv-rem)); flex-wrap: wrap;">
                        {#each BETS.filter((b) => b >= betMin && b <= betMax) as b}<button class="chip bet" class:is-selected={Number(bet) === b} type="button" on:click={() => bet = b}>{fmt(b)}</button>{/each}
                        <button class="chip bet" class:is-selected={Number(bet) === betMax} type="button" on:click={() => bet = Math.min(betMax, balance) || betMin}>Макс.</button>
                    </div>
                    <label class="ui-input-wrap" style="width: 100%; box-sizing: border-box; margin-top: calc(0.625 * var(--srv-rem));"><i class="ic ic-sm ic-gem ui-icon" aria-hidden="true"></i><input class="ui-input" type="text" placeholder="Своя сумма" aria-label={"Ставка в " + DONATE} value={bet} on:input={(e) => { bet = Math.min(betMax, Number(String(e.target.value).replace(/\D+/g, "")) || 0); }}></label>
                    <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">От {fmt(betMin)} до {don(betMax)}</div>
                    {#if result !== null}
                        <div class="pill-warn" style="align-self: flex-start; margin-top: calc(0.75 * var(--srv-rem)); background: var({result === 0 ? '--danger-soft' : '--success-soft'}); color: var({result === 0 ? '--danger' : '--success'});"><i class="ic ic-sm ic-{result === 0 ? 'bomb' : 'circle-check'}" aria-hidden="true"></i><span>{result === 0 ? "Мина — ставка сгорела" : result === 1 ? `Выигрыш ${don(win)}` : "Ставка возвращена"}</span></div>
                    {/if}
                    <div style="margin-top: calc(1.125 * var(--srv-rem));"><div class="tile__k">Возможный выигрыш</div><div class="mid">до {don(payOf(ROWS - 1))}</div><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">если пройти все {ROWS} рядов</div></div>
                    <div style="margin-top: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
                        <button class="ui-btn ui-btn--primary ui-btn--l ui-btn--block" type="button" disabled={pending} on:click={start}><i class="ic ic-play" aria-hidden="true"></i><span>Играть за {don(Number(bet) || 0)}</span></button>
                        <p class="t-muted" style="margin: 0; font-size: calc(0.75 * var(--srv-rem));">При смерти или выходе из игры партия закрывается в вашу пользу.</p>
                    </div>
                {:else}
                    <div class="tile__k">Текущий множитель</div>
                    <div class="big" style="color: var({rowsDone ? '--success' : '--text-primary'});">×{mult}</div>
                    <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem)); margin-bottom: calc(0.625 * var(--srv-rem));">{cur < ROWS ? `следующий ряд — ×${COEF[cur]}` : "все ряды пройдены"}</div>
                    <div class="kv"><span>Ставка</span><span>{don(stake)}</span></div>
                    <div class="kv"><span>Пройдено рядов</span><span>{rowsDone} из {ROWS}</span></div>
                    <div class="kv"><span>Заберёте сейчас</span><span class="ui-price ui-price--donate">{rowsDone ? don(win) : `${don(stake)} (возврат)`}</span></div>
                    <div style="margin-top: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
                        <button class="ui-btn ui-btn--primary ui-btn--l ui-btn--block" type="button" on:click={cashout}><i class="ic ic-hand-coins" aria-hidden="true"></i><span>{rowsDone ? `Забрать ${don(win)}` : "Забрать ставку"}</span></button>
                        <p class="t-muted" style="margin: 0; font-size: calc(0.75 * var(--srv-rem));">При смерти или выходе из игры партия закрывается в вашу пользу: выплата по последнему пройденному ряду, без рядов — возврат ставки.</p>
                    </div>
                {/if}
            </div>
        </div>
    </section>

    <aside class="tile" style="width: calc(19 * var(--srv-rem)); flex: none; padding: 0; display: flex; flex-direction: column; overflow: hidden;">
        <div style="padding: calc(0.875 * var(--srv-rem)) calc(1 * var(--srv-rem)) calc(0.5 * var(--srv-rem)); display: flex; align-items: center;"><span class="tile__k" style="flex: 1;"><i class="ic ic-clock-3" aria-hidden="true"></i>Последние партии</span><span class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">за эту сессию</span></div>
        <div style="flex: 1; overflow: auto;">
            {#if !history.length}
                <div class="ui-empty" style="margin: calc(3 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-clock-3" aria-hidden="true"></i></div><p class="ui-empty__title">Партий пока не было</p><p class="ui-empty__text">Здесь появятся ваши последние партии в Сапёр и их итог.</p></div>
            {/if}
            {#each history as h}
                <div class="hr"><span class="hr__ic"><i class="ic ic-{h.res === 0 ? 'bomb' : 'gem'}" aria-hidden="true"></i></span><span style="min-width: 0;"><b style="display: block; font-size: calc(0.8125 * var(--srv-rem));">Сапёр · ставка {don(h.stake)}</b><span class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">пройдено рядов: {h.rows}</span></span><span class="hr__r" style="color: var({h.res === 0 ? '--danger' : '--success'});">{h.res === 0 ? `−${don(h.stake)}` : h.res === 1 ? `+${don(h.win)}` : "возврат"}</span></div>
            {/each}
        </div>
    </aside>
</div>
</div>
