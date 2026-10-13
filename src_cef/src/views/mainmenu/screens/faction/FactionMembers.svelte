<script>
    // Фракция · Состав и ранги (макет FactionMembers.dc.html). Данные — планшет (fapi.js): membersLoad → table.members,
    // rpc getRanks / getSettings (права из mainInit). Действия (права проверяет сервер, здесь — только видимость кнопок):
    // invitePlayer(ник или ID) — Invite; updatePlayerRank(uuid, rank) — SetRank и ранг ниже своего; deletePlayer(uuid) — UnInvite;
    // права ранга (лидер): rankAccessLoad(id) → table.rankAccess [{id, name, type 0 есть / 1 нет}], updateRankAccess(id, json {id: type}).
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { api, parse, hm } from './fapi.js';

    export let g;
    const A = api(g);

    let info = null, me = null, members = null, ranks = [], online = null;
    addListernEvent("table.mainInit", async () => { info = await A.rpc("getSettings"); ranks = (await A.rpc("getRanks")) || []; });
    addListernEvent("table.ranks", async () => ranks = (await A.rpc("getRanks")) || []);
    addListernEvent("table.members", (m, list, o) => { me = parse(m); members = parse(list) || []; online = parse(o); });
    addListernEvent("table.updateMember", (m) => { const u = parse(m); if (u && members) members = members.map((x) => x.uuid === u.uuid ? u : x); });
    A.call("mainLoad");
    A.call("membersLoad");

    let q = "", f = 0, sel = null;
    $: inSquads = (members || []).filter((m) => m.departmentId > 0);
    $: rows = (members || []).filter((m) => (f === 0 || (f === 1 && m.isOnline) || (f === 2 && m.departmentId > 0)) && (!q || (m.name + " " + m.rankName).toLowerCase().includes(q.toLowerCase())));
    $: myRank = me ? Number(me.rank) : 0;
    $: maxRank = ranks.reduce((m, r) => Math.max(m, Number(r.id)), 0);
    $: rankName = (id) => (ranks.find((r) => Number(r.id) === Number(id)) || {}).name || `ранг ${id}`;
    const canManage = (m) => info && me && m.uuid !== me.uuid && Number(m.rank) < myRank;

    let confirmKick = null, kickTimer = null;
    const setRank = (m, d) => { const r = Number(m.rank) + d; if (r >= 1 && r < myRank) A.call("updatePlayerRank", m.uuid, r); };
    const kick = (m) => {
        if (confirmKick !== m.uuid) { confirmKick = m.uuid; clearTimeout(kickTimer); kickTimer = setTimeout(() => confirmKick = null, 3000); return; }
        confirmKick = null;
        A.call("deletePlayer", m.uuid);
    };

    let inviting = false, inviteName = "";
    const invite = () => { if (inviteName.trim()) { A.call("invitePlayer", inviteName.trim()); inviteName = ""; inviting = false; } };

    // ---- Права ранга (лидер) ----
    let rsel = null, access = null, changed = {};
    $: if (rsel === null && ranks.length) rsel = Number(ranks[ranks.length - 1].id);
    addListernEvent("table.rankAccess", (j) => { access = parse(j) || []; changed = {}; });
    $: if (info && info.isLeader && rsel !== null) loadAccess(rsel);
    let loadedFor = null;
    const loadAccess = (id) => { if (loadedFor === id) return; loadedFor = id; access = null; A.call("rankAccessLoad", id); };
    const flip = (a) => { const on = (changed[a.id] !== undefined ? changed[a.id] : a.type) === 0; changed = { ...changed, [a.id]: on ? 1 : 0 }; if (changed[a.id] === a.type) { const c = { ...changed }; delete c[a.id]; changed = c; } };
    const save = () => { if (Object.keys(changed).length) { A.call("updateRankAccess", rsel, JSON.stringify(changed)); access = access.map((a) => changed[a.id] !== undefined ? { ...a, type: changed[a.id] } : a); changed = {}; } };
    $: rs = ranks.find((r) => Number(r.id) === rsel);
</script>

<div class="mm-scr mm-scr--FactionMembers">
<div class="win-body">
    <section class="win-col" style="gap: calc(0.75 * var(--srv-rem));">
        <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));">
            <div class="ui-input-wrap" style="flex: 1;"><input class="ui-input" type="text" placeholder="Ник или ранг" bind:value={q} aria-label="Поиск по составу"></div>
            <div class="ui-seg">
                {#each [`Все · ${(members || []).length}`, `В сети · ${online ? online.online : (members || []).filter((m) => m.isOnline).length}`, `В отрядах · ${inSquads.length}`] as l, i}<button class="ui-seg__item" class:is-selected={i === f} type="button" on:click={() => f = i}>{l}</button>{/each}
            </div>
            {#if info && info.invite}<button class="ui-btn ui-btn--primary" type="button" on:click={() => inviting = !inviting}><i class="ic ic-user-plus" aria-hidden="true"></i><span>Пригласить</span></button>{/if}
        </div>
        {#if inviting}
            <div class="tile" style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem)); padding: calc(0.75 * var(--srv-rem)) calc(1 * var(--srv-rem));">
                <span class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Ник или ID игрока рядом с вами:</span>
                <div class="ui-input-wrap" style="width: calc(16 * var(--srv-rem));"><input class="ui-input" type="text" placeholder="Aziz_Rahimov или 18" bind:value={inviteName}></div>
                <button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={!inviteName.trim()} on:click={invite}>Отправить приглашение</button>
                <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => inviting = false}>Отмена</button>
            </div>
        {/if}
        <div class="tile" style="padding: 0; flex: 1; min-height: 0; overflow: auto;">
            {#if !members}
                <div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)); text-align: center;">Загружаем состав…</div>
            {:else}
                <table class="mt"><thead><tr><th>Игрок</th><th>Ранг</th><th>Отряд</th><th>Очки ранга</th><th>Онлайн за неделю</th><th></th></tr></thead>
                    <tbody>
                        {#each rows as m (m.uuid)}
                            <tr class:is-sel={sel === m.uuid} on:click={() => sel = m.uuid}>
                                <td><SrvPlayerMini nick={m.name} pid={m.isOnline ? m.playerId : ""} faction={`ранг ${m.rank}`} status={m.isOnline ? "on" : "off"} size="sm" /></td>
                                <td><b>{m.rankName || rankName(m.rank)}</b></td>
                                <td class="t-secondary">{m.departmentName || "—"}</td>
                                <td>{fmt(m.score || 0)}{m.maxScore ? ` / ${fmt(m.maxScore)}` : ""}</td>
                                <td class="t-muted">{hm(m.weekTime)}</td>
                                <td style="text-align: right;">
                                    {#if canManage(m)}
                                        <span style="display: inline-flex; gap: calc(0.25 * var(--srv-rem));">
                                            {#if info.setRank}<button class="ui-btn ui-btn--ghost sm" type="button" disabled={Number(m.rank) + 1 >= myRank} on:click|stopPropagation={() => setRank(m, 1)}>Ранг ↑</button><button class="ui-btn ui-btn--ghost sm" type="button" disabled={Number(m.rank) <= 1} on:click|stopPropagation={() => setRank(m, -1)}>Ранг ↓</button>{/if}
                                            {#if info.unInvite}<button class="ui-btn {confirmKick === m.uuid ? 'ui-btn--danger' : 'ui-btn--ghost'} sm" type="button" on:click|stopPropagation={() => kick(m)}>{confirmKick === m.uuid ? "Точно?" : "Уволить"}</button>{/if}
                                        </span>
                                    {/if}
                                </td>
                            </tr>
                        {/each}
                    </tbody>
                </table>
                {#if !rows.length}<div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)); text-align: center;">Никого не найдено</div>{/if}
            {/if}
        </div>
        <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Всего {(members || []).length} · в сети {online ? online.online : "—"} · повышать и увольнять можно только тех, у кого ранг ниже вашего.</div>
    </section>

    <aside class="tile" style="width: calc(30 * var(--srv-rem)); flex: none; display: grid; grid-template-columns: calc(11 * var(--srv-rem)) minmax(0, 1fr); gap: calc(0.875 * var(--srv-rem)); overflow: hidden;">
        <div style="display: flex; flex-direction: column; gap: calc(0.125 * var(--srv-rem)); overflow: auto;">
            <div class="tile__k" style="margin-bottom: calc(0.375 * var(--srv-rem));">Ранги</div>
            {#each ranks.slice().reverse() as r (r.id)}
                <div class="rk" class:is-sel={Number(r.id) === rsel} on:click={() => rsel = Number(r.id)}><span class="rk__n">{r.id}</span><span style="flex: 1; min-width: 0; font-weight: 600;">{r.name}</span><span class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">{(members || []).filter((m) => Number(m.rank) === Number(r.id)).length || ""}</span></div>
            {/each}
        </div>
        <div style="display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem)); min-width: 0;">
            <div class="tile__k">{rs ? `Ранг «${rs.name}»` : "Ранг"}</div>
            {#if rs}
                <div class="kv"><span>Зарплата / час</span><span style="color: var(--money);">{fmt(rs.salary)} $</span></div>
                <div class="kv"><span>Очков до повышения</span><span>{fmt(rs.maxScore)}</span></div>
            {/if}
            {#if info && info.isLeader}
                <div class="tile__k" style="margin-top: calc(0.5 * var(--srv-rem));">Права ранга</div>
                <div style="flex: 1; overflow: auto;">
                    {#if !access}<div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Загружаем…</div>
                    {:else}
                        {#each access as a (a.id)}
                            {@const on = (changed[a.id] !== undefined ? changed[a.id] : a.type) === 0}
                            <div class="perm"><span>{a.name}</span><label class="ui-toggle" style="font-size: 0;"><input type="checkbox" checked={on} disabled={rsel === maxRank} on:change={() => flip(a)} aria-label={a.name}><span class="ui-toggle__track" style="margin: 0; transform: scale(0.8);"></span></label></div>
                        {/each}
                    {/if}
                </div>
                <button class="ui-btn ui-btn--primary" type="button" disabled={!Object.keys(changed).length} on:click={save}>Сохранить права</button>
            {:else}
                <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: auto;">Права рангов меняет только лидер.</div>
            {/if}
        </div>
    </aside>
</div>
</div>
