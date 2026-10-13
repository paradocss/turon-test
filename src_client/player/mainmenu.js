// Новое главное меню игрока (CEF view 'MainMenu', src_cef/src/views/mainmenu) — фаза 1.
// Старое меню (PlayerGameMenu) не трогаем; новое к клавише не привязано, открывается только событием
// 'client.mainmenu.open' (для разработки: mp.events.call('client.mainmenu.open') или Trigger.ClientEvent с сервера).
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

// «+» у баланса RB и ссылки на магазин: пока магазин не переехал в новое меню — закрываем его и открываем донат-магазин (F9)
gm.events.add('client.mainmenu.openDonate', () => {
    try {
        if (!closeMainMenu()) return;
        if (global.binderFunctions && global.binderFunctions.o_donate) global.binderFunctions.o_donate();
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.openDonate", e.toString());
    }
});
