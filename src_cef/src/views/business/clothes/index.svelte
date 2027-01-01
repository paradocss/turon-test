<script>
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/store-ds.scss';
    import './clothes-ds.scss';
    import './clothes-icons.css';
    import { charMoney } from 'store/chars';
    import { translateText } from 'lang'
    import { executeClient } from 'api/rage'
    import { serverDateTime } from 'store/server'
    import { TimeFormat } from 'api/moment'
    import { format } from 'api/formatter'
    import { charGender } from 'store/chars'
    import { menu, getClothesDictionary, getBarberDictionary, clothesEmpty, getTattooDictionary } from 'json/clothes.js'
    import { clothesName } from '@/views/player/menu/elements/inventory/functions.js';
    import InputBlock from './input_item.svelte';

    export let viewData;

    if (!viewData) {
        viewData = {
            type: 'clothes',
            menuList: '',
            priceType: 0,
            priceList: '{"Masks":[{"DrawableId":36,"Textures":[36]},{"DrawableId":46,"Textures":[46]},{"DrawableId":175,"Textures":[175]}],"Undershirts":[{"DrawableId":31,"Textures":[31]},{"DrawableId":32,"Textures":[32]},{"DrawableId":33,"Textures":[33,1]},{"DrawableId":34,"Textures":[34,1]},{"DrawableId":69,"Textures":[69,1]}],"Shoes":[{"DrawableId":1,"Textures":[1,1,2,13,14,15]},{"DrawableId":7,"Textures":[7,1,2]},{"DrawableId":9,"Textures":[9,1,2]},{"DrawableId":21,"Textures":[21,1,2,3,4,5,6,7,8,9,10,11]},{"DrawableId":24,"Textures":[24]},{"DrawableId":25,"Textures":[25]},{"DrawableId":36,"Textures":[36,1,2,3]},{"DrawableId":71,"Textures":[71,3,4]},{"DrawableId":73,"Textures":[73]}],"Legs":[{"DrawableId":10,"Textures":[10,1,2]},{"DrawableId":20,"Textures":[20]},{"DrawableId":24,"Textures":[24,1,5]},{"DrawableId":25,"Textures":[25,1,5]},{"DrawableId":28,"Textures":[28,1,3,6,8,10,14,15]},{"DrawableId":52,"Textures":[52]},{"DrawableId":129,"Textures":[129]}],"Accessories":[{"DrawableId":10,"Textures":[10,1,2]},{"DrawableId":11,"Textures":[11]},{"DrawableId":12,"Textures":[12,1,2]},{"DrawableId":36,"Textures":[36]},{"DrawableId":115,"Textures":[115,1]},{"DrawableId":127,"Textures":[127]},{"DrawableId":126,"Textures":[126]}],"Tops":[{"DrawableId":29,"Textures":[29,5,7]},{"DrawableId":31,"Textures":[31,5,7]},{"DrawableId":234,"Textures":[234]},{"DrawableId":337,"Textures":[337,5]},{"DrawableId":348,"Textures":[348,2,5,8,10,12]},{"DrawableId":349,"Textures":[349,2,5,8,10,12]}],"Decals":[{"DrawableId":57,"Textures":[57]},{"DrawableId":58,"Textures":[58,1]}],"Hat":[{"DrawableId":122,"Textures":[122,1]}],"Glasses":[{"DrawableId":18,"Textures":[18,2,3,5,6,7,9,10]},{"DrawableId":5,"Textures":[5,1,2,3,4,5,6,7,8,9,10]},{"DrawableId":25,"Textures":[25]},{"DrawableId":26,"Textures":[26]}]}',
            gender: false
        };
    }

    const gender = viewData.gender ? "Male" : "Female";
 
    let menuData = [];

    // Вкладки: в json/clothes.js названия в родительном падеже (для старого «Выбор …») — здесь именительный
    const CAT_NAME = {
        "аксессуара": "Аксессуары", "бороды": "Борода", "ботинок": "Обувь", "браслетов": "Браслеты", "бровей": "Брови",
        "бронежелет": "Бронежилеты", "верхней одежды": "Верх", "волос на груди": "Волосы на груди", "головного убора": "Головные уборы",
        "декали": "Декали", "линз": "Линзы", "маски": "Маски", "нижней одежды": "Под верх", "очков": "Очки", "перчаток": "Перчатки",
        "помады": "Помада", "прически": "Причёски", "румянца": "Румяна", "рюкзаков": "Рюкзаки", "серёжек": "Серьги",
        "тату на голове": "Голова", "тату на левой ноге": "Левая нога", "тату на левой руке": "Левая рука",
        "тату на правой ноге": "Правая нога", "тату на правой руке": "Правая рука", "тату на торсе": "Торс",
        "теней": "Тени", "часов": "Часы", "штанов": "Штаны",
    };
    const catName = (t) => CAT_NAME[t] || (t ? t.charAt(0).toUpperCase() + t.slice(1) : "");

    // Шапка окна по типу магазина (viewData.type)
    const SHOP_TITLE = { clothes: "Магазин одежды", barber: "Барбершоп", tattoo: "Тату-салон" };
    const SHOP_ICON = { clothes: "shirt", barber: "user", tattoo: "sparkles" };
    const SHOP_BG = { clothes: "linear-gradient(135deg, #0099b5, #1eb53a)", barber: "linear-gradient(135deg, #5a2c7a, #c43a7a)", tattoo: "linear-gradient(135deg, #3a1a5a, #8e2a3a)" };

    let selectMenu = {};

    let isFraction = viewData.priceType === 2;

    let isLoad = false;

    const onSelectMenu = data => {
        if (selectMenu == data)
            return;
        
        selectDictionary = false;
        isLoad = true;
        selectMenu = data;
        selectSort = 0;

        switch (viewData.type) {
            case "clothes":
                selectTexture = 0;
                executeClient ('client.clothes.getDictionary', getDictionary (selectMenu.dictionary, getClothesDictionary (gender, selectMenu.dictionary)));
                executeClient ('client.clothes.updateCameraToBone', selectMenu.camera);
                
                break;
            case "barber":
                selectColor = 0;
                selectColorHighlight = 0;
                selectOpacity = 100;
                executeClient ('client.clothes.getDictionary', getDictionary (selectMenu.dictionary, getBarberDictionary (gender, selectMenu.dictionary)));
                executeClient ('client.clothes.updateCameraToBone', selectMenu.camera);
                break;
            case "tattoo":
                executeClient ('client.clothes.getDictionary', getDictionary (selectMenu.dictionary, getTattooDictionary (selectMenu.dictionary)));
                executeClient ('client.clothes.updateCameraToBone', selectMenu.camera);
                break;
        }
    }

    const OnOpen = (type, menuList) => {
        if (menuList)
            menuList = JSON.parse (menuList);
        else
            menuList = false;

        let newMenu = [];
        menu.forEach(data => {
            if (data.type == type && (!menuList || menuList.includes (data.dictionary)) && (!data.gender || data.gender === gender)) {
                newMenu.push (data)
            }
        });

        menuData = newMenu;
        onSelectMenu (menuData [0]);
    }


    const getDictionary = (dictionary, clothesData) => {

        //

        clothesData = JSON.parse (clothesData);

        const priceList = JSON.parse (viewData.priceList);
        const priceType = viewData.priceType;


        let returnData = {};

        if (priceType === 2) {
            if (!["Tops", "Legs", "Shoes"].includes(dictionary))
                returnData [-1] = {"Id": -1, "Variation": 0, "Name": "Пусто", "Textures": [0]}

            if (dictionary === "Undershort")
                returnData [-1] = {"Id": -1, "Variation": 0, "Name": "Пусто", "Textures": [0]}

            if (dictionary === "Tops" && priceList && priceList && priceList ["Undershort"])
                returnData [-1] = {"Id": -1, "Variation": 0, "Name": "Пусто", "Textures": [0]}
        }

        if (priceList && clothesData && priceList [dictionary]) {
            priceList [dictionary].forEach((data) => {
                if (clothesData [data[0]]) {
                    returnData [data[0]] = clothesData [data[0]];

                    if (priceType === 0)
                        returnData [data[0]].Price = Number (data[1]);
                    else if (priceType === 1)
                        returnData [data[0]].Donate = Number (data[1]);
                    else if (priceType === 2)
                        returnData [data[0]].Textures = data[1].sort((a, b) => a - b);
                }
            })
        }

        return JSON.stringify (returnData);
    }

    import { onMount, onDestroy } from 'svelte'
    
    onDestroy(() => {
        window.events.removeEvent("cef.clothes.updateDictionary", UpdateDictionary);
        window.events.removeEvent("cef.clothes.setName", setName);
        window.events.removeEvent("cef.clothes.getTorso", GetTorso);
        window.events.removeEvent("cef.clothes.getColor", GetColor);
        window.events.removeEvent("cef.clothes.getTop", GetTop);
    });

    onMount(() => {
        OnOpen (viewData.type, viewData.menuList);
    });

    //

    let selectDictionary = false;
    let selectTexture = 0;
    let dictionaryData = [];  
    let textureSort = [];
    let selectSort = 0;
    
    let torso = clothesEmpty[gender][3];  
    let torsos = {};
    let torsosTexture = 0;

    const UpdateDictionary = (json) => {
        if (refCategory)
            refCategory.scrollTop = 0;
            
        dictionaryData = JSON.parse (json);
        OnSelectDictionary (dictionaryData[0]);
        OnSettingConditions ();

        window.loaderData.delay ("clothes.OnBuy", 1.5, false)
        isLoad = false;
        window.loaderData.delay ("clothes.OnBuy", 1.5, false)
    }

    window.events.addEvent("cef.clothes.updateDictionary", UpdateDictionary);

    const setName = (name) => {
        for(let i = 0; i < dictionaryData.length; i++) {
            if (dictionaryData [i] === selectDictionary) {
                dictionaryData [i].descName = name;
                break;
            }
        }
    }

    window.events.addEvent("cef.clothes.setName", setName);


    let refCategory;

    const OnSelectDictionary = data => {
        if (selectDictionary == data)
            return;

        selectDictionary = data;

        switch (viewData.type) {
            case "clothes":
                selectSort = 0;
                if (selectDictionary.Textures) {
                    
                    textureSort = selectDictionary.Textures.slice (0, length);
                    OnSelectClothes (selectDictionary.Textures [0]);
                }
                break;
            case "barber":
                selectSort = 1;
                if (selectMenu.dictionary == "Hair") {
                    OnSelectHair ();
                    OnSelectColor (selectColor);
                }
                else if (selectMenu.dictionary == "Eyes")
                    OnSelectEyes ();
                else {
                    OnSelectOverlay ();
                    OnSelectColor (selectColor);
                }
                break;
            case "tattoo":
                OnSetDecoration ();
                break;
        }        
    }

    const OnSelectClothes = (index) => {
        selectSort = 0;
        selectTexture = index;
        executeClient ('client.shop.getIndexToTextureName', selectDictionary.Name, selectDictionary.TName, selectTexture, selectDictionary.Id);

        const func = selectMenu.function;
        if (func && func[0] && func[0].event) {
            if (selectMenu.dictionary === "Torsos") {
                if (selectDictionary.Torsos [torso]) {
                    executeClient ('client.clothes.setComponentVariation', 
                                                    3, 
                                                    selectDictionary.Torsos [torso], 
                                                    selectTexture);
                }
            } else {
                let variation = selectDictionary.Variation;

                if (selectDictionary.Id == -1) {
                    if (func[0].event === "setComponentVariation") 
                        variation = clothesEmpty[gender][func[0].componentId];
                    else 
                        variation = -1;
                }

                executeClient ('client.clothes.' + func[0].event, 
                                                    func[0].componentId, 
                                                    variation, 
                                                    selectTexture);
            }
        }

        OnInitConditions ();
    }


    const OnSelectHair = () => {
        const func = selectMenu.function;
        if (func && func[0] && func[0].event)
            executeClient ('client.clothes.setComponentVariation', 
                                                func[0].componentId, 
                                                selectDictionary.Variation, 
                                                0);
        OnInitConditions ();
    }

    const OnSelectEyes = () => {

        const func = selectMenu.function;
        if (func && func[0] && func[0].event)
            executeClient ('client.clothes.setEyeColor', selectDictionary.Variation);

        OnInitConditions ();
    }

    const OnSelectOverlay = () => {
        const func = selectMenu.function;
        if (func && func[0] && func[0].event) 
            executeClient ('client.clothes.setHeadOverlay', 
                                                func[0].overlayID, 
                                                selectDictionary.Variation, 
                                                selectOpacity);

        OnInitConditions ();
    }


    const OnSetDecoration = () => {

        if (gender == "Male") 
            executeClient ('client.clothes.setDecoration', selectMenu.tattooId, JSON.stringify (selectDictionary.Slots), selectDictionary.Dictionary, selectDictionary.MaleHash);
        else 
            executeClient ('client.clothes.setDecoration', selectMenu.tattooId, JSON.stringify (selectDictionary.Slots), selectDictionary.Dictionary, selectDictionary.FemaleHash);

        OnInitConditions ();
    }

    let colorsData = [];
    let colorsDataSort = [];
    let selectColor = 0;
    let colorsHighlightData = [];
    let colorsHighlightDataSort = [];
    let selectColorHighlight = 0;  
    let selectOpacity = 100;  

    const OnSelectColor = (colorId) => {
        selectSort = 1;

        selectColor = colorId;
        const func = selectMenu.function;
        if (func && func[1] && func[1].event) {
            
            if (selectMenu.dictionary == "Hair")
                executeClient ('client.clothes.setHairColor', 
                                                    selectColor, 
                                                    selectColorHighlight);
            else if (func[1].overlayID)
                executeClient ('client.clothes.setHeadOverlayColor', 
                                                    func[1].overlayID, 
                                                    func[1].colorType,
                                                    selectColor);
        }
        OnInitConditions ();
    }

    const OnSelectColorHighlight = (colorId) => {
        
        selectSort = 2;
        selectColorHighlight = colorId;
        const func = selectMenu.function;
        if (func && func[1] && func[1].event) {
            
            if (selectMenu.dictionary == "Hair")
                executeClient ('client.clothes.setHairColor', 
                                                    selectColor, 
                                                    selectColorHighlight);
        }
        OnInitConditions ();
    }


    const OnSelectOpacity = (opacity) => {
        selectOpacity = opacity;  
        const func = selectMenu.function;
        if (func && func[0] && func[0].event) {
            executeClient ('client.clothes.setHeadOverlay', 
                                                func[0].overlayID, 
                                                selectDictionary.Variation, 
                                                selectOpacity);
                                            
            executeClient ('client.clothes.setHeadOverlayColor', 
                                                func[1].overlayID, 
                                                func[1].colorType,
                                                selectColor);
        }
        OnInitConditions ();
    }

    const getName = (name) => {
        if(typeof name == "number") 
        {
            if (clothesName [`${selectMenu.dictionary}_${name}_${gender}`]) name = clothesName [`${selectMenu.dictionary}_${name}_${gender}`];
            else if (clothesName [`${selectMenu.dictionary}_${name}`]) name = clothesName [`${selectMenu.dictionary}_${name}`];
            else name = `#${name}`;
        }
        return name;
    }

    const MouseUse = (toggled) => {
        executeClient ("client.camera.toggled", toggled);
    }

    //

    const OnSettingConditions = () => {
        if (["Body", "Torso", "LeftArm", "RightArm"].includes (selectMenu.dictionary) || (selectDictionary && selectDictionary.Torso != undefined)) {//Если передеваем верх            
            executeClient ('client.clothes.getTorso');
        }

        if (selectDictionary && selectDictionary.Torsos != undefined) {//Если передеваем верх            
            executeClient ('client.clothes.getTop');
        }
        
        if (selectMenu.color != undefined) {
            executeClient ('client.clothes.getColor', selectMenu.isHair);
        }        
    }

    const GetTorso = (drawable, texture) => {
        torsos = {};
        torsosTexture = texture;
        const defaultTorsos = [0, 1, 2, 4, 5, 6, 8, 11, 12, 14, 15, 112, 113, 114];
        if (!defaultTorsos.includes (drawable)) {//15 дефолтный пустой торс
            const torsosData = JSON.parse (getClothesDictionary (gender, "Torsos"));
            Object.values (torsosData).forEach((data) => {
                if (data && data.Torsos && Object.values (data.Torsos)) {
                    Object.values (data.Torsos).forEach((torso) => {
                        if (torso === drawable) {
                            torsos = data.Torsos;
                            //torsosTexture = texture;
                        }
                    })
                }
            })
        }
        OnInitConditions ();
    }

    window.events.addEvent("cef.clothes.getTorso", GetTorso);

    const GetTop = (drawable) => {
        torso = clothesEmpty[gender][3];
        if (torso != drawable) {
            let isSuccess = false;
            const topsData = JSON.parse (getClothesDictionary (gender, "Tops"));
            Object.values (topsData).forEach((data) => {
                if (data && data.Variation == drawable) {
                    torso = data.Torso;
                    isSuccess = true;
                }
            });
            //
            if (!isSuccess) {
                const undershortData = JSON.parse (getClothesDictionary (gender, "Undershort"));
                Object.values (undershortData).forEach((data) => {
                    if (data && data.Variation == drawable) {
                        torso = data.Torso;
                    }
                })
            }
        }
        

        OnInitConditions ();
    }

    window.events.addEvent("cef.clothes.getTop", GetTop);

    const OnInitConditions = () => {
        if (selectDictionary && selectDictionary.Torso != undefined) {//Если передеваем верх

            executeClient ('client.clothes.setComponentVariation', 8, clothesEmpty[gender][8], 0, false);
            
            if (torsos [selectDictionary.Torso])
                executeClient ('client.clothes.setComponentVariation', 3, torsos [selectDictionary.Torso], torsosTexture, false);
            else
                executeClient ('client.clothes.setComponentVariation', 3, selectDictionary.Torso, torsosTexture, false);
        }

        if (selectDictionary.IsHair != undefined) {
            executeClient ('client.clothes.setComponentVariation', 2, 0, 0, false);
        }

        if (selectDictionary.IsHat != undefined) {
            executeClient ('client.clothes.clearProp', 0);
        }

        if (selectDictionary.IsGlasses != undefined) {
            executeClient ('client.clothes.clearProp', 1);
            executeClient ('client.clothes.clearProp', 2);
        }
        
        if (["Masks"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.clearMask');
        }

        if (["Hat", "Glasses", "Ears"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.setComponentVariation', 1, clothesEmpty[gender][1], 0, false);
        }
        
        //Барбер
        if (["Hair", "Beard", "Eyebrows", "Eyes", "Lips", "Palette", "Makeup"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.setComponentVariation', 1, clothesEmpty[gender][1], 0, false);
            executeClient ('client.clothes.clearProp', 0);
        }
        
        if (["Eyebrows", "Eyes", "Makeup"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.clearProp', 1);
        }

        if (["Body"].includes (selectMenu.dictionary)) {            
            if (torsos [clothesEmpty[gender][3]])
                executeClient ('client.clothes.setComponentVariation', 3, torsos [clothesEmpty[gender][3]], torsosTexture, false);
            else
                executeClient ('client.clothes.setComponentVariation', 3, clothesEmpty[gender][3], torsosTexture, false);

            executeClient ('client.clothes.setComponentVariation', 8, clothesEmpty[gender][8], 0, false);
            executeClient ('client.clothes.setComponentVariation', 11, clothesEmpty[gender][11], 0, false);
        }
        //Тату
        if (["Head"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.setComponentVariation', 1, clothesEmpty[gender][1], 0, false);
            executeClient ('client.clothes.clearProp', 0);
        }

        if (["Torso", "LeftArm", "RightArm"].includes (selectMenu.dictionary)) {            
            if (torsos [clothesEmpty[gender][3]])
                executeClient ('client.clothes.setComponentVariation', 3, torsos [clothesEmpty[gender][3]], torsosTexture, false);
            else
                executeClient ('client.clothes.setComponentVariation', 3, clothesEmpty[gender][3], torsosTexture, false);

            executeClient ('client.clothes.setComponentVariation', 8, clothesEmpty[gender][8], 0, false);
            executeClient ('client.clothes.setComponentVariation', 11, clothesEmpty[gender][11], 0, false);
        }

        if (["LeftLeg", "RightLeg"].includes (selectMenu.dictionary)) {
            executeClient ('client.clothes.setComponentVariation', 4, clothesEmpty[gender][4], 0, false);
        }
    }

    const length = 8;

    //let returnSort = SplitColorsArray (selectTexture, selectDictionary.Textures, textureSort)
    const SplitColorsArray = (select, array,  sortArray) => {
        //.findIndex(a => a == anim);

        let index = array.findIndex(a => a == sortArray [0]);
        if (index != -1 && (index - 1) === select) {
            return array.slice ((index - 1), (index - 1) + length);
        } 
        
        index = array.findIndex(a => a == sortArray [length - 1]);
        if (index != -1 && (index + 1) === select) {
            index = array.findIndex(a => a == sortArray [0]);
            if (index != -1)
                return array.slice ((index + 1), (index + 1) + length);
        }
        return -1;
    }


    /*const SplitColorsArray = (select) => {
        //.findIndex(a => a == anim);

        let gtaid = colorsDataSort[0].gtaid - 1;
        if (gtaid === select) {
            colorsDataSort = colorsData.slice (gtaid, gtaid + length);
            return;
        } 
        
        gtaid = colorsDataSort[length - 1].gtaid + 1;
        if (gtaid === select) {
            gtaid = colorsDataSort[0].gtaid + 1;
            colorsDataSort = colorsData.slice (gtaid, gtaid + length);
        }
    }*/

    const GetColor = (json) => {
        colorsData = JSON.parse (json);

        colorsDataSort = colorsData.slice (0, length);

        if (selectMenu.colorHighlight) {
            colorsHighlightData = colorsData;
            colorsHighlightDataSort = colorsDataSort;
        }
    }

    window.events.addEvent("cef.clothes.getColor", GetColor);

    const handleKeyDown = (event) => {
        const { keyCode } = event;

        if (keyCode != 13) 
            window.loaderData.delay ("clothes.OnBuy", 1.5, false)

        switch (keyCode) {
            case 69: {
                if (!menuData)
                    return;

                let index = menuData.findIndex(a => a == selectMenu);
                if(menuData [index + 1] === undefined) 
                    return;
                
                index++;
                onSelectMenu (menuData [index])
                break;
            }
            case 81: {
                if (!menuData)
                    return;

                let index = menuData.findIndex(a => a == selectMenu);
                if(menuData [index - 1] === undefined) 
                    return;
                
                index--;
                onSelectMenu (menuData [index])
                break;
            }
            //
            case 38: {
                if (!dictionaryData)
                    return;

                let index = dictionaryData.findIndex(a => a == selectDictionary);
                if(dictionaryData [index - 1] === undefined) 
                    return;
                
                index--;
                OnSelectDictionary (dictionaryData [index]);

                const el = document.querySelector(`#menu_${index}`);
                const bounds = el.getBoundingClientRect();
                refCategory.scrollTop = (bounds.height * index) + ((bounds.height / 10) * index);
                break;
            }
            //
            case 40: {
                if (!dictionaryData)
                    return;

                let index = dictionaryData.findIndex(a => a == selectDictionary);
                if(dictionaryData [index + 1] === undefined) 
                    return;
                
                index++;
                OnSelectDictionary (dictionaryData [index]);

                const el = document.querySelector(`#menu_${index}`);
                const bounds = el.getBoundingClientRect();
                refCategory.scrollTop = (bounds.height * index) + ((bounds.height / 10) * index);
                break;
            }
            //
            case 37:
                switch (selectSort) {
                    case 0:
                        if (!selectDictionary.Textures)
                            return;

                        let index = selectDictionary.Textures.findIndex(a => a == selectTexture);
                        if(selectDictionary.Textures [index - 1] === undefined) 
                            return;
                        
                        OnSelectClothes (selectDictionary.Textures [index - 1]);

                        let returnSort = SplitColorsArray (selectTexture, selectDictionary.Textures, textureSort)

                        if (returnSort != -1)
                            textureSort = returnSort;
                        break;
                    case 1:
                        if(--selectColor < 0) 
                            selectColor = 0;
                        else {
                            OnSelectColor (selectColor);
                            let returnSort = SplitColorsArray (selectColor, colorsDataSort, colorsData);
                            if (returnSort != -1)
                                colorsDataSort = returnSort;
                        }
                        break;
                    case 2:
                        if(--selectColorHighlight < 0) 
                            selectColorHighlight = 0;
                        else {
                            OnSelectColorHighlight (selectColorHighlight);
                            let returnSort = SplitColorsArray (selectColorHighlight, colorsHighlightDataSort, colorsHighlightData);
                            if (returnSort != -1)
                                colorsHighlightDataSort = returnSort;
                        }
                        break;
                }
                break;
            case 39:
                switch (selectSort) {
                    case 0:
                        if (selectDictionary.Textures === undefined)
                            return;

                        let index = selectDictionary.Textures.findIndex(a => a == selectTexture);
                        if(selectDictionary.Textures [index + 1] === undefined) 
                            return;
                        
                        OnSelectClothes (selectDictionary.Textures [index + 1]);

                        let returnSort = SplitColorsArray (selectTexture, selectDictionary.Textures, textureSort)

                        if (returnSort != -1)
                            textureSort = returnSort;
                        break;
                    case 1:
                        if(++selectColor > colorsData.length - 1) 
                            selectColor = colorsData.length - 1;
                        else {
                            OnSelectColor (selectColor);
                            let returnSort = SplitColorsArray (selectColor, colorsDataSort, colorsData);
                            if (returnSort != -1)
                                colorsDataSort = returnSort;
                        }
                        break;
                    case 2:
                        if(++selectColorHighlight > colorsHighlightData.length - 1) 
                            selectColorHighlight = colorsHighlightData.length - 1;
                        else {
                            OnSelectColorHighlight (selectColorHighlight);
                            let returnSort = SplitColorsArray (selectColorHighlight, colorsHighlightDataSort, colorsHighlightData);
                            if (returnSort != -1)
                                colorsHighlightDataSort = returnSort;
                        }
                        break;
                }
                break;
            case 13:
                OnBuy ()
                break;

        }
    }

    const handleKeyUp = (event) => {
        const { keyCode } = event;
        switch (keyCode) {
            case 27:
                OnExit ()
                break;

        }
    }
    const OnExit = () => {
        executeClient ('client.shop.close');
    }

    const OnBuy = () => {
        if (!selectDictionary)
            return;

        if (isLoad)
            return;

        if (!window.loaderData.delay ("clothes.OnBuy", 1.5))
            return;

        switch (viewData.type) {
            case "clothes":
                if (!isFraction)
                    executeClient (`client.clothes.buy`, selectMenu.dictionary, selectDictionary.Id, selectTexture);
                else
                    executeClient (`client.table.editClothingSet`, selectMenu.dictionary, selectDictionary.Id, selectTexture);
                break;
            case "barber":
                executeClient (`client.barber.buy`, selectMenu.dictionary, selectDictionary.Id, selectColor, selectColorHighlight, selectOpacity);
                break;                
            case "tattoo":
                executeClient (`client.tattoo.buy`, selectMenu.dictionary, selectDictionary.Id);                
                break;
        }
    }
</script>

<svelte:window on:keyup={handleKeyUp} on:keydown={handleKeyDown} />

<!-- Одежда / барбершоп / тату по макету Store.dc.html (общая панель ui/ds/store-ds.scss + clothes-ds.scss).
     Логика выбора и примерки, клавиши (↑↓ позиция, ←→ вариация/цвет, Q/E категория, Enter купить, Esc выйти) — прежние. -->
<div class="srv-ui st-ds cl-ds">
    <div class="sp" role="dialog" aria-label={SHOP_TITLE[viewData.type] || 'Магазин'} on:mouseenter={() => MouseUse (false)} on:mouseleave={() => MouseUse (true)}>
        <div class="sp__h">
            <span class="sp__i" style="background: {SHOP_BG[viewData.type] || 'linear-gradient(135deg, #0099b5, #1eb53a)'};"><i class="ic ic-{SHOP_ICON[viewData.type] || 'shirt'}" aria-hidden="true"></i></span>
            <div class="sp__t"><b>{SHOP_TITLE[viewData.type] || 'Магазин'}</b><small>{isFraction ? 'Форма фракции' : 'Примерка бесплатна · оплата при покупке'}</small></div>
            <button class="spx" type="button" on:click={OnExit} aria-label="Закрыть (Esc)"><i class="ic ic-sm ic-x" aria-hidden="true"></i></button>
        </div>
        {#if !isFraction}
            <div class="sp__w"><i class="ic ic-sm ic-banknote" aria-hidden="true"></i><span>Наличные</span><span class="grow"></span><b>{format("money", $charMoney)} $</b></div>
        {/if}
        <div class="spc">
            {#each menuData as data}
                <button type="button" class:is-on={selectMenu == data} on:click={() => onSelectMenu (data)}>{catName (data.title)}</button>
            {/each}
        </div>
        <div class="sp__b" bind:this={refCategory}>
            <div class="spl"><span>{catName (selectMenu.title)}</span><span>{dictionaryData.length} шт.</span></div>
            {#each dictionaryData as data, index}
                <button class="spr" id="menu_{index}" class:is-on={data === selectDictionary} type="button" on:click={() => OnSelectDictionary (data)}>
                    <span class="spr__m"><b>{@html getName(data.descName)}</b>{#if data.Textures && data.Textures.length > 1}<small>{data.Textures.length} вариаций</small>{/if}</span>
                    {#if data.Donate > 0 && !isFraction}
                        <span class="spr__p cl-uzc">{format("money", data.Donate)} UZC</span>
                    {:else if data.Price > 0 && !isFraction}
                        <span class="spr__p">{format("money", data.Price)} $</span>
                    {/if}
                </button>
            {:else}
                <div class="sst"><span class="sst__i"><i class="ic ic-{SHOP_ICON[viewData.type] || 'shirt'}" aria-hidden="true"></i></span><b>{isLoad ? 'Загрузка…' : 'Пусто'}</b><span>{isLoad ? 'Подбираем ассортимент' : 'В этой категории пока ничего нет.'}</span></div>
            {/each}
        </div>

        <!-- Вариации и цвета выбранной позиции -->
        {#if (selectDictionary && selectDictionary.Textures && selectDictionary.Textures.length > 0) || (selectMenu.color && colorsData.length > 0) || (selectMenu.colorHighlight && colorsHighlightData.length > 0) || selectMenu.opacity}
            <div class="cl-opts">
                {#if selectDictionary && selectDictionary.Textures && selectDictionary.Textures.length > 0}
                    <div class="spl" class:is-dim={selectSort != 0}><span>Вариация · ← →</span><span>{selectDictionary.Textures.length} шт.</span></div>
                    <div class="cl-vars">
                        {#each textureSort as index}
                            <button class="vn" type="button" class:is-on={selectTexture === index} id="texture_{index}" on:click={() => OnSelectClothes (index)}>{index}</button>
                        {/each}
                    </div>
                {/if}
                {#if selectMenu.color && colorsData.length > 0}
                    <div class="spl" class:is-dim={selectSort != 1}><span>Цвет</span><span>{colorsData.length}</span></div>
                    <div class="cl-vars">
                        {#each colorsDataSort as data, index}
                            <button class="sw" type="button" style="--sw: rgba({data.r}, {data.g}, {data.b}, {data.a});" class:is-on={selectColor === data.gtaid} id="colors_{index}" on:click={() => OnSelectColor (data.gtaid)} aria-label="Цвет {data.gtaid}"></button>
                        {/each}
                    </div>
                {/if}
                {#if selectMenu.colorHighlight && colorsHighlightData.length > 0}
                    <div class="spl" class:is-dim={selectSort != 2}><span>Второй цвет</span><span>{colorsHighlightData.length}</span></div>
                    <div class="cl-vars">
                        {#each colorsHighlightDataSort as data, index}
                            <button class="sw" type="button" style="--sw: rgba({data.r}, {data.g}, {data.b}, {data.a});" class:is-on={selectColorHighlight === data.gtaid} id="colorsHighlight_{index}" on:click={() => OnSelectColorHighlight (data.gtaid)} aria-label="Цвет {data.gtaid}"></button>
                        {/each}
                    </div>
                {/if}
                {#if selectMenu.opacity}
                    <div class="spl"><span>Насыщенность</span></div>
                    <InputBlock id="selectOpacity" leftText="0" centerText="" rightText="100" step={0.1} min={0} max={1} value={selectOpacity} callback={newvalue => OnSelectOpacity (newvalue)} />
                {/if}
            </div>
        {/if}

        <div class="sp__f">
            <div class="sp__sum">
                <span>{@html selectDictionary ? getName(selectDictionary.descName) : 'Выберите позицию'}</span>
                {#if selectDictionary && !isFraction}
                    {#if selectDictionary.Donate > 0}<b class="cl-uzc">{format("money", selectDictionary.Donate)} UZC</b>
                    {:else if selectDictionary.Price > 0}<b class:bad={selectDictionary.Price > $charMoney}>{format("money", selectDictionary.Price)} $</b>{/if}
                {/if}
            </div>
            <div class="sp__btns">
                <button class="sbt" type="button" on:click={OnExit}>Выйти</button>
                <button class="sbt sbt--pri" type="button" disabled={!selectDictionary || (!isFraction && !(selectDictionary.Donate > 0) && selectDictionary.Price > $charMoney)} on:click={OnBuy}>
                    {!selectDictionary ? 'Выберите позицию' : isFraction ? 'Установить' : (!(selectDictionary.Donate > 0) && selectDictionary.Price > $charMoney) ? `Не хватает ${format("money", selectDictionary.Price - $charMoney)} $` : 'Купить'}
                </button>
            </div>
            <div class="sp__k"><span><kbd>↑↓</kbd>позиция</span><span><kbd>←→</kbd>вариация</span><span><kbd>Q</kbd><kbd>E</kbd>категория</span><span><kbd>Enter</kbd>купить</span></div>
        </div>
    </div>
</div>
