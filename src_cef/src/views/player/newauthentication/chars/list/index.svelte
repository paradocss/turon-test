<script>
    // Выбор персонажа — макет Claude Design CharSelect.dc.html (стили chars-ds.scss). Персонаж стоит в мире, камера
    // показывает выбранного (updateIndex). Слоты accountData.charsSlot: UUID — персонаж, -1 — свободный, -2 — закрыт.
    // Клиент: client:OnSelectCharacterv2(uuid, spawn 0 место выхода / 1 фракция / 2 дом), client.char.delete(slot)
    // (удаление отложенное, повторный вызов — отмена), buyNewSlot(slot), client.camera.toggled.
    import { accountData, accountLogin } from 'store/account'
    import { selectChar, selectType, selectIndex, settings } from './../store.js';
    import { updateIndex } from 'store/customization';
    import { executeClient } from 'api/rage'
    import { format } from 'api/formatter'
    import fraction from 'json/fraction.js'
    import moment from 'moment';
    import { onDestroy } from 'svelte';

    // ── Автовход за последнего персонажа через 10 с (как раньше), отменяется любым действием ──
    let autoSpawnTimerId = null, autoSpawnUUID = -1, autoSpawnIndex = -1, autoLeft = 0, autoTick = null;
    const autoSpawnTime = 10;
    const stopAuto = () => {
        if (autoSpawnTimerId != null) clearTimeout (autoSpawnTimerId);
        if (autoTick != null) clearInterval (autoTick);
        autoSpawnTimerId = null; autoTick = null; autoLeft = 0;
    };
    const createSpawnTimer = (index, uuid) => {
        autoSpawnIndex = index; autoSpawnUUID = uuid; autoLeft = autoSpawnTime;
        autoTick = setInterval (() => { if (autoLeft > 0) autoLeft--; }, 1000);
        autoSpawnTimerId = setTimeout (() => {
            stopAuto ();
            if (autoSpawnUUID !== -1) executeClient ("client:OnSelectCharacterv2", autoSpawnUUID, 0);
        }, 1000 * autoSpawnTime);
    };
    $: if (autoSpawnIndex != -1 && autoSpawnIndex !== $selectIndex) { autoSpawnIndex = -1; autoSpawnUUID = -1; stopAuto (); }
    onDestroy (stopAuto);

    // Первичный выбор слота (как в старом list/index.svelte): последний персонаж или первый слот
    const getCharData = (chars, charid, index) => {
        if (chars && chars [charid] && chars [charid].Data) {
            const char = chars [charid];
            const isSelectChar = autoSpawnUUID === -1 && char.Data.UUID === $accountData.LastSelectCharUUID && char.Data.DeleteData === "-";
            if ($selectIndex == -1 || $selectType != settings.char || isSelectChar) {
                if ($selectType !== settings.create || $selectIndex == -1) {
                    selectIndex.set (index); updateIndex (index); selectType.set (settings.char); selectChar.set (char);
                    if (isSelectChar) createSpawnTimer (index, char.Data.UUID);
                }
            }
            return char;
        }
        if ($selectIndex == -1) { selectIndex.set (index); updateIndex (index); selectType.set (charid === -2 ? settings.buy : settings.create); }
        return charid;
    };

    $: slots = [0, 1, 2].map ((i) => {
        const id = ($accountData.charsSlot || [])[i];
        const c = getCharData ($accountData.chars, id, i);
        return { i, kind: c && c.Data ? "char" : id === -2 ? "locked" : "free", c };
    });

    const MouseUse = (toggled) => executeClient ("client.camera.toggled", toggled);

    const pick = (s) => {
        stopAuto ();
        if (s.kind === "char") { updateIndex (s.i); selectIndex.set (s.i); selectType.set (settings.char); selectChar.set (s.c); spawnId = 0; }
        else if (s.kind === "free") { updateIndex (s.i); selectIndex.set (s.i); selectType.set (settings.create); }
        else { selectIndex.set (s.i); selectType.set (settings.buy); }
    };

    // ── Место появления ──
    let spawnId = 0;
    const spawnOpts = (d) => {
        const o = [{ id: 0, t: "Место выхода", s: "Ничего не потеряете" }];
        if (d.FractionID > 0 || d.OrganizationID > 0) o.push({ id: 1, t: "Во фракции", s: "Нелегальное сгорит" });
        if (d.houseId !== undefined && d.houseId !== "-") o.push({ id: 2, t: "Дома", s: "Нелегальное сгорит" });
        return o;
    };
    const play = (s) => {
        stopAuto ();
        const d = s.c.Data;
        if (s.c.ban || d.DeleteData !== "-") return;
        executeClient ("client:OnSelectCharacterv2", d.UUID, spawnId);
    };

    // ── Удаление: подтверждение вводом имени, затем отложенное удаление на сервере ──
    let delSlot = -1, delInput = "";
    $: delName = delSlot >= 0 && slots[delSlot] && slots[delSlot].c && slots[delSlot].c.Data ? `${slots[delSlot].c.Data.FirstName}_${slots[delSlot].c.Data.LastName}` : "";
    const askDel = (e, s) => { e.stopPropagation (); stopAuto (); pick (s); delSlot = s.i; delInput = ""; };
    const doDel = () => {
        if (delInput.trim () !== delName || !window.loaderData.delay ("delete", 5)) return;
        executeClient ("client.char.delete", delSlot);
        delSlot = -1;
    };
    const cancelDel = (e, s) => { e.stopPropagation (); if (!window.loaderData.delay ("delete", 5)) return; pick (s); executeClient ("client.char.delete", s.i); };
    const delLeft = (d) => { try { const ms = moment (d).diff (moment ()); if (ms <= 0) return "скоро"; const h = Math.floor (ms / 3600000); return h >= 24 ? `${Math.floor (h / 24)} д ${h % 24} ч` : `${h} ч ${Math.floor (ms / 60000) % 60} мин`; } catch (e) { return ""; } };

    const buy = (s) => { pick (s); executeClient ('buyNewSlot', s.i); };

    const onKeyUp = (event) => {
        stopAuto ();
        if (delSlot >= 0) { if (event.keyCode === 27) delSlot = -1; else if (event.keyCode === 13) doDel (); return; }
        const cur = slots[$selectIndex];
        if (event.keyCode === 13 && cur && cur.kind === "char") play (cur);
        else if (event.keyCode === 37 || event.keyCode === 39) {
            const n = Math.min (2, Math.max (0, $selectIndex + (event.keyCode === 37 ? -1 : 1)));
            if (slots[n]) pick (slots[n]);
        }
    };
</script>

<svelte:window on:keyup={onKeyUp} on:mouseup={() => stopAuto ()} />

<div class="slots" on:mouseenter={() => MouseUse (false)} on:mouseleave={() => MouseUse (true)}>
    {#each slots as s (s.i)}
        <div class="slot" class:is-sel={$selectIndex === s.i} class:is-lock={s.kind === "locked"} on:click={() => pick (s)} role="button" aria-label="Слот {s.i + 1}">
            <span class="slot__no">Слот {s.i + 1}</span>
            {#if s.kind === "char"}
                <div class="slot__b">
                    <div class="nm">{s.c.Data.FirstName} {s.c.Data.LastName}</div>
                    <div class="meta">
                        <span class="chip">Уровень {s.c.Data.LVL}</span>
                        {#if s.c.Data.FractionID > 0 && fraction[s.c.Data.FractionID]}<span class="chip"><i class="ic ic-sm ic-users" aria-hidden="true"></i>{fraction[s.c.Data.FractionID]}</span>{/if}
                    </div>
                    <div class="kv"><span>Наличные</span><b class="m">{format ("money", s.c.Data.Money)} $</b><span>Банк</span><b class="m">{format ("money", s.c.Data.BankMoney)} $</b></div>
                    {#if s.c.ban && s.c.ban.Reason}
                        <div class="bn bn--err"><i class="ic ic-sm ic-triangle-alert" aria-hidden="true"></i><span>Заблокирован до {s.c.ban.Until}. Причина: {s.c.ban.Reason} ({s.c.ban.Admin})</span></div>
                    {:else if s.c.Data.DeleteData !== "-"}
                        <div class="bn bn--warn"><i class="ic ic-sm ic-clock-3" aria-hidden="true"></i><span>Будет удалён через {delLeft (s.c.Data.DeleteData)}</span></div>
                        <div class="slot__f"><button class="btn" type="button" on:click={(e) => cancelDel (e, s)}>Отменить удаление</button></div>
                    {:else}
                        {#if $selectIndex === s.i}
                            <div class="sp">{#each spawnOpts (s.c.Data) as o}<button class="sp__o" class:is-on={spawnId === o.id} type="button" on:click|stopPropagation={() => { stopAuto (); spawnId = o.id; }}><b>{o.t}</b><small>{o.s}</small></button>{/each}</div>
                        {/if}
                        <div class="slot__f">
                            <button class="btn btn--pri" type="button" on:click|stopPropagation={() => play (s)}><i class="ic ic-sm ic-arrow-up-right" aria-hidden="true"></i><span>{autoLeft > 0 && autoSpawnIndex === s.i ? `Играть · ${autoLeft}` : 'Играть'}</span></button>
                            <button class="btn btn--ic" type="button" on:click={(e) => askDel (e, s)} aria-label="Удалить персонажа" title="Удалить персонажа"><i class="ic ic-sm ic-trash-2" aria-hidden="true"></i></button>
                        </div>
                    {/if}
                </div>
            {:else if s.kind === "free"}
                <div class="empty"><div class="empty__ic"><i class="ic ic-user" aria-hidden="true"></i></div><b>Свободный слот</b><span>Внешность, имя и стартовая одежда</span>
                    <button class="btn btn--pri" type="button" on:click|stopPropagation={() => pick (s)}><span>Создать персонажа</span></button></div>
            {:else}
                <div class="empty lock"><div class="empty__ic"><i class="ic ic-lock" aria-hidden="true"></i></div><b>Слот закрыт</b><span>Два слота открыты сразу. Третий — 139 UZC, вместе с ним Gold VIP на 30 дней.</span>
                    <button class="btn" type="button" on:click|stopPropagation={() => buy (s)}><i class="ic ic-sm ic-gem" aria-hidden="true"></i><span>Открыть · 139 UZC</span></button></div>
            {/if}
        </div>
    {/each}
</div>
<div class="keys"><span><span class="kbd">←</span> <span class="kbd">→</span> выбор</span><span><span class="kbd">Enter</span> играть</span></div>

{#if delSlot >= 0}
    <div class="ov" on:click={() => delSlot = -1} on:mouseenter={() => MouseUse (false)}>
        <div class="md" role="dialog" aria-label="Удаление персонажа" on:click|stopPropagation>
            <h2>Удалить персонажа?</h2>
            <p>Персонаж <b>{delName}</b> будет удалён вместе с имуществом, машинами и деньгами. Удаление происходит не сразу — его можно отменить, пока идёт отсчёт. Чтобы подтвердить, введите имя персонажа.</p>
            <input type="text" bind:value={delInput} placeholder={delName} aria-label="Имя персонажа для подтверждения">
            <div class="md__f"><button class="btn" type="button" on:click={() => delSlot = -1}>Отмена</button><button class="btn btn--dng" type="button" disabled={delInput.trim () !== delName} on:click={doDel}><i class="ic ic-sm ic-trash-2" aria-hidden="true"></i><span>Удалить</span></button></div>
        </div>
    </div>
{/if}
