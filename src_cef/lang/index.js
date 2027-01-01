// Тексты берутся только из локального ru.json (раньше был вариант загрузки с cloud.redage.net).

/*
import { writable } from "svelte/store";
export const langText = writable({});

const getData = async (lang) => {
    const response = await fetch(`${lang}.json`);
    const ajax = await response.json();
    langText.set(ajax);
}

export const currentLang = writable('ru');
currentLang.subscribe(value => {
    getData (value);
});


export const translateText = (_langText, key) => {
    if (_langText && _langText[key])
        return _langText[key];

    return {};
}*/

//import { get, isString } from "lodash";
import { writable } from "svelte/store";

import test from './ru.json'

let lang = test;



export const currentLang = writable('ru');
currentLang.subscribe(value => {
    //getData (value);
});

const isString = (text) => typeof text === "string";

const get = (args) => {
    let formatArgs = false;
    let text = lang;
    for (let i = 0; i < args.length; i++) {
        text = text[args[i]];

        if (typeof text === "undefined") {
            text = false;
            break;
        }

        if (isString (text)) {
            formatArgs = args;
            formatArgs.splice(0, i + 1);
            break;
        }
    }

    if (formatArgs && typeof formatArgs[0] !== "undefined") {
        return {
            text: text,
            formatArgs: formatArgs
        }
    }

    return text;
}

const format = (text, ...args) => {
    return text.replace(/{(\d+)}/g, function (match, number) {
        return typeof args[number] !== "undefined" ? args[number] : match;
    });
};

export const translateText = (...keys) => {
    let result = get(keys);

    if (!isString(result) && result.formatArgs) {
        result = format(result.text, ...result.formatArgs);
    }

    // Нет в ru.json — ключ и есть русский текст (translateText('player1', 'Установить на машину')): показываем его,
    // а не «Неизвестный ключ player1.…». Подставляем {0}… из остальных аргументов, если они есть.
    if (isString(result)) return result;
    const last = keys.length > 1 ? keys[1] : keys[0];
    return isString(last) ? format(last, ...keys.slice(2)) : String(keys.join("."));
};