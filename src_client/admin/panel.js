// Графическая админ-панель (F6). Клиент только открывает/закрывает интерфейс и пересылает запросы на сервер.
// Все права и валидация — на сервере (NeptuneEvo/Admin/Panel/AdminPanel.cs).

global.adminPanelActive = false;

const sendToCef = (type, json) => {
    mp.gui.emmit(`window.events.callEvent("cef.adminpanel.data", ${JSON.stringify(type)}, ${JSON.stringify(json)})`);
};

const openPanel = () => {
    global.menuOpen();
    mp.gui.cursor.visible = true;
    global.adminPanelActive = true;
    mp.gui.emmit(`window.router.setView('AdminPanel');`);
    mp.events.callRemote('admin.panel.open');
};

const closePanel = () => {
    if (!global.adminPanelActive) return;
    global.adminPanelActive = false;
    mp.gui.emmit(`window.router.setHud();`);
    global.menuClose();
    mp.gui.cursor.visible = false;
};

global.binderFunctions.o_adminpanel = () => {
    try {
        if (!global.loggedin || global.chatActive || global.editing) return;
        if (global.isAdmin !== true || global.adminLVL < 1) return;
        if (global.adminPanelActive) {
            closePanel();
            return;
        }
        if (new Date().getTime() - global.lastCheck < 1000) return;
        if (global.menuCheck()) return;
        global.lastCheck = new Date().getTime();
        openPanel();
    }
    catch (e) {
        mp.events.callRemote("client_trycatch", "admin/panel", "o_adminpanel", e.toString());
    }
};

gm.events.add('client.adminpanel.close', () => {
    closePanel();
});

gm.events.add('client.adminpanel.forceClose', () => {
    closePanel();
});

// Сервер -> CEF
gm.events.add('client.adminpanel.data', (type, json) => {
    if (!global.adminPanelActive) return;
    sendToCef(type, json);
});

// CEF -> сервер (запрос данных)
gm.events.add('client.adminpanel.request', (type, json) => {
    if (!global.adminPanelActive) return;
    if (!global.antiFlood("adminpanel.request." + type, 250)) return;
    mp.events.callRemote('admin.panel.request', String(type), String(json || "{}"));
});

// CEF -> сервер (действие)
const closeAfter = ['sp', 'report.sp'];
gm.events.add('client.adminpanel.action', (action, json) => {
    if (!global.adminPanelActive) return;
    mp.events.callRemote('admin.panel.action', String(action), String(json || "{}"));
    if (closeAfter.includes(action)) closePanel();
});

// Локальные переключатели (используют существующие бинды noclip.js / esp.js)
gm.events.add('client.adminpanel.local', (name, value) => {
    try {
        if (!global.adminPanelActive || global.isAdmin !== true) return;
        switch (name) {
            case 'noclip':
                global.fly.flying = !global.fly.flying;
                mp.events.callRemote('invisible', global.fly.flying);
                sendToCef('local', JSON.stringify({ noclip: global.fly.flying }));
                break;
            case 'esp': {
                const state = Math.max(0, Math.min(4, parseInt(value) || 0));
                mp.events.call('setEspState', state);
                mp.events.callRemote('saveEspState', state);
                sendToCef('local', JSON.stringify({ esp: state }));
                break;
            }
        }
    }
    catch (e) {
        mp.events.callRemote("client_trycatch", "admin/panel", "local", e.toString());
    }
});

gm.events.add('client.adminpanel.getLocal', () => {
    if (!global.adminPanelActive) return;
    sendToCef('local', JSON.stringify({
        noclip: !!(global.fly && global.fly.flying),
        esp: global.esptoggle || 0
    }));
});
