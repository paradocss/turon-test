<script>
    // Ячейка инвентаря по макету Inventory.dc.html (класс .cell, стили — inventory-ds.scss).
    // События mousedown/mouseup/mouseenter/mouseleave пробрасываются как раньше — логика в inventory.svelte.
    import { formatPlate } from '@/ui/ds/plate.js';
    import { ItemType, itemsInfo, ItemId } from 'json/itemsInfo.js'
    import { getPng } from './getPng.js'

    export let item;
    export let defaultIcon = undefined;   // иконка пустого слота (класс .ic-*), например у экипировки
    export let defaultName = undefined;   // подпись пустого слота («Шапка»)
    export let defaultStyle = "";         // "smoll" — быстрые слоты
    export let index = undefined;         // номер быстрого слота (1–5)
    export let ghost = false;             // призрак при перетаскивании

    let iconInfo = itemsInfo [item.ItemId];
    $: if (item) iconInfo = itemsInfo [item.ItemId] || { Name: "", functionType: 0 };

    const Bool = (text) => String(text).toLowerCase() === "true";
    const isCloth = (info, it) => info.functionType === ItemType.Clothes && it.ItemId != -5 && it.ItemId != -9 && it.ItemId != -1 && String(it.Data || "").split("_").length >= 2;

    let imgOk = true;
    let lastSrc = "";
    $: src = item && item.ItemId != 0 ? getPng(item, iconInfo) : "";
    $: if (src !== lastSrc) { lastSrc = src; imgOk = true; }

    // Подпись в углу: количество / пол одежды / номер SIM / патроны
    $: q = !item || item.ItemId == 0 ? "" :
        (item.ItemId === 19 && String(item.Data || "").split("_").length >= 1) ? String(item.Data).split("_")[0] :
        item.ItemId == -9 ? "x" + item.Data :
        isCloth(iconInfo, item) ? (Bool(String(item.Data).split("_")[2]) ? "М" : "Ж") :
        (item.Count > 1 && iconInfo.functionType !== ItemType.Clothes && iconInfo.functionType !== ItemType.Weapons) ? item.Count : "";
    $: cap = !item || item.ItemId == 0 ? (defaultName || "") :
        item.ItemId == ItemId.VehicleNumber ? formatPlate(item.Data) :
        item.ItemId == ItemId.SimCard ? String(item.Data || "") :
        (iconInfo.Name || "");
</script>
{#if item && item.ItemId != 0}
    <div class="cell has {defaultStyle}" class:is-sel={item.active || item.hover} class:is-ghost={ghost} class:is-off={!item.use} class:is-anim={item.anim}
        title={iconInfo.Name} on:mousedown on:mouseup on:mouseenter on:mouseleave>
        {#if index !== undefined}<span class="cell__k">{index}</span>{/if}
        {#if src && imgOk}<span class="cell__img" style="background-image: url({src})"></span><img class="cell__probe" {src} alt="" on:error={() => imgOk = false}>{:else}<i class="ic ic-package" aria-hidden="true"></i>{/if}
        {#if q !== ""}<span class="cell__q">{q}</span>{/if}
        {#if !item.use}<i class="ic ic-lock cell__lock" aria-hidden="true"></i>{/if}
        <span class="cell__l">{cap}</span>
    </div>
{:else}
    <div class="cell {defaultStyle}" class:eq-empty={defaultName !== undefined} class:is-hov={item && item.hover} class:is-off={item && !item.use}
        on:mousedown on:mouseup on:mouseenter on:mouseleave>
        {#if index !== undefined}<span class="cell__k">{index}</span>{/if}
        {#if defaultIcon}<i class="ic ic-{defaultIcon} cell__hi" aria-hidden="true"></i>{/if}
        {#if item && !item.use}<i class="ic ic-lock cell__lock" aria-hidden="true"></i>{/if}
        {#if defaultName !== undefined}<span class="cell__l">{defaultName}</span>{/if}
    </div>
{/if}
