import moment from 'moment';
import { plural, fmt } from '@/ui/ds/fmt.js';

// Минуты онлайна → «2 ч 14 м» / «312 ч» (от 100 ч минуты не показываем)
export const fmtMinutes = (min) => {
    if (min === undefined || min === null || min === "") return "—";
    const m = Math.max(0, Math.round(Number(min) || 0));
    const h = Math.floor(m / 60);
    if (h >= 100) return fmt(h) + " ч";
    if (h > 0) return `${h} ч ${m % 60} м`;
    return `${m} м`;
};

// Только часы: «312 ч», «0 ч»
export const fmtHours = (min) => {
    if (min === undefined || min === null || min === "") return "—";
    return fmt(Math.floor(Math.max(0, Number(min) || 0) / 60)) + " ч";
};

const valid = (d) => d && moment(d).isValid() && moment(d).year() > 2000;

export const fmtDate = (d) => valid(d) ? moment(d).format("DD.MM.YYYY") : "—";

export const daysLeft = (d) => {
    if (!valid(d)) return 0;
    const ms = moment(d).diff(moment());
    return ms > 0 ? Math.ceil(ms / 86400000) : 0;
};

export const daysWord = (n) => `${n} ${plural(n, "день", "дня", "дней")}`;

// «сегодня» / «3 дня назад» / «2 месяца назад»
export const ago = (d) => {
    if (!valid(d)) return "";
    const days = Math.floor(moment().startOf("day").diff(moment(d).startOf("day"), "days", true));
    if (days <= 0) return "сегодня";
    if (days === 1) return "вчера";
    if (days < 31) return `${days} ${plural(days, "день", "дня", "дней")} назад`;
    const months = Math.floor(days / 30.44);
    if (months < 12) return `${months} ${plural(months, "месяц", "месяца", "месяцев")} назад`;
    const years = Math.floor(days / 365.25);
    return `${years} ${plural(years, "год", "года", "лет")} назад`;
};
