// Новое главное меню игрока (CEF view 'MainMenu', src_cef/src/views/mainmenu).
// Старое меню (PlayerGameMenu на Esc) пока не трогаем. F9 (o_donate) открывает это меню на вкладке «Магазин»
// (global.toggleMainMenu); с сервера или для разработки — событие 'client.mainmenu.open' (tab, sub).
// Данные — те же, что у старого меню: server.gamemenu.updatestats → client.inventory.stats → charStore.

let mainMenuOpened = false;

const closeMainMenu = () => {
    if (!mainMenuOpened) return false;
    mainMenuOpened = false;
    mp.gui.emmit(`window.router.setHud();`);
    global.menuClose();
    return true;
};

gm.events.add('client.mainmenu.open', (tab = "char", sub = "") => {
    try {
        if (mainMenuOpened) return;
        if (!global.loggedin || global.chatActive || global.editing || global.cuffed || global.isDeath == true || global.isDemorgan == true || global.attachedtotrunk || global.menuCheck()) return;
        const data = JSON.stringify({ tab: String(tab || "char"), sub: String(sub || "") });
        mainMenuOpened = true;
        global.menuOpen();
        mp.gui.emmit(`window.router.setView('MainMenu', ${data})`);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.open", e.toString());
    }
});

gm.events.add('client.mainmenu.close', () => {
    try {
        closeMainMenu();
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.close", e.toString());
    }
});

// Свежая статистика персонажа для экранов «Персонаж» (сервер не шлёт её повторно, если ничего не изменилось)
gm.events.add('client.mainmenu.stats', () => {
    if (!global.loggedin) return;
    mp.events.callRemote('server.gamemenu.updatestats');
});

// Клавиша (F9 — магазин): открыть меню на нужной вкладке или закрыть, если оно уже открыто
global.toggleMainMenu = (tab = "char", sub = "") => {
    if (mainMenuOpened) closeMainMenu();
    else mp.events.call('client.mainmenu.open', tab, sub);
};
