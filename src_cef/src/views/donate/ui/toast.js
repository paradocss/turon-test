import { writable } from 'svelte/store';

// Тосты донат-магазина (снизу по центру)
export const toasts = writable([]);
let seq = 0;

const push = (kind, text, ttl = 3200) => {
    const id = ++seq;
    toasts.update(list => [...list.slice(-3), { id, kind, text }]);
    setTimeout(() => toasts.update(list => list.filter(t => t.id !== id)), ttl);
};

export const toast = {
    success: (text, ttl) => push("success", text, ttl),
    error: (text, ttl) => push("error", text, ttl),
    info: (text, ttl) => push("info", text, ttl),
};

// Отслеживание покупки: если после отправки запроса баланс UZC уменьшился — показываем успех.
let pending = null;
export const trackPurchase = (title) => {
    pending = { title, until: Date.now() + 10000 };
};
export const onBalanceChange = (prev, next) => {
    if (!pending) return;
    if (Date.now() > pending.until) { pending = null; return; }
    if (typeof prev === "number" && typeof next === "number" && next < prev) {
        toast.success(`Покупка совершена: ${pending.title}`);
        pending = null;
    }
};
