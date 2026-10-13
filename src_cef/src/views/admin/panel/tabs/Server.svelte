<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import Num from '../Num.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { state, action, request } from '../store';

    onMount(() => request('state'));

    let globalText = '';
    let restartMin = '5';
    let restartReason = '';
    let confirmRestart = false;
    let weather = 0;
    let hours = '12', minutes = '0';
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
        [12, 'Лёгкий снег'], [13, 'Рождество'], [14, 'Хэллоуин'],
    ];
    const mults = [1, 2, 3, 4, 5];
    const restartChips = [1, 5, 10, 15, 30];

    $: rOk = restartMin !== '' && Number(restartMin) >= 1 && Number(restartMin) <= 30;
    $: timeOk = hours !== '' && minutes !== '' && Number(hours) <= 23 && Number(minutes) <= 59;
    $: left = $state.restartLeft > 0 ? `${Math.floor($state.restartLeft / 60)}:${String($state.restartLeft % 60).padStart(2, '0')}` : '';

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

<div class="amain amain--col">
    <div class="g2">
        <div class="box" use:autohide>
            <div class="box__h"><Icon name="megaphone" /><span>Объявление всем</span><span class="agrow"></span><span class="box__note">global</span></div>
            <textarea class="ain" rows="3" maxlength="150" placeholder="Текст увидят все игроки в чате" aria-label="Текст объявления" bind:value={globalText}></textarea>
            <div class="arow" style="margin-top: calc(0.5 * var(--srv-rem))">
                <span class="ahint agrow">До 6 уровня сообщение уходит на подтверждение другому администратору (/accept), как и в чат-команде.</span>
                <span class="ahint anum">{globalText.length} / 150</span>
                <Btn cmd="global" kind="primary" icon="megaphone" disabled={globalText.trim().length < 2} on:click={() => { action('global', { text: globalText }); globalText = ''; }}>Отправить</Btn>
            </div>
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="server" /><span>Сервер</span></div>
            <div class="sl">
                <span class="agrow"><b>PayDay</b><span class="ahint">Внеплановая выплата зарплаты всем онлайн</span></span>
                <Btn cmd="payday" icon="hand-coins" on:click={() => action('payday')}>PayDay</Btn>
            </div>
            <div class="sl">
                <span class="agrow"><b>Сохранить сервер</b><span class="ahint">Принудительное сохранение (saveserver)</span></span>
                <Btn cmd="saveserver" icon="save" on:click={() => action('saveserver')}>Сохранить</Btn>
            </div>
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="rotate-ccw" /><span>Перезагрузка сервера</span><span class="agrow"></span><span class="box__note">restart</span></div>
            {#if left}
                <div class="rs">
                    <Icon name="timer" />
                    <span class="agrow"><span class="ahint" style="display: block">Идёт отсчёт · осталось</span><b>{left}</b></span>
                    <Btn cmd="restart" icon="x" on:click={() => { action('restart.cancel'); setTimeout(() => request('state'), 500); }}>Отменить</Btn>
                    <button class="abtn abtn--icon" type="button" title="Обновить" aria-label="Обновить" on:click={() => request('state')}><Icon name="refresh-cw" /></button>
                </div>
                <div class="ahint" style="margin-top: calc(0.375 * var(--srv-rem))">Сервер сам предупреждает игроков в чате.</div>
            {:else}
                <div class="awrap">
                    <span class="alabel">Через</span>
                    <Num bind:value={restartMin} min={1} max={30} maxlength={2} width="calc(3.5 * var(--srv-rem))" label="Минут до рестарта" />
                    <span class="amuted">мин · 1–30</span>
                    {#each restartChips as m}<button class="achip" class:is-selected={String(restartMin) === String(m)} type="button" on:click={() => restartMin = String(m)}>{m} мин</button>{/each}
                </div>
                <div class="arow" style="margin-top: calc(0.5 * var(--srv-rem))">
                    <input class="ain ain--grow" maxlength="100" placeholder="Причина (необязательно)" aria-label="Причина рестарта" bind:value={restartReason} />
                    <Btn cmd="restart" kind={confirmRestart ? 'confirm' : 'danger'} icon="rotate-ccw" disabled={!rOk} on:click={doRestart}>{confirmRestart ? 'Подтвердить' : 'Запустить'}</Btn>
                </div>
                <div class="ahint" style="margin-top: calc(0.375 * var(--srv-rem))">Игроки получают предупреждения в чат, по окончании — штатная остановка с сохранением.</div>
            {/if}
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="percent" /><span>Множители</span></div>
            <div class="sl">
                <span class="agrow"><b>Деньги</b> <span class="amuted">сейчас x{$state.moneyMultiplier}</span></span>
                <div class="ui-seg aseg">{#each mults as v}<button class="ui-seg__item" class:is-selected={moneyMult === v} type="button" on:click={() => moneyMult = v}>x{v}</button>{/each}</div>
                <Btn cmd="MoneyMultiplier" on:click={() => action('moneymult', { value: Number(moneyMult) })}>Применить</Btn>
            </div>
            <div class="sl">
                <span class="agrow"><b>Опыт</b> <span class="amuted">сейчас x{$state.expMultiplier}</span></span>
                <div class="ui-seg aseg">{#each mults as v}<button class="ui-seg__item" class:is-selected={expMult === v} type="button" on:click={() => expMult = v}>x{v}</button>{/each}</div>
                <Btn cmd="expmultiplier" on:click={() => action('expmult', { value: Number(expMult) })}>Применить</Btn>
            </div>
        </div>

        <div class="box is-wide" use:autohide>
            <div class="box__h"><Icon name="cloud-sun" /><span>Погода и время</span><span class="agrow"></span><span class="box__note">sw / st</span></div>
            <div class="arow">
                <span class="alabel" style="width: calc(4 * var(--srv-rem))">Погода</span>
                <Select class="agrow" bind:value={weather} options={weathers.map(w => ({ value: w[0], label: w[1] }))} />
                <Btn cmd="sw" on:click={() => action('weather', { value: Number(weather) })}>Применить</Btn>
                <Btn cmd="sw" kind="ghost" icon="undo-2" on:click={() => action('weather', { value: -1 })}>Сбросить (авто)</Btn>
                <span style="width: calc(1.5 * var(--srv-rem))"></span>
                <span class="alabel">Время</span>
                <Num bind:value={hours} min={0} max={23} maxlength={2} width="calc(3.5 * var(--srv-rem))" label="Часы" />
                <span>:</span>
                <Num bind:value={minutes} min={0} max={59} maxlength={2} width="calc(3.5 * var(--srv-rem))" label="Минуты" />
                <Btn cmd="st" disabled={!timeOk} on:click={() => action('time', { h: Number(hours), m: Number(minutes) })}>Применить</Btn>
                <Btn cmd="st" kind="ghost" icon="undo-2" on:click={() => action('time', { h: -1, m: -1 })}>Сбросить</Btn>
            </div>
        </div>
    </div>
</div>
