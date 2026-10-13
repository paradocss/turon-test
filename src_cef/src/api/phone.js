// Номера телефонов РУз: +998 КК ХХХ-ХХ-ХХ. В игре номер — число из 9 цифр (код оператора + 7 цифр), например 901234567.
// Служебные номера (112, 911, 101, 4386, 99999991..99999999) короче 9 цифр и показываются как есть.
// Сервер: dotnet/resources/NeptuneEvo/Players/Phone/Sim/Repository.cs — правила менять вместе.

export const SIM_OPERATORS = [
    { code: 90, name: "Beeline" },
    { code: 93, name: "Ucell" },
    { code: 95, name: "Uzmobile" },
    { code: 97, name: "Mobiuz" },
];
export const SIM_DONATE_CODES = [99, 88, 77, 66, 55];

const SUBSCRIBER = 10000000;

// "+998 90 123-45-67", "998901234567", "90 123 45 67" -> 901234567; короткие служебные -> как есть; мусор -> 0
export const parsePhone = (value) => {
    let digits = String(value === undefined || value === null ? "" : value).replace(/\D+/g, "");
    if (digits.length === 12 && digits.indexOf("998") === 0) digits = digits.slice(3);
    const n = Number(digits);
    return Number.isFinite(n) ? n : 0;
};

export const formatPhone = (value) => {
    const n = Number(value);
    if (!Number.isFinite(n) || n < 100000000 || n > 999999999) return String(value);
    const s = String(n);
    return `+998 ${s.slice(0, 2)} ${s.slice(2, 5)}-${s.slice(5, 7)}-${s.slice(7, 9)}`;
};

// Уровень «красоты» 7-значной абонентской части: 0 — самый дорогой (777-77-77), 8 — обычный.
// Совпадает с Sim.Repository.BeautyTier на сервере.
export const simBeautyTier = (number) => {
    const s = String(Math.abs(Number(number) || 0) % SUBSCRIBER).padStart(7, "0");
    let run = 1, maxRun = 1;
    for (let i = 1; i < s.length; i++) {
        run = s[i] === s[i - 1] ? run + 1 : 1;
        if (run > maxRun) maxRun = run;
    }
    const step = s.charCodeAt(1) - s.charCodeAt(0);
    let straight = step === 1 || step === -1;
    for (let i = 2; straight && i < s.length; i++)
        if (s.charCodeAt(i) - s.charCodeAt(i - 1) !== step) straight = false;
    const reversed = s.split("").reverse().join("");
    const distinct = Object.keys(s.split("").reduce((a, c) => (a[c] = 1, a), {})).length;
    const t = s.slice(3);

    if (maxRun === 7) return 0;
    if (maxRun === 6 || straight) return 1;
    if (maxRun === 5) return 2;
    if (s === reversed || distinct <= 2) return 3;
    if (maxRun === 4) return 4;
    if ((t[0] === t[1] && t[2] === t[3]) || (t[0] === t[2] && t[1] === t[3])) return 5;
    if (maxRun === 3) return 6;
    if (s[5] === s[6]) return 7;
    return 8;
};
