<script>
    // Фракция · Отряды (макет FactionSquads.dc.html). Планшет (fapi.js): departmentsLoad → table.departments
    // [{id, playerCount, chiefName, name, tag}]; departmentLoad(id) → table.department(dept, members, online).
    // createDepartment(name 2–25, tag 2–5) — право CreateDepartment; removeDepartment(id) — DeleteDepartment.
    import { addListernEvent } from 'api/functions';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { api, parse } from './fapi.js';

    export let g;
    const A = api(g);

    let info = null, list = null, sel = null, dep = null, depMembers = [];
    addListernEvent("table.mainInit", async () => info = await A.rpc("getSettings"));
    addListernEvent("table.departments", (j) => { list = parse(j) || []; if (!sel && list.length) open(list[0].id); });
    addListernEvent("table.department", (d, m) => { dep = parse(d); depMembers = parse(m) || []; });
    A.call("mainLoad");
    A.call("departmentsLoad");
    const open = (id) => { sel = id; dep = null; A.call("departmentLoad", id); };

    const DEP_RANK = ["Участник", "Зам. №2", "Зам. №1", "Начальник"];
    let creating = false, name = "", tag = "";
    $: okNew = name.trim().length >= 2 && name.trim().length <= 25 && tag.trim().length >= 2 && tag.trim().length <= 5;
    const create = () => { if (okNew) { A.call("createDepartment", name.trim(), tag.trim()); creating = false; name = tag = ""; setTimeout(() => A.call("departmentsLoad"), 600); } };
    let confirmDel = false;
    const remove = () => {
        if (!confirmDel) { confirmDel = true; setTimeout(() => confirmDel = false, 3000); return; }
        confirmDel = false;
        A.call("removeDepartment", sel); sel = null; dep = null;
        setTimeout(() => A.call("departmentsLoad"), 600);
    };
</script>

<div class="mm-scr mm-scr--FactionSquads">
<div class="win-body">
    <section style="width: calc(36 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem)); min-height: 0;">
        <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));">
            <h2 class="mm-h2" style="flex: 1;">Отряды</h2>
            {#if info && info.createDepartment}<button class="ui-btn ui-btn--primary ui-btn--s" type="button" on:click={() => creating = !creating}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Создать отряд</span></button>{/if}
        </div>
        {#if creating}
            <div class="tile" style="padding: calc(0.875 * var(--srv-rem)); display: flex; flex-direction: column; gap: calc(0.625 * var(--srv-rem));">
                <div class="tile__k">Новый отряд</div>
                <div style="display: flex; gap: calc(0.5 * var(--srv-rem));">
                    <div class="ui-input-wrap" style="flex: 1;"><input class="ui-input" type="text" maxlength="25" placeholder="Название, например «Патруль-3»" bind:value={name} aria-label="Название отряда"></div>
                    <div class="ui-input-wrap" style="width: calc(7 * var(--srv-rem));"><input class="ui-input" type="text" maxlength="5" placeholder="Тег" bind:value={tag} aria-label="Тег отряда"></div>
                </div>
                <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));"><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); flex: 1;">Название 2–25 символов, тег 2–5. Не больше 15 отрядов.</span><button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => creating = false}>Отмена</button><button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={!okNew} on:click={create}>Создать</button></div>
            </div>
        {/if}
        <div style="flex: 1; min-height: 0; overflow: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
            {#if !list}<div class="t-muted">Загружаем отряды…</div>
            {:else if !list.length}<div class="ui-empty" style="margin: calc(3 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-users" aria-hidden="true"></i></div><p class="ui-empty__title">Отрядов пока нет</p><p class="ui-empty__text">Отряды создаёт лидер или игроки с правом «Создавать отделы».</p></div>
            {:else}
                {#each list as s (s.id)}
                    <div class="sq" class:is-sel={sel === s.id} style="--c: var(--accent);" on:click={() => open(s.id)}>
                        <span class="sq__ic"><i class="ic ic-users" aria-hidden="true"></i></span>
                        <span style="min-width: 0;"><span class="sq__t"><span>{s.name}</span><span class="ui-badge" style="font-size: calc(0.625 * var(--srv-rem));">{s.tag}</span></span><span class="sq__s" style="display: block;">Начальник: {s.chiefName || "нет"}</span></span>
                        <span class="sq__n"><b>{s.playerCount}</b></span>
                    </div>
                {/each}
            {/if}
        </div>
    </section>

    <aside class="tile" style="flex: 1; display: flex; flex-direction: column; gap: calc(0.875 * var(--srv-rem)); overflow: hidden;">
        {#if !dep}
            <div class="t-muted" style="margin: auto;">{list && list.length ? "Загружаем отряд…" : "Выберите отряд слева"}</div>
        {:else}
            <div class="sh" style="--c: var(--accent);">
                <span class="sh__ic"><i class="ic ic-lg ic-users" aria-hidden="true"></i></span>
                <div style="flex: 1; min-width: 0;"><div class="sh__t">{dep.name} · {dep.tag}</div><div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Создан {dep.date ? new Date(dep.date).toLocaleDateString("ru-RU") : "—"}</div></div>
                {#if info && info.deleteDepartment}<button class="ui-btn {confirmDel ? 'ui-btn--danger' : 'ui-btn--ghost'} ui-btn--s" type="button" on:click={remove}><i class="ic ic-sm ic-x" aria-hidden="true"></i><span>{confirmDel ? "Точно удалить?" : "Удалить отряд"}</span></button>{/if}
            </div>
            <div class="kvg">
                <div class="kc"><span>Состав</span><b>{dep.playerCount}</b></div>
                <div class="kc"><span>Начальник</span><b>{dep.chief}</b></div>
                <div class="kc"><span>Зам. №1</span><b>{dep.zam1}</b></div>
                <div class="kc"><span>Зам. №2</span><b>{dep.zam2}</b></div>
            </div>
            <div class="tile__k">Состав отряда</div>
            <div style="flex: 1; min-height: 0; overflow: auto;">
                {#each depMembers as m (m.uuid)}
                    <div class="mr"><div style="flex: 1; min-width: 0;"><SrvPlayerMini nick={m.name} faction={m.rankName} status={m.isOnline ? "on" : "off"} size="sm" /></div><span class="mr__r">{DEP_RANK[m.departmentRank] || ""}</span></div>
                {:else}
                    <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">В отряде пока никого. Добавлять людей в отряд можно в старом планшете (F7) → Отряды.</div>
                {/each}
            </div>
        {/if}
    </aside>
</div>
</div>
