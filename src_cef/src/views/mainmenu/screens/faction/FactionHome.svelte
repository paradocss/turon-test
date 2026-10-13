<script>
    // Фракция · Главная (макет FactionHome.dc.html). Данные — планшет фракции/организации (fapi.js):
    // mainLoad → table.mainInit (+ rpc getSettings/getStats/getBoard/getRanks), table.online; membersLoad → table.members;
    // tasksMyLoad → table.tasks. Объявления: getBoard(page), addBoard(title, text) — право TableWall.
    import { createEventDispatcher } from 'svelte';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { api, parse } from './fapi.js';

    export let g;
    const dispatch = createEventDispatcher();
    const A = api(g);

    let info = null, stats = null, board = null, online = null, me = null, members = [], ranks = [], tasks = [];
    addListernEvent("table.online", (j) => online = parse(j));
    addListernEvent("table.mainInit", async () => {
        info = await A.rpc("getSettings");
        stats = await A.rpc("getStats");
        board = await A.rpc("getBoard");
        ranks = (await A.rpc("getRanks")) || [];
    });
    addListernEvent("table.board", async () => board = await A.rpc("getBoard"));
    addListernEvent("table.members", (m, list) => { me = parse(m); members = parse(list) || []; });
    addListernEvent("table.tasks", (j) => tasks = parse(j) || []);
    A.call("mainLoad");
    A.call("membersLoad");
    if (g === "frac") A.call("tasksMyLoad");

    $: rankInfo = me && ranks.find((r) => Number(r.id) === Number(me.rank));
    $: nextRank = me && ranks.find((r) => Number(r.id) === Number(me.rank) + 1);
    $: top = members.slice().sort((a, b) => (b.score || 0) - (a.score || 0)).slice(0, 5);
    $: money = stats && Number(stats.money) >= 0 ? stats.money : null;

    // Объявление: страница (1 — самое новое), всего board.count
    const page = (d) => { if (!board) return; const p = Math.max(1, Math.min(board.count || 1, (board.page || 1) + d)); if (p !== board.page) A.call("getBoard", p); };
    let writing = false, title = "", text = "";
    const post = () => { if (title.trim() && text.trim()) { A.call("addBoard", title.trim(), text.trim().slice(0, 100)); writing = false; title = text = ""; } };

    let confirmLeave = false, leaveTimer = null;
    const leave = () => {
        if (!confirmLeave) { confirmLeave = true; clearTimeout(leaveTimer); leaveTimer = setTimeout(() => confirmLeave = false, 3000); return; }
        executeClient("client.mainmenu.close");
        A.call("leave");
    };
    const ago = (t) => { const d = new Date(t); return isNaN(d) ? "" : d.toLocaleDateString("ru-RU") + " " + d.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit" }); };
</script>

<div class="mm-scr mm-scr--FactionHome">
<div class="win-body" style="flex-direction: column; gap: calc(1 * var(--srv-rem));">
{#if !info}
    <div class="tile aload" style="flex: 1; display: flex;"><span class="aspin" style="width: calc(2.5 * var(--srv-rem)); height: calc(2.5 * var(--srv-rem));"></span><span>Загружаем фракцию…</span></div>
{:else}
    <section class="fh">
        <div class="emb"><i class="ic ic-{g === 'frac' ? 'shield' : 'users'}" aria-hidden="true"></i></div>
        <div>
            <div class="fn">{info.name}</div>
            <div class="t-secondary" style="font-size: calc(0.875 * var(--srv-rem)); margin-top: calc(0.25 * var(--srv-rem));">
                {#if me}Вы — <b style="color: var(--text-primary);">{me.rankName || `ранг ${me.rank}`}</b> · ранг {me.rank} из {ranks.length || "—"}{#if me.departmentName} · отряд «{me.departmentName}»{/if}{:else}Загружаем ваш ранг…{/if}
            </div>
            {#if me && nextRank && me.maxScore}
                <div style="max-width: calc(26 * var(--srv-rem)); margin-top: calc(0.625 * var(--srv-rem));"><div class="ui-progress-head" style="margin-bottom: calc(0.25 * var(--srv-rem)); font-size: calc(0.75 * var(--srv-rem));"><span class="t-secondary">До ранга «{nextRank.name}»</span><span>{fmt(me.score || 0)} / {fmt(me.maxScore)} очков</span></div><div class="hbar"><span style="width: {Math.min(100, (me.score || 0) / me.maxScore * 100)}%; background: var(--accent);"></span></div></div>
            {/if}
        </div>
        <div class="fs">
            <div><span>Онлайн</span><b style="color: var(--success);">{online ? `${online.online} / ${online.all}` : "—"}</b></div>
            <div><span>Зарплата / час</span><b style="color: var(--money);">{rankInfo ? `${fmt(rankInfo.salary)} $` : "—"}</b></div>
            <div><span>Очки ранга</span><b>{me ? fmt(me.score || 0) : "—"}</b></div>
            <div><span>{g === "frac" ? "Казна" : "Счёт"}</span><b style="color: var(--money);">{money !== null ? `${fmt(money)} $` : "—"}</b></div>
        </div>
    </section>

    <div class="g3">
        <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.625 * var(--srv-rem)); overflow: hidden;">
            <div style="display: flex; align-items: center; gap: calc(0.5 * var(--srv-rem));"><span class="tile__k" style="flex: 1;">Объявление лидера</span>
                {#if board && board.count > 1}<button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s" type="button" aria-label="Новее" disabled={board.page <= 1} on:click={() => page(-1)}><i class="ic ic-sm ic-chevron-left" aria-hidden="true"></i></button><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">{board.page} / {board.count}</span><button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s" type="button" aria-label="Старее" disabled={board.page >= board.count} on:click={() => page(1)}><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>{/if}
                {#if info.tableWall}<button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => writing = !writing}><i class="ic ic-sm ic-square-pen" aria-hidden="true"></i><span>Написать</span></button>{/if}
            </div>
            {#if writing}
                <div class="ann" style="display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
                    <input class="ui-input" type="text" maxlength="30" placeholder="Заголовок" bind:value={title} />
                    <textarea class="ui-input" maxlength="100" rows="3" placeholder="Текст объявления, до 100 символов" bind:value={text} style="resize: none; height: auto;"></textarea>
                    <div style="display: flex; gap: calc(0.5 * var(--srv-rem)); justify-content: flex-end;"><button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => writing = false}>Отмена</button><button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={!title.trim() || !text.trim()} on:click={post}>Опубликовать</button></div>
                </div>
            {:else if board && board.title}
                <div class="ann"><div style="font-weight: 700; margin-bottom: calc(0.25 * var(--srv-rem));">{board.title}</div><div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{board.text}</div><div class="t-muted" style="font-size: calc(0.71875 * var(--srv-rem)); margin-top: calc(0.375 * var(--srv-rem));">{board.name} · {board.rankName} · {ago(board.time)}</div></div>
            {:else}
                <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Объявлений пока нет.</div>
            {/if}
            {#if g === "frac"}
                <div class="tile__k" style="margin-top: calc(0.375 * var(--srv-rem));">Мои задания</div>
                {#each tasks.slice(0, 4) as t}
                    <div class="tk"><span class="tk__ic"><i class="ic ic-{t.status ? 'circle-check' : 'flag'}" aria-hidden="true"></i></span><span style="flex: 1; min-width: 0;"><b style="display: block;">{t.name}</b><div class="hbar" style="margin-top: calc(0.375 * var(--srv-rem));"><span style="width: {t.maxCount ? Math.min(100, t.count / t.maxCount * 100) : 0}%; background: var({t.status ? '--success' : '--accent'});"></span></div></span><span style="text-align: right; font-size: calc(0.75 * var(--srv-rem)); width: calc(6.5 * var(--srv-rem));"><b style="display: block;">{t.count} / {t.maxCount}</b>{#if t.exp}<span class="t-muted">+{t.exp} очков</span>{/if}</span></div>
                {:else}
                    <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Заданий пока нет.</div>
                {/each}
                {#if tasks.length}<button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => dispatch("sub", "tasks")} style="align-self: flex-start;"><span>Все задания</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>{/if}
            {/if}
        </div>

        <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.375 * var(--srv-rem)); overflow: hidden;">
            <div class="tile__k">Ресурсы</div>
            {#if stats}
                {#if stats.maxMats > 0 || stats.mats > 0}<div class="biz"><span style="flex: 1;">Материалы</span><b>{fmt(stats.mats)}{stats.maxMats ? ` / ${fmt(stats.maxMats)}` : ""}</b></div>{/if}
                {#if stats.medKits >= 0}<div class="biz"><span style="flex: 1;">Аптечки</span><b>{fmt(stats.medKits)}</b></div>{/if}
                {#if stats.drugs >= 0}<div class="biz"><span style="flex: 1;">Наркотики</span><b>{fmt(stats.drugs)}</b></div>{/if}
                {#if stats.warZonesCount >= 0}<div class="biz"><span style="flex: 1;">Зоны войны</span><b>{stats.warZonesCount}</b></div>{/if}
                {#if stats.gangZonesCount >= 0}<div class="biz"><span style="flex: 1;">Территории</span><b>{stats.gangZonesCount}</b></div>{/if}
                {#if stats.bizCount >= 0}<div class="biz"><span style="flex: 1;">Бизнесы под контролем</span><b>{stats.bizCount}</b></div>{/if}
            {/if}
            {#if info.isGunAccessStock || info.isAccessStock}
                <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => dispatch("sub", "armory")} style="align-self: flex-start; margin-top: calc(0.375 * var(--srv-rem));"><span>Склад</span><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button>
            {/if}
        </div>

        <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.375 * var(--srv-rem)); overflow: hidden;">
            <div class="tile__k">Лучшие по очкам ранга</div>
            {#each top as p, i}
                <div class="rank"><b>{i + 1}</b><div style="flex: 1; min-width: 0;"><SrvPlayerMini nick={p.name} faction={p.rankName} status={p.isOnline ? "on" : "off"} size="sm" /></div><span class="t-secondary" style="font-size: calc(0.75 * var(--srv-rem));">{fmt(p.score || 0)}</span></div>
            {:else}
                <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Загружаем состав…</div>
            {/each}
            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: calc(0.375 * var(--srv-rem)); margin-top: auto;">
                <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => dispatch("sub", "members")}>Состав</button>
                <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => dispatch("sub", "garage")}>Гараж</button>
                {#if !info.isLeader}<button class="ui-btn ui-btn--{confirmLeave ? 'danger' : 'ghost'} ui-btn--s" type="button" on:click={leave} style="grid-column: 1 / 3;">{confirmLeave ? "Точно уйти? Нажмите ещё раз" : `Покинуть ${g === "frac" ? "фракцию" : "организацию"}`}</button>{/if}
            </div>
        </div>
    </div>
{/if}
</div>
</div>
