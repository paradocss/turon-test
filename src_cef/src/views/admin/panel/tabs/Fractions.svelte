<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import Num from '../Num.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { fractions, players, action, request } from '../store';

    onMount(() => {
        request('fractions');
        request('players');
    });

    let selectedFrac = null;
    let search = '';
    let leaderId = '';
    let rankId = '';
    let kickId = '';
    let rank = 1;

    $: fracList = $fractions || [];
    $: shownFracs = fracList.filter(f => {
        const s = search.toLowerCase().trim();
        return !s || String(f.id) === s || String(f.name).toLowerCase().includes(s) || String(f.leader || '').toLowerCase().includes(s);
    });
    $: frac = fracList.find(f => f.id === selectedFrac) || null;
    $: members = frac ? ($players || []).filter(p => p.frac === frac.id) : [];
    $: onlineBy = (name) => ($players || []).find(p => p.name === name);
    $: leaderOn = frac && frac.leader ? onlineBy(frac.leader) : null;
    $: rankOptions = frac ? frac.ranks.filter(r => r.rank < frac.leaderRank).map(r => ({ value: r.rank, label: `${r.rank} — ${r.name}` })) : [];

    const who = (id) => {
        const s = String(id).trim();
        if (s === '') return { ok: false, text: 'Введите ID игрока' };
        const p = ($players || []).find(p => String(p.id) === s);
        return { ok: !isNaN(Number(s)), text: p ? `${p.name}${p.fracName && p.fracName !== '-' ? ' · ' + p.fracName : ''}` : 'Не найден онлайн' };
    };
    $: wLeader = who(leaderId);
    $: wRank = who(rankId);
    $: wKick = who(kickId);

    const refresh = () => setTimeout(() => { request('fractions'); request('players'); }, 600);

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
    const fill = (id) => { leaderId = String(id); rankId = String(id); kickId = String(id); };
</script>

<div class="amain">
    <section class="acol is-grow">
        <div class="arow">
            <input class="ain ain--grow" type="text" placeholder="Фракция или ник лидера" aria-label="Поиск фракции" bind:value={search} />
            <button class="abtn" type="button" on:click={() => request('fractions')}><Icon name="refresh-cw" /><span>Обновить</span></button>
        </div>
        <div class="box box--flush ascroll">
            <table class="atable">
                <thead><tr><th class="num" style="width: calc(3 * var(--srv-rem))">ID</th><th>Фракция</th><th class="num">Онлайн</th><th class="num">Всего</th><th>Лидер</th></tr></thead>
                <tbody>
                    {#if !$fractions}
                        {#each Array(8) as _}
                            <tr><td><span class="askel" style="width: 60%"></span></td><td><span class="askel" style="width: 70%"></span></td><td><span class="askel" style="width: 50%"></span></td><td><span class="askel" style="width: 50%"></span></td><td><span class="askel" style="width: 70%"></span></td></tr>
                        {/each}
                    {:else}
                        {#each shownFracs as f (f.id)}
                            <tr class="is-click" class:is-selected={f.id === selectedFrac} on:click={() => { selectedFrac = f.id; rank = 1; }}>
                                <td class="num amuted">{f.id}</td>
                                <td><b style="font-weight: 600">{f.name}</b></td>
                                <td class="num" style="color: {f.online > 0 ? 'var(--success)' : 'var(--text-muted)'}">{f.online}</td>
                                <td class="num">{f.total}</td>
                                <td>
                                    {#if f.leader}<span class="cell"><span>{f.leader}</span>{#if onlineBy(f.leader)}<span class="dot dot--on" title="В сети"></span>{/if}</span>
                                    {:else}<span class="amuted">не назначен</span>{/if}
                                </td>
                            </tr>
                        {/each}
                    {/if}
                </tbody>
            </table>
            {#if $fractions && !shownFracs.length}<div class="aempty"><span class="aempty__x">Ничего не найдено</span></div>{/if}
        </div>
        <div class="ahint">Сервер знает состав только онлайн. Точка у лидера — он сейчас в сети.</div>
    </section>

    <section class="acol is-scroll" style="width: calc(27 * var(--srv-rem)); flex: none">
        {#if frac}
            <div class="box">
                <div class="box__h"><Icon name="flag" /><span>{frac.name} · ID {frac.id}</span></div>
                <div class="kvg kvg--3">
                    <div class="kc"><span>Онлайн</span><b>{frac.online}</b></div>
                    <div class="kc"><span>Всего</span><b>{frac.total}</b></div>
                    <div class="kc"><span>Рангов</span><b>{frac.ranks.length}</b></div>
                </div>
                <div class="alabel" style="margin: calc(0.75 * var(--srv-rem)) 0 calc(0.375 * var(--srv-rem))">Текущий лидер</div>
                {#if frac.leader}
                    <SrvPlayerMini nick={frac.leader} pid={leaderOn ? leaderOn.id : ''} faction={`ранг ${frac.leaderRank}`} status={leaderOn ? 'on' : 'off'} admin={leaderOn ? leaderOn.admin : 0} />
                {:else}
                    <span class="pill-warn"><Icon name="triangle-alert" /><span>Лидер не назначен</span></span>
                {/if}
            </div>
        {:else}
            <div class="box"><div class="aempty" style="padding: calc(1 * var(--srv-rem))"><Icon name="flag" /><div class="aempty__x">Выберите фракцию слева, чтобы назначить лидера или ранг</div></div></div>
        {/if}

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="crown" /><span>Назначить лидером</span><span class="agrow"></span><span class="box__note">setleader</span></div>
            <div class="arow">
                <Num bind:value={leaderId} placeholder="ID" width="calc(5 * var(--srv-rem))" label="ID игрока" />
                <span class="asec agrow aclamp">{frac ? wLeader.text : 'Сначала выберите фракцию'}</span>
                <Btn cmd="setleader" kind="primary" disabled={!frac || !wLeader.ok} on:click={() => { action('setleader', { id: Number(leaderId), frac: frac.id }); refresh(); }}>Назначить</Btn>
            </div>
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="trending-up" /><span>Установить ранг</span><span class="agrow"></span><span class="box__note">setfracrank</span></div>
            <div class="arow">
                <Num bind:value={rankId} placeholder="ID" width="calc(5 * var(--srv-rem))" label="ID игрока" />
                <Select class="agrow" bind:value={rank} placeholder={frac ? 'Ранг фракции' : 'Выберите фракцию'} disabled={!frac} options={rankOptions} />
                <Btn cmd="setfracrank" disabled={!frac || !wRank.ok} on:click={() => { action('setfracrank', { id: Number(rankId), rank: Number(rank) }); refresh(); }}>Установить</Btn>
            </div>
            <div class="ahint" style="margin-top: calc(0.375 * var(--srv-rem))">{rankId ? wRank.text + '. ' : ''}Ранг ставится в текущей фракции игрока. Лидерский ранг — только через «Назначить лидером».</div>
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="user-x" /><span>Снять лидера · выгнать</span><span class="agrow"></span><span class="box__note">delleader / delfrac</span></div>
            <div class="arow">
                <Num bind:value={kickId} placeholder="ID" width="calc(5 * var(--srv-rem))" label="ID игрока" />
                <span class="asec agrow aclamp">{wKick.text}</span>
            </div>
            <div class="g2b" style="margin-top: calc(0.5 * var(--srv-rem))">
                <Btn cmd="delleader" block kind={confirm === 'dl' ? 'confirm' : 'danger'} disabled={!wKick.ok} on:click={() => twoStep('dl', () => { action('delleader', { id: Number(kickId) }); refresh(); })}>{confirm === 'dl' ? 'Точно снять?' : 'Снять лидера'}</Btn>
                <Btn cmd="delfrac" block kind={confirm === 'df' ? 'confirm' : 'danger'} disabled={!wKick.ok} on:click={() => twoStep('df', () => { action('delfrac', { id: Number(kickId) }); refresh(); })}>{confirm === 'df' ? 'Точно выгнать?' : 'Выгнать из фракции'}</Btn>
            </div>
            {#if frac && frac.leader && !leaderOn}<div class="ahint" style="margin-top: calc(0.375 * var(--srv-rem))">Лидер не в сети — снять его из панели нельзя (delleader работает по ID онлайн-игрока).</div>{/if}
        </div>

        {#if frac}
            <div class="box">
                <div class="box__h"><Icon name="users" /><span>Онлайн во фракции · {members.length}</span></div>
                {#each members as m (m.id)}
                    <button class="fm" type="button" title="Подставить ID во все поля" on:click={() => fill(m.id)}>
                        <span class="agrow aclamp">[{m.id}] {m.name}</span><span class="amuted">ур. {m.lvl}</span>
                    </button>
                {:else}
                    <div class="ahint">Никого онлайн</div>
                {/each}
            </div>
        {/if}
    </section>
</div>
