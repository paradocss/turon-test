let eventsPool = {};
window.events = {}

window.events.callEvent = (eventName, ...args) => {
    if (!eventsPool [eventName]) {
        //console.log(`[events] Error, event ${eventName} not found in pool.`);
        return false;
    }

    eventsPool [eventName](...args);
};

window.events.addEvent = (eventName, callback) => {
    window.events.removeEvent(eventName);
    eventsPool [eventName] = callback;
};

// callback — снять только свой обработчик: при смене экрана новый регистрируется раньше,
// чем уничтожается старый, и removeEvent старого без проверки снял бы уже новый обработчик
window.events.removeEvent = (eventName, callback) => {

    if (callback && eventsPool [eventName] !== callback)
        return;

    if (eventsPool [eventName]) {
        eventsPool [eventName] = null;
        delete eventsPool [eventName];
    }
};