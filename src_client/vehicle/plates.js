// Автономера (Узбекистан): окно «Регистрация автономеров» у полиции (CEF view 'PlateShop', src_cef/src/views/plates)
// и донат-раздел «Номера» (views/donate/main/sections/Numbers.svelte → PlateEditor mode="legal").
// Сервер → CEF: client.plates.open(json) → setView('PlateShop', json); client.plates.update(json) → cef.plates.update;
//               client.donate.plate(json) → cef.donate.plate
// CEF → сервер: client.plates.request.<region|spin|save|install|close> → server.plates.<…>;
//               client.donate.plate.<state|start|region|spin|save> → server.donate.plate.<…>

let platesOpened = false;

const canAct = () => global.loggedin && !global.cuffed && global.isDeath != true;

// JSON с сервера → безопасный JS-литерал (parse/stringify отбрасывает всё, что не данные)
const toLiteral = (json) => {
    try {
        return JSON.stringify(typeof json === "string" ? JSON.parse(json) : json);
    } catch (e) {
        return "null";
    }
};

const closePlates = () => {
    if (!platesOpened) return false;
    platesOpened = false;
    mp.gui.emmit(`window.router.setHud();`);
    global.menuClose();
    return true;
};

// ── Окно у полиции ──

gm.events.add('client.plates.open', (json) => {
    try {
        if (platesOpened) {
            mp.gui.emmit(`window.events.callEvent("cef.plates.update", ${toLiteral(json)})`);
            return;
        }
        if (global.menuCheck() || !global.loggedin || global.chatActive || global.cuffed || global.isDeath == true) return;
        platesOpened = true;
        global.menuOpen();
        mp.gui.emmit(`window.router.setView('PlateShop', ${toLiteral(json)})`);
        gm.discord(translateText("Регистрирует автономер"));
    } catch (e) {
        mp.events.callRemote("client_trycatch", "vehicle/plates", "client.plates.open", e.toString());
    }
});

gm.events.add('client.plates.update', (json) => {
    try {
        if (!platesOpened) return;
        mp.gui.emmit(`window.events.callEvent("cef.plates.update", ${toLiteral(json)})`);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "vehicle/plates", "client.plates.update", e.toString());
    }
});

gm.events.add('client.plates.close', () => {
    try {
        closePlates();
    } catch (e) {
        mp.events.callRemote("client_trycatch", "vehicle/plates", "client.plates.close", e.toString());
    }
});

// CEF → сервер (имена request.* не совпадают с ответами сервера, иначе ответ снова вызвал бы запрос)
gm.events.add('client.plates.request.close', () => {
    closePlates();
    mp.events.callRemote('server.plates.close');
});

gm.events.add('client.plates.request.region', (code) => {
    if (!platesOpened || !canAct()) return;
    mp.events.callRemote('server.plates.region', String(code));
});

gm.events.add('client.plates.request.spin', (what) => {
    if (!platesOpened || !canAct()) return;
    mp.events.callRemote('server.plates.spin', what === "letters" ? "letters" : "digits");
});

gm.events.add('client.plates.request.save', () => {
    if (!platesOpened || !canAct()) return;
    mp.events.callRemote('server.plates.save');
});

gm.events.add('client.plates.request.install', (sqlId, number) => {
    if (!platesOpened || !canAct()) return;
    mp.events.callRemote('server.plates.install', Number(sqlId), String(number));
});

// ── Донат-раздел «Номера» (номер юрлица за UZC) ──

gm.events.add('client.donate.plate', (json) => {
    try {
        mp.gui.emmit(`window.events.callEvent("cef.donate.plate", ${toLiteral(json)})`);
    } catch (e) {
        mp.events.callRemote("client_trycatch", "vehicle/plates", "client.donate.plate", e.toString());
    }
});

gm.events.add('client.donate.plate.state', () => {
    if (!global.loggedin) return;
    mp.events.callRemote('server.donate.plate.state');
});

gm.events.add('client.donate.plate.start', (letters) => {
    if (!canAct()) return;
    mp.events.callRemote('server.donate.plate.start', String(letters));
    gm.discord(translateText("Покупает автономер"));
});

gm.events.add('client.donate.plate.region', (code) => {
    if (!canAct()) return;
    mp.events.callRemote('server.donate.plate.region', String(code));
});

gm.events.add('client.donate.plate.spin', () => {
    if (!canAct()) return;
    mp.events.callRemote('server.donate.plate.spin');
});

gm.events.add('client.donate.plate.save', () => {
    if (!canAct()) return;
    mp.events.callRemote('server.donate.plate.save');
});
