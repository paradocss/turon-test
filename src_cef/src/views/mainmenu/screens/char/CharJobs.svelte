<script>
    // Персонаж → Работы (макет CharJobs.dc.html).
    // Данные с сервера (Jobs/WorkManager.cs): JobsMinLvl, лицензии B/C в JobJoin, точки Points; опыт — charData.jobSkillsInfo
    // (пороги Main.GetPlayerJobLevelBonus). Устроиться можно только в центре занятости (колшейп JobSelect) — ставим метку;
    // уволиться — client «selectJob»(-1) → jobjoin(-1) → WorkManager.Layoff (как кнопка в старом окне работ).
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { executeClient } from 'api/rage';
    import { charData, charWorkID } from 'store/chars';
    import { fmt } from '@/ui/ds/fmt.js';
    import { profile } from '../../data.js';

    const CENTER = [-1298.5, -567.38];
    // id — JobsId, sk — индекс навыка (hud.js), lic — индекс Licenses (1 = B, 2 = C)
    const J = [
        { id: 1, sk: 0, lvl: 0, name: "Электрик", lic: [], veh: "", at: [724.96, 134.0], place: "Электростанция", desc: "Ремонт электрощитков по городу: точки выдаются по одной, оплата за каждый ремонт." },
        { id: 5, sk: 1, lvl: 0, name: "Газонокосильщик", lic: [], veh: "Газонокосилка · служебный номер …LWN", at: [-1330.48, 42.13], place: "Гольф-клуб", desc: "Стрижка газонов на служебной газонокосилке по отмеченным участкам. Подходит для первых часов на сервере." },
        { id: 4, sk: 4, lvl: 1, name: "Водитель автобуса", lic: [2], veh: "Городской автобус · номер …BUS", at: [435.24, -653.01], place: "Автобусный парк", desc: "Проезд маршрута по остановкам на городском автобусе. Оплата за пройденные остановки." },
        { id: 2, sk: 2, lvl: 2, name: "Почтальон", lic: [1], veh: "Служебный фургон · номер …PST", at: [132.97, 95.95], place: "Почта GoPostal", desc: "Развоз писем и посылок по адресам на служебном фургоне." },
        { id: 3, sk: 3, lvl: 2, name: "Таксист", lic: [1], veh: "Такси в аренду · номер …TAX", at: [908.15, -174.37], place: "Таксопарк", desc: "Принимаете вызовы игроков и везёте по адресу. Стоимость поездки платит пассажир." },
        { id: 8, sk: 5, lvl: 2, name: "Автомеханик", lic: [1], veh: "Техпомощь в аренду · номер …MEC", at: [-229.61, -1378.21], place: "Автосервис", desc: "Ремонт и заправка машин игроков на месте. Цену назначаете вы, платит клиент." },
        { id: 7, sk: 7, lvl: 3, name: "Инкассатор", lic: [2], veh: "Броневик инкассации · номер …CLR", at: [-196.53, -830.68], place: "Депо инкассации", desc: "Сбор денег из банкоматов по маршруту на броневике." },
        { id: 6, sk: 6, lvl: 4, name: "Дальнобойщик", lic: [2], veh: "Тягач в аренду · номер …TRK", at: [1018.94, -2511.57], place: "Грузовой терминал", desc: "Доставка грузов на фуре между складами штата. Чем дальше маршрут, тем выше оплата." },
    ];
    const LIC_NAME = { 1: "Права категории B", 2: "Права категории C" };
    // Пороги уровней 1..5 по индексу навыка (Main.GetPlayerJobLevelBonus)
    const T = [[700, 2100, 4500, 7500, 15000], [2000, 6000, 12000, 20000, 40000], [200, 600, 1200, 2000, 4000], [25, 75, 200, 500, 1000],
        [3000, 10000, 20000, 35000, 70000], [10, 25, 50, 100, 250], [30, 90, 200, 350, 700], [150, 400, 900, 1500, 3000]];
    const BONUS = [0, 5, 10, 12, 15, 20];
    const NO_BONUS = [3, 5, 6];

    $: myLvl = $profile.level;
    $: lic = $profile.licenses || [];
    $: work = Number($charWorkID) || Number(($charData || {}).WorkID) || 0;
    $: skills = ($charData && $charData.jobSkillsInfo) || [];

    const build = (j, myLvl, lic, skills, work) => {
        const exp = Number((skills[j.sk] || {}).current) || 0;
        const th = T[j.sk];
        let lv = 0; th.forEach((t, k) => { if (exp >= t) lv = k + 1; });
        const prev = lv ? th[lv - 1] : 0, next = th[lv];
        const req = [{ k: "Уровень персонажа", v: `с ${j.lvl} · у вас ${myLvl}`, ok: myLvl >= j.lvl }];
        if (!j.lic.length) req.push({ k: "Права и лицензии", v: "не нужны", ok: null });
        j.lic.forEach((x) => req.push({ k: LIC_NAME[x], v: lic[x] ? "есть" : "нет", ok: !!lic[x] }));
        const miss = req.filter((r) => r.ok === false).map((r) => r.k === "Уровень персонажа" ? `${j.lvl} уровень` : r.k.toLowerCase());
        return {
            exp, lv, req, miss, current: work === j.id,
            toNext: next == null ? "максимальный" : fmt(next - exp),
            pct: next == null ? 100 : Math.round((exp - prev) / (next - prev) * 100),
            bonus: NO_BONUS.includes(j.sk) ? "без бонуса" : `+${BONUS[lv]}%`,
        };
    };
    $: B = J.map((j) => build(j, myLvl, lic, skills, work));
    let sel = null;
    $: if (sel === null && work) sel = Math.max(0, J.findIndex((j) => j.id === work));
    $: si = sel === null ? 0 : sel;
    $: j = J[si];
    $: b = B[si];

    // Блипы «Гражданская шахта» и «Лесные ресурсы» на сервере (Jobs/Miner.cs, Jobs/Lumberjack.cs)
    const FREE = [
        { name: "Шахтёр", place: "Гражданская шахта", sub: "Нужна кирка · руду сдаёте скупщику", at: [124.83, -397.94] },
        { name: "Лесоруб", place: "Лесные ресурсы", sub: "Нужен топор · брёвна сдаёте скупщику", at: [-490.6, -1124.5] },
    ];

    let toasts = [];
    const toast = (t, text) => { const n = { id: Date.now() + Math.random(), t, text }; toasts = toasts.concat([n]).slice(-3); setTimeout(() => toasts = toasts.filter((x) => x.id !== n.id), 4000); };
    const mark = () => {
        if (b.current) { executeClient("client.mainmenu.waypoint", j.at[0], j.at[1]); toast("Метка поставлена", `${j.place} отмечен на карте`); return; }
        executeClient("client.mainmenu.waypoint", CENTER[0], CENTER[1]);
        if (b.miss.length) toast("Метка: центр занятости", `Чтобы устроиться, нужно: ${b.miss.join(", ")}`);
        else toast("Метка поставлена", work ? "Центр занятости — сначала уволитесь с текущей работы" : "Центр занятости — устроиться можно там");
    };
    let quitConfirm = false;
    $: if (si >= 0) quitConfirm = false;
    const quit = () => {
        if (!quitConfirm) { quitConfirm = true; return; }
        quitConfirm = false;
        executeClient("selectJob", -1);
        setTimeout(() => executeClient("client.mainmenu.stats"), 800);
    };
</script>

<div class="mm-scr mm-scr--CharJobs">
<div class="win-body">
    <aside style="width: calc(30 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.25 * var(--srv-rem)); overflow: auto; min-height: 0;">
        <div class="tile__k" style="padding: 0 calc(0.25 * var(--srv-rem)) calc(0.5 * var(--srv-rem));"><i class="ic ic-briefcase" aria-hidden="true"></i><span>Работы · ваш уровень {myLvl}</span></div>
        {#each J as x, i}
            <button class="li" class:is-selected={i === si} type="button" on:click={() => sel = i} style="opacity: {B[i].miss.length ? 0.55 : 1};">
                <span class="lvl-tag">ур. {Math.max(1, x.lvl)}</span>
                <span class="li__main"><span class="li__title" style="display: block;">{x.name}</span><span class="li__sub">{x.place}{B[i].exp ? ` · опыт ${fmt(B[i].exp)} · ${B[i].lv} ур.` : ""}</span></span>
                {#if B[i].current}<span class="ui-badge ui-badge--new">Ваша</span>{/if}
                {#if B[i].miss.length}<i class="ic ic-sm ic-lock" aria-hidden="true" style="color: var(--text-muted);"></i>{/if}
            </button>
        {/each}
        <!-- Свободный заработок: без устройства, уровней и навыков (Jobs/Miner.cs, Jobs/Lumberjack.cs) — только метка -->
        <div class="tile__k" style="padding: calc(0.75 * var(--srv-rem)) calc(0.25 * var(--srv-rem)) calc(0.5 * var(--srv-rem));"><i class="ic ic-map-pin" aria-hidden="true"></i><span>Свободный заработок · без устройства</span></div>
        {#each FREE as x}
            <button class="li" type="button" on:click={() => { executeClient("client.mainmenu.waypoint", x.at[0], x.at[1]); toast("Метка поставлена", `${x.place} отмечен на карте`); }}>
                <span class="lvl-tag">—</span>
                <span class="li__main"><span class="li__title" style="display: block;">{x.name}</span><span class="li__sub">{x.sub}</span></span>
                <i class="ic ic-sm ic-map-pin" aria-hidden="true" style="color: var(--text-muted);"></i>
            </button>
        {/each}
    </aside>

    <section class="win-col tile" style="padding: calc(2 * var(--srv-rem)); gap: calc(1.25 * var(--srv-rem));">
        <div style="display: flex; align-items: flex-start; justify-content: space-between; gap: calc(1 * var(--srv-rem));">
            <div>
                <div class="tile__k"><span>{j.lvl ? `С ${j.lvl} уровня` : "С первого уровня"}</span></div>
                <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); margin-top: calc(0.375 * var(--srv-rem));"><span style="font-family: var(--font-display); font-size: calc(2.5 * var(--srv-rem)); font-weight: 800;">{j.name}</span>{#if b.current}<span class="ui-badge ui-badge--new">Вы работаете здесь</span>{/if}</div>
            </div>
            <div style="text-align: right;"><div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Бонус к оплате за уровень</div><div class="big" style="color: var(--money); font-size: calc(1.75 * var(--srv-rem));">{b.bonus}</div></div>
        </div>
        <p class="t-secondary" style="margin: 0; font-size: calc(1 * var(--srv-rem)); max-width: calc(52 * var(--srv-rem));">{j.desc}</p>
        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: calc(1.5 * var(--srv-rem)); flex: 1; min-height: 0;">
            <div>
                <div class="tile__k" style="margin-bottom: calc(0.375 * var(--srv-rem));"><i class="ic ic-file-text" aria-hidden="true"></i>Требования</div>
                {#each b.req as r}<div class="kv"><span>{r.k}</span><span style="color: {r.ok === null ? 'var(--text-primary)' : r.ok ? 'var(--success)' : 'var(--danger)'};">{r.v}</span></div>{/each}
                <div class="kv"><span>Служебный транспорт</span>{#if j.veh}<span class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem)); font-weight: 500;">{j.veh}</span>{:else}<span class="t-muted" style="font-weight: 500;">не выдаётся</span>{/if}</div>
                <div class="kv"><span>Где работать</span><span>{j.place}</span></div>
            </div>
            <div>
                <div class="tile__k" style="margin-bottom: calc(0.375 * var(--srv-rem));"><i class="ic ic-trending-up" aria-hidden="true"></i>Опыт работы</div>
                <div class="kv"><span>Набрано опыта</span><span>{fmt(b.exp)}</span></div>
                <div class="kv"><span>Уровень работы</span><span>{b.lv} из 5</span></div>
                <div class="kv"><span>До следующего уровня</span><span>{b.toNext}</span></div>
                <div class="hbar" style="margin-top: calc(0.75 * var(--srv-rem));"><span style="width: {b.pct}%;"></span></div>
                <div class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem)); margin-top: calc(0.625 * var(--srv-rem));">{NO_BONUS.includes(j.sk) ? "Опыт копится за каждое задание; уровень показывает ваш стаж." : "С уровнем работы растёт оплата: до +20% на 5 уровне."}</div>
            </div>
        </div>
        <div style="display: flex; gap: calc(0.5 * var(--srv-rem));">
            <button class="ui-btn ui-btn--primary ui-btn--l" type="button" on:click={mark}><i class="ic ic-map-pin" aria-hidden="true"></i><span>{b.current ? "Метка на карте" : "Устроиться · метка на центр занятости"}</span></button>
            {#if b.current}<button class="ui-btn ui-btn--danger ui-btn--l" type="button" on:click={quit}>{quitConfirm ? "Точно уволиться?" : "Уволиться"}</button>{/if}
        </div>
    </section>
</div>

{#if toasts.length}
    <div class="atoasts" style="top: auto; bottom: calc(7.5 * var(--srv-rem)); right: calc(12.5 * var(--srv-rem));">
        {#each toasts as n (n.id)}
            <div class="ui-toast ui-toast--success" role="status"><div class="ui-toast__icon"><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i></div><div class="ui-toast__main"><div class="ui-toast__title">{n.t}</div><div class="ui-toast__text">{n.text}</div></div></div>
        {/each}
    </div>
{/if}
</div>
