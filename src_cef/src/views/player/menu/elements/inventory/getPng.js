
import { ItemType, ItemId } from 'json/itemsInfo.js'
import { parsePlate, normalizePlate } from '@/ui/ds/plate.js'

// Предмет «Номер на автомобиль» (Data = номер): рисуем табличку РУз (регион | номер | флаг UZ) SVG-картинкой,
// вместо старой items/272.png RedAge. Шрифт — Tektur из ДС (подключён в интерфейсе), запасной — Arial Narrow.
export const plateSvgUrl = (number) => {
    const p = parsePlate(number);
    const esc = (t) => String(t).replace(/[<>&"]/g, "");
    const region = p ? p.region : "";
    const main = esc(p ? p.main : normalizePlate(number) || "UZ");
    const x0 = region ? 84 : 12, mainW = 412 - x0;
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 520 112">`
        + `<rect x="3" y="3" width="514" height="106" rx="12" fill="#fff" stroke="#111" stroke-width="6"/>`
        + (region ? `<text x="44" y="78" text-anchor="middle" font-family="Tektur, Arial Narrow, sans-serif" font-weight="700" font-size="62" fill="#111">${esc(region)}</text><rect x="82" y="10" width="5" height="92" fill="#111"/>` : "")
        + `<text x="${x0 + mainW / 2}" y="80" text-anchor="middle" font-family="Tektur, Arial Narrow, sans-serif" font-weight="700" font-size="68" fill="#111" textLength="${Math.min(mainW - 16, main.length * 40)}" lengthAdjust="spacingAndGlyphs">${main}</text>`
        + `<rect x="430" y="22" width="68" height="40" fill="#0099b5"/><rect x="430" y="42" width="68" height="20" fill="#fff"/><rect x="430" y="49" width="68" height="13" fill="#1eb53a"/>`
        + `<rect x="430" y="40" width="68" height="2" fill="#ce1126"/><rect x="430" y="48" width="68" height="2" fill="#ce1126"/><rect x="430" y="22" width="68" height="40" fill="none" stroke="#111" stroke-width="2"/>`
        + `<text x="464" y="94" text-anchor="middle" font-family="Tektur, Arial, sans-serif" font-weight="800" font-size="28" fill="#111">UZ</text>`
        + `</svg>`;
    return "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
}

const Bool = (text) => {
    return String(text).toLowerCase() === "true";
}

export const getPngToItemId = (data) => {
    let title = data.Name;
    let png = data.Png;

    switch (data.Type)
    {
        case 0:
            const itemInfo = window.getItem (data.ItemId)
            png = getPng (data, itemInfo);

            if (title.length < 1) {
                if (data.ItemId === ItemId.CarCoupon) {
                    title = data.Data.toLowerCase();
                } else {
                    title = itemInfo.Name;
                }
            }
            break;
        case 1:
            switch (data.ItemId)
            {
                case 1:
                    png = document.cloud + "img/roulette/items_13.png";
                    if (title.length < 1)
                        title = "VIP Silver";
                    break;
                case 2:
                    png = document.cloud + "img/roulette/items_14.png";
                    if (title.length < 1)
                        title = "VIP Gold";
                    break;
                case 3:
                    png = document.cloud + "img/roulette/items_15.png";
                    if (title.length < 1)
                        title = "VIP Platinum";
                    break;
                case 4:
                    png = document.cloud + "img/roulette/items_16.png";
                    if (title.length < 1)
                        title = "VIP Diamond";
                    break;
            }
            break;
        case 2:
            png = document.cloud + "img/roulette/items_0.png";
            if (title.length < 1)
                title = "Игровая валюта";
            break;
        case 3:
            png = document.cloud + "img/roulette/items_5.png";
            if (title.length < 1)
                title = "RedBucks";
            break;
    }
    return {
        name: title,
        png: png
    }
}

export const isPng = (url) => {
    return /^((ftp|http|https):\/\/)?(www\.)?([A-Za-zА-Яа-я0-9]{1}[A-Za-zА-Яа-я0-9\-]*\.?)*\.{1}[A-Za-zА-Яа-я0-9-]{2,8}(\/([\w#!:.?+=&%@!\-\/])*)?/.test(url);
}

export const getPng = (localItem, iconInfo) => {
    try {
        if (localItem.ItemId !== ItemId.BodyArmor && iconInfo.functionType === ItemType.Clothes) {
            let pngDirectory = "inventoryItems/clothes";
            
            let dataParse;
            if (localItem.Data.split("_").length) 
                dataParse = localItem.Data.split("_");
    
            
            let drawableId = 0;
            let textureId = 0;

            if (dataParse[0] != undefined)
                drawableId = Number (dataParse[0]);

            if (dataParse[1] != undefined)
                textureId = Number (dataParse[1]);

            if (Bool (dataParse[2])) 
                pngDirectory += "/male"
            else 
                pngDirectory += "/female"
            
            switch (localItem.ItemId) {
                case ItemId.Mask:
                    pngDirectory += "/masks"
                    break;
                case ItemId.Glasses:
                    pngDirectory += "/glasses"
                    break;                 
                case ItemId.Ears:
                    pngDirectory += "/ears"
                    break;
                case ItemId.Jewelry:
                    pngDirectory += "/accessories"
                    break;                   
                case ItemId.Bracelets:
                    pngDirectory += "/bracelets"
                    break;
                case ItemId.Hat:
                    pngDirectory += "/hats"
                    break;
                case ItemId.Leg:
                    pngDirectory += "/legs"
                    break;
                case ItemId.Feet:
                    pngDirectory += "/shoes"
                    break;  
                case ItemId.Top:
                    pngDirectory += "/tops"
                    break;
                case ItemId.Undershit:
                    pngDirectory += "/undershit"
                    break;
                case ItemId.Watches:
                    pngDirectory += "/watches"
                    break;                    
                case ItemId.Bag:
                    pngDirectory += "/bags"
                    break;
                case ItemId.Gloves:
                    pngDirectory += "/gloves"
                    break;
            }
            pngDirectory += `/${drawableId}_${textureId}`
            // Иконки одежды — WebP 160px в client_packages (cloud/inventoryItems/clothes, ~130 МБ); внешний сервер (ClothesCdnUrl) — PNG
            return document.cloudClothes ? document.cloudClothes + pngDirectory + '.png' : document.cloud + pngDirectory + '.webp';
        } else if (localItem.ItemId === ItemId.VehicleNumber) {
            return plateSvgUrl (localItem.Data);
        } else if (localItem.ItemId === ItemId.CarCoupon) {
            return document.cloud + "inventoryItems/vehicle" + `/${localItem.Data.toLowerCase()}.png`;
        }
        return document.cloud + "inventoryItems/items" + `/${localItem.ItemId}.png`;
    }
    catch (e) 
    {
        console.log("asdas - " + e.toString())
    }
}