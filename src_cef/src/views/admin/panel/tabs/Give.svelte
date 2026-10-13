<script>
    import { autohide } from '../access';
    import Num from '../Num.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { init, players, selectedId, action, request } from '../store';

    onMount(() => request('players'));

    let targetId = $selectedId >= 0 ? String($selectedId) : '';
    let amounts = { givemoney: '10000', givereds: '100', giveexp: '1', givelvl: '1' };
    let caseId = 0;

    $: target = ($players || []).find(p => String(p.id) === String(targetId).trim());
    $: idOk = String(targetId).trim() !== '' && !isNaN(Number(targetId));
    $: lim = $init.limits;

    const give = (name, amount) => action(name, { id: Number(targetId), amount: Number(amount) });

    $: blocks = [
        { cmd: 'givemoney', label: 'Деньги', icon: 'banknote', color: 'var(--money)', unit: '$', max: lim.money, presets: [10000, 100000, 1000000, 10000000] },
        { cmd: 'givereds', label: 'UZC (UzCoin)', icon: 'gem', color: 'var(--donate)', unit: 'UZC', max: lim.reds, presets: [15, 70, 140, 700] },
        { cmd: 'giveexp', label: 'Опыт', icon: 'sparkles', color: 'var(--info)', unit: 'exp', max: lim.exp, presets: [1, 5, 10, 50] },
        { cmd: 'givelvl', label: 'Уровни', icon: 'star', color: 'var(--warning)', unit: 'ур.', max: lim.lvl, presets: [1, 5, 10] },
    ].map(b => ({ ...b, presets: b.presets.filter(p => !b.max || p <= b.max) }));
    const inRange = (v, max) => { const n = Number(v); return v !== '' && n >= 1 && (!max || n <= max); };
    const cases = [0, 1, 2];
    const short = (n) => n >= 1000000 ? `${n / 1000000}M` : n >= 1000 ? `${n / 1000}K` : String(n);
</script>

<div class="amain amain--col">
    <div class="box giveto">
        <div class="arow">
            <span class="alabel">Получатель</span>
            <Num bind:value={targetId} placeholder="ID" label="ID получателя" />
            <div class="agrow" style="margin-left: calc(0.875 * var(--srv-rem))">
                {#if target}
                    <SrvPlayerMini nick={target.name} pid={target.id} lvl={target.lvl} faction={target.fracName && target.fracName !== '-' ? target.fracName : ''} admin={target.admin} />
                {:else}
                    <span class="amuted">{idOk ? 'Игрок не найден онлайн' : 'Введите ID игрока'}</span>
                {/if}
            </div>
            {#if target}<span class="ahint anum" style="white-space: nowrap">Наличные: <span class="money">{fmt(target.money)} $</span></span>{/if}
        </div>
    </div>

    <div class="gg">
        {#each blocks as b (b.cmd)}
            <div class="box gb" use:autohide>
                <div class="gb__h"><span class="gb__ic" style="color: {b.color}"><Icon name={b.icon} /></span><b>{b.label}</b><span class="box__note amono">{b.cmd}</span></div>
                <div class="arow">
                    <Num bind:value={amounts[b.cmd]} min={1} max={b.max} maxlength={10} width="0" class="ain--grow" label={b.label} />
                    <span class="amuted" style="width: calc(2.5 * var(--srv-rem))">{b.unit}</span>
                </div>
                <div class="awrap">
                    {#each b.presets as p}<button class="achip" class:is-selected={String(amounts[b.cmd]) === String(p)} type="button" on:click={() => amounts[b.cmd] = String(p)}>{short(p)}</button>{/each}
                </div>
                <div class="ahint" class:is-err={!inRange(amounts[b.cmd], b.max)}>От 1 до {fmt(b.max)}</div>
                <Btn cmd={b.cmd} block disabled={!idOk || !inRange(amounts[b.cmd], b.max)} on:click={() => give(b.cmd, amounts[b.cmd])}>Выдать</Btn>
            </div>
        {/each}
        <div class="box gb" use:autohide>
            <div class="gb__h"><span class="gb__ic" style="color: var(--accent)"><Icon name="gift" /></span><b>Бесплатный кейс</b><span class="box__note amono">givecase</span></div>
            <div class="ui-seg aseg aseg--fill">
                {#each cases as k}<button class="ui-seg__item" class:is-selected={caseId === k} type="button" on:click={() => caseId = k}>Free Case #{k}</button>{/each}
            </div>
            <Btn cmd="givecase" block disabled={!idOk} on:click={() => action('givecase', { id: Number(targetId), caseid: Number(caseId) })}>Выдать</Btn>
        </div>
    </div>
    <div class="ahint">Каждая выдача проверяется сервером по вашему уровню и лимитам.</div>
</div>
