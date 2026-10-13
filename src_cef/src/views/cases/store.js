// Кейсы: данные с сервера и действия игрока.
// Сервер → клиент (src_client/player/cases.js) → CEF: window.events.callEvent("cef.cases.<name>", ...)
// CEF → клиент → сервер: executeClient("client.cases.request.<state|items|wins|feed>" | "client.cases.<buy|open|take|sell>", ...)
//   → mp.events.callRemote("server.cases.<...>", ...)
import { writable, get } from 'svelte/store';
import 'api/events';
import { executeClient } from 'api/rage';

export const RARITY = [
    { cls: "r-blue", name: "Синяя", low: "синяя" },
    { cls: "r-yellow", name: "Жёлтая", low: "жёлтая" },
    { cls: "r-pink", name: "Розовая", low: "розовая" },
    { cls: "r-red", name: "Красная", low: "красная" },
];
export const rarity = (r) => RARITY[r] || RARITY[0];

export const img = (image) => image ? document.cloud + 'img/roulette/' + image + '.png' : "";

// ───────── Данные ─────────
export const state = writable(null);         // { balance, cases[], winsCount, playtime, playtimeEvery, playtimeCase, x10Discount }
export const items = writable({});          // caseId → [{ index, name, desc, image, rarity, chance, min, max, sell }]
export const wins = writable(null);         // [{ id, caseId, index, name, image, rarity, amount, sell, expensive }]
export const feed = writable(null);         // [{ player, case, item, image, rarity, amount, time }]
export const opening = writable(null);      // { caseId, count, phase: "wait" | "spin" | "result", wins[], fast, done{} }
export const busy = writable({});           // ключ действия → true, пока ждём ответ сервера
export const toasts = writable([]);         // локальные тосты экрана кейсов

const parse = (json) => {
    if (typeof json !== "string") return json;
    try { return JSON.parse(json); } catch (e) { return null; }
};

const normFeed = (e) => e && ({
    player: e.player != null ? e.player : e.Player,
    case: e.case != null ? e.case : e.Case,
    item: e.item != null ? e.item : e.Item,
    image: e.image != null ? e.image : e.Image,
    rarity: Number(e.rarity != null ? e.rarity : e.Rarity) || 0,
    amount: Number(e.amount != null ? e.amount : e.Amount) || 0,
    time: e.time != null ? e.time : e.Time,
});

let toastSeq = 0;
export const toast = (kind, title, text = "", ttl) => {
    const id = ++toastSeq;
    toasts.update(list => [{ id, kind, title, text }, ...list].slice(0, 3));
    setTimeout(() => toasts.update(list => list.filter(t => t.id !== id)), ttl || (kind === "error" ? 6000 : 4000));
};

const setBusy = (key, value) => busy.update(b => {
    const n = Object.assign({}, b);
    if (value) n[key] = true; else delete n[key];
    return n;
});

// ───────── Запросы ─────────
export const requestState = () => executeClient("client.cases.request.state");
export const requestWins = () => executeClient("client.cases.request.wins");
export const requestFeed = () => executeClient("client.cases.request.feed");

const itemsRequested = {};
export const requestItems = (caseId, force = false) => {
    if (!force && (get(items)[caseId] || itemsRequested[caseId])) return;
    itemsRequested[caseId] = Date.now();
    executeClient("client.cases.request.items", Number(caseId));
};

const getCase = (caseId) => {
    const s = get(state);
    return s && s.cases ? s.cases.find(c => c.id === caseId) : null;
};

// Покупка. then: "open" — открыть столько же сразу, как сервер подтвердит покупку новым состоянием.
let pendingBuy = null;
export const buy = (caseId, count, then = null, fast = false) => {
    const c = getCase(caseId);
    if (!c || get(busy).buy) return;
    pendingBuy = { caseId, count, then, fast, owned: c.owned || 0, until: Date.now() + 6000 };
    setBusy("buy", true);
    executeClient("client.cases.buy", Number(caseId), Number(count));
    setTimeout(() => {
        if (pendingBuy && Date.now() >= pendingBuy.until) {
            pendingBuy = null;
            setBusy("buy", false);
        }
    }, 6100);
};

let openTimer = null;
export const open = (caseId, count, fast = false) => {
    const o = get(opening);
    if (o && o.phase !== "result") return;
    opening.set({ caseId, count, phase: "wait", wins: [], fast, done: {} });
    executeClient("client.cases.open", Number(caseId), Number(count));
    clearTimeout(openTimer);
    openTimer = setTimeout(() => {
        const cur = get(opening);
        if (cur && cur.phase === "wait") {
            opening.set(null);
            toast("error", "Кейс не открылся", "Сервер не ответил. Попробуйте ещё раз.");
        }
    }, 8000);
};

// Какой кейс сейчас показан на странице с лентой — только там играем прокрутку
export const reelCase = writable(null);

export const finishSpin = () => opening.update(o => o && o.phase === "spin" ? Object.assign({}, o, { phase: "result" }) : o);
export const closeResult = () => opening.set(null);

const markDone = (ids, how) => opening.update(o => {
    if (!o) return o;
    const done = Object.assign({}, o.done);
    ids.forEach(id => { done[id] = how; });
    return Object.assign({}, o, { done });
});

export const take = (winId) => {
    executeClient("client.cases.take", String(winId));
    if (winId !== "all") markDone([winId], "take");
};

export const sell = (winId, confirmed = false) => {
    executeClient("client.cases.sell", String(winId), !!confirmed);
    if (winId !== "all") markDone([winId], "sell");
};

// ───────── События с сервера ─────────
const on = (name, fn) => window.events && window.events.addEvent("cef.cases." + name, fn);

on("state", (json) => {
    const s = parse(json);
    if (!s || !Array.isArray(s.cases)) return;
    state.set(s);
    if (pendingBuy) {
        const c = s.cases.find(x => x.id === pendingBuy.caseId);
        if (c && (c.owned || 0) >= pendingBuy.owned + pendingBuy.count) {
            const p = pendingBuy;
            pendingBuy = null;
            setBusy("buy", false);
            if (p.then === "open") open(p.caseId, p.count, p.fast);
        }
    }
});

on("items", (caseId, json) => {
    const list = parse(json);
    if (!Array.isArray(list)) return;
    items.update(m => Object.assign({}, m, { [Number(caseId)]: list }));
});

on("result", (caseId, json) => {
    const list = parse(json);
    if (!Array.isArray(list) || !list.length) return;
    clearTimeout(openTimer);
    const o = get(opening) || {};
    const id = Number(caseId);
    const spin = list.length === 1 && !o.fast && get(reelCase) === id;
    opening.set({ caseId: id, count: list.length, phase: spin ? "spin" : "result", wins: list, fast: !!o.fast, done: {} });
});

on("wins", (json) => {
    const list = parse(json);
    if (Array.isArray(list)) wins.set(list);
});

on("feed", (json) => {
    const list = parse(json);
    if (Array.isArray(list)) feed.set(list.map(normFeed).slice(0, 30));
});

on("feedPush", (json) => {
    const e = normFeed(parse(json));
    if (!e) return;
    feed.update(list => [e, ...(list || [])].slice(0, 30));
});
