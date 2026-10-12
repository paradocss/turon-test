// Логика скидки «Предложение дня» (-30%) — 1:1 с прежними getPrice() и сервером (Donate.GetPrice)
export const hasUniqueDiscount = (unique, category, index) => {
    if (!unique || typeof unique !== "string") return false;
    const d = unique.split("_");
    return d[0] === category && Number(d[1]) === Number(index) && Number(d[2]) === 0;
};

export const uniquePrice = (price, category, index, unique) =>
    hasUniqueDiscount(unique, category, index) ? Math.round(price * 0.7) : price;

// Палитра свечения карточек (r, g, b)
export const TONES = [
    "255, 45, 85",
    "255, 149, 64",
    "64, 156, 255",
    "52, 199, 120",
    "175, 110, 255",
    "255, 196, 64",
    "0, 200, 210",
];
export const tone = (i) => TONES[Math.abs(i) % TONES.length];
