<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import { init, vehicles, action, request } from '../store';
    import dlcData from '../dlcVehicles.json';

    onMount(() => {
        if (!$vehicles) request('vehicles');
    });

    let search = '';
    let model = '';
    let color1 = 0, color2 = 0;
    let fuel = 100;
    let source = 'all';

    const dlc = (dlcData.vehicles || []).map(v => ({ model: v.model, dlc: true, verified: v.verified }));

    $: vanilla = ($vehicles || []).map(m => ({ model: m, dlc: false, verified: true }));
    $: all = source === 'dlc' ? dlc : (source === 'vanilla' ? vanilla : [...dlc, ...vanilla]);
    $: list = all.filter(v => !search || v.model.includes(search.toLowerCase().trim())).slice(0, 400);
    $: canDlc = $init && $init.level >= 6;
</script>

<div class="ap-split">
    <div class="ap-col" style="width: 420px; min-width: 420px;">
        <div class="ap-row">
            <input class="ap-grow" placeholder="Поиск модели" bind:value={search} />
            <Select bind:value={source} options={[{ value: 'all', label: 'Все' }, { value: 'dlc', label: 'Кастомные (DLC)' }, { value: 'vanilla', label: 'GTA V' }]} />
        </div>
        <div class="ap-muted" style="margin-bottom: 6px">Показано {list.length} из {all.length}</div>
        <div class="ap-scroll">
            {#each list as v (v.dlc + v.model)}
                <div class="ap-list-item selectable" class:selected={model === v.model} on:click={() => model = v.model}>
                    <span>{v.model}</span>
                    <span>
                        {#if v.dlc}<span class="ap-badge gold">DLC</span>{/if}
                        {#if v.dlc && !v.verified}<span class="ap-badge" title="Имя взято из названия dlcpack и не найдено в автосалонах — модель может называться иначе">?</span>{/if}
                    </span>
                </div>
            {/each}
        </div>
    </div>
    <div class="ap-col ap-grow">
        <div class="ap-card" use:autohide>
            <h3>Создать транспорт (veh)</h3>
            <div class="ap-row">
                <input class="ap-grow" placeholder="Модель" bind:value={model} />
                <input class="w60" type="number" min="0" max="160" bind:value={color1} title="Основной цвет" />
                <input class="w60" type="number" min="0" max="160" bind:value={color2} title="Доп. цвет" />
                <Btn cmd="veh" kind="primary" disabled={!model} on:click={() => action('veh', { model, color1: Number(color1), color2: Number(color2) })}>Создать</Btn>
            </div>
            {#if !canDlc}
                <div class="ap-muted">Кастомные (DLC) модели создаются только с 6 уровня — так работает /veh для незнакомых серверу имён.</div>
            {/if}
        </div>
        <div class="ap-card" use:autohide>
            <h3>Текущий / ближайший транспорт</h3>
            <div class="ap-row">
                <Btn cmd="fixcar" kind="green" on:click={() => action('fixcar')}>Починить (fixcar)</Btn>
                <Btn cmd="flip" on:click={() => action('flip')}>Перевернуть (flip)</Btn>
                <Btn cmd="delveh" kind="danger" on:click={() => action('delveh')}>Удалить текущий (delveh)</Btn>
                <Btn cmd="delmyveh" kind="danger" on:click={() => action('delmyveh')}>Удалить все свои (delmyveh)</Btn>
            </div>
            <div class="ap-row">
                <input class="w80" type="number" min="1" max="199" bind:value={fuel} title="Литров" />
                <Btn cmd="afuel" on:click={() => action('afuel', { fuel: Number(fuel) })}>Заправить (afuel)</Btn>
            </div>
            <div class="ap-muted">fixcar, delveh и afuel работают, когда вы сидите в транспорте. flip — свой или ближайший в радиусе 15 м. delveh удаляет только админ-транспорт.</div>
        </div>
    </div>
</div>
