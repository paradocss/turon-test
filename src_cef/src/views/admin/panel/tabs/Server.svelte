<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import { state, action, request } from '../store';

    onMount(() => request('state'));

    let globalText = '';
    let restartMin = 5;
    let restartReason = '';
    let confirmRestart = false;
    let weather = 0;
    let hours = 12, minutes = 0;
    let moneyMult = 1, expMult = 1;
    let multInit = false;

    $: if (!multInit && $state && $state.moneyMultiplier) {
        moneyMult = $state.moneyMultiplier;
        expMult = $state.expMultiplier;
        multInit = true;
    }

    const weathers = [
        [0, 'Ясно (Extra sunny)'], [1, 'Чисто'], [2, 'Облачно'], [3, 'Смог'], [4, 'Туман'], [5, 'Пасмурно'],
        [6, 'Дождь'], [7, 'Гроза'], [8, 'Проясняется'], [9, 'Нейтрально'], [10, 'Снег'], [11, 'Метель'],
        [12, 'Лёгкий снег'], [13, 'Рождество'], [14, 'Хэллоуин'], [-1, 'Сбросить (авто)'],
    ];

    const doRestart = () => {
        if (!confirmRestart) {
            confirmRestart = true;
            setTimeout(() => confirmRestart = false, 4000);
            return;
        }
        confirmRestart = false;
        action('restart', { minutes: Number(restartMin), reason: restartReason });
        setTimeout(() => request('state'), 500);
    };
</script>

<div class="ap-grid" style="grid-template-columns: repeat(2, 1fr); gap: 12px;">
    <div class="ap-card" use:autohide style="grid-column: span 2">
        <h3>Объявление (global)</h3>
        <div class="ap-row">
            <input class="ap-grow" maxlength="150" placeholder="Текст глобального сообщения" bind:value={globalText} />
            <Btn cmd="global" kind="primary" disabled={globalText.trim().length < 2} on:click={() => { action('global', { text: globalText }); globalText = ''; }}>Отправить</Btn>
        </div>
        <div class="ap-muted">До 6 уровня сообщение уходит на подтверждение другому администратору (/accept), как и в чат-команде.</div>
    </div>

    <div class="ap-card" use:autohide>
        <h3>Сервер</h3>
        <div class="ap-row">
            <Btn cmd="saveserver" on:click={() => action('saveserver')}>Сохранить (saveserver)</Btn>
            <Btn cmd="payday" on:click={() => action('payday')}>PayDay</Btn>
        </div>
    </div>

    <div class="ap-card" use:autohide>
        <h3>Перезагрузка (restart)</h3>
        {#if $state.restartLeft > 0}
            <div class="ap-row">
                <span class="ap-badge red">Осталось {Math.floor($state.restartLeft / 60)}:{String($state.restartLeft % 60).padStart(2, '0')}</span>
                <Btn cmd="restart" on:click={() => { action('restart.cancel'); setTimeout(() => request('state'), 500); }}>Отменить</Btn>
                <button class="ap-btn" on:click={() => request('state')}>Обновить</button>
            </div>
        {:else}
            <div class="ap-row">
                <input class="w60" type="number" min="1" max="30" bind:value={restartMin} title="Минут до рестарта" />
                <input class="ap-grow" maxlength="100" placeholder="Причина (необязательно)" bind:value={restartReason} />
                <Btn cmd="restart" kind="danger" on:click={doRestart}>{confirmRestart ? 'Подтвердить' : 'Запустить'}</Btn>
            </div>
            <div class="ap-muted">Игроки получают предупреждения в чат, по окончании — штатная остановка с сохранением.</div>
        {/if}
    </div>

    <div class="ap-card" use:autohide>
        <h3>Множители</h3>
        <div class="ap-row">
            <span class="ap-muted" style="width: 70px">Деньги</span>
            <Select bind:value={moneyMult} options={[1, 2, 3, 4, 5].map(v => ({ value: v, label: `x${v}` }))} />
            <Btn cmd="MoneyMultiplier" on:click={() => action('moneymult', { value: Number(moneyMult) })}>Применить</Btn>
            <span class="ap-muted">сейчас x{$state.moneyMultiplier}</span>
        </div>
        <div class="ap-row">
            <span class="ap-muted" style="width: 70px">Опыт</span>
            <Select bind:value={expMult} options={[1, 2, 3, 4, 5].map(v => ({ value: v, label: `x${v}` }))} />
            <Btn cmd="expmultiplier" on:click={() => action('expmult', { value: Number(expMult) })}>Применить</Btn>
            <span class="ap-muted">сейчас x{$state.expMultiplier}</span>
        </div>
    </div>

    <div class="ap-card" use:autohide>
        <h3>Погода и время</h3>
        <div class="ap-row">
            <Select class="ap-grow" bind:value={weather} options={weathers.map(w => ({ value: w[0], label: w[1] }))} />
            <Btn cmd="sw" on:click={() => action('weather', { value: Number(weather) })}>Погода (sw)</Btn>
        </div>
        <div class="ap-row">
            <input class="w60" type="number" min="0" max="23" bind:value={hours} title="Часы" />
            <input class="w60" type="number" min="0" max="59" bind:value={minutes} title="Минуты" />
            <Btn cmd="st" on:click={() => action('time', { h: Number(hours), m: Number(minutes) })}>Время (st)</Btn>
            <Btn cmd="st" on:click={() => action('time', { h: -1, m: -1 })}>Сбросить</Btn>
        </div>
    </div>
</div>
