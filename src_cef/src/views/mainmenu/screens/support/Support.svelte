<script>
    // Поддержка (макеты SupportReports / SupportNew). Свои репорты — client.reports.myLoad → сервер Core/Report.cs MyReports →
    // mm.reports.my(json [{id, q, status 0 ждёт / 1 отвечен / 2 закрыт без ответа, admin, answer, opened, closed}], queue).
    // Новый — client.reports.send(text) → sendReportFromClient (сервер: 6–150 символов, раз в минуту, один открытый).
    // Репорт — одно сообщение и один ответ администратора: переписки, закрытия игроком и оценки на сервере нет.
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { createEventDispatcher } from 'svelte';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { profile } from '../../data.js';

    export let sub = "my";
    const dispatch = createEventDispatcher();

    let list = null, queue = 0;
    addListernEvent("mm.reports.my", (j, q) => { try { list = JSON.parse(j) || []; } catch (e) { list = []; } queue = Number(q) || 0; if (sel === null && list.length) sel = list[0].id; });
    const load = () => executeClient("client.reports.myLoad");
    load();

    const S = [
        ["Ждёт администратора", "var(--warning)", "var(--warning-soft)", "clock-3"],
        ["Отвечен", "var(--success)", "var(--success-soft)", "circle-check"],
        ["Закрыт без ответа", "var(--text-muted)", "var(--glass-highlight)", "x"],
    ];
    let f = 0, sel = null;
    $: shown = (list || []).filter((r) => f === 0 || (f === 1 && r.status === 0) || (f === 2 && r.status !== 0));
    $: cur = (list || []).find((r) => r.id === sel) || null;
    $: open = (list || []).find((r) => r.status === 0) || null;
    const when = (s) => { const d = new Date(s); if (isNaN(d)) return ""; const t = d.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit" }); return (new Date().toDateString() === d.toDateString() ? "сегодня" : d.toLocaleDateString("ru-RU", { day: "2-digit", month: "2-digit" })) + " · " + t; };
    const ini = (n) => { const p = String(n || "?").split("_"); return ((p[0] || "?").charAt(0) + (p[1] || "").charAt(0)).toUpperCase(); };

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
        text = ""; topic = "";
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
                <div style="flex: 1;"><div style="font-weight: 700;">У вас уже есть открытый репорт #{open.id}</div><div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Одновременно можно держать только один активный репорт. Дождитесь ответа администратора — после него можно написать снова.</div></div>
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
                <span class="t-muted" style="flex: 1; font-size: calc(0.75 * var(--srv-rem));">{err || "Один репорт — один вопрос. Без капса и оскорблений: такие репорты закрываются без ответа."}</span>
                {#if text}<button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => { text = ""; topic = ""; }}><span>Очистить</span></button>{/if}
                <span class="cnt" style="color: var({text.length >= MAX ? '--danger' : text.length > MAX - 30 ? '--warning' : '--text-muted'});">{text.length} / {MAX}</span>
            </div>
        </div>
        <span style="flex: 1;"></span>
        <div style="display: flex; align-items: center; gap: calc(0.875 * var(--srv-rem)); padding-top: calc(1 * var(--srv-rem)); border-top: 1px solid var(--border);">
            <i class="ic ic-sm ic-clock-3" aria-hidden="true" style="color: var(--text-muted);"></i>
            <span class="t-secondary" style="flex: 1; font-size: calc(0.8125 * var(--srv-rem));">Сейчас в очереди {queue} {queue === 1 ? "репорт" : "репортов"} · новый репорт — не чаще раза в минуту</span>
            <button class="ui-btn ui-btn--ghost" type="button" on:click={() => dispatch("sub", "my")}>Мои репорты</button>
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
    <section class="tile" style="width: calc(34 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem)); padding: calc(1 * var(--srv-rem));">
        <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));"><h2 class="mm-h2" style="flex: 1;">Мои репорты</h2><button class="ui-btn ui-btn--ghost ui-btn--s ui-btn--icon" type="button" aria-label="Обновить" on:click={load}><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i></button><button class="ui-btn ui-btn--primary ui-btn--s" type="button" on:click={() => dispatch("sub", "new")}><i class="ic ic-sm ic-circle-plus" aria-hidden="true"></i><span>Создать новый</span></button></div>
        <div class="ui-seg" role="tablist" style="align-self: flex-start;">
            {#each [`Все · ${(list || []).length}`, `Открытые · ${(list || []).filter((r) => r.status === 0).length}`, `Закрытые · ${(list || []).filter((r) => r.status !== 0).length}`] as l, i}<button class="ui-seg__item" class:is-selected={i === f} type="button" role="tab" on:click={() => f = i}>{l}</button>{/each}
        </div>
        <div style="flex: 1; min-height: 0; overflow: auto; display: flex; flex-direction: column; gap: calc(0.5 * var(--srv-rem));">
            {#if !list}<div class="t-muted">Загружаем репорты…</div>
            {:else if !list.length}<div class="ui-empty" style="margin: calc(3.75 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-message-square" aria-hidden="true"></i></div><p class="ui-empty__title">Репортов пока нет</p><p class="ui-empty__text">Если нашли нарушителя, застряли или есть вопрос по игре — напишите администрации.</p><button class="ui-btn ui-btn--primary" type="button" on:click={() => dispatch("sub", "new")} style="margin-top: calc(0.875 * var(--srv-rem));">Создать репорт</button></div>
            {:else}
                {#each shown as r (r.id)}
                    <button class="rp" class:is-sel={r.id === sel} type="button" style="--rp: {S[r.status][1]};" on:click={() => sel = r.id}>
                        <div class="rp__t"><span>#{r.id}</span><span class="st" style="background: {S[r.status][2]}; color: {S[r.status][1]};"><i class="ic ic-{S[r.status][3]}" aria-hidden="true"></i><span>{S[r.status][0]}</span></span><span style="flex: 1;"></span><span class="t-muted" style="font-weight: 600; font-size: calc(0.75 * var(--srv-rem));">{when(r.opened)}</span></div>
                        <div class="rp__x">{r.q}</div>
                    </button>
                {:else}<div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)) 0; text-align: center; font-size: calc(0.8125 * var(--srv-rem));">В этом фильтре репортов нет</div>{/each}
            {/if}
        </div>
        <div class="kvg" style="grid-template-columns: repeat(3, minmax(0, 1fr));"><div class="kc"><span>Всего</span><b>{(list || []).length}</b></div><div class="kc"><span>Отвечено</span><b>{(list || []).filter((r) => r.status === 1).length}</b></div><div class="kc"><span>В очереди сервера</span><b>{queue}</b></div></div>
    </section>

    <section class="win-col tile" style="padding: calc(1.5 * var(--srv-rem)); gap: calc(1.125 * var(--srv-rem)); overflow: hidden;">
        {#if !cur}
            <div class="ui-empty" style="margin: auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-info" aria-hidden="true"></i></div><p class="ui-empty__title">Как работает репорт</p><p class="ui-empty__text">Одно сообщение — один ответ администратора. Ответ закрывает репорт. Чтобы уточнить что-то, создайте новый.</p></div>
        {:else}
            <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));"><h2 class="mm-h2">Репорт #{cur.id}</h2><span class="st" style="background: {S[cur.status][2]}; color: {S[cur.status][1]};"><i class="ic ic-{S[cur.status][3]}" aria-hidden="true"></i><span>{S[cur.status][0]}</span></span><span style="flex: 1;"></span><span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Создан {when(cur.opened)}</span></div>
            <div class="msg"><div class="msg__h"><span class="ui-avatar" style="width: calc(2 * var(--srv-rem)); height: calc(2 * var(--srv-rem)); font-size: calc(0.6875 * var(--srv-rem));">{ini($profile.name)}</span><b>{$profile.name || "Вы"}</b><span class="t-muted">· {when(cur.opened)}</span></div><div>{cur.q}</div></div>
            {#if cur.status === 1}
                <div class="msg msg--adm"><div class="msg__h"><span class="ui-avatar" style="width: calc(2 * var(--srv-rem)); height: calc(2 * var(--srv-rem)); font-size: calc(0.6875 * var(--srv-rem)); background: var(--accent-soft); color: var(--accent);">{ini(cur.admin)}</span><b>{cur.admin || "Администратор"}</b><span class="abadge">Администратор</span><span class="t-muted">{cur.closed ? `· ${when(cur.closed)} · репорт закрыт` : "· репорт закрыт"}</span></div><div>{cur.answer}</div></div>
            {:else if cur.status === 0}
                <div class="msg" style="display: flex; align-items: center; gap: calc(1 * var(--srv-rem)); border: 1px dashed var(--border-control); background: transparent;">
                    <i class="ic ic-lg ic-clock-3" aria-hidden="true" style="color: var(--warning);"></i>
                    <div style="flex: 1;"><div style="font-weight: 700;">Ожидает ответа · репортов в очереди: {queue}</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Ответ придёт уведомлением в игре. Пока репорт открыт, новый создать нельзя.</div></div>
                    <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={load}><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Обновить</span></button>
                </div>
            {:else}
                <div class="msg" style="display: flex; align-items: center; gap: calc(1 * var(--srv-rem)); border: 1px dashed var(--border-control); background: transparent;">
                    <i class="ic ic-lg ic-x" aria-hidden="true" style="color: var(--text-muted);"></i>
                    <div style="flex: 1;"><div style="font-weight: 700;">Репорт закрыт без ответа</div><div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Например, вы вышли из игры до ответа администратора. Если вопрос ещё актуален — создайте новый репорт.</div></div>
                    <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => dispatch("sub", "new")}><i class="ic ic-sm ic-rotate-ccw" aria-hidden="true"></i><span>Написать снова</span></button>
                </div>
            {/if}
            <span style="flex: 1;"></span>
            <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); padding-top: calc(0.875 * var(--srv-rem)); border-top: 1px solid var(--border);"><i class="ic ic-sm ic-info" aria-hidden="true" style="color: var(--text-muted);"></i><span class="t-muted" style="flex: 1; font-size: calc(0.8125 * var(--srv-rem));">Репорт — одно сообщение и один ответ администратора. Ответ закрывает репорт, переписки нет.</span></div>
        {/if}
    </section>
</div>
</div>
{/if}
