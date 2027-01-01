<script>
    import { translateText } from 'lang'
    import { executeClient } from 'api/rage'
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/store-ds.scss';
    import './store-icons.css';
    import { charMoney } from 'store/chars';
    import { format } from 'api/formatter';
    //import './fonts/style.css'
    import { ItemType, itemsInfo, ItemId } from 'json/itemsInfo.js'
    import { getPng } from './getPng.js' 



    let
        title = '',
        titleIcon = '',
        btn = '',
        elements = [],
        type = 0;

    window.smOpen = (_title, _titleIcon, _btn, _json, _type = 0) => {
        title = _title;
        titleIcon = _titleIcon;
        btn = _btn;
        elements = JSON.parse (_json);
        type = _type;
    }

    const configImages = [
        { name: 'Сим-карта', url: 'inventoryItems/items/sm-icon-sim.png' },
        { name: 'Рабочий топор', url: 'inventoryItems/items/244.png' },
        { name: 'Обычная кирка', url: 'inventoryItems/items/234.png' },
        { name: 'Усиленная кирка', url: 'inventoryItems/items/235.png' },
        { name: 'Профессиональная кирка', url: 'inventoryItems/items/236.png' },
        { name: 'Сумка', url: 'inventoryItems/clothes/male/bags/40_0.png' },
        { name: 'Сумка с дрелью', url: 'inventoryItems/items/15.png' },
        { name: 'Стяжки', url: 'inventoryItems/items/18.png' },
        { name: 'Мешок', url: 'inventoryItems/items/17.png' },
        { name: 'Бронежилет', url: 'inventoryItems/items/-9.png' },
        { name: 'Отмычка для замков', url: 'inventoryItems/items/11.png' },
        { name: 'Военная отмычка', url: 'inventoryItems/items/16-war.png' },
        { name: 'Радиоперехватчик', url: 'inventoryItems/items/279.png' },
        { name: 'QR-код', url: 'inventoryItems/items/270.png' },
        { name: 'Услуга по отмыву денег', url: 'inventoryItems/items/otmyv.png' },
        { name: 'Понизить розыск', url: 'inventoryItems/items/rozysk.png' },
        { name: 'Взломать наручники', url: 'inventoryItems/items/naruchniki.png' },
        { name: 'Мед. карта', url: 'inventoryItems/items/med.png' },
        { name: 'Лотерейный билет', url: 'inventoryItems/items/lottery.png' },
        { name: 'Лицензия на оружие', url: 'inventoryItems/items/litsenzia.png' },
        { name: 'Угон автотранспорта', url: 'inventoryItems/items/ugon.png' },
        { name: 'Перевозка автотранспорта', url: 'inventoryItems/items/perevozkaa.png' },
        { name: 'Перевозка оружия', url: 'inventoryItems/items/perevozkaw.png' },
        { name: 'Перевозка денег', url: 'inventoryItems/items/perevozkam.png' },
        { name: 'Перевозка трупов', url: 'inventoryItems/items/perevozkat.png' },
        { name: 'Сдать бронежилет', url: 'inventoryItems/items/-9.png' },
        { name: 'Дубинка', url: 'inventoryItems/items/181.png' },
        { name: 'Stun Gun', url: 'inventoryItems/items/109.png' },
        { name: 'Combat Pistol', url: 'inventoryItems/items/101.png' },
        { name: 'Heavy Pistol', url: 'inventoryItems/items/104.png' },
        { name: 'Pistol Mk2', url: 'inventoryItems/items/112.png' },
        { name: 'Pistol 50', url: 'inventoryItems/items/102.png' },
        { name: 'Ceramic Pistol', url: 'inventoryItems/items/151.png' },
        { name: 'Pump Shotgun Mk2', url: 'inventoryItems/items/149.png' },
        { name: 'Carbine Rifle Mk2', url: 'inventoryItems/items/133.png' },
        { name: 'Special Carbine', url: 'inventoryItems/items/129.png' },
        { name: 'Special Carbine Mk2', url: 'inventoryItems/items/134.png' },
        { name: 'SMG', url: 'inventoryItems/items/117.png' },
        { name: 'Bullpup Shotgun', url: 'inventoryItems/items/143.png' },
        { name: 'SawnOff Shotgun', url: 'inventoryItems/items/142.png' },
        { name: 'Heavy Shotgun', url: 'inventoryItems/items/146.png' },
        { name: 'Carbine Rifle', url: 'inventoryItems/items/127.png' },
        { name: 'Sniper Rifle', url: 'inventoryItems/items/136.png' },
        { name: 'Combat PDW', url: 'inventoryItems/items/119.png' },
        { name: 'Combat MG', url: 'inventoryItems/items/121.png' },
        { name: 'Combat MG Mk2', url: 'inventoryItems/items/125.png' },
        { name: 'Bullpup Rifle', url: 'inventoryItems/items/130.png' },
        { name: 'Аптечка', url: 'inventoryItems/items/1.png' },
        { name: 'Дробь', url: 'inventoryItems/items/204.png' },
        { name: 'Малый калибр', url: 'inventoryItems/items/201.png' },
        { name: 'Автоматный калибр', url: 'inventoryItems/items/202.png' },
        { name: 'Снайперский калибр', url: 'inventoryItems/items/203.png' },
        { name: 'Пистолетный калибр', url: 'inventoryItems/items/200.png' },
        { name: 'AP Pistol', url: 'inventoryItems/items/108.png' },
        { name: 'Assault SMG', url: 'inventoryItems/items/118.png' },
        { name: 'Sweeper Shotgun', url: 'inventoryItems/items/148.png' },
        { name: 'Assault Shotgun', url: 'inventoryItems/items/144.png' },
        { name: 'Advanced Rifle', url: 'inventoryItems/items/128.png' },
        { name: 'Bullpup Rifle Mk2', url: 'inventoryItems/items/135.png' },
        { name: 'Heavy Sniper', url: 'inventoryItems/items/137.png' },
        { name: 'Marksman Rifle Mk2', url: 'inventoryItems/items/140.png' },
        { name: 'Бейдж', url: 'inventoryItems/items/-7.png' },
        { name: 'Фейерверк обычный', url: 'inventoryItems/items/216.png' },
        { name: 'Фейерверк звезда', url: 'inventoryItems/items/217.png' },
        { name: 'Фейерверк взрывной', url: 'inventoryItems/items/218.png' },
        { name: 'Фейерверк фонтан', url: 'inventoryItems/items/219.png' },
        { name: 'Материалы', url: 'inventoryItems/items/13.png' },
        { name: 'Наркотики', url: 'inventoryItems/items/14.png' },
        { name: 'Эксклюзивный кейс', url: 'inventoryItems/items/281.png' },
        { name: 'Стул', url: 'inventoryItems/items/313.png' },
        { name: 'Конус', url: 'inventoryItems/items/371.png' },
        { name: 'Светящийся конус', url: 'inventoryItems/items/372.png' },
        { name: 'Отбойник', url: 'inventoryItems/items/373.png' },
        { name: 'Отбойник', url: 'inventoryItems/items/374.png' },
        { name: 'Перекрытие', url: 'inventoryItems/items/375.png' },
        { name: 'Знак STOP', url: 'inventoryItems/items/376.png' },
        { name: 'Знак НЕТ ПРОЕЗДА', url: 'inventoryItems/items/377.png' },
        { name: 'КПП', url: 'inventoryItems/items/378.png' },
        { name: 'Большой забор', url: 'inventoryItems/items/379.png' },
        { name: 'Маленький забор', url: 'inventoryItems/items/380.png' },
        { name: 'Ночной свет', url: 'inventoryItems/items/381.png' },
        { name: 'Камера видеонаблюдения', url: 'inventoryItems/items/382.png' },
        { name: 'Камера видеонаблюдения', url: 'inventoryItems/items/383.png' },


    ];

    // Картинка товара: предмет — по itemId (getPng), услуга (ItemId 0) — по имени из configImages
    const getOtherImageUrl = (name) => {
        const ind = configImages.findIndex(x => x.name === name);
        return ind === -1 ? "" : document.cloud + configImages[ind].url;
    }
    const imgOf = (v) => { try { return v.ItemId == 0 ? getOtherImageUrl(v.Name) : getPng(v, itemsInfo[v.ItemId]); } catch (e) { return ""; } }
    const strip = (t) => String(t || "").replace(/<[^>]*>/g, "");
    const priceNum = (v) => Number(String(v.Price || "").replace(/[^\d]+/g, "")) || 0;
    const priceCur = (v) => String(v.Price || "").replace(/[0-9\s.,]+/g, "").trim() || "$";

    const getTypeName = (v) => {
        if (strip(v.Name).match(/Сдать/)) return "Сдать";
        if (!type) return "Купить";
        else if (type == 1) return "Взять";
        return "Сдать";
    }

    // Окно по макету Store.dc.html: категории — по типу предмета (itemsInfo.Type), услуги — отдельной группой
    $: groupOf = (v) => v.ItemId == 0 ? "Услуги" : ((itemsInfo[v.ItemId] && itemsInfo[v.ItemId].Type) || "Разное");
    $: groups = [...new Set(elements.map(groupOf))];
    let group = "Все";
    let sel = -1;
    $: if (elements) { sel = -1; group = "Все"; }
    $: shown = elements.map((v, i) => ({ v, i })).filter(x => group === "Все" || groupOf(x.v) === group);
    $: cur = sel >= 0 ? elements[sel] : null;
    $: lack = cur && !type && priceCur(cur) === "$" && priceNum(cur) > ($charMoney || 0) ? priceNum(cur) - ($charMoney || 0) : 0;

    const buy = () => { if (cur) executeClient ('client.sm.click', cur.Id); };

    const HandleKeyDown = (event) => {
        const { keyCode } = event;
        if (keyCode === 13 && cur) buy();
        if (keyCode !== 27) return;
        ClickExit();
    }

    const ClickExit = () => {
        executeClient ('client.sm.exit');
    }
</script>
<svelte:window on:keyup={HandleKeyDown} />
<!-- 24/7, чёрный рынок, склады фракций: smOpen(title, icon, btn, json [{Id, Name, Price, ItemId, Data}], type 0 купить / 1 взять / 2 сдать).
     Клик по позиции — выбор, «Купить» — client.sm.click(Id) (как раньше клик по карточке), Esc — client.sm.exit. -->
<div class="srv-ui st-ds">
    <div class="sp" role="dialog" aria-label={strip(title)}>
        <div class="sp__h">
            <span class="sp__i"><i class="ic ic-shopping-bag" aria-hidden="true"></i></span>
            <div class="sp__t"><b>{@html title}</b><small>{type == 1 ? 'Выдача' : type == 2 ? 'Приём' : 'Оплата наличными'}</small></div>
            <button class="spx" type="button" on:click={ClickExit} aria-label="Закрыть (Esc)"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button>
        </div>
        <div class="sp__w"><i class="ic ic-sm ic-banknote" aria-hidden="true"></i><span>Наличные</span><span class="grow"></span><b>{format("money", $charMoney)} $</b></div>
        {#if groups.length > 1}
            <div class="spc">{#each ["Все", ...groups] as g}<button type="button" class:is-on={group === g} on:click={() => group = g}>{g}</button>{/each}</div>
        {/if}
        <div class="sp__b">
            {#each shown as x (x.i)}
                <button class="spr" class:is-on={sel === x.i} type="button" on:click={() => sel = x.i} on:dblclick={() => { sel = x.i; buy(); }}>
                    <span class="spr__i">{#if imgOf(x.v)}<img src={imgOf(x.v)} alt="" on:error={(e) => e.target.style.visibility = "hidden"}>{:else}<i class="ic ic-package" aria-hidden="true"></i>{/if}</span>
                    <span class="spr__m"><b>{strip(x.v.Name)}</b><small>{groupOf(x.v)}</small></span>
                    {#if x.v.Price}<span class="spr__p">{format("money", priceNum(x.v))} {priceCur(x.v)}</span>{/if}
                </button>
            {:else}
                <div class="sst"><span class="sst__i"><i class="ic ic-package" aria-hidden="true"></i></span><b>Пусто</b><span>Здесь пока нет товаров.</span></div>
            {/each}
        </div>
        <div class="sp__f">
            <div class="sp__sum"><span>{cur ? strip(cur.Name) : 'Выберите позицию'}</span>{#if cur && cur.Price}<b class:bad={lack > 0}>{format("money", priceNum(cur))} {priceCur(cur)}</b>{/if}</div>
            <div class="sp__btns">
                <button class="sbt" type="button" on:click={ClickExit}>Выйти</button>
                <button class="sbt sbt--pri" type="button" disabled={!cur || lack > 0} on:click={buy}>{lack > 0 ? `Не хватает ${format("money", lack)} $` : cur ? getTypeName(cur) : 'Выберите позицию'}</button>
            </div>
            <div class="sp__k"><span><kbd>Enter</kbd>{cur ? getTypeName(cur).toLowerCase() : 'выбор'}</span><span><kbd>Esc</kbd>выйти</span><span>двойной клик — сразу</span></div>
        </div>
    </div>
</div>
