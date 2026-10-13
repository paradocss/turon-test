<script>
    // Фракция · Гараж (макет FactionGarage.dc.html, урезан под сервер). Планшет (fapi.js): vehiclesLoad →
    // table.vehicles(isVehicleUpdateRank, [{model, number, rank, rankName, isEvacuation, isGps}]) — только доступный рангу.
    // evacuation(number) — 20 $, машина пустая; gps(number) — метка; updateVehicleRank(number, rank) — право SetVehicleRank.
    import { addListernEvent } from 'api/functions';
    import { api, parse } from './fapi.js';
    import Plate from '../../../plates/Plate.svelte';
    import '../../../plates/plates.scss';

    export let g;
    const A = api(g);

    let list = null, canRank = false, ranks = [];
    addListernEvent("table.vehicles", (can, j) => { canRank = !!can; list = parse(j) || []; });
    A.call("vehiclesLoad");
    A.rpc("getRanks").then((r) => ranks = r || []);

    let q = "";
    $: rows = (list || []).filter((v) => !q || (v.model + " " + v.number).toLowerCase().includes(q.toLowerCase()));
    let sel = null;
    $: d = rows.find((v) => v.number === sel) || null;
    const evac = (v) => { A.call("evacuation", v.number); setTimeout(() => A.call("vehiclesLoad"), 800); };
    const gps = (v) => A.call("gps", v.number);
    const setRank = (v, r) => { A.call("updateVehicleRank", v.number, Number(r)); setTimeout(() => A.call("vehiclesLoad"), 600); };
</script>

<div class="mm-scr mm-scr--FactionGarage">
<div class="win-body">
    <section class="win-col" style="gap: calc(0.75 * var(--srv-rem)); min-height: 0;">
        <div style="display: flex; align-items: center; gap: calc(0.625 * var(--srv-rem));">
            <div class="ui-input-wrap" style="width: calc(22 * var(--srv-rem));"><input class="ui-input" type="text" placeholder="Модель или номер" bind:value={q}></div>
            <span class="t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">{list ? `${list.length} в доступе вашего ранга` : ""}</span>
        </div>
        <div class="tile" style="padding: 0; flex: 1; min-height: 0; overflow: auto;">
            {#if !list}
                <div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)); text-align: center;">Загружаем гараж…</div>
            {:else if !list.length}
                <div class="ui-empty" style="margin: calc(5 * var(--srv-rem)) auto;"><div class="ui-empty__art"><i class="ic ic-xl ic-car" aria-hidden="true"></i></div><p class="ui-empty__title">В гараже нет транспорта</p><p class="ui-empty__text">Транспорта для вашего ранга пока нет.</p></div>
            {:else}
                <table class="mt"><thead><tr><th>Транспорт</th><th>Номер</th><th>Доступ</th><th style="text-align: right;">Действие</th></tr></thead>
                    <tbody>
                        {#each rows as v (v.number)}
                            <tr class:is-sel={sel === v.number} on:click={() => sel = v.number}>
                                <td><div class="vm"><span class="vm__ic"><i class="ic ic-sm ic-car" aria-hidden="true"></i></span><b>{v.model}</b></div></td>
                                <td><Plate number={v.number} size="s" /></td>
                                <td>с ранга «{v.rankName || v.rank}»</td>
                                <td style="text-align: right;"><span style="display: inline-flex; gap: calc(0.25 * var(--srv-rem));">
                                    {#if v.isGps}<button class="ui-btn ui-btn--ghost sm" type="button" on:click|stopPropagation={() => gps(v)}><i class="ic ic-sm ic-map-pin" aria-hidden="true"></i><span>Метка</span></button>{/if}
                                    {#if v.isEvacuation}<button class="ui-btn ui-btn--secondary sm" type="button" on:click|stopPropagation={() => evac(v)}>Эвакуировать · 20 $</button>{/if}
                                </span></td>
                            </tr>
                        {/each}
                    </tbody>
                </table>
                {#if !rows.length}<div class="t-muted" style="padding: calc(2.5 * var(--srv-rem)); text-align: center;">Ничего не найдено</div>{/if}
            {/if}
        </div>
        <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Эвакуация возвращает пустой транспорт на парковку фракции. Взять машину — на парковке фракции.</div>
    </section>

    <aside style="width: calc(25 * var(--srv-rem)); flex: none; display: flex; flex-direction: column; gap: calc(1 * var(--srv-rem)); min-height: 0;">
        {#if d}
            <div class="tile" style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
                <div class="vh"><span class="vh__ic"><i class="ic ic-lg ic-car" aria-hidden="true"></i></span><div style="flex: 1; min-width: 0;"><div class="mid">{d.model}</div><div style="margin-top: calc(0.375 * var(--srv-rem));"><Plate number={d.number} size="m" /></div></div></div>
                <div class="kv"><span>Доступ с ранга</span><span>{d.rankName || d.rank}</span></div>
                {#if canRank && ranks.length}
                    <div class="tile__k">Сменить доступ</div>
                    <div style="display: flex; flex-wrap: wrap; gap: calc(0.375 * var(--srv-rem));">
                        {#each ranks as r (r.id)}<button class="chip" class:is-selected={Number(r.id) === Number(d.rank)} type="button" on:click={() => setRank(d, r.id)}>{r.name}</button>{/each}
                    </div>
                {/if}
            </div>
        {:else}
            <div class="tile t-muted" style="font-size: calc(0.8125 * var(--srv-rem));">Выберите транспорт в списке, чтобы увидеть подробности.</div>
        {/if}
    </aside>
</div>
</div>
