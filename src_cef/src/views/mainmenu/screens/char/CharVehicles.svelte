<script>
    // Персонаж → Транспорт (макет CharVehicles.dc.html).
    // Данные: client.mainmenu.carsLoad → server.mainmenu.cars (Players/Phone/Cars/MenuCars.cs) → client.mainmenu.cars
    //   (+ название и ходовые модели из игры) → mm.cars(json {cars, house, slots, nearGarage, evac, impound[x,y]}).
    // Действия — те же, что в телефоне: client.vehicle.action(number, gps|evac|repair|sell); проверки и подтверждение
    // продажи (диалог CAR_SELL_TOGOV) — на сервере. Штраф оплачивается у NPC штрафстоянки — ставим туда метку.
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import Plate from '../../../plates/Plate.svelte';

    let data = null, sel = 0;
    addListernEvent("mm.cars", (j) => {
        try { data = JSON.parse(j); } catch (e) { data = { cars: [] }; }
        if (sel >= ((data && data.cars) || []).length) sel = 0;
    });
    const load = () => executeClient("client.mainmenu.carsLoad");
    load();
    let reloadTimer = null;
    const reloadSoon = () => { clearTimeout(reloadTimer); reloadTimer = setTimeout(load, 900); };
    onDestroy(() => clearTimeout(reloadTimer));

    const usd = (n) => fmt(Math.round(Number(n) || 0)) + " $";
    // Редкость по цене в салоне (4 цвета дизайн-системы)
    const RAR = [[250000, "r-legendary", "Красная"], [75000, "r-epic", "Розовая"], [25000, "r-rare", "Жёлтая"], [0, "r-common", "Синяя"]];
    const rarity = (c) => RAR.find((r) => (c.buy || 0) >= r[0]) || RAR[RAR.length - 1];
    const title = (c) => (c.info && c.info.name) || (c.m ? c.m.charAt(0).toUpperCase() + c.m.slice(1) : "Транспорт");
    const where = (c) => c.where === "impound" ? "на штрафстоянке"
        : c.where === "garage" ? "в гараже дома"
        : c.where === "street" ? (c.dist >= 0 ? (c.dist < 50 ? "рядом с вами" : `на улице · ${c.dist >= 1000 ? (c.dist / 1000).toFixed(1).replace(".", ",") + " км" : c.dist + " м"}`) : "на улице")
        : "на парковке";
    const lvl = (v) => v >= 0 ? `${v + 1} ур.` : "сток";
    // Картинки машин — те же, что у телефона (client_packages/interface/cloud/inventoryItems/vehicle); нет файла — значок
    const img = (c) => c && c.m ? `${document.cloud || ""}inventoryItems/vehicle/${String(c.m).toLowerCase()}.png` : "";
    let noImg = {};
    const imgFail = (m) => { noImg = { ...noImg, [m]: true }; };

    $: cars = (data && data.cars) || [];
    $: car = cars[sel] || null;
    $: slots = data ? (data.house ? Math.max(data.slots || 0, cars.length) : cars.length) : 0;
    $: free = data && data.house ? Array.from({ length: Math.max(0, slots - cars.length) }) : [];
    $: r = car ? rarity(car) : RAR[3];
    $: perf = car && car.info ? [
        ["Макс. скорость", `${car.info.speed} км/ч`, Math.min(100, car.info.speed / 3.2)],
        ["Разгон", `${Math.min(10, Math.round(car.info.accel * 25))} / 10`, Math.min(100, car.info.accel * 250)],
        ["Торможение", `${Math.min(10, Math.round(car.info.brake * 7))} / 10`, Math.min(100, car.info.brake * 70)],
        ["Управление", `${Math.min(10, Math.round(car.info.grip * 3.5))} / 10`, Math.min(100, car.info.grip * 35)],
    ] : [];
    $: mods = car ? [["Двигатель", lvl(car.eng)], ["Тормоза", lvl(car.brk)], ["Коробка", lvl(car.trn)], ["Подвеска", lvl(car.sus)], ["Турбо", car.trb >= 0 ? "есть" : "нет"]] : [];

    // Тосты
    let toasts = [];
    const toast = (icon, t, text) => { const n = { id: Date.now() + Math.random(), icon, t, text }; toasts = toasts.concat([n]).slice(-3); setTimeout(() => toasts = toasts.filter((x) => x.id !== n.id), 3500); };

    const act = (func) => { if (car) { executeClient("client.vehicle.action", car.n, func); reloadSoon(); } };
    const wp = (xy, text) => { executeClient("client.mainmenu.waypoint", xy[0], xy[1]); toast("map-pin", "Метка поставлена", text); };
    const markCar = () => {
        if (!car) return;
        if (car.where === "impound" && data.impound) wp(data.impound, "Штрафстоянка отмечена на карте");
        else if (car.where === "garage" && data.home) wp(data.home, "Гараж вашего дома отмечен на карте");
        else if (car.pos) wp(car.pos, "Машина отмечена на карте");
        else if (car.air) act("gps");
        else toast("info", "Машины нет на карте", "Сейчас машина не выставлена в мире");
    };
    let impOpen = false;
    const payAtImpound = () => { impOpen = false; executeClient("client.mainmenu.waypoint", data.impound[0], data.impound[1]); toast("map-pin", "Метка поставлена", "Штраф оплачивается у сотрудника штрафстоянки"); };
    // Продажа: сервер сам спрашивает подтверждение (диалог) — меню закрываем, как телефон
    const sell = () => { if (!car) return; const n = car.n; executeClient("client.mainmenu.close"); executeClient("client.vehicle.action", n, "sell"); };

    export const handleEsc = () => { if (impOpen) { impOpen = false; return true; } return false; };
</script>

<div class="mm-scr mm-scr--CharVehicles">
<div class="win-body">
    <aside style="width: calc(24 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(0.375 * var(--srv-rem)); min-height: 0; overflow: auto;">
        <div class="tile__k" style="padding: 0 calc(0.25 * var(--srv-rem)) calc(0.5 * var(--srv-rem));"><i class="ic ic-car" aria-hidden="true"></i><span>{data ? (data.house ? `Гараж · ${cars.length} из ${slots} мест` : `Личный транспорт · ${cars.length}`) : "Транспорт"}</span></div>
        {#if !data}
            {#each [1, 2, 3] as _}<div class="li" style="cursor: default;"><span class="skel" style="width: 100%; height: calc(2.5 * var(--srv-rem));"></span></div>{/each}
        {:else}
            {#each cars as c, i (c.n)}
                {@const rr = rarity(c)}
                <button class="li {rr[1]}" class:is-selected={i === sel} type="button" on:click={() => sel = i}>
                    <span class="li__icon" style="overflow: hidden;">{#if !noImg[c.m]}<img src={img(c)} alt="" on:error={() => imgFail(c.m)} style="width: 140%; height: 140%; object-fit: contain;">{:else}<i class="ic ic-{c.air ? 'plane' : 'car'}" aria-hidden="true"></i>{/if}</span>
                    <span class="li__main"><span class="li__title" style="display: block;">{title(c)}</span><span class="li__sub" style="display: flex; align-items: center; gap: calc(0.375 * var(--srv-rem)); margin-top: calc(0.1875 * var(--srv-rem)); color: {c.where === 'impound' ? 'var(--warning)' : 'var(--text-muted)'};"><Plate number={c.n} size="s" /><span>{c.own ? "" : "дома · "}{where(c)}</span></span></span>
                    <i class="ic ic-sm ic-chevron-right" aria-hidden="true" style="color: var(--text-muted);"></i>
                </button>
            {/each}
            {#each free as _}
                <div class="li" style="border: 1px dashed var(--border); cursor: default;"><span class="li__icon" style="background: transparent;"><i class="ic ic-circle-plus" aria-hidden="true"></i></span><span class="li__main"><span class="li__title" style="display: block; color: var(--text-muted);">Свободное место</span><span class="li__sub">Купите машину в автосалоне</span></span></div>
            {/each}
        {/if}
        <div class="li" style="margin-top: auto; padding: calc(0.625 * var(--srv-rem)) calc(0.875 * var(--srv-rem)); cursor: default;"><span class="li__icon" style="width: calc(2 * var(--srv-rem)); height: calc(2 * var(--srv-rem));"><i class="ic ic-sm ic-house" aria-hidden="true"></i></span><span class="li__main"><span class="li__title" style="display: block; font-size: calc(0.8125 * var(--srv-rem));">Больше мест — в гараже дома</span><span class="li__sub">Число мест зависит от гаража вашего дома</span></span></div>
    </aside>

    {#if data && !car}
        <section class="win-col" style="align-items: center; justify-content: center;">
            <div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-car" aria-hidden="true"></i></div><p class="ui-empty__title">Личного транспорта нет</p><p class="ui-empty__text">Купленные в автосалоне машины появятся здесь: где стоят, тюнинг и цена продажи.</p></div>
        </section>
    {:else if car}
        <section class="win-col {r[1]}" style="gap: calc(1 * var(--srv-rem));">
            <div style="position: relative; height: calc(22 * var(--srv-rem)); flex: none; border-radius: var(--radius-lg); overflow: hidden; background: var(--r-grad); box-shadow: inset 0 0 0 1px var(--r-c);">
                <div class="mm-shot" style="position: absolute; top: 0; left: 0; right: 0; bottom: 0; background: transparent;">{#if !noImg[car.m]}<img src={img(car)} alt="" on:error={() => imgFail(car.m)} style="position: absolute; right: 6%; top: 8%; width: 58%; height: 78%; object-fit: contain; filter: drop-shadow(0 calc(1.5 * var(--srv-rem)) calc(2 * var(--srv-rem)) rgba(0, 0, 0, 0.55));">{:else}<i class="ic ic-{car.air ? 'plane' : 'car'}" aria-hidden="true" style="color: var(--r); max-width: calc(11 * var(--srv-rem)); max-height: calc(11 * var(--srv-rem)); width: calc(11 * var(--srv-rem)); height: calc(11 * var(--srv-rem));"></i>{/if}</div>
                <div style="position: absolute; left: calc(1.75 * var(--srv-rem)); bottom: calc(1.5 * var(--srv-rem));">
                    <span class="ui-badge ui-badge--rarity">{r[2]}</span>
                    <div style="font-family: var(--font-display); font-size: calc(2.25 * var(--srv-rem)); font-weight: 800; margin-top: calc(0.5 * var(--srv-rem));">{title(car)}</div>
                    <div style="display: flex; align-items: center; gap: calc(0.75 * var(--srv-rem)); margin-top: calc(0.375 * var(--srv-rem));"><Plate number={car.n} size="m" /><span class="t-secondary">{where(car)}{car.own ? "" : " · машина домовладельца"}</span></div>
                </div>
                <div style="position: absolute; right: calc(1.5 * var(--srv-rem)); bottom: calc(1.5 * var(--srv-rem)); display: flex; gap: calc(0.5 * var(--srv-rem)); align-items: center;">
                    <button class="ui-btn ui-btn--primary" type="button" on:click={markCar}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Метка на карте</span></button>
                    {#if car.where === "impound"}
                        <button class="ui-btn ui-btn--secondary" type="button" on:click={() => impOpen = true}><i class="ic ic-sm ic-banknote" aria-hidden="true"></i><span>На штрафстоянке — забрать за {usd(car.fee)}</span></button>
                    {:else if car.hp <= 0 && data.nearGarage}
                        <button class="ui-btn ui-btn--secondary" type="button" on:click={() => act("repair")}><i class="ic ic-sm ic-wrench" aria-hidden="true"></i><span>Восстановить</span></button>
                    {/if}
                    {#if car.canEvac}
                        <button class="ui-btn ui-btn--secondary" type="button" disabled={!data.nearGarage} title={data.nearGarage ? "" : "Подойдите к гаражу своего дома"} on:click={() => act("evac")}><i class="ic ic-sm ic-house" aria-hidden="true"></i><span>{data.nearGarage ? `Эвакуировать в гараж · ${usd(data.evac)}` : "Эвакуация — у гаража дома"}</span></button>
                    {/if}
                </div>
            </div>
            <div style="flex: 1; min-height: 0; display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: calc(1 * var(--srv-rem));">
                <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.875 * var(--srv-rem));">
                    <div style="display: flex; align-items: center; justify-content: space-between;"><div class="tile__k"><i class="ic ic-gauge" aria-hidden="true"></i>Ходовые</div><span class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">по модели</span></div>
                    {#each perf as p}<div><div class="ui-progress-head" style="margin-bottom: calc(0.375 * var(--srv-rem));"><span class="t-secondary">{p[0]}</span><span class="t-num-small">{p[1]}</span></div><div class="hbar"><span style="width: {p[2]}%; background: var(--r);"></span></div></div>{/each}
                </div>
                <div class="tile" style="padding: calc(0.75 * var(--srv-rem)) calc(1.25 * var(--srv-rem));">
                    <div class="tile__k" style="margin: calc(0.375 * var(--srv-rem)) 0;"><i class="ic ic-zap" aria-hidden="true"></i>Тюнинг</div>
                    {#each mods as m}<div class="kv"><span>{m[0]}</span><span>{m[1]}</span></div>{/each}
                </div>
                <div class="tile" style="padding: calc(0.75 * var(--srv-rem)) calc(1.25 * var(--srv-rem)); display: flex; flex-direction: column;">
                    <div class="tile__k" style="margin: calc(0.375 * var(--srv-rem)) 0;"><i class="ic ic-landmark" aria-hidden="true"></i>Цена</div>
                    <div class="kv"><span>Цена в салоне</span><span>{car.buy ? usd(car.buy) : "—"}</span></div>
                    <div class="kv"><span>Продать государству</span><span style="color: var(--money);">{car.sell ? usd(car.sell) : "—"}</span></div>
                    <div class="kv"><span>Топливо</span><span>{car.fuel} л</span></div>
                    <div class="kv"><span>Состояние</span><span style="color: {car.hp <= 0 ? 'var(--danger)' : 'inherit'};">{car.hp <= 0 ? "разбита" : Math.round(car.hp / 10) + "%"}</span></div>
                    {#if car.own && car.sell && car.where !== "impound"}
                        <button class="ui-btn ui-btn--danger ui-btn--s" type="button" on:click={sell} style="margin-top: calc(0.75 * var(--srv-rem)); align-self: flex-start;">Продать за {usd(car.sell)}</button>
                    {/if}
                </div>
            </div>
        </section>
    {/if}
</div>

{#if impOpen && car}
    <div class="amodal-wrap" style="z-index: 1000;"><div class="ui-modal" role="dialog" style="width: calc(30 * var(--srv-rem));">
        <h2 class="ui-modal__title" style="font-size: calc(1.25 * var(--srv-rem));">Забрать со штрафстоянки</h2>
        <div class="ui-modal__body">
            <p class="t-secondary" style="margin: 0 0 calc(0.75 * var(--srv-rem));">{title(car)} ({car.n}) стоит на штрафстоянке. Штраф оплачивается у сотрудника штрафстоянки — после оплаты машина появится рядом с ней.</p>
            <div class="kv"><span>Штраф</span><span style="color: var(--money);">{usd(car.fee)}</span></div>
        </div>
        <div class="ui-modal__foot"><button class="ui-btn ui-btn--ghost" type="button" on:click={() => impOpen = false}>Отмена</button><button class="ui-btn ui-btn--primary" type="button" on:click={payAtImpound}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Метка на штрафстоянку</span></button></div>
    </div></div>
{/if}

{#if toasts.length}
    <div class="atoasts" style="top: auto; bottom: calc(7.5 * var(--srv-rem)); right: calc(12.5 * var(--srv-rem));">
        {#each toasts as n (n.id)}
            <div class="ui-toast ui-toast--success" role="status"><div class="ui-toast__icon"><i class="ic ic-sm ic-{n.icon}" aria-hidden="true"></i></div><div class="ui-toast__main"><div class="ui-toast__title">{n.t}</div><div class="ui-toast__text">{n.text}</div></div></div>
        {/each}
    </div>
{/if}
</div>
