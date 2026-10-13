<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import { fractions, players, action, request } from '../store';

    onMount(() => {
        request('fractions');
        request('players');
    });

    let selectedFrac = null;
    let targetId = '';
    let rank = 1;

    $: fracList = $fractions || [];
    $: frac = fracList.find(f => f.id === selectedFrac) || null;
    $: members = frac ? ($players || []).filter(p => p.frac === frac.id) : [];
    $: targetName = (() => {
        const p = ($players || []).find(p => String(p.id) === String(targetId).trim());
        return p ? `${p.name}${p.fracName && p.fracName !== '-' ? ' · ' + p.fracName : ''}` : '';
    })();
    $: idOk = String(targetId).trim() !== '' && !isNaN(Number(targetId));

    const refresh = () => setTimeout(() => { request('fractions'); request('players'); }, 600);
</script>

<div class="ap-split">
    <div class="ap-col" style="width: 420px; min-width: 420px;">
        <div class="ap-row" style="justify-content: space-between">
            <span class="ap-muted">Фракций: {fracList.length}</span>
            <button class="ap-btn" on:click={() => request('fractions')}>Обновить</button>
        </div>
        <div class="ap-scroll">
            <table class="ap-table">
                <thead><tr><th>ID</th><th>Фракция</th><th>Онлайн</th><th>Всего</th><th>Лидер</th></tr></thead>
                <tbody>
                    {#each fracList as f (f.id)}
                        <tr class="clickable" class:selected={f.id === selectedFrac} on:click={() => { selectedFrac = f.id; rank = 1; }}>
                            <td>{f.id}</td>
                            <td>{f.name}</td>
                            <td>{f.online}</td>
                            <td>{f.total}</td>
                            <td class="ap-muted">{f.leader || '—'}</td>
                        </tr>
                    {/each}
                </tbody>
            </table>
        </div>
    </div>

    <div class="ap-col ap-grow ap-scroll">
        <div class="ap-card" use:autohide>
            <h3>Игрок</h3>
            <div class="ap-row">
                <input class="w80" placeholder="ID" bind:value={targetId} />
                <span class="ap-muted">{targetName || (idOk ? 'не найден онлайн' : 'введите ID игрока')}</span>
            </div>
        </div>
        {#if frac}
            <div class="ap-card" use:autohide>
                <h3>{frac.name} (ID {frac.id})</h3>
                <div class="ap-row">
                    <Btn cmd="setleader" kind="primary" disabled={!idOk} on:click={() => { action('setleader', { id: Number(targetId), frac: frac.id }); refresh(); }}>Назначить лидером (setleader)</Btn>
                </div>
                <div class="ap-row">
                    <Select bind:value={rank} options={frac.ranks.filter(r => r.rank < frac.leaderRank).map(r => ({ value: r.rank, label: `${r.rank} — ${r.name}` }))} />
                    <Btn cmd="setfracrank" disabled={!idOk} on:click={() => { action('setfracrank', { id: Number(targetId), rank: Number(rank) }); refresh(); }}>Установить ранг</Btn>
                </div>
                <div class="ap-muted">Ранг ставится в текущей фракции игрока. Лидерский ранг — только через «Назначить лидером».</div>
            </div>
        {:else}
            <div class="ap-empty">Выберите фракцию слева, чтобы назначить лидера или ранг</div>
        {/if}
        <div class="ap-card" use:autohide>
            <h3>Исключение</h3>
            <div class="ap-row">
                <Btn cmd="delleader" kind="danger" disabled={!idOk} on:click={() => { action('delleader', { id: Number(targetId) }); refresh(); }}>Снять лидера (delleader)</Btn>
                <Btn cmd="delfrac" kind="danger" disabled={!idOk} on:click={() => { action('delfrac', { id: Number(targetId) }); refresh(); }}>Выгнать из фракции (delfrac)</Btn>
            </div>
        </div>
        {#if frac}
            <div class="ap-card" use:autohide>
                <h3>Онлайн во фракции ({members.length})</h3>
                {#each members as m (m.id)}
                    <div class="ap-list-item selectable" on:click={() => targetId = String(m.id)}>
                        <span>[{m.id}] {m.name}</span><span class="ap-muted">ур. {m.lvl}</span>
                    </div>
                {:else}
                    <div class="ap-empty">Никого онлайн</div>
                {/each}
            </div>
        {/if}
    </div>
</div>
