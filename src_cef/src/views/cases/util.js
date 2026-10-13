// Мелкие расчёты экранов кейсов
import { RARITY } from './store.js';
import { fmt } from '@/ui/ds/fmt.js';

// Персональная скидка «Предложение дня» −30% — 1:1 с сервером (Donate.GetPrice) и views/donate/ui/pricing.js
export const hasUnique = (unique, caseId) => {
    if (!unique || typeof unique !== "string") return false;
    const d = unique.split("_");
    return d[0] === "cases" && Number(d[1]) === Number(caseId) && Number(d[2]) === 0;
};
export const finalPrice = (price, caseId, unique) => hasUnique(unique, caseId) ? Math.round(price * 0.7) : price;

// Редкость кейса = самая ценная редкость, которую он может дать. Пока предметы не пришли — редкость гаранта.
export const caseRarity = (c, list) => {
    if (list && list.length) return Math.min(RARITY.length - 1, Math.max.apply(null, list.map(i => Number(i.rarity) || 0)));
    return Math.min(RARITY.length - 1, Math.max(0, Number(c && c.pityRarity) || 0));
};

// Предметы: сначала редкие, внутри редкости — по убыванию шанса
export const sortItems = (list) => (list || []).slice().sort((a, b) => (b.rarity - a.rarity) || (a.chance - b.chance));

// Суммарный шанс по редкостям (для легенды «Красная 0,5%»)
export const chanceByRarity = (list) => {
    const sum = [0, 0, 0, 0];
    (list || []).forEach(i => { const r = Math.min(3, Math.max(0, Number(i.rarity) || 0)); sum[r] += Number(i.chance) || 0; });
    return sum;
};

export const itemTitle = (w) => {
    if (!(w.amount > 1) || /\d/.test(w.name)) return w.name;
    if (/^сим-карта/i.test(w.name)) return `${w.name} ${w.amount}`; // amount — сам номер
    return `${w.name} ×${fmt(w.amount)}`;
};
