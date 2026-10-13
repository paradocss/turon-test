<script>
    // HUD · спидометр (макет Hud.dc.html): дуга 270°, шкала — от максимальной скорости модели (vehicleState.maxSpeed,
    // округление вверх до 60 км/ч), топливо, предупреждения, индикаторы (только показ — курсора в HUD нет).
    // Данные — те же window.vehicleState.*, что у старого спидометра; info(name, plate) — шапка (src_client/player/hud.js).
    import { fly } from 'svelte/transition';
    import { inVehicle } from 'store/hud'
    import keys from 'store/keys'
    import { keyLabel } from '../keyLabel.js'
    import Plate from '../../../plates/Plate.svelte';

    let speed = 0;
    let maxSpeed = 200;
    let fuel = 0;
    let vClass = 0;
    let model = "", plate = "";

    window.vehicleState = {}
    window.vehicleState.speed = (value) => speed = Math.max(0, Math.round(Number(value) || 0));
    window.vehicleState.maxSpeed = (value) => maxSpeed = Math.max(60, Number(value) * 1.15 || 200);
    window.vehicleState.fuel = (value, cls) => { fuel = Math.max(0, Number(value) || 0); vClass = Number(cls) || 0; };
    window.vehicleState.info = (name, num) => { model = String(name || ""); plate = String(num || ""); };

    let autoPilot = false;
    window.vehicleState.autoPilot = (value) => autoPilot = value;
    let belt = false;
    window.vehicleState.belt = (value) => belt = value;
    let cruiseControl = false;
    window.vehicleState.cruiseControl = (value) => cruiseControl = value;
    let rightIL = false;
    window.vehicleState.rightIL = (value) => rightIL = value;
    let leftIL = false;
    window.vehicleState.leftIL = (value) => leftIL = value;
    let doors = false; // true — открыта (vehiclesync.js: vLock → doors(false))
    window.vehicleState.doors = (value) => doors = value;
    let engine = false;
    window.vehicleState.engine = (value) => engine = value;
    let isToggledVehicleHud = true;
    window.vehicleState.isToggledVehicleHud = (value) => isToggledVehicleHud = value;

    // Шкала: максимум модели вверх до 20, метки через 1/6
    $: scaleMax = Math.ceil(maxSpeed / 60) * 60; // кратно 60 — 7 ровных меток через scaleMax/6
    $: labels = Array.from({ length: 7 }, (_, i) => {
        const v = scaleMax / 6 * i;
        const a = (135 + 270 * i / 6) * Math.PI / 180;
        return { v, x: 95 + 62 * Math.cos(a) * 190 / 220, y: 95 + 62 * Math.sin(a) * 190 / 220 };
    });
    $: shown = engine ? speed : 0;
    $: arc = Math.min(100, shown / scaleMax * 100);
    $: fast = shown > scaleMax * 0.8;
    // Бак: топливо приходит в литрах; 100 — полный бак у большинства машин RedAge
    $: fuelPct = Math.min(100, fuel);
    $: fuelColor = fuelPct < 15 ? "var(--danger)" : fuelPct < 30 ? "var(--warning)" : "var(--accent)";
    $: warns = [
        ...(fuel <= 0 ? [{ cls: "", icon: "triangle-alert", t: "Нет топлива — заправьтесь на АЗС" }] : fuelPct < 15 ? [{ cls: "is-amber", icon: "fuel", t: "Мало топлива" }] : []),
        ...(!belt && engine && speed > 5 ? [{ cls: "is-amber", icon: "shield-alert", t: "Пристегните ремень" }] : []),
    ];
    $: ind = [
        { icon: "shield-check", label: "Ремень", on: belt, warn: !belt, key: "" },
        { icon: "settings", label: "Мотор", on: engine, key: keyLabel($keys[38]) },
        { icon: "navigation", label: "Круиз", on: cruiseControl || autoPilot, key: keyLabel($keys[28]) },
        { icon: "lock", label: "Замки", on: !doors, key: keyLabel($keys[39]) },
    ];
</script>

{#if $inVehicle && isToggledVehicleHud}
    <div class="srv-ui hd hd-sp" in:fly={{ x: 50, duration: 500 }} out:fly={{ x: 50, duration: 250 }}>
        <div class="pl sp" aria-label="Спидометр">
            <div class="sp__h">
                <i class="ic ic-sm ic-car" aria-hidden="true" style="color: var(--accent);"></i>
                <span class="ell">{model || "Транспорт"}</span>
                <span class="sp__lr"><i class="arw" class:on={leftIL}>◀</i><i class="arw" class:on={rightIL}>▶</i></span>
                {#if plate}<Plate number={plate} size="s" />{/if}
            </div>
            <div class="gg">
                <svg viewBox="0 0 220 220" aria-hidden="true">
                    <path d="M44.95 175.05 A92 92 0 1 1 175.05 175.05" fill="none" stroke="rgba(255,255,255,0.12)" stroke-width="10" stroke-linecap="round"></path>
                    <path d="M44.95 175.05 A92 92 0 1 1 175.05 175.05" fill="none" stroke={fast ? "var(--danger)" : "var(--accent)"} stroke-width="10" stroke-linecap="round" pathLength="100" stroke-dasharray="{arc.toFixed(1)} 100"></path>
                    <path d="M54.85 165.15 A78 78 0 1 1 165.15 165.15" fill="none" stroke="rgba(255,255,255,0.35)" stroke-width="6" pathLength="240" stroke-dasharray="1 19"></path>
                </svg>
                {#each labels as t}<span class="gg__l" style="left: calc(var(--u) * {t.x.toFixed(1)}); top: calc(var(--u) * {t.y.toFixed(1)});">{t.v}</span>{/each}
                <div class="gg__c"><div class="gg__v num" class:is-off={!engine}>{shown}</div><div class="gg__u">КМ/Ч</div>{#if !engine}<div class="gg__w">Двигатель заглушён</div>{/if}</div>
            </div>
            <div class="fuel" title="Топливо"><i class="ic ic-sm ic-fuel" aria-hidden="true" style="color: {fuelColor};"></i><span class="fuel__t"><i style="width: {fuelPct}%; background: {fuelColor};"></i></span><span class="num" style="color: {fuelColor};">{Math.round(fuel)} л</span></div>
            {#each warns as x}<div class="warn {x.cls}"><i class="ic ic-sm ic-{x.icon}" aria-hidden="true"></i><span>{x.t}</span></div>{/each}
            <div class="ind">
                {#each ind as d}<span class="indb" class:is-on={d.on} class:is-warn={d.warn}><i class="ic ic-sm ic-{d.icon}" aria-hidden="true"></i><span>{d.label}</span>{#if d.key}<span class="k indb__k">{d.key}</span>{/if}</span>{/each}
            </div>
        </div>
    </div>
{/if}
