<script>
    // Поддержка — репорт как диалог (в духе Telegram). Сервер: Core/Report.cs + Core/ReportDialogs.cs.
    // Список: client.reports.myLoad → mm.reports.my(json [{id, q, status 0 открыт / 1 закрыт, admin, taken, opened, closed}], queue).
    // Лента: client.reports.threadLoad(id) → mm.reports.thread(json {id, status, taken, msgs[{k 0 игрок / 1 админ / 2 система, a, t, at}]}).
    // Живые сообщения: mm.reports.msg(json {rid, msg}); закрытие: mm.reports.closed(id).
    // Написать в открытый диалог — client.reports.say(text) (сервер: мут, антифлуд 3 с, до 300 символов);
    // закрыть — client.reports.close. Новый диалог — client.reports.send(text) (6–150 символов, раз в минуту, один открытый).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { createEventDispatcher, afterUpdate } from 'svelte';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { profile } from '../../data.js';

    export let sub = "my";
    const dispatch = createEventDispatcher();

    let list = null, queue = 0, sel = null, th = null;
    addListernEvent("mm.reports.my", (j, q) => {
        try { list = JSON.parse(j) || []; } catch (e) { list = []; }
        queue = Number(q) || 0;
        if ((sel === null || !list.some((r) => r.id === sel)) && list.length) sel = list[0].id;
    });
    addListernEvent("mm.reports.thread", (j) => {
        try { const d = JSON.parse(j); if (d && d.id === sel) th = d; } catch (e) {}
    });
    addListernEvent("mm.reports.msg", (j) => {
        let d = null; try { d = JSON.parse(j); } catch (e) { return; }
        if (!d) return;
        if (th && th.id === d.rid) th = { ...th, msgs: th.msgs.concat([d.msg]) };
        if (!list || !list.some((r) => r.id === d.rid)) load();
    });
    addListernEvent("mm.reports.closed", (id) => {
        if (th && th.id === Number(id)) th = { ...th, status: 1 };
        load();
    });
    const load = () => executeClient("client.reports.myLoad");
    load();
    $: if (sel !== null && (!th || th.id !== sel)) { th = null; executeClient("client.reports.threadLoad", sel); }

    let f = 0;
    $: shown = (list || []).filter((r) => f === 0 || (f === 1 && r.status === 0) || (f === 2 && r.status !== 0));
    $: cur = (list || []).find((r) => r.id === sel) || null;
    $: open = (list || []).find((r) => r.status === 0) || null;
    $: isOpen = th ? th.status === 0 : (cur ? cur.status === 0 : false);
    const pad = (n) => String(n).padStart(2, "0");
    const time = (s) => { const d = new Date(s); return isNaN(d) ? "" : `${pad(d.getHours())}:${pad(d.getMinutes())}`; };
    const day = (s) => { const d = new Date(s); if (isNaN(d)) return ""; const now = new Date(); if (now.toDateString() === d.toDateString()) return "Сегодня"; const y = new Date(now); y.setDate(now.getDate() - 1); if (y.toDateString() === d.toDateString()) return "Вчера"; return d.toLocaleDateString("ru-RU", { day: "numeric", month: "long" }); };
    const when = (s) => { const d = new Date(s); if (isNaN(d)) return ""; return (new Date().toDateString() === d.toDateString() ? "" : d.toLocaleDateString("ru-RU", { day: "2-digit", month: "2-digit" }) + " · ") + time(s); };
    const ini = (n) => { const p = String(n || "?").split("_"); return ((p[0] || "?").charAt(0) + (p[1] || "").charAt(0)).toUpperCase(); };
    // Лента с разделителями по дням
    $: feed = (() => {
        const out = []; let last = "";
        ((th && th.msgs) || []).forEach((m, i) => { const d = day(m.at); if (d !== last) { out.push({ sep: d, key: "d" + i }); last = d; } out.push({ m, key: "m" + i }); });
        return out;
    })();
    $: taken = th ? th.taken : (cur ? cur.taken : "");

    // Прокрутка вниз при новых сообщениях
    let feedEl, lastLen = -1, lastId = null;
    afterUpdate(() => {
        const n = th ? th.msgs.length : 0, id = th ? th.id : null;
        if (feedEl && (n !== lastLen || id !== lastId)) { feedEl.scrollTop = feedEl.scrollHeight; lastLen = n; lastId = id; }
    });

    // ---- Сообщение в открытый диалог ----
    const SAY_MAX = 300;
    let say = "";
    const sendSay = () => {
        const v = say.trim();
        if (!v || !isOpen) return;
        executeClient("client.reports.say", v);
        say = "";
    };
    const onSayKey = (e) => { if (e.keyCode === 13 && !e.shiftKey) { e.preventDefault(); sendSay(); } };
    let confirmClose = false, ccTimer = null;
    const closeDialog = () => {
        if (!confirmClose) { confirmClose = true; clearTimeout(ccTimer); ccTimer = setTimeout(() => confirmClose = false, 3000); return; }
        confirmClose = false;
        executeClient("client.reports.close");
    };

    // ---- Новый репорт ----
    const MAX = 150;
    const TOPICS = [["rules", "Нарушение правил", "shield-alert", "Нарушение правил: ID "], ["bug", "Баг / застрял", "wrench", "Баг / застрял: "], ["ask", "Вопрос по игре", "message-circle", "Вопрос по игре: "]];
    let text = "", topic = "", err = "";
    const pickTopic = (t) => { let rest = text; TOPICS.forEach((o) => { if (rest.indexOf(o[3]) === 0) rest = rest.slice(o[3].length); }); topic = t[0]; text = (t[3] + rest).slice(0, MAX); };
    $: trimmed = text.trim();
    const send = () => {
        err = "";
        if (trimmed.length < 10 || TOPICS.some((t) => trimmed === t[3].trim())) { err = "Слишком коротко: опишите, что случилось — ID игрока и суть проблемы."; return; }
        if (trimmed === trimmed.toUpperCase() && /[А-ЯA-Z]{6,}/.test(trimmed)) { err = "Уберите капс: репорты целиком заглавными буквами закрываются без ответа."; return; }
        executeClient("client.reports.send", trimmed);
        text = ""; topic = ""; sel = null; th = null;
        dispatch("sub", "my");
    };
</script>

{#if sub === "new"}
<div class="mm-scr mm-scr--SupportNew">
<div class="win-body">
    <section class="win-col tile" style="padding: calc(1.5 * var(--srv-rem)); gap: calc(1 * var(--srv-rem));">
        <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><h2 class="mm-h2" style="flex: 1;">Новый репорт</h2><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Сообщение уйдёт всем администраторам в сети</span></div>
        {#if open}
            <div class="lockbar">
                <i class="ic ic-lg ic-lock" aria-hidden="true" style="color: var(--warning);"></i>
                <div style="flex: 1;"><div style="font-weight: 700;">У вас открыт диалог #{open.id}</div><div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Пишите в него — администратор видит всю переписку. Новый репорт можно создать, когда закроете текущий.</div></div>
                <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => { sel = open.id; dispatch("sub", "my"); }}><span>Открыть #{open.id}</span></button>
            </div>
        {/if}
        <div>
            <div class="tile__k" style="margin-bottom: calc(0.5 * var(--srv-rem));">Тема — подставит начало текста</div>
            <div style="display: flex; gap: calc(0.5 * var(--srv-rem)); flex-wrap: wrap;">{#each TOPICS as t}<button class="chip" class:is-selected={topic === t[0]} type="button" disabled={!!open} on:click={() => pickTopic(t)}><i class="ic ic-sm ic-{t[2]}" aria-hidden="true"></i><span>{t[1]}</span></button>{/each}</div>
        </div>
        <div>
            <textarea class="ta" maxlength={MAX} placeholder="Например: ID 57 убил меня без причины у мэрии и уехал" aria-label="Текст репорта" disabled={!!open} bind:value={text}></textarea>
            <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">
                <span class="t-muted" style="flex: 1; font-size: calc(0.75 * var(--srv-rem));">{err || "Опишите суть в первом сообщении — дальше можно переписываться с администратором в диалоге."}</span>
                {#if text}<button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => { text = ""; topic = ""; }}><span>Очистить</span></button>{/if}
                <span class="cnt" style="color: var({text.length >= MAX ? '--danger' : text.length > MAX - 30 ? '--warning' : '--text-muted'});">{text.length} / {MAX}</span>
            </div>
        </div>
        <span style="flex: 1;"></span>
        <div style="display: flex; align-items: center; gap: calc(0.875 * var(--srv-rem)); padding-top: calc(1 * var(--srv-rem)); border-top: 1px solid var(--border);">
            <i class="ic ic-sm ic-clock-3" aria-hidden="true" style="color: var(--text-muted);"></i>
            <span class="t-secondary" style="flex: 1; font-size: calc(0.8125 * var(--srv-rem));">Сейчас в очереди {queue} {queue === 1 ? "репорт" : "репортов"} · новый репорт — не чаще раза в минуту</span>
            <button class="ui-btn ui-btn--ghost" type="button" on:click={() => dispatch("sub", "my")}>Мои диалоги</button>
            <button class="ui-btn ui-btn--primary ui-btn--l" type="button" disabled={!!open || !trimmed} on:click={send}><i class="ic ic-sm ic-message-square" aria-hidden="true"></i><span>Отправить</span></button>
        </div>
    </section>
    <aside style="width: calc(26 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
        <div class="tile" style="padding: calc(1 * var(--srv-rem)) calc(1.25 * var(--srv-rem));">
            <div class="tile__k" style="margin-bottom: calc(0.25 * var(--srv-rem));"><i class="ic ic-info" aria-hidden="true"></i>Что писать</div>
            <div class="tip"><i class="ic ic-user" aria-hidden="true" style="color: var(--accent);"></i><div><b>ID нарушителя</b><span class="t-secondary">Номер над головой игрока или в списке игроков — он точнее ника.</span></div></div>
            <div class="tip"><i class="ic ic-file-text" aria-hidden="true" style="color: var(--accent);"></i><div><b>Что случилось</b><span class="t-secondary">Коротко и по делу: что произошло, когда и примерно где на карте.</span></div></div>
            <div class="tip"><i class="ic ic-map-pin" aria-hidden="true" style="color: var(--accent);"></i><div><b>Если застряли</b><span class="t-secondary">Назовите место: номер дома, бизнес, гараж или ближайшую метку.</span></div></div>
            <div class="tip"><i class="ic ic-triangle-alert" aria-hidden="true" style="color: var(--warning);"></i><div><b>Не сюда</b><span class="t-secondary">Жалобы на администрацию и обжалование наказаний — не через репорт.</span></div></div>
        </div>
    </aside>
</div>
</div>
{:else}
<div class="mm-scr mm-scr--SupportReports">
<div class="win-body">
    <section class="tile" style="width: calc(30 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem)); padding: calc(1 * var(--srv-rem));">
        <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));"><h2 class="mm-h2" style="flex: 1;">Диалоги</h2><button class="ui-btn ui-btn--ghost ui-btn--s ui-btn--icon" type="button" aria-label="Обновить" on:click={load}><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i></button><button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={!!open} title={open ? "Сначала закройте открытый диалог" : ""} on:click={() => dispatch("sub", "new")}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Новый</span></button></div>
        <div class="ui-seg" role="tablist" style="align-self: flex-start;">
            {#each [`Все · ${(list || []).length}`, `Открыт · ${(list || []).filter((r) => r.status === 0).length}`, `История · ${(list || []).filter((r) => r.status !== 0).length}`] as l, i}<button class="ui-seg__item" class:is-selected={i === f} type="button" role="tab" on:click={() => f = i}>{l}</button>{/each}
        </div>
        <div class="ui-scroll--compact" style="flex: 1; min-height: 0; overflow: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
            {#if !list}<div class="t-muted">Загружаем диалоги…</div>
            {:else if !list.length}<div class="ui-empty" style="margin: calc(3.75 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-message-square" aria-hidden="true"></i></div><p class="ui-empty__title">Диалогов пока нет</p><p class="ui-empty__text">Если нашли нарушителя, застряли или есть вопрос по игре — напишите администрации.</p><button class="ui-btn ui-btn--primary" type="button" on:click={() => dispatch("sub", "new")} style="margin-top: calc(0.875 * var(--srv-rem));">Создать репорт</button></div>
            {:else}
                {#each shown as r (r.id)}
                    <button class="rp" class:is-sel={r.id === sel} type="button" style="--rp: {r.status === 0 ? 'var(--success)' : 'var(--text-muted)'};" on:click={() => sel = r.id}>
                        <div class="rp__t"><span>#{r.id}</span>{#if r.status === 0}<span class="st" style="background: var(--success-soft); color: var(--success);"><i class="ic ic-message-circle" aria-hidden="true"></i><span>{r.taken && r.taken.length > 1 ? "Отвечает " + r.taken : "Ждёт администратора"}</span></span>{:else}<span class="st" style="background: var(--glass-highlight); color: var(--text-muted);"><i class="ic ic-lock" aria-hidden="true"></i><span>Закрыт</span></span>{/if}<span style="flex: 1;"></span><span class="t-muted" style="font-weight: 600; font-size: calc(0.75 * var(--srv-rem));">{when(r.opened)}</span></div>
                        <div class="rp__x">{r.q}</div>
                    </button>
                {:else}<div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)) 0; text-align: center; font-size: calc(0.8125 * var(--srv-rem));">Здесь диалогов нет</div>{/each}
            {/if}
        </div>
        <div class="kvg" style="grid-template-columns: repeat(2, minmax(0, 1fr));"><div class="kc"><span>Диалогов</span><b>{(list || []).length}</b></div><div class="kc"><span>В очереди сервера</span><b>{queue}</b></div></div>
    </section>

    <section class="win-col tile" style="padding: 0; gap: 0; overflow: hidden;">
        {#if !cur}
            <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-info" aria-hidden="true"></i></div><p class="ui-empty__title">Как работает поддержка</p><p class="ui-empty__text">Репорт — это диалог с администрацией: пишите и получайте ответы, пока вопрос не решён. Закрыть диалог можете вы или администратор, история сохранится здесь.</p></div>
        {:else}
            <div class="dlg__head">
                <h2 class="mm-h2">Диалог #{cur.id}</h2>
                {#if isOpen}<span class="st" style="background: var(--success-soft); color: var(--success);"><i class="ic ic-message-circle" aria-hidden="true"></i><span>{taken && taken.length > 1 ? "Отвечает " + taken : "Ждёт администратора · в очереди " + queue}</span></span>
                {:else}<span class="st" style="background: var(--glass-highlight); color: var(--text-muted);"><i class="ic ic-lock" aria-hidden="true"></i><span>Закрыт</span></span>{/if}
                <span style="flex: 1;"></span>
                <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Создан {when(cur.opened)}</span>
            </div>
            <div class="dlg__feed ui-scroll--compact" bind:this={feedEl}>
                {#if !th}<div class="t-muted" style="margin: auto;">Загружаем переписку…</div>
                {:else}
                    {#each feed as it (it.key)}
                        {#if it.sep}<div class="dlg__day"><span>{it.sep}</span></div>
                        {:else if it.m.k === 2}<div class="dlg__sys"><span>{it.m.t} · {time(it.m.at)}</span></div>
                        {:else}
                            <div class="dlg__row" class:is-me={it.m.k === 0}>
                                {#if it.m.k === 1}<span class="ui-avatar dlg__ava">{ini(it.m.a)}</span>{/if}
                                <div class="dlg__msg" class:is-adm={it.m.k === 1}>
                                    {#if it.m.k === 1}<div class="dlg__who"><b>{it.m.a || "Администратор"}</b><span class="abadge">Администратор</span></div>{/if}
                                    <div class="dlg__txt">{it.m.t}</div>
                                    <div class="dlg__at">{time(it.m.at)}</div>
                                </div>
                            </div>
                        {/if}
                    {/each}
                {/if}
            </div>
            {#if isOpen}
                <div class="dlg__input">
                    <textarea class="ta dlg__ta" rows="2" maxlength={SAY_MAX} placeholder="Сообщение администратору — Enter отправит, Shift+Enter — новая строка" aria-label="Сообщение" bind:value={say} on:keydown={onSayKey}></textarea>
                    <div class="dlg__bar">
                        <span class="cnt" style="color: var({say.length >= SAY_MAX ? '--danger' : '--text-muted'});">{say.length} / {SAY_MAX}</span>
                        <span style="flex: 1;"></span>
                        <button class="ui-btn ui-btn--ghost ui-btn--s" class:is-confirm={confirmClose} type="button" on:click={closeDialog}><i class="ic ic-sm ic-lock" aria-hidden="true"></i><span>{confirmClose ? "Точно закрыть?" : "Закрыть диалог"}</span></button>
                        <button class="ui-btn ui-btn--primary ui-btn--s" type="button" disabled={!say.trim()} on:click={sendSay}><i class="ic ic-sm ic-message-square" aria-hidden="true"></i><span>Отправить</span></button>
                    </div>
                </div>
            {:else}
                <div class="dlg__closed">
                    <i class="ic ic-sm ic-lock" aria-hidden="true" style="color: var(--text-muted);"></i>
                    <span class="t-secondary" style="flex: 1; font-size: calc(0.8125 * var(--srv-rem));">Диалог закрыт — история сохранена. Если вопрос остался, создайте новый репорт.</span>
                    <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" disabled={!!open} on:click={() => dispatch("sub", "new")}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Новый репорт</span></button>
                </div>
            {/if}
        {/if}
    </section>
</div>
</div>
{/if}

<style>
    .dlg__head { display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); padding: calc(1 * var(--srv-rem)) calc(1.5 * var(--srv-rem)); border-bottom: 1px solid var(--border); }
    .dlg__feed { flex: 1; min-height: 0; overflow-y: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem)); padding: calc(1 * var(--srv-rem)) calc(1.5 * var(--srv-rem)); }
    .dlg__day, .dlg__sys { display: flex; justify-content: center; margin: calc(0.375 * var(--srv-rem)) 0; }
    .dlg__day span, .dlg__sys span { padding: calc(0.25 * var(--srv-rem)) calc(0.75 * var(--srv-rem)); border-radius: var(--radius-pill); background: var(--surface-2); color: var(--text-muted); font-size: calc(0.75 * var(--srv-rem)); font-weight: 600; }
    .dlg__sys span { background: transparent; border: 1px dashed var(--border); }
    .dlg__row { display: flex; align-items: flex-end; gap: calc(0.5 * var(--srv-rem)); max-width: 78%; }
    .dlg__row.is-me { align-self: flex-end; flex-direction: row-reverse; }
    .dlg__ava { flex: none; width: calc(2 * var(--srv-rem)); height: calc(2 * var(--srv-rem)); font-size: calc(0.6875 * var(--srv-rem)); background: var(--accent-soft); color: var(--accent); }
    .dlg__msg { position: relative; padding: calc(0.5 * var(--srv-rem)) calc(0.875 * var(--srv-rem)) calc(0.375 * var(--srv-rem)); border-radius: calc(1 * var(--srv-rem)) calc(1 * var(--srv-rem)) calc(1 * var(--srv-rem)) calc(0.25 * var(--srv-rem)); background: var(--surface-2); min-width: 0; }
    .is-me .dlg__msg { border-radius: calc(1 * var(--srv-rem)) calc(1 * var(--srv-rem)) calc(0.25 * var(--srv-rem)) calc(1 * var(--srv-rem)); background: var(--accent-soft); }
    .dlg__msg.is-adm { background: var(--surface-3); }
    .dlg__who { display: flex; align-items: center; gap: calc(0.5 * var(--srv-rem)); margin-bottom: calc(0.125 * var(--srv-rem)); font-size: calc(0.8125 * var(--srv-rem)); color: var(--accent); }
    .dlg__txt { white-space: pre-wrap; word-break: break-word; font-size: calc(0.9375 * var(--srv-rem)); line-height: 1.4; }
    .dlg__at { margin-top: calc(0.125 * var(--srv-rem)); text-align: right; color: var(--text-muted); font-size: calc(0.6875 * var(--srv-rem)); }
    .dlg__input { padding: calc(0.75 * var(--srv-rem)) calc(1.5 * var(--srv-rem)) calc(1 * var(--srv-rem)); border-top: 1px solid var(--border); }
    /* класс .ta описан только для экрана «Новый репорт» (screens.gen.css) — здесь полный стиль поля */
    .dlg__ta { display: block; width: 100%; height: calc(3.5 * var(--srv-rem)); box-sizing: border-box; padding: calc(0.625 * var(--srv-rem)) calc(0.875 * var(--srv-rem)); border: 1px solid var(--border-control); border-radius: var(--radius-md); background: var(--surface-2); color: var(--text-primary); font: inherit; font-size: calc(0.9375 * var(--srv-rem)); line-height: 1.5; resize: none; outline: none; }
    .dlg__ta:focus { border-color: var(--accent); }
    .dlg__ta::-webkit-input-placeholder { color: var(--text-muted); }
    .dlg__bar .cnt { font-size: calc(0.75 * var(--srv-rem)); font-variant-numeric: tabular-nums; }
    .dlg__bar { display: flex; align-items: center; gap: calc(0.5 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem)); }
    .dlg__closed { display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); padding: calc(0.875 * var(--srv-rem)) calc(1.5 * var(--srv-rem)); border-top: 1px solid var(--border); }
    .is-confirm { color: var(--danger); }
</style>
