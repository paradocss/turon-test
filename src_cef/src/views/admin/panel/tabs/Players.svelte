<script>
    import { autohide } from '../access';
    import Select from '../Select.svelte';
    import Num from '../Num.svelte';
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { init, players, card, items, selectedId, request, action } from '../store';
    import { canAny } from '../access';

    let search = '';
    let sortKey = 'id';
    const sorts = [{ value: 'id', label: 'ID' }, { value: 'name', label: 'Имя' }, { value: 'lvl', label: 'Уровень' }];

    $: filtered = ($players || [])
        .filter(p => {
            if (!search) return true;
            const s = search.toLowerCase().trim();
            return String(p.id) === s || p.name.toLowerCase().includes(s) || (p.fracName || '').toLowerCase().includes(s);
        })
        .sort((a, b) => sortKey === 'name' ? a.name.localeCompare(b.name) : (sortKey === 'lvl' ? b.lvl - a.lvl : a.id - b.id));

    const pick = (p) => {
        selectedId.set(p.id);
        card.set(null);
        request('player', { id: p.id });
    };

    onMount(() => {
        request('players');
        if ($selectedId >= 0) request('player', { id: $selectedId });
        if (!$items) request('items');
    });

    // Игрок вышел: выбран, список уже пришёл, а в нём его нет
    $: left = $selectedId >= 0 && ($players || []).length > 0 && !($players || []).find(p => p.id === $selectedId);
    $: leftName = $card && $card.id === $selectedId ? $card.name : `ID ${$selectedId}`;
    const closeCard = () => { selectedId.set(-1); card.set(null); };

    // поля ввода
    let money = '10000';
    let itemId = '';
    let itemCount = '1';
    let itemData = '';
    let weaponId = '';
    let serial = '';
    let reason = '';
    let jailMin = '30', muteMin = '30';
    let banDays = '7', banHard = false;
    let adminLevel = 1;
    let vipRank = 1, vipDays = '30';

    $: itemList = ($items && $items.items || []).map(it => ({ value: it.id, label: it.name, sub: `id ${it.id}` }));
    $: weaponList = (($items && $items.weapons) || []).map(w => ({ value: w.id, label: w.name, sub: w.strong ? `${w.id} · с 6 ур.` : w.id }));
    $: adminLevels = [1, 2, 3, 4, 5, 6, 7, 8].filter(l => !$init || l <= Math.max(1, Math.min(8, $init.level))).map(l => ({ value: l, label: String(l) }));

    const run = (name, args = {}) => {
        if (!$card) return;
        action(name, { id: $card.id, ...args });
    };
    const need = (r) => r && r.trim().length >= 2;
    $: reasonOk = need(reason);
    $: hardAcc = $init.access.hardban || { ok: false, min: 9 };

    let confirmBan = false;
    const doBan = () => {
        if (!need(reason)) return;
        if (!confirmBan) { confirmBan = true; setTimeout(() => confirmBan = false, 4000); return; }
        confirmBan = false;
        run('ban', { days: Number(banDays), reason, hard: banHard });
    };

    $: c = $card;
    $: badges = c ? [
        c.vip > 0 ? { t: `VIP ${c.vip}${c.vipDate ? ' до ' + c.vipDate : ''}`, cls: 'abadge--vip' } : null,
        c.dead ? { t: 'Мёртв', cls: 'abadge--danger' } : null,
        c.demorgan > 0 ? { t: `Деморган ${c.demorgan} мин`, cls: 'abadge--danger' } : null,
        c.mute > 0 ? { t: `Мут ${c.mute} мин`, cls: 'abadge--danger' } : null,
        c.admin > 0 ? { t: `Админ ${c.admin}`, cls: '' } : null,
    ].filter(Boolean) : [];
    $: stats = c ? [
        ['Уровень · опыт', `ур. ${c.lvl} · ${fmt(c.exp)} exp`],
        ['HP / броня', `${c.hp} / ${c.armor}`, c.dead ? 'var(--danger)' : ''],
        ['Варны', `${c.warns} / 3`, c.warns > 0 ? 'var(--warning)' : ''],
        c.reds >= 0 ? ['RedBucks', `${fmt(c.reds)} RB`, 'var(--donate)'] : null,
        ['Наличные', `${fmt(c.money)} $`, 'var(--money)'],
        ['Банк. счёт', String(c.bank), 'var(--money)'],
        ['Пинг', `${c.ping} мс`, c.ping > 120 ? 'var(--warning)' : ''],
        ['K / D', `${c.kills} / ${c.deaths}`],
        ['Измерение', String(c.dimension)],
        ['В транспорте', c.inVehicle ? 'да' : 'нет'],
        ['Создан', c.created],
        ['Фракция', c.fraction !== '-' ? `${c.fracRankName} (${c.fracRank})` : '—'],
    ].filter(Boolean) : [];
    $: facLine = c ? (c.fraction !== '-' ? `${c.fraction} · ${c.fracRankName} (${c.fracRank})` : 'Без фракции') : '';
</script>

<div class="amain">
    <section class="acol p-list">
        <div class="arow">
            <input class="ain ain--grow" type="text" placeholder="ID, ник или фракция" aria-label="Поиск игроков" bind:value={search} />
            <button class="abtn abtn--icon" type="button" title="Обновить список" aria-label="Обновить список" on:click={() => request('players')}><Icon name="refresh-cw" /></button>
        </div>
        <div class="arow is-between">
            <div class="ui-seg aseg">
                {#each sorts as s}
                    <button class="ui-seg__item" class:is-selected={sortKey === s.value} type="button" on:click={() => sortKey = s.value}>{s.label}</button>
                {/each}
            </div>
            <span class="arow ahint"><span class="dot dot--on"></span><span>Онлайн {($players || []).length}{search ? ` · найдено ${filtered.length}` : ''}</span></span>
        </div>
        <div class="box box--flush ascroll">
            <table class="atable">
                <thead>
                    <tr><th class="num">ID</th><th>Ник</th><th class="num">Ур.</th><th class="num">Пинг</th><th>Фракция</th><th class="num">$</th></tr>
                </thead>
                <tbody>
                    {#each filtered as p (p.id)}
                        <tr class="is-click" class:is-selected={p.id === $selectedId} on:click={() => pick(p)}>
                            <td class="num amuted">{p.id}</td>
                            <td class="is-clip" style="max-width: calc(11 * var(--srv-rem))" title={p.name}><span class="cell"><b style="font-weight: 600">{p.name}</b>{#if p.admin > 0}<span class="abadge">A{p.admin}</span>{/if}</span></td>
                            <td class="num">{p.lvl}</td>
                            <td class="num" style="color: {p.ping > 120 ? 'var(--warning)' : 'var(--text-secondary)'}">{p.ping}</td>
                            <td class="asec is-clip" title={p.fracName}>{p.fracName}</td>
                            <td class="num">{fmt(p.money)}</td>
                        </tr>
                    {/each}
                </tbody>
            </table>
            {#if !filtered.length}<div class="aempty"><span class="aempty__x">Никого не найдено по запросу</span></div>{/if}
        </div>
        <div class="ahint">Список обновляется сам каждые 5 с.</div>
    </section>

    {#if $selectedId < 0}
        <section class="acol is-grow">
            <div class="box box--fill"><div class="aempty"><Icon name="user" /><div class="aempty__t">Игрок не выбран</div><div class="aempty__x">Выберите игрока из списка слева</div></div></div>
        </section>
    {:else if left}
        <section class="acol is-grow">
            <div class="box box--fill"><div class="aempty">
                <Icon name="log-out" />
                <div class="aempty__t">{leftName} вышел с сервера</div>
                <div class="aempty__x">Действия с карточкой недоступны.</div>
                <div class="arow"><button class="abtn abtn--ghost" type="button" on:click={closeCard}>Закрыть карточку</button></div>
            </div></div>
        </section>
    {:else if !$card}
        <section class="acol is-grow">
            <div class="box box--fill"><div class="aload"><span class="aspin"></span><span>Загрузка карточки… (игрок мог выйти)</span></div></div>
        </section>
    {:else}
        <section class="acol is-grow is-scroll">
            <div class="box p-card-head">
                <div class="agrow">
                    <SrvPlayerMini nick={c.name} pid={c.id} lvl={c.lvl} faction={facLine} admin={c.admin} size="lg" />
                    {#if badges.length}
                        <div class="awrap p-badges">{#each badges as b}<span class="abadge {b.cls}">{b.t}</span>{/each}</div>
                    {/if}
                </div>
                <span class="amono amuted">UUID {c.uuid}</span>
                <button class="abtn" type="button" on:click={() => request('player', { id: c.id })}><Icon name="refresh-cw" /><span>Обновить</span></button>
            </div>

            <div class="kvg kvg--auto">
                {#each stats as s}<div class="kc"><span>{s[0]}</span><b style="color: {s[2] || 'var(--text-primary)'}">{s[1]}</b></div>{/each}
            </div>

            <div class="pgrid">
                <div class="box" class:is-wide={!canAny($init, ['additem', 'givegun'])} use:autohide>
                    <div class="box__h"><Icon name="navigation" /><span>Основное</span></div>
                    <div class="awrap">
                        <Btn cmd="sp" icon="scan-eye" on:click={() => run('sp')}>Следить</Btn>
                        <Btn cmd="tp" icon="arrow-up-right" on:click={() => run('tp')}>К нему</Btn>
                        <Btn cmd="metp" icon="move" on:click={() => run('metp')}>К себе</Btn>
                        <Btn cmd="sethp" icon="heart-pulse" on:click={() => run('heal')}>Вылечить</Btn>
                        <Btn cmd="revive" icon="heart-pulse" on:click={() => run('revive')}>Оживить</Btn>
                    </div>
                    <div class="arow">
                        <Num bind:value={money} min={1} max={$init.limits.money} width="calc(8 * var(--srv-rem))" label="Сумма" />
                        <span class="amuted agrow aclamp">$ · 1–{fmt($init.limits.money)}</span>
                        <Btn cmd="givemoney" icon="banknote" on:click={() => run('givemoney', { amount: Number(money) })}>Выдать деньги</Btn>
                    </div>
                </div>

                <div class="box" use:autohide>
                    <div class="box__h"><Icon name="package" /><span>Предметы и оружие</span></div>
                    <Select bind:value={itemId} placeholder={`Предмет · ${itemList.length} шт.`} options={itemList} />
                    <div class="arow">
                        <Num bind:value={itemCount} min={1} max={$init.limits.items} maxlength={5} label="Количество" />
                        <input class="ain ain--grow" placeholder="Данные (необязательно)" aria-label="Данные предмета"
                               title="Необязательно (как 3-й аргумент /additem)" bind:value={itemData} />
                        <Btn cmd="additem" disabled={!itemId} on:click={() => run('additem', { item: itemId, count: Number(itemCount), data: itemData })}>Выдать предмет</Btn>
                    </div>
                    <div class="ahint" style="margin-top: calc(0.25 * var(--srv-rem))">Количество 1–{fmt($init.limits.items)}</div>
                    <div style="margin-top: calc(0.75 * var(--srv-rem))"><Select bind:value={weaponId} placeholder={`Оружие · ${weaponList.length} шт.`} options={weaponList} /></div>
                    <div class="arow">
                        <input class="ain ain--grow" placeholder="Серийник (авто)" maxlength="9" aria-label="Серийный номер" bind:value={serial} />
                        <Btn cmd="givegun" disabled={!weaponId} on:click={() => run('givegun', { weapon: weaponId, serial })}>Выдать оружие</Btn>
                    </div>
                    <div class="ahint" style="margin-top: calc(0.25 * var(--srv-rem))">Пустой серийник сгенерируется автоматически</div>
                </div>

                <div class="box is-wide" use:autohide>
                    <div class="box__h"><Icon name="gavel" /><span>Наказания</span></div>
                    <div class="arow">
                        <input class="ain ain--grow" class:is-invalid={!reasonOk} maxlength="100" placeholder="Причина — обязательно для любого наказания"
                               aria-label="Причина наказания" bind:value={reason} />
                        <span class="ahint" class:is-err={!reasonOk}>{reasonOk ? 'Причина будет указана в наказании' : 'Минимум 2 символа'}</span>
                    </div>
                    <div class="pun-grid">
                        <div class="pun">
                            <span class="alabel">Тюрьма</span>
                            <span class="arow"><Num bind:value={jailMin} min={5} max={10080} maxlength={5} label="Минуты тюрьмы" /><span class="ahint">мин</span></span>
                            <Btn cmd="jail" kind="danger" block disabled={!reasonOk} on:click={() => run('jail', { minutes: Number(jailMin), reason })}>Тюрьма</Btn>
                        </div>
                        <div class="pun">
                            <span class="alabel">Мут</span>
                            <span class="arow"><Num bind:value={muteMin} min={5} max={10080} maxlength={5} label="Минуты мута" /><span class="ahint">мин</span></span>
                            <Btn cmd="mute" kind="danger" block disabled={!reasonOk} on:click={() => run('mute', { minutes: Number(muteMin), reason })}>Мут</Btn>
                        </div>
                        <div class="pun">
                            <span class="alabel">Варн</span>
                            <span class="ahint">Сейчас {c.warns} / 3</span>
                            <Btn cmd="warn" kind="danger" block disabled={!reasonOk} on:click={() => run('warn', { reason })}>Варн</Btn>
                        </div>
                        <div class="pun">
                            <span class="alabel">Кик</span>
                            <span class="ahint">Отключить от сервера</span>
                            <Btn cmd="kick" kind="danger" block disabled={!reasonOk} on:click={() => run('kick', { reason })}>Кик</Btn>
                        </div>
                        <div class="pun">
                            <span class="alabel">Бан</span>
                            <span class="arow">
                                <Num bind:value={banDays} min={1} max={3650} maxlength={4} label="Дней (3650 = навсегда)" />
                                <span class="ahint">дн.</span>
                            </span>
                            <span class="arow">
                                <label class="ui-check" title={!hardAcc.ok ? (hardAcc.min < 0 ? 'Хардбан — только директор' : `Хардбан с ${hardAcc.min} ур.`) : 'Бан по железу'}
                                       class:is-disabled={!hardAcc.ok}>
                                    <input type="checkbox" bind:checked={banHard} disabled={!hardAcc.ok} />
                                    <span class="ui-check__box"><Icon name="check" /></span><span>Хард</span>
                                </label>
                                {#if !hardAcc.ok}<span class="abtn__lock" class:abtn__lock--dir={hardAcc.min < 0}><Icon name={hardAcc.min < 0 ? 'crown' : 'lock'} />{hardAcc.min < 0 ? 'Только директор' : `с ${hardAcc.min} ур.`}</span>{/if}
                            </span>
                            <Btn cmd={banHard ? 'hardban' : 'ban'} kind={confirmBan ? 'confirm' : 'danger'} block disabled={!reasonOk} on:click={doBan}>{confirmBan ? 'Точно забанить?' : 'Бан'}</Btn>
                        </div>
                    </div>
                    <div class="awrap" style="margin-top: calc(0.625 * var(--srv-rem))">
                        <Btn cmd="unjail" icon="door-open" on:click={() => run('unjail')}>Выпустить из тюрьмы</Btn>
                        <Btn cmd="unmute" icon="undo-2" on:click={() => run('unmute')}>Снять мут</Btn>
                        <span class="ahint">Срок: тюрьма и мут 5–10 080 мин, бан 1–3650 дн. (3650 — навсегда)</span>
                    </div>
                </div>

                <div class="box is-wide" use:autohide>
                    <div class="box__h"><Icon name="crown" /><span>Статус</span></div>
                    <div class="awrap">
                        <span class="alabel">VIP</span>
                        <Select width="calc(6 * var(--srv-rem))" bind:value={vipRank} options={[0, 1, 2, 3, 4, 5].map(r => ({ value: r, label: String(r) }))} />
                        <Num bind:value={vipDays} min={1} max={1095} maxlength={4} label="Дней VIP" />
                        <span class="amuted">дней</span>
                        <Btn cmd="givevip" on:click={() => run('givevip', { rank: Number(vipRank), days: Number(vipDays) })}>Выдать VIP</Btn>
                        <span style="width: calc(1.5 * var(--srv-rem))"></span>
                        <span class="alabel">Админ-уровень</span>
                        <Select width="calc(5 * var(--srv-rem))" bind:value={adminLevel} options={adminLevels} />
                        <Btn cmd="setadmin" kind="danger" icon="shield" on:click={() => run('setadmin', { level: Number(adminLevel) })}>Сделать админом</Btn>
                    </div>
                </div>
            </div>
        </section>
    {/if}
</div>
