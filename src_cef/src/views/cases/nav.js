// Навигация внутри экрана кейсов и верхний слой (модалки). Esc закрывает верхний слой: модалка → выигрыш → страница.
import { writable, get } from 'svelte/store';
import { opening, closeResult, finishSpin } from './store.js';

// name: "list" | "case" | "mine" | "wins"
export const view = writable({ name: "list", caseId: null, autoOpen: 0 });
export const go = (name, caseId = null, autoOpen = 0) => view.set({ name, caseId, autoOpen });

// Одна модалка за раз поверх экрана (и поверх окна выигрыша):
// { type: "odds", caseId } | { type: "sell", win, onDone } | { type: "sellAll", count, sum, skipped }
export const modal = writable(null);
export const closeModal = () => modal.set(null);

// true — Esc обработан здесь; false — пусть закрывает внешний экран (донат-магазин / меню)
export const handleEsc = () => {
    if (get(modal)) { modal.set(null); return true; }
    const o = get(opening);
    if (o) {
        if (o.phase === "spin") finishSpin();
        else if (o.phase === "result") closeResult();
        return true; // "wait" — ждём ответ сервера, Esc не уводит со страницы
    }
    const v = get(view);
    if (v.name !== "list") { go("list"); return true; }
    return false;
};
