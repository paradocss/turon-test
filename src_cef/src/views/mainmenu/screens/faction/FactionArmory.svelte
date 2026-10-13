<script>
    // Фракция · Склад (макет FactionArmory.dc.html, урезан под сервер): списка оружия на сервере нет, есть
    // открыть/закрыть склад (updateGunStock — право OpenGunStock) и разрешить/запретить крафт (updateStock — OpenStock),
    // ресурсы — rpc getStats. Ответ — table.isStock → rpc getStock.
    import { addListernEvent } from 'api/functions';
    import { fmt } from '@/ui/ds/fmt.js';
    import { api } from './fapi.js';

    export let g;
    const A = api(g);

    let stock = null, stats = null;
    const refresh = async () => { stock = await A.rpc("getStock"); stats = await A.rpc("getStats"); };
    addListernEvent("table.mainInit", refresh);
    addListernEvent("table.isStock", async () => stock = await A.rpc("getStock"));
    A.call("mainLoad");
</script>

<div class="mm-scr mm-scr--FactionArmory">
<div class="win-body" style="flex-direction: column; gap: calc(1 * var(--srv-rem));">
    {#if !stock}
        <div class="t-muted">Загружаем склад…</div>
    {:else}
        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: calc(1 * var(--srv-rem));">
            <section class="tile" style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
                <div class="tile__k"><i class="ic ic-crosshair" aria-hidden="true"></i>Склад оружия</div>
                <div class="mid" style="color: var({stock.isGunStock ? '--success' : '--danger'});">{stock.isGunStock ? "Открыт" : "Закрыт"}</div>
                <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Пока склад закрыт, брать с него оружие и снаряжение нельзя никому.</div>
                {#if stock.isGunAccessStock}<button class="ui-btn ui-btn--{stock.isGunStock ? 'secondary' : 'primary'}" type="button" on:click={() => A.call("updateGunStock")}>{stock.isGunStock ? "Закрыть склад" : "Открыть склад"}</button>
                {:else}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Открывать и закрывать склад может руководство.</div>{/if}
            </section>
            <section class="tile" style="display: flex; flex-direction: column; gap: calc(0.75 * var(--srv-rem));">
                <div class="tile__k"><i class="ic ic-wrench" aria-hidden="true"></i>Крафт оружия</div>
                <div class="mid" style="color: var({stock.isStock ? '--success' : '--danger'});">{stock.isStock ? "Разрешён" : "Запрещён"}</div>
                <div class="t-secondary" style="font-size: calc(0.8125 * var(--srv-rem));">Изготовление оружия из материалов фракции.</div>
                {#if stock.isAccessStock}<button class="ui-btn ui-btn--{stock.isStock ? 'secondary' : 'primary'}" type="button" on:click={() => A.call("updateStock")}>{stock.isStock ? "Запретить крафт" : "Разрешить крафт"}</button>
                {:else}<div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Разрешать крафт может руководство.</div>{/if}
            </section>
        </div>
        {#if stats}
            <section class="tile" style="display: flex; flex-direction: column; gap: calc(0.25 * var(--srv-rem));">
                <div class="tile__k">Ресурсы фракции</div>
                {#if stats.mats >= 0}<div class="kv"><span>Материалы</span><span>{fmt(stats.mats)}{stats.maxMats ? ` / ${fmt(stats.maxMats)}` : ""}</span></div>{/if}
                {#if stats.medKits >= 0}<div class="kv"><span>Аптечки</span><span>{fmt(stats.medKits)}</span></div>{/if}
                {#if stats.drugs >= 0}<div class="kv"><span>Наркотики</span><span>{fmt(stats.drugs)}</span></div>{/if}
                {#if stats.money >= 0}<div class="kv"><span>{g === "frac" ? "Казна" : "Счёт"}</span><span style="color: var(--money);">{fmt(stats.money)} $</span></div>{/if}
            </section>
        {/if}
        <div class="t-muted" style="font-size: calc(0.75 * var(--srv-rem));">Список оружия на складе и выдача по рангам появятся, когда для них будет серверная часть.</div>
    {/if}
</div>
</div>
