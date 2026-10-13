// Иллюстрации кейсов из макета Claude Design (CaseArt.dc.html): 9 тем, картинки — ui/ds/cases/<тема>.webp.
// Тема и редкость рамки по названию кейса — как в макете «Кейсы · Все кейсы» (ShopCases.dc.html).
import clothes from './cases/clothes.webp';
import crown from './cases/crown.webp';
import cars from './cases/cars.webp';
import tuning from './cases/tuning.webp';
import city from './cases/city.webp';
import anim from './cases/anim.webp';
import streetwear from './cases/streetwear.webp';
import daily from './cases/daily.webp';
import special from './cases/special.webp';

export const CASE_ART = { clothes, crown, cars, tuning, city, anim, streetwear, daily, special };

// название → [тема, редкость рамки common|rare|epic|legendary]
const BY_NAME = {
    "бесплатный ежедневный кейс": ["daily", "common"],
    "бесплатный кейс": ["daily", "common"],
    "оружейный кейс": ["city", "rare"],
    "автомобильный кейс": ["cars", "epic"],
    "стандартный кейс": ["special", "common"],
    "странный кейс": ["anim", "common"],
    "особенный кейс": ["special", "epic"],
    "редкий кейс": ["city", "rare"],
    "лютый кейс": ["streetwear", "epic"],
    "мужской кейс": ["clothes", "rare"],
    "женский кейс": ["streetwear", "rare"],
    "интересный кейс": ["anim", "epic"],
    "бронированный кейс": ["tuning", "legendary"],
    "легендарный кейс": ["crown", "legendary"],
    "экзотический кейс": ["tuning", "legendary"],
    "вертолётный кейс": ["cars", "legendary"],
    "вертолетный кейс": ["cars", "legendary"],
    "кейс с фейерверками": ["anim", "epic"],
    "бронзовый кейс [м]": ["clothes", "rare"],
    "бронзовый кейс [ж]": ["streetwear", "rare"],
    "хромированный кейс [м]": ["clothes", "epic"],
    "хромированный кейс [ж]": ["streetwear", "epic"],
    "золотой кейс [м]": ["crown", "legendary"],
    "золотой кейс [ж]": ["crown", "legendary"],
};

// Кейс, которого нет в макете (новый в casesConfig.json): тема по ключевым словам
const BY_WORD = [
    [/авто|машин|вертол|тачк/, "cars"], [/брон|тюнинг|экзот/, "tuning"], [/женск|\[ж\]/, "streetwear"],
    [/мужск|одежд|\[м\]/, "clothes"], [/легенд|золот|vip|вип/, "crown"], [/анимац|фейервер|эффект|странн|интерес/, "anim"],
    [/ежеднев|бесплат/, "daily"], [/оруж|редк|город/, "city"],
];

export const caseTheme = (name) => {
    const key = String(name || "").trim().toLowerCase();
    if (BY_NAME[key]) return BY_NAME[key];
    for (const [re, theme] of BY_WORD) if (re.test(key)) return [theme, "rare"];
    return ["special", "common"];
};

// Редкость макета → класс 4 игровых редкостей дизайн-системы (tokens.css: r-blue / r-yellow / r-pink / r-red)
export const RARITY_CLASS = { common: "r-blue", rare: "r-yellow", epic: "r-pink", legendary: "r-red" };
