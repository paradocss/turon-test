import { isPng, getPng } from "@/views/player/menu/elements/inventory/getPng";

export const daysName = [
    "Понедельник",
    "Вторник",
    "Среда",
    "Четверг",
    "Пятница",
    "Суббота",
    "Воскресенье",
    "Еженедельная награда",
]

const getPngToItemId = (item) => {
    const itemData = {
        ItemId: item.itemId,
        Data: item.data,
    }
    return getPng (itemData, window.getItem (item.itemId))
}

// В БД наград (ra3_mainconfig.everydayaward.pngUrl) зашиты адреса облака RedAge, которого больше нет — те же файлы
// лежат у нас в client_packages/interface/cloud. Предметы строим по itemId (одежда — через свой сервер иконок).
const redageCloud = /^https?:\/\/cloud\.redage\.net\/cloud\//i;

export const getPngUrl = (item) => {
    if (typeof item.image === "string" && redageCloud.test(item.image))
        return item.type === 0 ? getPngToItemId (item) : item.image.replace(redageCloud, document.cloud);
    if (isPng(item.image))
        return item.image;
    else
        return getPngToItemId (item);
}

export const getTypeToTitle = (type, itemId) => {
    switch (type)
    {
        case 0:
            return window.getItem (itemId).Name;
        case 1:
            switch (itemId)
            {
                case 1:
                    return "VIP Silver";
                case 2:
                    return "VIP Gold";
                case 3:
                    return "VIP Platinum";
                case 4:
                    return "VIP Diamond";
            }
            break;
        case 2:
            return "Игровая валюта";
        case 3:
            return "UZC";
    }
    return "";
}

export const statusType = {
    none: 0,
    received: 1,
    receive: 2,
    skip: 3,
    time: 4,
}

const formatIntZero = (num, length) => {
    return ("0" + num).slice(0 - length);
}

export const getTimeFromMins = (mins, isNonSec = false) => {
    let hours = Math.trunc(mins / 60);
    let minutes = mins % 60;
    if (isNonSec)
        return formatIntZero(hours, 2) + ':' + formatIntZero(minutes, 2);
        
    return formatIntZero(hours, 2) + ':' + formatIntZero(minutes, 2) + ':00';
}

export const getTimeFromMinsText = (mins) => {
    let hours = Math.trunc(mins / 60);
    let minutes = mins % 60;

    let minutesText = "минут";

    switch(minutes) {
        case 1:
            minutesText = "минута";
            break;
        case 2:
        case 3:
        case 4:
            minutesText = "минуты";
            break;
    }

    if (hours > 0) {
        let hoursText = "часов";
        switch(hours) {
            case 1:
                hoursText = "час";
                break;
            case 2:
            case 3:
            case 4:
                hoursText = "часа";
                break;
        }

        return `${hours} ${hoursText} ${minutes} ${minutesText}`;
    }

    return `${minutes} ${minutesText}`;
}