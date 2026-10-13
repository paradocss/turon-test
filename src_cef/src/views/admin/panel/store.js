import { writable, get } from 'svelte/store';
import { executeClient } from 'api/rage';

export const init = writable(null);
export const players = writable([]);
export const card = writable(null);
export const state = writable({});
export const local = writable({ noclip: false, esp: 0 });
export const vehicles = writable(null);
export const curveh = writable(null); // текущий / ближайший транспорт: { number, formatted, model, holder, sqlId, access, inVehicle }
export const items = writable(null);
export const fractions = writable(null);
export const points = writable([]);
export const logs = writable(null);
export const mypos = writable(null);
export const selectedId = writable(-1);
export const prices = writable(null);
export const reportThread = writable(null); // { rid, author, msgs[{k 0 игрок / 1 админ / 2 система, a, t, at}] } — лента выбранного репорта

const parse = (json) => {
    try {
        return typeof json === 'string' ? JSON.parse(json) : json;
    } catch (e) {
        return null;
    }
};

window.events.addEvent('cef.adminpanel.data', (type, json) => {
    const data = parse(json);
    switch (type) {
        case 'init':
            if (!data) return;
            init.set(data);
            state.set(data.state || {});
            points.set(data.points || []);
            break;
        case 'players':
            players.set(Array.isArray(data) ? data : []);
            break;
        case 'player':
            card.set(data);
            break;
        case 'state':
            if (data) state.set(data);
            break;
        case 'local':
            if (data) local.update(l => ({ ...l, ...data }));
            break;
        case 'vehicles':
            vehicles.set(Array.isArray(data) ? data : []);
            break;
        case 'curveh':
            curveh.set(data || false);
            break;
        case 'items':
            items.set(data || { items: [], weapons: [] });
            break;
        case 'fractions':
            fractions.set(Array.isArray(data) ? data : []);
            break;
        case 'points':
            points.set(Array.isArray(data) ? data : []);
            break;
        case 'logs':
            logs.set(data || { panel: [], db: [] });
            break;
        case 'mypos':
            mypos.set(data);
            break;
        case 'prices':
            prices.set(data);
            break;
        case 'reportThread':
            reportThread.set(data);
            break;
        case 'reportMsg': // живое сообщение в диалоге репорта
            if (data) reportThread.update((t) => t && t.rid === data.rid ? { ...t, msgs: t.msgs.concat([data.msg]) } : t);
            break;
    }
});

export const request = (type, args = {}) => {
    executeClient('client.adminpanel.request', type, JSON.stringify(args));
};

export const action = (name, args = {}) => {
    executeClient('client.adminpanel.action', name, JSON.stringify(args));
};

export const localToggle = (name, value = 0) => {
    executeClient('client.adminpanel.local', name, value);
};

export const close = () => {
    executeClient('client.adminpanel.close');
};

// Доступ к команде: { ok, min }. min = -1 — только директор (по логину).
export const access = (cmd) => {
    const data = get(init);
    if (!data || !data.access || !data.access[cmd]) return { ok: false, min: 9 };
    return data.access[cmd];
};

export const accessHint = (cmd) => {
    const a = access(cmd);
    if (a.ok) return '';
    if (a.min < 0) return 'Только директор';
    return `Нужен ${a.min} ур.`;
};

export const resetAll = () => {
    init.set(null);
    card.set(null);
    selectedId.set(-1);
    vehicles.set(null);
    curveh.set(null);
    items.set(null);
    fractions.set(null);
    logs.set(null);
    mypos.set(null);
    prices.set(null);
};
