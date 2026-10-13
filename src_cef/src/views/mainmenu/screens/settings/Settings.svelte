<script>
    // Настройки (макеты Settings / SettingsSound / SettingsChat / SettingsKeys) — только то, что реально работает в игре.
    // Значения — store/settings (сервер шлёт loadChatConfig → settingsStore.init). Сохранение — client "chatconfig"(json):
    // src_client/player/chat.js применяет сразу (UpdateSettingsData) и шлёт серверу chatConfigSave → таблица chatcfg.
    // Клавиши — src_client/player/bind.js: client:binder("get", тип) → window.binder.setData; "update", index — ждёт нажатия
    // клавиши (повтор той же клавиши снимает бинд), имя клавиши после смены приходит в store/keys (keysStore.updateName).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import { storeSettings } from 'store/settings';
    import keys from 'store/keys';

    export let sub = "ui";

    let dirty = false, timer = null;
    let v = { ...$storeSettings };
    const unsub = storeSettings.subscribe((s) => { if (!dirty) v = { ...s }; });
    const save = () => { clearTimeout(timer); timer = null; dirty = false; executeClient("chatconfig", JSON.stringify(v)); };
    const set = (k, val) => { v = { ...v, [k]: val }; dirty = true; clearTimeout(timer); timer = setTimeout(save, 500); };
    onDestroy(() => { if (timer) save(); unsub(); });

    const T = (k, label) => ({ k, label, type: "tg" });
    const S = (k, label, min = 0, max = 100, unit = "%") => ({ k, label, type: "sl", min, max, unit });
    const C = (k, label, opts) => ({ k, label, type: "cy", opts });

    const GROUPS = {
        ui: [
            { icon: "shapes", title: "HUD на экране", rows: [T("HudToggled", "Игровой интерфейс"), T("HudStats", "Деньги и персонаж"), T("HudSpeed", "Спидометр"), T("HudOnline", "Онлайн сервера"), T("HudLocation", "Район и улица"), T("HudMap", "Мини-карта"), T("HudKey", "Подсказки клавиш")] },
            { icon: "users", title: "Игроки", rows: [T("TagsHead", "Ники над игроками"), T("hitPoint", "Цифры урона по игрокам"), C("cEfValue", "Эффект при попадании", ["Нет", "Молнии", "Знаки"]), C("notifCount", "Уведомлений на экране", ["1", "2", "3", "4", "5"])] },
            { icon: "car", title: "Дальность прорисовки · для слабых ПК", rows: [S("DistancePlayer", "Игроки", 0, 50, ""), S("DistanceVehicle", "Транспорт", 0, 50, "")] },
        ],
        chat: [
            { icon: "message-circle", title: "Чат", rows: [T("Timestamp", "Время сообщений"), T("ChatShadow", "Тень текста"), S("Fontsize", "Размер шрифта", 10, 20, ""), S("Pagesize", "Строк на экране", 5, 20, ""), S("Widthsize", "Ширина", 0, 100), S("ChatOpacity", "Прозрачность чата", 0, 100), S("Transition", "Плавность анимации", 0, 100)] },
        ],
        sound: [
            { icon: "message-circle", title: "Голосовой чат", rows: [S("VolumeVoice", "Громкость голосов"), S("VolumeRadio", "Громкость рации"), T("Deaf", "Не слышать других игроков"), T("FirstMute", "Заглушить новичков (1 уровень)")] },
            { icon: "sliders-horizontal", title: "Игра и интерфейс", rows: [S("VolumeInterface", "Звуки интерфейса"), S("VolumeQuest", "Квестовые персонажи"), S("VolumeAmbient", "Окружение"), S("VolumePhoneRadio", "Радио в телефоне")] },
        ],
    };
    // cEfValue / notifCount — циклы: cEfValue 0..2, notifCount 1..5
    const cyIndex = (r) => r.k === "notifCount" ? (Number(v[r.k]) || 1) - 1 : (Number(v[r.k]) || 0);
    const cySet = (r, d) => { const n = r.opts.length; const i = (cyIndex(r) + d + n) % n; set(r.k, r.k === "notifCount" ? i + 1 : i); };

    const reset = () => {
        const D = { Timestamp: false, ChatShadow: true, Fontsize: 16, ChatOpacity: 50, Pagesize: 10, Widthsize: 100, Transition: 0,
            TagsHead: true, HudToggled: true, HudStats: true, HudSpeed: true, HudOnline: true, HudLocation: true, HudKey: true, HudMap: true,
            VolumeInterface: 100, VolumeQuest: 50, VolumeAmbient: 50, VolumePhoneRadio: 50, VolumeVoice: 100, VolumeRadio: 70,
            Deaf: false, FirstMute: false, DistancePlayer: 50, DistanceVehicle: 50, cEfValue: 0, notifCount: 2, hitPoint: false };
        const keysOf = [].concat(...(GROUPS[sub] || []).map((g) => g.rows.map((r) => r.k)));
        keysOf.forEach((k) => { if (k in D) v = { ...v, [k]: D[k] }; });
        dirty = true; save();
    };

    // ---- Клавиши ----
    const KEY_TABS = [["all", "Основные"], ["vehicle", "Транспорт"], ["fast", "Быстрый доступ"], ["fraction", "Фракция"], ["other", "Разное"], ["admin", "Администрация"]];
    let keyTab = "all", binds = null, waiting = -1;
    let prevBinder = null;
    $: if (sub === "keys") mountBinder();
    const mountBinder = () => {
        if (prevBinder === null) prevBinder = window.binder || {};
        window.binder = {
            setData: (j) => { try { binds = JSON.parse(j); } catch (e) { binds = []; } },
            setBindData: () => {},
            updateData: (index, name) => { if (binds) binds = binds.map((b) => b.index === index ? { ...b, name } : b); },
            index: () => { waiting = -1; },
        };
        executeClient("client:binder", "get", keyTab);
    };
    const pickTab = (t) => { keyTab = t; binds = null; waiting = -1; executeClient("client:binder", "get", t); };
    const rebind = (b) => { waiting = b.index; executeClient("client:binder", "update", b.index); };
    // Имя клавиши поменялось на клиенте → перезапросить список, чтобы показать новое
    let lastKeys = null;
    const unsubKeys = keys.subscribe((s) => { const j = JSON.stringify(s); if (lastKeys !== null && j !== lastKeys && sub === "keys") { waiting = -1; executeClient("client:binder", "get", keyTab); } lastKeys = j; });
    onDestroy(() => { unsubKeys(); if (prevBinder !== null) window.binder = prevBinder; });
    const resetKeys = () => { executeClient("client:binder", "refresh", keyTab); };

    export const handleEsc = () => { if (waiting >= 0) { waiting = -1; return true; } return false; };
</script>

<div class="mm-scr mm-scr--{sub === 'sound' ? 'SettingsSound' : sub === 'chat' ? 'SettingsChat' : sub === 'keys' ? 'SettingsKeys' : 'Settings'}">
<div class="win-body" style="flex-direction: column;">
{#if sub !== "keys"}
    <div style="display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: calc(1 * var(--srv-rem)); align-items: start;">
        {#each GROUPS[sub] || [] as g}
            <section class="tile" style="padding: calc(0.75 * var(--srv-rem)) calc(1.25 * var(--srv-rem));">
                <div class="tile__k" style="margin: calc(0.5 * var(--srv-rem)) 0 calc(0.375 * var(--srv-rem));"><i class="ic ic-{g.icon}" aria-hidden="true"></i>{g.title}</div>
                {#each g.rows as r}
                    <div class="srow">
                        <span>{r.label}</span>
                        {#if r.type === "tg"}
                            <label class="ui-toggle"><input type="checkbox" checked={!!v[r.k]} on:change={() => set(r.k, !v[r.k])} aria-label={r.label}><span class="ui-toggle__track"></span></label>
                        {:else if r.type === "sl"}
                            <div class="sl"><input class="rng" type="range" min={r.min} max={r.max} step="1" value={Number(v[r.k]) || 0} style="--p: {((Number(v[r.k]) || 0) - r.min) / (r.max - r.min) * 100}%;" on:input={(e) => set(r.k, parseInt(e.target.value, 10) || 0)} aria-label={r.label}><span class="sl__v">{Number(v[r.k]) || 0}{r.unit}</span></div>
                        {:else}
                            <div class="mm-cycler"><button type="button" on:click={() => cySet(r, -1)} aria-label="Назад"><i class="ic ic-sm ic-chevron-left" aria-hidden="true"></i></button><span class="mm-cycler__val">{r.opts[cyIndex(r)] || r.opts[0]}</span><button type="button" on:click={() => cySet(r, 1)} aria-label="Вперёд"><i class="ic ic-sm ic-chevron-right" aria-hidden="true"></i></button></div>
                        {/if}
                    </div>
                {/each}
            </section>
        {/each}
    </div>
    <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); margin-top: auto;">
        <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem)); flex: 1;">Применяется сразу и сохраняется на сервере для этого персонажа.{sub === "sound" ? " Общая громкость игры — в настройках GTA V." : ""}</span>
        <button class="ui-btn ui-btn--ghost" type="button" on:click={reset}><i class="ic ic-sm ic-rotate-ccw" aria-hidden="true"></i><span>Сбросить по умолчанию</span></button>
    </div>
{:else}
    <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));">
        <div class="ui-seg">{#each KEY_TABS as [id, label]}<button class="ui-seg__item" class:is-selected={keyTab === id} type="button" on:click={() => pickTab(id)}>{label}</button>{/each}</div>
        <span style="flex: 1;"></span>
        <button class="ui-btn ui-btn--ghost" type="button" on:click={resetKeys}><i class="ic ic-sm ic-rotate-ccw" aria-hidden="true"></i><span>Сбросить раздел</span></button>
    </div>
    <div class="tile" style="flex: 1; min-height: 0; overflow: auto; padding: calc(0.5 * var(--srv-rem)) calc(1.25 * var(--srv-rem)); margin-top: calc(0.75 * var(--srv-rem));">
        {#if !binds}
            <div class="t-muted" style="padding: calc(1.5 * var(--srv-rem)) 0;">Загружаем клавиши…</div>
        {:else if !binds.length}
            <div class="t-muted" style="padding: calc(1.5 * var(--srv-rem)) 0;">В этом разделе нет действий.</div>
        {:else}
            {#each binds as b (b.index)}
                <div class="srow">
                    <span>{b.title}</span>
                    {#if waiting === b.index}
                        <span style="display: inline-flex; align-items: center; gap: calc(0.5 * var(--srv-rem));"><span class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Нажмите новую клавишу · та же — снять</span><button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => waiting = -1}>Отмена</button></span>
                    {:else}
                        <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" on:click={() => rebind(b)} style="min-width: calc(7 * var(--srv-rem));"><span class="ui-kbd">{b.name || "—"}</span></button>
                    {/if}
                </div>
            {/each}
        {/if}
    </div>
    <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); margin-top: calc(0.5 * var(--srv-rem));">Нажмите на клавишу и затем новую. Занятые клавиши выбрать нельзя. Esc отменяет выбор.</div>
{/if}
</div>
</div>
