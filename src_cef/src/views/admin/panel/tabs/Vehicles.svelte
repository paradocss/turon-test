<script>
    import { autohide } from '../access';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import Num from '../Num.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { init, vehicles, curveh, action, request } from '../store';
    import Plate from '@/views/plates/Plate.svelte';
    import '@/views/plates/plates.scss';
    import dlcData from '../dlcVehicles.json';

    onMount(() => {
        if (!$vehicles) request('vehicles');
        request('curveh');
    });

    let search = '';
    let model = '';
    let color1 = '0', color2 = '0';
    let fuel = '100';
    let source = 'all';

    const dlc = (dlcData.vehicles || []).map(v => ({ model: v.model, dlc: true, verified: v.verified }));

    $: vanilla = ($vehicles || []).map(m => ({ model: m, dlc: false, verified: true }));
    $: all = source === 'dlc' ? dlc : (source === 'vanilla' ? vanilla : [...dlc, ...vanilla]);
    $: found = all.filter(v => !search || v.model.includes(search.toLowerCase().trim()));
    $: list = found.slice(0, 300);
    $: canDlc = $init && $init.level >= 6;
    $: sources = [
        { value: 'all', label: `Все · ${dlc.length + vanilla.length}` },
        { value: 'dlc', label: 'Кастомные (DLC)' },
        { value: 'vanilla', label: 'GTA V' },
    ];

    // Поле поиска — оно же поле модели: можно вписать любое имя, как в /veh
    const onSearch = (e) => {
        search = e.target.value;
        model = search.trim().toLowerCase();
    };
    const pick = (v) => { model = v.model; };

    // Упрощённая палитра GTA: 16 показательных индексов из 0–160 (цвет образца — ближайший)
    const PAL = [[0, '#0d1116', 'Metallic Black'], [4, '#99a0a6', 'Metallic Silver'], [27, '#c00e1a', 'Metallic Red'], [28, '#da1918', 'Torino Red'],
        [38, '#f78616', 'Orange'], [42, '#f5c400', 'Yellow'], [49, '#155c2d', 'Dark Green'], [55, '#66b81f', 'Lime Green'],
        [61, '#22305e', 'Galaxy Blue'], [64, '#2354a1', 'Metallic Blue'], [70, '#0b9cf1', 'Ultra Blue'], [88, '#b39b70', 'Metallic Beige'],
        [111, '#fffff6', 'Metallic White'], [135, '#f21f99', 'Hot Pink'], [145, '#621276', 'Purple'], [158, '#c8a24c', 'Pure Gold']];
    const hexOf = (v) => {
        const n = parseInt(v, 10) || 0;
        let best = PAL[0];
        PAL.forEach(p => { if (Math.abs(p[0] - n) < Math.abs(best[0] - n)) best = p; });
        return best[1];
    };

    $: modelDlc = !!dlc.find(v => v.model === model);
    $: colorsOk = [color1, color2].every(v => v !== '' && Number(v) >= 0 && Number(v) <= 160);

    let confirm = '';
    let confirmTimer;
    const twoStep = (key, fn) => {
        if (confirm !== key) {
            confirm = key;
            clearTimeout(confirmTimer);
            confirmTimer = setTimeout(() => confirm = '', 3000);
            return;
        }
        confirm = '';
        fn();
    };
</script>

<div class="amain">
    <section class="acol is-grow">
        <div class="box box--fill" use:autohide>
            <div class="box__h"><Icon name="circle-plus" /><span>Создать транспорт</span><span class="agrow"></span><span class="box__note">veh{canDlc ? '' : ' · DLC с 6 ур.'}</span></div>
            <div class="arow">
                <input class="ain ain--grow" type="text" placeholder="Модель: sultan, t20, m5cs…" aria-label="Поиск или имя модели" value={search} on:input={onSearch} />
                <div class="ui-seg aseg">
                    {#each sources as s}
                        <button class="ui-seg__item" class:is-selected={source === s.value} type="button" on:click={() => source = s.value}>{s.label}</button>
                    {/each}
                </div>
            </div>
            <div class="vlist">
                <div class="vml">
                    {#each list as v (v.dlc + v.model)}
                        <button class="vmo" class:is-selected={model === v.model} class:is-off={v.dlc && !canDlc} type="button"
                                title={v.dlc && !canDlc ? 'Кастомные (DLC) модели — с 6 уровня' : v.model} on:click={() => pick(v)}>
                            <b class="agrow">{v.model}</b>
                            {#if v.dlc}<span class="abadge abadge--state">DLC</span>{/if}
                            {#if v.dlc && !v.verified}<span class="abadge" title="Имя взято из названия dlcpack и не найдено в автосалонах — модель может называться иначе">?</span>{/if}
                            {#if v.dlc && !canDlc}<Icon name="lock" />{/if}
                        </button>
                    {/each}
                </div>
                {#if !list.length}
                    <div class="aempty"><span class="aempty__x">{$vehicles ? 'Модель не найдена в списке. Имя можно ввести вручную — «Создать» возьмёт его из поля.' : 'Загрузка списка моделей…'}</span></div>
                {/if}
            </div>
            <div class="ahint" style="margin-bottom: calc(0.5 * var(--srv-rem))">
                Показано {list.length} из {found.length}. «?» — имя модели не подтверждено, транспорт может не создаться.{canDlc ? '' : ' Кастомные (DLC) модели создаются только с 6 уровня — так работает /veh для незнакомых серверу имён.'}
            </div>
            <div class="vcolors">
                <div>
                    <div class="arow"><span class="alabel" style="width: calc(6.5 * var(--srv-rem))" title="0–160">Основной цвет</span><Num bind:value={color1} min={0} max={160} maxlength={3} width="calc(3.5 * var(--srv-rem))" label="Основной цвет" /><span class="vsw" style="background: {hexOf(color1)}"></span></div>
                    <div class="vpal">{#each PAL as p}<button type="button" class:is-on={String(p[0]) === String(color1)} style="background: {p[1]}" title="{p[0]} · {p[2]}" on:click={() => color1 = String(p[0])}></button>{/each}</div>
                </div>
                <div>
                    <div class="arow"><span class="alabel" style="width: calc(6.5 * var(--srv-rem))">Доп. цвет</span><Num bind:value={color2} min={0} max={160} maxlength={3} width="calc(3.5 * var(--srv-rem))" label="Дополнительный цвет" /><span class="vsw" style="background: {hexOf(color2)}"></span></div>
                    <div class="vpal">{#each PAL as p}<button type="button" class:is-on={String(p[0]) === String(color2)} style="background: {p[1]}" title="{p[0]} · {p[2]}" on:click={() => color2 = String(p[0])}></button>{/each}</div>
                </div>
                <div class="acol" style="align-items: flex-end">
                    <span class="asec" style="font-size: calc(0.75 * var(--srv-rem))">{model ? `${model}${modelDlc ? ' · DLC' : ''} · цвета ${color1 || 0} / ${color2 || 0}` : 'Модель не выбрана'}</span>
                    <Btn cmd="veh" kind="primary" icon="car" disabled={!model || !colorsOk} on:click={() => action('veh', { model, color1: Number(color1), color2: Number(color2) })}>Создать</Btn>
                </div>
            </div>
        </div>
    </section>
    <section class="acol" style="width: calc(25 * var(--srv-rem)); flex: none">
        <div class="box" use:autohide>
            <div class="box__h"><Icon name="car" /><span>Текущий / ближайший</span><span class="agrow"></span><button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s" type="button" title="Обновить" aria-label="Обновить" on:click={() => request('curveh')}><Icon name="rotate-ccw" /></button></div>
            {#if $curveh}
                <div class="vcur">
                    <Plate size="s" number={$curveh.number} />
                    <div class="vcur__info">
                        <b>{$curveh.model}</b>
                        <span class="asec">{$curveh.holder ? `владелец ${$curveh.holder}` : ($curveh.access || 'служебный')}{$curveh.sqlId ? ` · #${$curveh.sqlId}` : ''}{$curveh.inVehicle ? '' : ' · рядом'}</span>
                    </div>
                </div>
            {:else if $curveh === false}
                <div class="ahint" style="margin-bottom: calc(0.5 * var(--srv-rem))">Транспорта рядом нет (15 м)</div>
            {/if}
            <div class="g2b">
                <Btn cmd="fixcar" icon="wrench" block on:click={() => action('fixcar')}>Починить</Btn>
                <Btn cmd="flip" icon="rotate-ccw" block on:click={() => action('flip')}>Перевернуть</Btn>
            </div>
            <div class="arow" style="margin-top: calc(0.5 * var(--srv-rem))">
                <Num bind:value={fuel} min={1} max={199} maxlength={3} width="calc(4 * var(--srv-rem))" label="Литров" />
                <span class="ahint agrow">л · 1–199</span>
                <Btn cmd="afuel" icon="fuel" on:click={() => action('afuel', { fuel: Number(fuel) })}>Заправить</Btn>
            </div>
            <div style="margin-top: calc(0.5 * var(--srv-rem))">
                <Btn cmd="delveh" icon="trash-2" block kind={confirm === 'cur' ? 'confirm' : 'danger'} on:click={() => twoStep('cur', () => action('delveh'))}>{confirm === 'cur' ? 'Точно удалить текущий?' : 'Удалить текущий'}</Btn>
            </div>
            <div class="ahint" style="margin-top: calc(0.625 * var(--srv-rem))">Починить, заправить и удалить работают, <b>когда вы сидите в транспорте</b>. Перевернуть — свой или ближайший в радиусе 15 м. Удаляется только админ-транспорт.</div>
        </div>
        <div class="box" use:autohide>
            <div class="box__h"><Icon name="trash-2" /><span>Мой админ-транспорт</span><span class="agrow"></span><span class="box__note">delmyveh</span></div>
            <Btn cmd="delmyveh" block kind={confirm === 'all' ? 'confirm' : 'danger'} on:click={() => twoStep('all', () => action('delmyveh'))}>{confirm === 'all' ? 'Точно удалить все свои?' : 'Удалить все свои'}</Btn>
        </div>
    </section>
</div>
