<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import { init, players, selectedId, action, request } from '../store';

    onMount(() => request('players'));

    let targetId = $selectedId >= 0 ? String($selectedId) : '';
    let money = 10000;
    let reds = 100;
    let exp = 1;
    let lvl = 1;
    let caseId = 0;

    $: target = ($players || []).find(p => String(p.id) === String(targetId).trim());
    $: idOk = String(targetId).trim() !== '' && !isNaN(Number(targetId));
    $: lim = $init.limits;

    const give = (name, amount) => action(name, { id: Number(targetId), amount: Number(amount) });
</script>

<div class="ap-card" use:autohide>
    <h3>Получатель</h3>
    <div class="ap-row">
        <input class="w80" placeholder="ID" bind:value={targetId} />
        <span class="ap-muted">{target ? `${target.name} · ур. ${target.lvl} · $${Number(target.money).toLocaleString('ru-RU')}` : (idOk ? 'игрок не найден онлайн' : 'введите ID игрока')}</span>
    </div>
</div>

<div class="ap-grid" style="grid-template-columns: repeat(2, 1fr); gap: 12px;">
    <div class="ap-card" use:autohide>
        <h3>Деньги (givemoney)</h3>
        <div class="ap-row">
            <input class="w140" type="number" min="1" max={lim.money} bind:value={money} />
            <Btn cmd="givemoney" disabled={!idOk} on:click={() => give('givemoney', money)}>Выдать</Btn>
        </div>
        <div class="ap-muted">От 1 до {Number(lim.money).toLocaleString('ru-RU')}$</div>
    </div>
    <div class="ap-card" use:autohide>
        <h3>RedBucks (givereds)</h3>
        <div class="ap-row">
            <input class="w140" type="number" min="1" max={lim.reds} bind:value={reds} />
            <Btn cmd="givereds" disabled={!idOk} on:click={() => give('givereds', reds)}>Выдать</Btn>
        </div>
        <div class="ap-muted">От 1 до {Number(lim.reds).toLocaleString('ru-RU')}</div>
    </div>
    <div class="ap-card" use:autohide>
        <h3>Опыт (giveexp)</h3>
        <div class="ap-row">
            <input class="w140" type="number" min="1" max={lim.exp} bind:value={exp} />
            <Btn cmd="giveexp" disabled={!idOk} on:click={() => give('giveexp', exp)}>Выдать</Btn>
        </div>
        <div class="ap-muted">От 1 до {lim.exp}</div>
    </div>
    <div class="ap-card" use:autohide>
        <h3>Уровни (givelvl)</h3>
        <div class="ap-row">
            <input class="w140" type="number" min="1" max={lim.lvl} bind:value={lvl} />
            <Btn cmd="givelvl" disabled={!idOk} on:click={() => give('givelvl', lvl)}>Выдать</Btn>
        </div>
        <div class="ap-muted">От 1 до {lim.lvl}</div>
    </div>
    <div class="ap-card" use:autohide>
        <h3>Бесплатный кейс (givecase)</h3>
        <div class="ap-row">
            <Select bind:value={caseId} options={[{ value: 0, label: 'Free Case #0' }, { value: 1, label: 'Free Case #1' }, { value: 2, label: 'Free Case #2' }]} />
            <Btn cmd="givecase" disabled={!idOk} on:click={() => action('givecase', { id: Number(targetId), caseid: Number(caseId) })}>Выдать</Btn>
        </div>
    </div>
</div>
