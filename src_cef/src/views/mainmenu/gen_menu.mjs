// Генератор стилей экранов главного меню из макета Claude Design (canvas SpNsnjiogVZJHzcideXbuF).
// Usage: node gen_menu.mjs <canvas project dir> <blob svg dir> <Screen.dc.html>...
//   → menu.gen.css: общий menu.css макета под корнем .mm-scr;
//   → screens.gen.css: стили <helmet> каждого экрана под .mm-scr--<Screen>.
// Масштаб как в ui/ds/gen_ds.py: «N rem» → calc(N * var(--srv-rem)); «N px» (N > 2) → calc(N/16 * var(--srv-rem)),
// 1 --srv-rem = 16px на 1080p. Иконки .ic-* (маски на /_blob/<id>) → встроенный SVG (наши Lucide из ui/ds/icons*.js,
// недостающие — svg-файлы макета из <blob svg dir>). Файл СГЕНЕРИРОВАН — правки делать в генераторе.
import fs from 'fs';
import path from 'path';
import { pathToFileURL, fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url));
const [, , projDir, blobDir, ...screens] = process.argv;
const ds = path.resolve(here, '../../ui/ds');
const { ICONS, ALIASES } = await import(pathToFileURL(path.join(ds, 'icons.js')));
await import(pathToFileURL(path.join(ds, 'icons-mainmenu.js')));
await import(pathToFileURL(path.join(ds, 'icons-admin.js')));

const REM = 'var(--srv-rem)';
const num = (n) => String(Math.round(n * 10000) / 10000);
const units = (text) => text
    .replace(/(?<![\w.#-])(-?\d*\.?\d+)rem\b/g, (_, n) => `calc(${n} * ${REM})`)
    .replace(/(?<![\w.#-])(-?\d*\.?\d+)px\b/g, (m, n) => (Math.abs(+n) <= 2 ? m : `calc(${num(+n / 16)} * ${REM})`));

const svgOf = (name) => {
    const nodes = ICONS[name] || ICONS[ALIASES && ALIASES[name]];
    if (!nodes) return null;
    const inner = nodes.map(([tag, attrs]) => '<' + tag + Object.entries(attrs).map(([k, v]) => ` ${k}="${v}"`).join('') + '/>').join('');
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="black" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${inner}</svg>`;
};
const dataUri = (svg) => 'url("data:image/svg+xml,' + svg.replace(/\s+/g, ' ').replace(/"/g, "'").replace(/#/g, '%23').replace(/</g, '%3C').replace(/>/g, '%3E') + '")';
const missing = [];
const icons = (text) => text.replace(/\.ic-([a-z0-9-]+)\{--i:url\(\/_blob\/([0-9a-f]{32})\)\}/g, (m, name, id) => {
    let svg = svgOf(name);
    const file = path.join(blobDir, id + '.svg');
    if (!svg && fs.existsSync(file)) svg = fs.readFileSync(file, 'utf8').replace(/<\?xml[^>]*>/, '').trim();
    if (!svg) { missing.push(name); return ''; }
    return `.ic-${name}{--i:${dataUri(svg)}}`;
});

// Ограничение селекторов корнем; @media/@keyframes — как в gen_ds.py
function scope(text, root) {
    const out = [];
    let i = 0;
    const n = text.length;
    const block = (b) => { let d = 0, j = b; for (; j < n; j++) { if (text[j] === '{') d++; else if (text[j] === '}') { d--; if (!d) break; } } return j; };
    while (i < n) {
        if (text.startsWith('/*', i)) { const j = text.indexOf('*/', i) + 2; i = j; continue; }
        if (/\s/.test(text[i])) { i++; continue; }
        const b = text.indexOf('{', i);
        if (b < 0) break;
        const head = text.slice(i, b).trim();
        if (head.startsWith('@keyframes') || head.startsWith('@font-face') || head.startsWith('@import')) { const j = block(b); out.push(text.slice(i, j + 1)); i = j + 1; continue; }
        if (head.startsWith('@media') || head.startsWith('@supports')) { const j = block(b); out.push(head + '{' + scope(text.slice(b + 1, j), root) + '}'); i = j + 1; continue; }
        const e = text.indexOf('}', b);
        const body = text.slice(b + 1, e);
        const sels = head.split(',').map(s => s.trim()).filter(Boolean).flatMap((s) => {
            if (s === 'body' || s === 'html' || s.startsWith('.scene') || s.startsWith('.win ') || s === '.win') return [];
            if (s === ':root') return [root];
            if (s === '*') return [root, root + ' *'];
            return [root + ' ' + s];
        });
        if (sels.length) out.push(sels.join(',') + '{' + body + '}');
        i = e + 1;
    }
    return out.join('\n');
}

// Иконки, которых нет в menu.css макета, но они нужны экранам (Lucide 0.4xx, ISC)
const EXTRA_ICONS = {
    minus: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="black" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12h14"/></svg>',
    bomb: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="black" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="11" cy="13" r="9"/><path d="M14.35 4.65 16.3 2.7a2.41 2.41 0 0 1 3.4 0l1.6 1.6a2.4 2.4 0 0 1 0 3.4l-1.95 1.95"/><path d="m22 2-1.5 1.5"/></svg>',
};
const extraCss = Object.entries(EXTRA_ICONS).map(([n, svg]) => `.mm-scr .ic-${n}{--i:${dataUri(svgOf(n) || svg)}}`).join('\n');

const header = (what) => `/* ${what} — СГЕНЕРИРОВАНО src_cef/src/views/mainmenu/gen_menu.mjs из макета Claude Design «Главное меню игрока». Не править руками. */\n`;
const menuCss = fs.readFileSync(path.join(projDir, 'menu.css'), 'utf8');
fs.writeFileSync(path.join(here, 'menu.gen.css'), header('menu.css') + units(icons(scope(menuCss, '.mm-scr'))) + '\n' + extraCss + '\n');

let screensCss = header('стили экранов (<helmet>)');
for (const s of screens) {
    const html = fs.readFileSync(path.join(projDir, s), 'utf8');
    const name = s.replace(/\.dc\.html$/, '');
    const styles = [...html.matchAll(/<helmet>[\s\S]*?<style>([\s\S]*?)<\/style>/g)].map(m => m[1]).join('\n');
    screensCss += `\n/* ${name} */\n` + units(scope(styles, `.mm-scr--${name}`)) + '\n';
}
fs.writeFileSync(path.join(here, 'screens.gen.css'), screensCss);
console.log('ok; screens:', screens.length, 'missing icons:', missing.length ? missing.join(' ') : 'none');
