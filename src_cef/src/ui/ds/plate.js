// Автономера РУз — общий форматтер для всех экранов (инвентарь, админка, окно номеров).
// Хранение без пробелов (8 символов): физлицо RRLDDDLL → «01 D 899 RB», юрлицо RRDDDLLL → «01 899 UZB».
// Служебные / старые номера не по формату возвращаются как есть.
const PRIVATE_RX = /^(\d{2})([A-Z])(\d{3})([A-Z]{2})$/;
const LEGAL_RX = /^(\d{2})(\d{3})([A-Z0-9]{3})$/;

export const REGIONS = [
    { code: "01", name: "Ташкент" }, { code: "10", name: "Ташкентская область" }, { code: "20", name: "Сырдарьинская область" },
    { code: "25", name: "Джизакская область" }, { code: "30", name: "Самаркандская область" }, { code: "40", name: "Ферганская область" },
    { code: "50", name: "Наманганская область" }, { code: "60", name: "Андижанская область" }, { code: "70", name: "Кашкадарьинская область" },
    { code: "75", name: "Сурхандарьинская область" }, { code: "80", name: "Бухарская область" }, { code: "85", name: "Навоийская область" },
    { code: "90", name: "Хорезмская область" }, { code: "95", name: "Каракалпакстан" },
];

export const normalizePlate = (text) => String(text == null ? "" : text).toUpperCase().replace(/\s+/g, "");

// → { kind: "private" | "legal", region, letters, digits, main } | null
export const parsePlate = (text) => {
    const t = normalizePlate(text);
    let m = t.match(PRIVATE_RX);
    if (m) return { kind: "private", region: m[1], letters: m[2] + m[4], digits: m[3], main: `${m[2]} ${m[3]} ${m[4]}` };
    m = t.match(LEGAL_RX);
    if (m) return { kind: "legal", region: m[1], letters: m[3], digits: m[2], main: `${m[2]} ${m[3]}` };
    return null;
};

// formatPlate("01D899RB") → "01 D 899 RB"; formatPlate("01899UZB") → "01 899 UZB"; не по формату — как есть
export const formatPlate = (text) => {
    const p = parsePlate(text);
    if (!p) return normalizePlate(text);
    return `${p.region} ${p.main}`;
};

export const regionName = (code, regions) => {
    const list = regions && regions.length ? regions : REGIONS;
    const r = list.find(x => x.code === code);
    return r ? r.name : code;
};
