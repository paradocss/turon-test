// Иконки HUD (CSS-маски) из сгенерированных стилей главного меню (views/mainmenu/menu.gen.css, из макета Claude Design).
// Usage: node gen_hud_icons.mjs → hud-icons.css (корень .hd). Файл СГЕНЕРИРОВАН — список иконок правится здесь.
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url));
const src = fs.readFileSync(path.resolve(here, '../../mainmenu/menu.gen.css'), 'utf8');
const NEED = 'user users star banknote landmark gem flag mic-off smartphone package shopping-bag sliders-horizontal megaphone heart shield map-pin clock-3 car fuel zap settings eye navigation lock shield-check triangle-alert wrench shield-alert circle-check info hand-coins sparkles gavel heart-pulse skull shirt bell message-square gift x'.split(' ');
// Нет в макете меню — Lucide 0.4xx (ISC)
const EXTRA = {
    mic: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="black" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 2a3 3 0 0 0-3 3v7a3 3 0 0 0 6 0V5a3 3 0 0 0-3-3Z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/><line x1="12" x2="12" y1="19" y2="22"/></svg>',
};
const dataUri = (svg) => 'url("data:image/svg+xml,' + svg.replace(/\s+/g, ' ').replace(/"/g, "'").replace(/#/g, '%23').replace(/</g, '%3C').replace(/>/g, '%3E') + '")';

let out = '/* Иконки HUD — СГЕНЕРИРОВАНО gen_hud_icons.mjs из views/mainmenu/menu.gen.css. Не править руками. */\n';
out += '.hd .ic{display:inline-block;flex:none;width:calc(var(--u) * 20);height:calc(var(--u) * 20);background-color:currentColor;-webkit-mask:var(--i) center/contain no-repeat;mask:var(--i) center/contain no-repeat;vertical-align:middle}\n';
out += '.hd .ic-sm{width:calc(var(--u) * 16);height:calc(var(--u) * 16)}\n.hd .ic-xs{width:calc(var(--u) * 10);height:calc(var(--u) * 10)}\n.hd .ic-lg{width:calc(var(--u) * 32);height:calc(var(--u) * 32)}\n.hd .ic-xl{width:calc(var(--u) * 48);height:calc(var(--u) * 48)}\n';
const missing = [];
for (const n of NEED) {
    const m = src.match(new RegExp('\\.mm-scr \\.ic-' + n.replace(/-/g, '\\-') + '\\{--i:(url\\("[^"]*"\\))\\}'));
    if (m) out += `.hd .ic-${n}{--i:${m[1]}}\n`; else missing.push(n);
}
for (const [n, svg] of Object.entries(EXTRA)) out += `.hd .ic-${n}{--i:${dataUri(svg)}}\n`;
fs.writeFileSync(path.join(here, 'hud-icons.css'), out);
console.log('ok; missing:', missing.length ? missing.join(' ') : 'none');
