<script>
    // Персонаж → Навыки (макет CharSkills.dc.html).
    // Верхний блок: в макете — статы GTA (выносливость и т.п.), но на сервере RAGE они не растут (нет сценария freemode),
    // поэтому кольца показывают реальные навыки работ: charData.jobSkillsInfo из server.gamemenu.updatestats
    // (Main.GetPlayerJobLevelBonus — уровни 0–5, бонус к оплате). Лицензии — profile.licenses (Licenses[0..8]).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { executeClient } from 'api/rage';
    import { charData } from 'store/chars';
    import { fmt } from '@/ui/ds/fmt.js';
    import CharRail from '../../parts/CharRail.svelte';
    import { profile, LICENSES } from '../../data.js';

    // Порядок как в hud.js (getJobSkillsInfo): индексы навыков 0..7
    const JOB_ICONS = ["zap", "leaf", "mail", "navigation", "bus", "wrench", "truck", "banknote"];
    const BONUS = [0, 5, 10, 12, 15, 20]; // Main.GetPlayerJobLevelBonus: множитель оплаты по уровню
    const NO_BONUS = [3, 5, 6]; // таксист, механик, дальнобойщик — уровень без бонуса к оплате (множитель 1)

    $: skills = (($charData && $charData.jobSkillsInfo) || []).map((s, i) => {
        const lvl = Number(s.currentLevel) || 0, cur = Number(s.current) || 0, max = Number(s.max) || 1;
        return {
            name: s.name, icon: JOB_ICONS[i] || "briefcase", lvl, cur,
            p: Math.min(100, Math.round(cur / max * 100)),
            how: lvl >= 5 ? "максимальный уровень" : `опыт ${fmt(cur)} · до ${lvl + 1} ур. ${fmt(Math.max(0, (Number(s.nextLevel) || 0) - cur))}`,
            bonus: NO_BONUS.includes(i) ? "" : (lvl > 0 ? `+${BONUS[lvl]}% к оплате` : ""),
        };
    });

    const SCHOOL = [435.84, -984.12], POLICE = [479.08, -996.77], EMS = [322.79, -586.43];
    // [название, для чего, иконка, где получить, координаты]
    const LIC = [
        ["Права категории A", "мотоциклы", "car", "Автошкола", SCHOOL],
        ["Права категории B", "легковые автомобили", "car", "Автошкола", SCHOOL],
        ["Права категории C", "грузовые автомобили и автобусы", "truck", "Автошкола", SCHOOL],
        ["Лицензия на лодки", "водный транспорт", "navigation", "Автошкола", SCHOOL],
        ["Лицензия на вертолёт", "полёты на вертолётах", "plane", "Автошкола", SCHOOL],
        ["Лицензия на самолёт", "полёты на самолётах", "plane", "Автошкола", SCHOOL],
        ["Лицензия на оружие", "ношение и покупка оружия", "crosshair", "Полиция (LSPD) или правительство", POLICE],
        ["Медицинская карта", "справка о здоровье", "heart-pulse", "Больница (EMS)", EMS],
        ["Лицензия парамедика", "работа парамедиком", "heart-pulse", "Больница (EMS)", EMS],
    ];
    $: have = $profile.licenses || [];
    $: haveCount = LIC.filter((_, i) => have[i]).length;

    let toasts = [];
    const mark = (l) => {
        executeClient("client.mainmenu.waypoint", l[4][0], l[4][1]);
        const n = { id: Date.now() + Math.random(), text: `${l[3]} — отмечено на карте` };
        toasts = toasts.concat([n]).slice(-3);
        setTimeout(() => toasts = toasts.filter((x) => x.id !== n.id), 3500);
    };
    const refresh = () => executeClient("client.mainmenu.stats");
</script>

<div class="mm-scr mm-scr--CharSkills">
<div class="win-body">
    <CharRail p={$profile} />
    <div class="win-col">
        <section class="tile" style="flex: none; display: flex; flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
            <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
                <div class="tile__k"><i class="ic ic-chart-column" aria-hidden="true"></i>Навыки работ</div>
                <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem));">
                    <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Растут от выполненных заданий · 5 уровней</span>
                    <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={refresh}><i class="ic ic-sm ic-refresh-cw" aria-hidden="true"></i><span>Обновить</span></button>
                </div>
            </div>
            <div style="display: grid; grid-template-columns: repeat(8, minmax(0, 1fr)); gap: calc(0.75 * var(--srv-rem));">
                {#if !skills.length && $profile.hasStats}
                    <div class="t-muted" style="grid-column: 1 / -1; padding: calc(1 * var(--srv-rem)) 0;">Вы ещё не работали ни на одной работе — опыт появится после первых заданий.</div>
                {:else if !skills.length}
                    {#each Array(8) as _}<div class="sk"><span class="skel" style="width: calc(6 * var(--srv-rem)); height: calc(6 * var(--srv-rem)); border-radius: 50%;"></span><span class="skel" style="width: 70%;"></span><span class="skel" style="width: 50%;"></span></div>{/each}
                {:else}
                    {#each skills as s}
                        <div class="sk">
                            <span class="ring" style="--p: {s.p}; --ring-c: {s.lvl >= 5 ? 'var(--success)' : 'var(--accent)'};"><span class="big" style="font-size: calc(1.5 * var(--srv-rem));">{s.lvl}</span></span>
                            <span style="font-weight: 700; display: flex; align-items: center; gap: calc(0.375 * var(--srv-rem));"><i class="ic ic-sm ic-{s.icon}" aria-hidden="true" style="color: var(--text-muted);"></i><span>{s.name}</span></span>
                            <span class="sk__how">{s.how}{#if s.bonus}<br><span style="color: var(--money);">{s.bonus}</span>{/if}</span>
                        </div>
                    {/each}
                {/if}
            </div>
        </section>

        <section class="tile" style="flex: 1; min-height: 0; display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
            <div style="display: flex; align-items: center; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
                <div class="tile__k"><i class="ic ic-file-text" aria-hidden="true"></i>Лицензии</div>
                <span class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">{$profile.licenses ? `Есть ${haveCount} из ${LIC.length}` : "Загружаем…"}</span>
            </div>
            <div class="lic-head" style="grid-template-columns: minmax(0, 1.6fr) calc(8.5 * var(--srv-rem)) minmax(0, 1.6fr) calc(9.5 * var(--srv-rem));"><span>Лицензия</span><span>Статус</span><span>Где получить</span><span></span></div>
            <div style="flex: 1; min-height: 0; overflow: auto;">
                {#each LIC as l, i}
                    <div class="lic-row" style="grid-template-columns: minmax(0, 1.6fr) calc(8.5 * var(--srv-rem)) minmax(0, 1.6fr) calc(9.5 * var(--srv-rem));">
                        <span class="lic-name"><i class="ic ic-{l[2]}" aria-hidden="true" style="color: var(--text-muted);"></i><span style="display: flex; flex-direction: column; min-width: 0;"><span>{l[0]}</span><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem)); font-weight: 500;">{l[1]}</span></span></span>
                        <span><span class="lic-st {have[i] ? 'lic-st--yes' : 'lic-st--no'}">{!$profile.licenses ? "—" : have[i] ? "Есть" : "Нет"}</span></span>
                        <span class="t-secondary">{l[3]}</span>
                        <span style="text-align: right;">{#if !have[i]}<button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => mark(l)}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Метка</span></button>{/if}</span>
                    </div>
                {/each}
            </div>
        </section>
    </div>
</div>

{#if toasts.length}
    <div class="atoasts" style="top: auto; bottom: calc(7.5 * var(--srv-rem)); right: calc(12.5 * var(--srv-rem));">
        {#each toasts as n (n.id)}
            <div class="ui-toast ui-toast--success" role="status"><div class="ui-toast__icon"><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i></div><div class="ui-toast__main"><div class="ui-toast__title">Метка поставлена</div><div class="ui-toast__text">{n.text}</div></div></div>
        {/each}
    </div>
{/if}
</div>
