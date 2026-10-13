// Числа по правилам дизайн-системы: разряды через узкий неразрывный пробел U+202F («1 250 000»).
// Intl.NumberFormat('ru-RU') в разных сборках Chromium ставит U+00A0 или U+202F — поэтому регулярка, как SRV.fmt.
export const fmt = (n) => {
    const v = Math.round(Number(n) || 0);
    return String(v).replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
};

// Проценты шанса: 0,5 / 12,34 (запятая, без лишних нулей)
export const pct = (n) => {
    const v = Number(n) || 0;
    const s = v >= 10 ? v.toFixed(1) : v >= 1 ? v.toFixed(2) : v.toFixed(2);
    return s.replace(/\.?0+$/, '').replace('.', ',') + '%';
};

// Склонение: plural(5, "кейс", "кейса", "кейсов")
export const plural = (k, one, few, many) => {
    const n = Math.abs(k) % 100, m = n % 10;
    if (m === 1 && n !== 11) return one;
    if (m >= 2 && m <= 4 && (n < 12 || n > 14)) return few;
    return many;
};

// Таймер «ч:мм» / «м:сс»: minutesToClock(102) → «1:42»
export const minutesToClock = (min) => {
    const m = Math.max(0, Math.round(Number(min) || 0));
    return Math.floor(m / 60) + ':' + String(m % 60).padStart(2, '0');
};
