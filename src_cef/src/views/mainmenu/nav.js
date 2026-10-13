// Вкладки и подразделы главного меню (как в макете MenuHeader.dc.html).
// dim — подраздел есть в шапке макета, но экрана для него в макете нет.
const c = (id, label, dim = false) => ({ id, label, dim });

export const TABS = [
    { id: "char", label: "Персонаж", chips: [c("main", "Основное"), c("stats", "Статистика"), c("veh", "Транспорт"), c("prop", "Имущество"), c("skills", "Навыки"), c("jobs", "Работы"), c("inv", "Инвентарь · I")] },
    { id: "faction", label: "Фракция", chips: [c("home", "Главная"), c("members", "Состав и ранги"), c("squads", "Отряды"), c("tasks", "Задания"), c("garage", "Гараж"), c("armory", "Склад оружия"), c("complaints", "Жалобы"), c("war", "Война за бизнесы", true), c("top", "Лучшие", true), c("form", "Анкета", true)] },
    { id: "shop", label: "Магазин", chips: [c("home", "Витрина"), c("premium", "VIP и подписка"), c("currency", "Игровая валюта"), c("services", "Услуги"), c("clothes", "Одежда"), c("cars", "Транспорт"), c("anims", "Анимации"), c("skins", "Скины"), c("inv", "Донат-инвентарь"), c("history", "История покупок"), c("topup", "Пополнить")] },
    { id: "cases", label: "Кейсы", chips: [c("list", "Все кейсы"), c("mine", "Мои кейсы"), c("wins", "Мои выигрыши")] },
    { id: "rewards", label: "Награды", chips: [c("bp", "Battle Pass", true), c("quests", "Задания"), c("daily", "Ежедневные"), c("ach", "Достижения"), c("donate", "Донат-награды"), c("events", "События и новости")] },
    { id: "anim", label: "Анимации", chips: [] },
    { id: "mini", label: "Мини-игры", chips: [] },
    { id: "support", label: "Поддержка", chips: [c("my", "Мои репорты"), c("new", "Создать репорт"), c("rules", "Правила")] },
    { id: "settings", label: "Настройки", chips: [c("ui", "Интерфейс"), c("sound", "Звук"), c("chat", "Чат"), c("keys", "Клавиши"), c("macros", "Макросы", true), c("aim", "Прицел", true), c("sec", "Безопасность", true)] },
];

export const firstSub = (tabId) => {
    const t = TABS.find(x => x.id === tabId);
    return t && t.chips.length ? t.chips[0].id : "";
};

// Готовые экраны фазы 1; остальное — заглушка «Раздел в разработке»
export const READY = { "char/main": true, "char/stats": true, "cases/list": true, "cases/mine": true, "cases/wins": true };
