// Кейсы (новый интерфейс views/cases): пересылка между CEF и сервером.
// CEF → сервер: client.cases.request.<state|items|wins|feed> и client.cases.<buy|open|take|sell> → server.cases.<…>
// (запросы не называются client.cases.state/items/… — эти имена занимают ответы сервера, иначе ответ снова вызвал бы запрос)
// Сервер → CEF: client.cases.<name>(json) → window.events.callEvent("cef.cases.<name>", <json-литерал>)

const canAct = () => global.loggedin && !global.cuffed && global.isDeath != true;

// JSON с сервера → безопасный JS-литерал: parse/stringify отбрасывает всё, что не данные
const toLiteral = (json) => {
    try {
        return JSON.stringify(typeof json === "string" ? JSON.parse(json) : json);
    } catch (e) {
        return "null";
    }
};
const toCef = (name, ...args) => {
    mp.gui.emmit(`window.events.callEvent("cef.cases.${name}", ${args.join(", ")})`);
};

gm.events.add('client.cases.request.state', () => {
    mp.events.callRemote('server.cases.state');
});

gm.events.add('client.cases.request.items', (caseId) => {
    mp.events.callRemote('server.cases.items', Number(caseId));
});

gm.events.add('client.cases.buy', (caseId, count) => {
    if (!canAct()) return;
    mp.events.callRemote('server.cases.buy', Number(caseId), Number(count) === 10 ? 10 : 1);
    gm.discord(translateText("Покупает кейсы"));
});

gm.events.add('client.cases.open', (caseId, count) => {
    if (!canAct()) return;
    mp.events.callRemote('server.cases.open', Number(caseId), Math.max(1, Math.min(10, Number(count) || 1)));
    gm.discord(translateText("Крутит кейсы"));
});

gm.events.add('client.cases.request.wins', () => {
    mp.events.callRemote('server.cases.wins');
});

gm.events.add('client.cases.take', (winId) => {
    if (!canAct()) return;
    mp.events.callRemote('server.cases.take', String(winId));
});

gm.events.add('client.cases.sell', (winId, confirmed) => {
    if (!canAct()) return;
    mp.events.callRemote('server.cases.sell', String(winId), confirmed === true || confirmed === "true");
});

gm.events.add('client.cases.request.feed', () => {
    mp.events.callRemote('server.cases.feed');
});

// ── ответы сервера

gm.events.add('client.cases.state', (json) => {
    toCef("state", toLiteral(json));
});

gm.events.add('client.cases.items', (caseId, json) => {
    toCef("items", Number(caseId), toLiteral(json));
});

gm.events.add('client.cases.result', (caseId, json) => {
    toCef("result", Number(caseId), toLiteral(json));
});

gm.events.add('client.cases.wins', (json) => {
    toCef("wins", toLiteral(json));
});

gm.events.add('client.cases.feed', (json) => {
    toCef("feed", toLiteral(json));
});

gm.events.add('client.cases.feedPush', (json) => {
    toCef("feedPush", toLiteral(json));
});
