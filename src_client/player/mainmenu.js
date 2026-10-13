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

// Персонаж → Транспорт: список с сервера (Players/Phone/Cars/MenuCars.cs) + название и ходовые модели из игры
gm.events.add('client.mainmenu.carsLoad', () => {
    if (!global.loggedin) return;
    mp.events.callRemote('server.mainmenu.cars');
});

const modelInfo = (model) => {
    const hash = mp.game.joaat(String(model || "").toLowerCase());
    const info = { name: "", speed: 0, accel: 0, brake: 0, grip: 0 };
    try {
        const label = mp.game.vehicle.getDisplayNameFromVehicleModel(hash);
        const text = label ? mp.game.ui.getLabelText(label) : "";
        info.name = text && text !== "NULL" ? text : "";
    } catch (e) {}
    try { info.speed = Math.round(mp.game.vehicle.getVehicleModelMaxSpeed(hash) * 3.6); } catch (e) {}
    try { info.accel = mp.game.vehicle.getVehicleModelAcceleration(hash); } catch (e) {}
    try { info.brake = mp.game.vehicle.getVehicleModelMaxBraking(hash); } catch (e) {}
    try { info.grip = mp.game.vehicle.getVehicleModelMaxTraction(hash); } catch (e) {}
    return info;
};

gm.events.add('client.mainmenu.cars', (json) => {
    try {
        const data = JSON.parse(json);
        (data.cars || []).forEach((c) => { c.info = modelInfo(c.m); });
        mp.gui.emmit(`window.listernEvent('mm.cars', ${JSON.stringify(JSON.stringify(data))})`);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.cars", e.toString());
    }
});

// Персонаж → Имущество: server.mainmenu.prop (Players/Phone/Property/MenuProperty.cs) + адрес по координатам из игры
gm.events.add('client.mainmenu.propLoad', () => {
    if (!global.loggedin) return;
    mp.events.callRemote('server.mainmenu.prop');
});

const addressAt = (pos) => {
    if (!pos) return "";
    const [x, y, z] = pos;
    let street = "", zone = "";
    try {
        const s = mp.game.pathfind.getStreetNameAtCoord(x, y, z, 0, 0);
        street = s && s.streetName ? mp.game.ui.getStreetNameFromHashKey(s.streetName) : "";
    } catch (e) {}
    try {
        const zn = mp.game.zone.getNameOfZone(x, y, z);
        zone = zn ? mp.game.ui.getLabelText(zn) : "";
        if (zone === "NULL") zone = "";
    } catch (e) {}
    return [zone, street].filter(Boolean).join(", ");
};

gm.events.add('client.mainmenu.prop', (json) => {
    try {
        const data = JSON.parse(json);
        (data.list || []).forEach((p) => {
            p.where = addressAt(p.pos);
            (p.cars || []).forEach((c) => { c.name = modelInfo(c.m).name; });
        });
        mp.gui.emmit(`window.listernEvent('mm.prop', ${JSON.stringify(JSON.stringify(data))})`);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.prop", e.toString());
    }
});

gm.events.add('client.mainmenu.propPay', (kind, id, amount, src) => {
    if (new Date().getTime() - (global.lastCheck || 0) < 1000) return;
    global.lastCheck = new Date().getTime();
    mp.events.callRemote('server.mainmenu.prop.pay', String(kind), Number(id) || 0, Math.floor(Number(amount) || 0), String(src));
});

gm.events.add('client.mainmenu.propSell', (kind, id) => {
    mp.events.callRemote('server.mainmenu.prop.sell', String(kind), Number(id) || 0);
});

// Метка на карте из экранов меню (работы, имущество, штрафстоянка)
gm.events.add('client.mainmenu.waypoint', (x, y) => {
    try { mp.game.ui.setNewWaypoint(Number(x) || 0, Number(y) || 0); } catch (e) {}
});

// Персонаж → «Инвентарь · I»: закрыть меню и открыть инвентарь (старое меню по I), как клавиша
gm.events.add('client.mainmenu.inventory', () => {
    try {
        closeMainMenu();
        setTimeout(() => { if (global.binderFunctions.GameMenuOpen) global.binderFunctions.GameMenuOpen(); }, 100);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "player/mainmenu", "client.mainmenu.inventory", e.toString());
    }
});

// M — главное меню (бинд №63 в player/bind.js)
global.binderFunctions.o_mainmenu = () => {
    if (!global.loggedin || global.chatActive) return;
    global.toggleMainMenu("char", "main");
};

// Клавиша (F9 — магазин): открыть меню на нужной вкладке или закрыть, если оно уже открыто
global.toggleMainMenu = (tab = "char", sub = "") => {
    if (mainMenuOpened) closeMainMenu();
    else mp.events.call('client.mainmenu.open', tab, sub);
};
