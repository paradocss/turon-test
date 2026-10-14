<script>
    import { executeClient } from 'api/rage'
    import { translateText } from 'lang'
    import weaponsinfo from './assets/js/weaponsinfo'
    import { format } from 'api/formatter'
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/store-ds.scss';
    import './weapon-ds.scss';
    import './weapon-icons.css';
    import { charMoney } from 'store/chars';

    const wComponentsType = {
        1: "inv-item-Varmod",//-
        2: "inv-item-Clips",
        3: "inv-item-Suppressors", //Supp,
        4: "inv-item-Scopes", //Scope,
        5: "inv-item-Muzzle-Brakes", //Invalid,
        6: "inv-item-Barrels", //Clip2,
        7: "inv-item-Flashlights", //FlashLaser,
        8: "inv-item-Grips", //Scope2,
        9: "inv-item-Varmod", //Grip2,
    }

    let category = ['Пистолеты', 'Дробовики', 'Пистолеты-пулемёты', 'Винтовки'],
        sumAmmo = 0,
        activeWeaponId = 0,
        activeWeaponCategory = 0,
        cntAmmo = 0,
        weapons = [[{Name:"Pistol","Icon":"inv-item-Pistol","Mats":50},{Name:"SNS Pistol","Icon":"inv-item-SNS-Pistol","Mats":40}]],
        ammo = [],
        components = [],
        ctypes = [],
        activeComponentId = 0,
        activeComponentCategory = 0;

    let selectIWeapon = weapons[activeWeaponCategory][activeWeaponId];
    let activeWeaponInfo = weaponsinfo[selectIWeapon.Name];
    let activeComponentInfo = components[activeComponentId];
    
    // Названия типов модулей (ctypes с сервера, как wComponentsType) и строки характеристик
    const CTYPE_NAME = { 1: "Раскраска", 2: "Магазин", 3: "Глушитель", 4: "Прицел", 5: "Дульный тормоз", 6: "Ствол", 7: "Фонарик", 8: "Рукоятка", 9: "Раскраска" };
    const STATS = [["Урон", "damage"], ["Скорострельность", "ratefire"], ["Точность", "accuracy"], ["Дальность", "range"]];

    const maxAmmo = [
        100,
        50,
        300,
        250,
        48,
    ]

    const onHandleInput = (value) => {
        value = Math.round(value.replace(/\D+/g, ""));
        if (value < 1) value = 0;  
        const max = maxAmmo [activeWeaponCategory];
        if (value > max) {
            value = max
        }
        
        cntAmmo = value;
        sumAmmo = Math.round(value * ammo[activeWeaponCategory]);
    }

    window.weaponshop = (weaponJson, ammoJson) => {
        weapons = JSON.parse(weaponJson);
        ammo = JSON.parse(ammoJson);
    }
    
    window.weaponshopcomponents = (componentsJson, ctypesJson) => {
        components = JSON.parse(componentsJson);
        ctypes = JSON.parse(ctypesJson);
        onClickComponentCategory (ctypes[0])
    }

    const Specifications = (num) => {
        let step;
        let array = [];
            for (step = 0; step < 5; step++) {
                array += (`<li class=${step >= num ? '' : 'active'}></li>`)
            }
        return array
    }

    const onSelectComponent = () => {
        executeClient('client.weaponshop.components', selectIWeapon.Name.replace(/\s/g, ''));
    }

    const onClickWeaponCategory = (id) => {
        activeWeaponCategory = id;
        activeWeaponId = 0;
        cntAmmo = 0;
        sumAmmo = 0;
        selectIWeapon = weapons[activeWeaponCategory][activeWeaponId];
        activeWeaponInfo = weaponsinfo[selectIWeapon.Name];
    }

    const onClickWeapon = (id) => {
        activeWeaponId = id; 
        cntAmmo = 0;
        sumAmmo = 0;
        selectIWeapon = weapons[activeWeaponCategory][activeWeaponId];
        activeWeaponInfo = weaponsinfo[selectIWeapon.Name];
    }
    
    const onClickComponentCategory = (id) => {
        activeComponentCategory = id;
        let updateComponentId = false;
        components.forEach((item, index) => {
            if (item.type == id && !updateComponentId) {
                activeComponentId = index;
                updateComponentId = true;
            }
        });
        activeComponentInfo = components[activeComponentId];
    }

    const onClickComponent = (id) => {
        activeComponentId = id;
        activeComponentInfo = components[activeComponentId];
    }

    const onBuy = () => {
        executeClient('client.weaponshop.buy', activeWeaponCategory, activeWeaponId);
    }

    const onBuyAmmo = () => {
        executeClient('client.weaponshop.buyAmmo', activeWeaponCategory,cntAmmo);
    }

    const onBuyComponent = () => {
        executeClient('client.weaponshop.buyComponent', activeWeaponCategory, activeWeaponId, activeComponentInfo.hash);
    }

    const onExit = () => {
        executeClient('client.weaponshop.close');
    }

    const getLengthFix = (length) => {
        let rLength = 6;
        switch (length) {
            case 1:
            case 2:
            case 3:
                rLength = 3;
                break;
            case 4:
            case 5:
            case 6:
                rLength = 6;
                break;
            case 7:
            case 8:
            case 9:
                rLength = 9;
                break;
            case 10:
            case 11:
            case 12:
                rLength = 12;
                break;
            case 13:
            case 14:
            case 15:
                rLength = 15;
                break;
        }
        return rLength;
    }

    const getLengthFixToComponents = (type) => {
        let pushData = [];
        components.forEach((item, index) => {
            if (item.type == type) pushData.push({...item, index: index});
        });
        if (getLengthFix (pushData.length) != pushData.length) {
            for (let i = 0; i <= getLengthFix (pushData.length) - pushData.length; i++) {
                pushData.push(0);
            }
        }
        return pushData;
    }
    const onBack = () => {
        components = [];
        ctypes = [];
        activeComponentId = 0;
        activeComponentCategory = 0;
        activeComponentInfo = components[activeComponentId];
    }

    const HandleKeyDown = (event) => {
        const { keyCode } = event;
        if (keyCode !== 27) return;
        onExit()
    }
</script>
<svelte:window on:keyup={HandleKeyDown} />
<!-- Ammu-Nation по макету Store.dc.html (общая панель магазина + weapon-ds.scss). Логика и события клиента прежние:
     client.weaponshop.buy(кат., №), .buyAmmo(кат., кол-во), .components(имя) → weaponshopcomponents, .buyComponent, .close -->
<div class="srv-ui st-ds wp-ds">
    <div class="sp" role="dialog" aria-label="Ammu-Nation">
        <div class="sp__h">
            <span class="sp__i" style="background: linear-gradient(135deg, #8a2a1c, #d76a3a);"><i class="ic ic-crosshair" aria-hidden="true"></i></span>
            <div class="sp__t"><b>Ammu-Nation</b><small>{ctypes.length ? `Модули для ${selectIWeapon.Name}` : 'Нужна лицензия на оружие · оплата наличными'}</small></div>
            <button class="spx" type="button" on:click={ctypes.length ? onBack : onExit} aria-label={ctypes.length ? 'Назад' : 'Закрыть (Esc)'}><i class="ic ic-sm ic-x" aria-hidden="true"></i></button>
        </div>
        <div class="sp__w"><i class="ic ic-sm ic-banknote" aria-hidden="true"></i><span>Наличные</span><span class="grow"></span><b>{format("money", $charMoney)} $</b></div>
        <div class="spc">
            {#if ctypes.length}
                {#each ctypes as value}<button type="button" class:is-on={activeComponentCategory === value} on:click={() => onClickComponentCategory(value)}>{CTYPE_NAME[value] || 'Модуль'}</button>{/each}
            {:else}
                {#each category as value, index}<button type="button" class:is-on={activeWeaponCategory === index} on:click={() => onClickWeaponCategory(index)}>{value}</button>{/each}
            {/if}
        </div>
        <div class="sp__b">
            {#if ctypes.length}
                {#each components.map((c, i) => ({ c, i })).filter(x => x.c.type == activeComponentCategory) as x (x.i)}
                    <button class="spr" class:is-on={activeComponentId === x.i} type="button" on:click={() => onClickComponent(x.i)}>
                        <span class="spr__i"><span class="wp-ic {wComponentsType[activeComponentCategory]}"></span></span>
                        <span class="spr__m"><b>{@html x.c.Name}</b><small>{CTYPE_NAME[x.c.type] || 'Модуль'}</small></span>
                        <span class="spr__p">{format("money", x.c.Mats)} $</span>
                    </button>
                {:else}
                    <div class="sst"><span class="sst__i"><i class="ic ic-crosshair" aria-hidden="true"></i></span><b>Нет модулей</b><span>Для этого оружия модули не продаются.</span></div>
                {/each}
            {:else}
                {#each (weapons[activeWeaponCategory] || []) as w, index}
                    <button class="spr" class:is-on={activeWeaponId === index} type="button" on:click={() => onClickWeapon(index)}>
                        <span class="spr__i"><span class="wp-ic {w.Icon}"></span></span>
                        <span class="spr__m"><b>{@html w.Name}</b><small>{category[activeWeaponCategory]}</small></span>
                        <span class="spr__p">{format("money", w.Mats)} $</span>
                    </button>
                {/each}
            {/if}

            <!-- Карточка выбранного: характеристики и описание -->
            <div class="wp-card">
                <div class="wp-card__h"><b>{@html ctypes.length && activeComponentInfo ? activeComponentInfo.Name : selectIWeapon.Name}</b></div>
                <div class="wp-stats">
                    {#each STATS as st}
                        <div class="wp-stat"><span>{st[0]}</span><span class="wp-bar">{#each [0, 1, 2, 3, 4] as k}<i class:on={activeWeaponInfo && k < activeWeaponInfo[st[1]]}></i>{/each}</span></div>
                    {/each}
                </div>
                <p>{@html ctypes.length && activeComponentInfo ? activeComponentInfo.Desc : (activeWeaponInfo ? activeWeaponInfo.desc : '')}</p>
            </div>
            {#if !ctypes.length}
                <div class="spl"><span>Патроны</span><span>1 шт. = {ammo[activeWeaponCategory]} $</span></div>
                <div class="wp-ammo">
                    <input value={cntAmmo || ''} on:input={(event) => onHandleInput (event.target.value)} placeholder="Сколько патронов (до {maxAmmo[activeWeaponCategory]})" maxLength="6" aria-label="Количество патронов">
                    <button class="sbt" type="button" disabled={!cntAmmo} on:click={onBuyAmmo}>{sumAmmo > 0 ? `Купить · ${format("money", sumAmmo)} $` : 'Купить'}</button>
                </div>
            {/if}
            <div class="info2"><i class="ic ic-sm ic-info" aria-hidden="true"></i><span>Без лицензии на оружие покупка не пройдёт. Оружие и модули кладутся в инвентарь — нужен свободный слот.</span></div>
        </div>
        <div class="sp__f">
            {#if ctypes.length}
                <div class="sp__sum"><span>{@html activeComponentInfo ? activeComponentInfo.Name : 'Выберите модуль'}</span>{#if activeComponentInfo}<b class:bad={activeComponentInfo.Mats > $charMoney}>{format("money", activeComponentInfo.Mats)} $</b>{/if}</div>
                <div class="sp__btns">
                    <button class="sbt" type="button" on:click={onBack}>Назад</button>
                    <button class="sbt sbt--pri" type="button" disabled={!activeComponentInfo || activeComponentInfo.Mats > $charMoney} on:click={onBuyComponent}>{activeComponentInfo && activeComponentInfo.Mats > $charMoney ? `Не хватает ${format("money", activeComponentInfo.Mats - $charMoney)} $` : 'Купить модуль'}</button>
                </div>
            {:else}
                <div class="sp__sum"><span>{selectIWeapon.Name}</span><b class:bad={selectIWeapon.Mats > $charMoney}>{format("money", selectIWeapon.Mats)} $</b></div>
                <div class="sp__btns">
                    <button class="sbt" type="button" on:click={onSelectComponent}>Модули</button>
                    <button class="sbt sbt--pri" type="button" disabled={selectIWeapon.Mats > $charMoney} on:click={onBuy}>{selectIWeapon.Mats > $charMoney ? `Не хватает ${format("money", selectIWeapon.Mats - $charMoney)} $` : 'Купить оружие'}</button>
                </div>
            {/if}
            <div class="sp__k"><span><kbd>Esc</kbd>выйти</span></div>
        </div>
    </div>
</div>
