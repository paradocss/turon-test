// Доступ по уровню администратора: права приходят с сервера в $init.access ({ cmd: { ok, min } }).
// Сервер всё равно перепроверяет каждое действие — здесь только отображение.

export const canCmd = (initData, cmd) =>
    !!(initData && initData.access && initData.access[cmd] && initData.access[cmd].ok);

export const canAny = (initData, cmds) => !cmds || cmds.some((c) => canCmd(initData, c));

// use:autohide на .ap-card: блок скрывается, если в нём есть кнопки с правами (data-cmd)
// и ни одна из них не доступна (data-denied="1"). Блоки без таких кнопок не трогаются.
export function autohide(node) {
    const check = () => {
        const btns = node.querySelectorAll('[data-cmd]');
        if (!btns.length) {
            node.style.display = '';
            return;
        }
        const allDenied = Array.prototype.every.call(btns, (b) => b.getAttribute('data-denied') === '1');
        node.style.display = allDenied ? 'none' : '';
    };
    const mo = new MutationObserver(check);
    mo.observe(node, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-denied'] });
    check();
    return { destroy: () => mo.disconnect() };
}
