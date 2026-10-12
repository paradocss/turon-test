<script>
    import { onMount } from 'svelte';
    import Btn from '../Btn.svelte';
    import { init, players, card, items, selectedId, request, action } from '../store';

    let search = '';
    let sortKey = 'id';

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

    // поля ввода
    let money = 10000;
    let itemId = '';
    let itemCount = 1;
    let itemData = '';
    let weaponId = '';
    let serial = '';
    let jailMin = 30, jailReason = '';
    let muteMin = 30, muteReason = '';
    let warnReason = '';
    let kickReason = '';
    let banDays = 7, banReason = '', banHard = false;
    let adminLevel = 1;
    let vipRank = 1, vipDays = 30;
    let itemSearch = '';

    $: itemList = ($items && $items.items || []).filter(i => !itemSearch || i.name.toLowerCase().includes(itemSearch.toLowerCase()) || i.id.toLowerCase().includes(itemSearch.toLowerCase()));
    $: weaponList = ($items && $items.weapons) || [];

    const run = (name, args = {}) => {
        if (!$card) return;
        action(name, { id: $card.id, ...args });
    };
    const need = (reason) => reason && reason.trim().length >= 2;

    let confirmBan = false;
    const doBan = () => {
        if (!need(banReason)) return;
        if (!confirmBan) { confirmBan = true; setTimeout(() => confirmBan = false, 4000); return; }
        confirmBan = false;
        run('ban', { days: Number(banDays), reason: banReason, hard: banHard });
    };
</script>

<div class="ap-split">
    <div class="ap-col" style="width: 440px; min-width: 440px;">
        <div class="ap-row">
            <input class="ap-grow" placeholder="Поиск: ID, имя или фракция" bind:value={search} />
            <select bind:value={sortKey}>
                <option value="id">по ID</option>
                <option value="name">по имени</option>
                <option value="lvl">по уровню</option>
            </select>
            <button class="ap-btn" on:click={() => request('players')}>Обновить</button>
        </div>
        <div class="ap-muted" style="margin-bottom: 6px">Онлайн: {($players || []).length}{search ? ` · найдено: ${filtered.length}` : ''}</div>
        <div class="ap-scroll">
            <table class="ap-table">
                <thead>
                    <tr><th>ID</th><th>Имя</th><th>Ур.</th><th>Пинг</th><th>Фракция</th><th>Деньги</th></tr>
                </thead>
                <tbody>
                    {#each filtered as p (p.id)}
                        <tr class="clickable" class:selected={p.id === $selectedId} on:click={() => pick(p)}>
                            <td>{p.id}</td>
                            <td>{p.name}{#if p.admin > 0}<span class="ap-badge gold">A{p.admin}</span>{/if}</td>
                            <td>{p.lvl}</td>
                            <td>{p.ping}</td>
                            <td class="ap-muted">{p.fracName}</td>
                            <td>${Number(p.money).toLocaleString('ru-RU')}</td>
                        </tr>
                    {/each}
                </tbody>
            </table>
            {#if !filtered.length}<div class="ap-empty">Никого не найдено</div>{/if}
        </div>
    </div>

    <div class="ap-col ap-grow ap-scroll">
        {#if $selectedId < 0}
            <div class="ap-empty">Выберите игрока из списка</div>
        {:else if !$card}
            <div class="ap-empty">Загрузка карточки… (игрок мог выйти)</div>
        {:else}
            <div class="ap-card">
                <div class="ap-row" style="justify-content: space-between">
                    <div>
                        <div style="font-family: 'TTNorms-Bold'; font-size: 18px">{$card.name} <span class="ap-muted">[{$card.id}] · UUID {$card.uuid}</span></div>
                        <div class="ap-muted">
                            {$card.fraction !== '-' ? `${$card.fraction} · ${$card.fracRankName} (${$card.fracRank})` : 'Без фракции'}
                            {#if $card.admin > 0}<span class="ap-badge gold">Админ {$card.admin}</span>{/if}
                            {#if $card.vip > 0}<span class="ap-badge green">VIP {$card.vip}{$card.vipDate ? ` до ${$card.vipDate}` : ''}</span>{/if}
                            {#if $card.dead}<span class="ap-badge red">Мёртв</span>{/if}
                            {#if $card.demorgan > 0}<span class="ap-badge red">Деморган {$card.demorgan} мин.</span>{/if}
                            {#if $card.mute > 0}<span class="ap-badge red">Мут {$card.mute} мин.</span>{/if}
                        </div>
                    </div>
                    <button class="ap-btn" on:click={() => request('player', { id: $card.id })}>Обновить</button>
                </div>
                <div class="ap-stats" style="margin-top: 10px">
                    <div><span>Уровень:</span> {$card.lvl} ({$card.exp} exp)</div>
                    <div><span>Наличные:</span> ${Number($card.money).toLocaleString('ru-RU')}</div>
                    <div><span>Банк. счёт:</span> {$card.bank}</div>
                    <div><span>HP / Броня:</span> {$card.hp} / {$card.armor}</div>
                    <div><span>Пинг:</span> {$card.ping}</div>
                    <div><span>Измерение:</span> {$card.dimension}</div>
                    <div><span>Варны:</span> {$card.warns}/3</div>
                    <div><span>K / D:</span> {$card.kills} / {$card.deaths}</div>
                    <div><span>Создан:</span> {$card.created}</div>
                    {#if $card.reds >= 0}<div><span>RedBucks:</span> {$card.reds}</div>{/if}
                    <div><span>В транспорте:</span> {$card.inVehicle ? 'да' : 'нет'}</div>
                </div>
            </div>

            <div class="ap-card">
                <h3>Основное</h3>
                <div class="ap-row">
                    <Btn cmd="tp" on:click={() => run('tp')}>К нему (tp)</Btn>
                    <Btn cmd="metp" on:click={() => run('metp')}>К себе (metp)</Btn>
                    <Btn cmd="sp" on:click={() => run('sp')}>Следить (sp)</Btn>
                    <Btn cmd="sethp" kind="green" on:click={() => run('heal')}>Вылечить (sethp 100)</Btn>
                    <Btn cmd="revive" kind="green" on:click={() => run('revive')}>Оживить (revive)</Btn>
                </div>
                <div class="ap-row">
                    <input class="w140" type="number" min="1" max={$init.limits.money} bind:value={money} />
                    <Btn cmd="givemoney" on:click={() => run('givemoney', { amount: Number(money) })}>Выдать деньги</Btn>
                </div>
            </div>

            <div class="ap-card">
                <h3>Предметы и оружие</h3>
                <div class="ap-row">
                    <input class="w100" placeholder="Фильтр" bind:value={itemSearch} />
                    <select class="ap-grow" style="min-width: 220px" bind:value={itemId}>
                        <option value="">— предмет ({itemList.length}) —</option>
                        {#each itemList as it}<option value={it.id}>{it.name} ({it.id})</option>{/each}
                    </select>
                </div>
                <div class="ap-row">
                    <span class="ap-muted">Кол-во</span>
                    <input class="w60" type="number" min="1" max={$init.limits.items} bind:value={itemCount} title="Количество" />
                    <input class="w100" placeholder="Данные" bind:value={itemData} title="Необязательно (как 3-й аргумент /additem)" />
                    <Btn cmd="additem" disabled={!itemId} on:click={() => run('additem', { item: itemId, count: Number(itemCount), data: itemData })}>Выдать предмет</Btn>
                </div>
                <div class="ap-row">
                    <select class="ap-grow" bind:value={weaponId}>
                        <option value="">— оружие —</option>
                        {#each weaponList as w}<option value={w.id}>{w.name} ({w.id}){w.strong ? ' · с 6 ур.' : ''}</option>{/each}
                    </select>
                    <input class="w100" placeholder="Серийник (авто)" maxlength="9" bind:value={serial} />
                    <Btn cmd="givegun" disabled={!weaponId} on:click={() => run('givegun', { weapon: weaponId, serial })}>Выдать оружие</Btn>
                </div>
            </div>

            <div class="ap-card">
                <h3>Наказания <span class="ap-muted" style="text-transform: none">(причина обязательна)</span></h3>
                <div class="ap-row">
                    <input class="w60" type="number" min="5" max="10080" bind:value={jailMin} title="Минуты" />
                    <input class="ap-grow" placeholder="Причина тюрьмы" maxlength="100" bind:value={jailReason} />
                    <Btn cmd="jail" kind="danger" disabled={!need(jailReason)} on:click={() => run('jail', { minutes: Number(jailMin), reason: jailReason })}>Тюрьма</Btn>
                    <Btn cmd="unjail" on:click={() => run('unjail')}>Выпустить</Btn>
                </div>
                <div class="ap-row">
                    <input class="w60" type="number" min="5" max="10080" bind:value={muteMin} title="Минуты" />
                    <input class="ap-grow" placeholder="Причина мута" maxlength="100" bind:value={muteReason} />
                    <Btn cmd="mute" kind="danger" disabled={!need(muteReason)} on:click={() => run('mute', { minutes: Number(muteMin), reason: muteReason })}>Мут</Btn>
                    <Btn cmd="unmute" on:click={() => run('unmute')}>Снять мут</Btn>
                </div>
                <div class="ap-row">
                    <input class="ap-grow" placeholder="Причина варна" maxlength="100" bind:value={warnReason} />
                    <Btn cmd="warn" kind="danger" disabled={!need(warnReason)} on:click={() => run('warn', { reason: warnReason })}>Варн</Btn>
                </div>
                <div class="ap-row">
                    <input class="ap-grow" placeholder="Причина кика" maxlength="100" bind:value={kickReason} />
                    <Btn cmd="kick" kind="danger" disabled={!need(kickReason)} on:click={() => run('kick', { reason: kickReason })}>Кик</Btn>
                </div>
                <div class="ap-row">
                    <input class="w60" type="number" min="1" max="3650" bind:value={banDays} title="Дней (3650 = навсегда)" />
                    <input class="ap-grow" placeholder="Причина бана" maxlength="100" bind:value={banReason} />
                    <label class="ap-check" title={$init.access.hardban && !$init.access.hardban.ok ? `Хардбан с ${$init.access.hardban.min} ур.` : 'Бан по железу'}>
                        <input type="checkbox" bind:checked={banHard} disabled={!$init.access.hardban || !$init.access.hardban.ok} /> Хард
                    </label>
                    <Btn cmd={banHard ? 'hardban' : 'ban'} kind="danger" disabled={!need(banReason)} on:click={doBan}>{confirmBan ? 'Точно забанить?' : 'Бан'}</Btn>
                </div>
            </div>

            <div class="ap-card">
                <h3>Статус</h3>
                <div class="ap-row">
                    <span class="ap-muted">VIP</span>
                    <select bind:value={vipRank}>
                        {#each [0, 1, 2, 3, 4, 5] as r}<option value={r}>{r}</option>{/each}
                    </select>
                    <input class="w60" type="number" min="1" max="1095" bind:value={vipDays} title="Дней" />
                    <Btn cmd="givevip" on:click={() => run('givevip', { rank: Number(vipRank), days: Number(vipDays) })}>Выдать VIP</Btn>
                </div>
                <div class="ap-row">
                    <span class="ap-muted">Админ-уровень</span>
                    <select bind:value={adminLevel}>
                        {#each [1, 2, 3, 4, 5, 6, 7, 8] as l}<option value={l}>{l}</option>{/each}
                    </select>
                    <Btn cmd="setadmin" kind="danger" on:click={() => run('setadmin', { level: Number(adminLevel) })}>Сделать админом</Btn>
                </div>
            </div>
        {/if}
    </div>
</div>
