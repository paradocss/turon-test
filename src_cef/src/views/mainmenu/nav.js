// Вкладки и подразделы главного меню (как в макете MenuHeader.dc.html).
// dim — подраздел есть в шапке макета, но экрана для него в макете нет.
const c = (id, label, dim = false) => ({ id, label, dim });

export const TABS = [
    { id: "char", label: "Персонаж", chips: [c("main", "Основное"), c("stats", "Статистика"), c("veh", "Транспорт"), c("prop", "Имущество"), c("skills", "Навыки"), c("jobs", "Работы"), c("inv", "Инвентарь · I")] },
    { id: "faction", label: "Фракция", chips: [c("home", "Главная"), c("members", "Состав и ранги"), c("squads", "Отряды"), c("tasks", "Задания"), c("garage", "Гараж"), c("armory", "Склад"), c("complaints", "Жалобы", true), c("war", "Война за бизнесы", true), c("top", "Лучшие", true), c("form", "Анкета", true)] },
    { id: "shop", label: "Магазин", chips: [c("home", "Витрина"), c("packs", "Наборы"), c("premium", "VIP и подписка"), c("numbers", "Номера"), c("services", "Услуги"), c("currency", "Обмен валюты"), c("history", "История", true), c("topup", "Пополнить"), c("clothes", "Одежда", true), c("cars", "Транспорт", true)] },
    { id: "cases", label: "Кейсы", chips: [c("list", "Все кейсы"), c("mine", "Мои кейсы"), c("wins", "Мои выигрыши")] },
    { id: "rewards", label: "Награды", chips: [c("bp", "Battle Pass"), c("quests", "Задания"), c("daily", "Ежедневные"), c("ach", "Достижения"), c("donate", "Донат-награды"), c("events", "События и новости")] },
    { id: "anim", label: "Анимации", chips: [] },
    { id: "mini", label: "Мини-игры", chips: [] },
    { id: "support", label: "Поддержка", chips: [c("my", "Мои репорты"), c("new", "Создать репорт"), c("rules", "Правила", true)] },
    { id: "settings", label: "Настройки", chips: [c("ui", "Интерфейс"), c("sound", "Звук"), c("chat", "Чат"), c("keys", "Клавиши"), c("macros", "Макросы", true), c("aim", "Прицел", true), c("sec", "Безопасность", true)] },
];

export const firstSub = (tabId) => {
    const t = TABS.find(x => x.id === tabId);
    return t && t.chips.length ? t.chips[0].id : "";
};

// Готовые экраны; остальное — заглушка «Раздел в разработке»
export const READY = {
    "char/main": true, "char/stats": true, "char/veh": true, "char/prop": true, "char/skills": true, "char/jobs": true, "cases/list": true, "cases/mine": true, "cases/wins": true,
    "shop/home": true, "shop/packs": true, "shop/premium": true, "shop/numbers": true, "shop/services": true,
    "shop/currency": true, "shop/topup": true, "mini/": true,
    "rewards/bp": true, "rewards/daily": true, "rewards/donate": true,
    "support/my": true, "support/new": true,
    "settings/ui": true, "settings/sound": true, "settings/chat": true, "settings/keys": true,
    "faction/home": true, "faction/members": true, "faction/squads": true, "faction/tasks": true, "faction/garage": true, "faction/armory": true,
};

// Подраздел меню «Магазин» -> раздел донат-магазина (views/donate/main/sections)
export const SHOP_SECTION = { home: "home", packs: "packs", premium: "premium", numbers: "numbers", services: "services", currency: "exchange", topup: "topup" };
// Обратно: go(id) из экранов магазина -> [вкладка, подраздел]
export const DONATE_TO_MENU = {
    home: ["shop", "home"], packs: ["shop", "packs"], premium: ["shop", "premium"], numbers: ["shop", "numbers"],
    services: ["shop", "services"], exchange: ["shop", "currency"], topup: ["shop", "topup"], games: ["mini", ""], cases: ["cases", "list"], bp: ["rewards", "bp"],
};
