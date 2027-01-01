// Иконки инвентаря (CSS-маски) из сгенерированных стилей главного меню (views/mainmenu/menu.gen.css, из макета Claude Design).
// Usage: node gen_inv_icons.mjs → inv-icons.css (корень .invds). Файл СГЕНЕРИРОВАН — список иконок правится здесь.
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url));
const src = fs.readFileSync(path.resolve(here, '../../../../mainmenu/menu.gen.css'), 'utf8');
const NEED = 'package lock x banknote user shield heart briefcase eye sparkles gem clock-3 shirt hand-coins star ghost trash-2 move info triangle-alert car users arrow-up-right check crosshair shopping-bag wrench circle-check'.split(' ');
let out = '/* Иконки инвентаря — СГЕНЕРИРОВАНО gen_inv_icons.mjs из views/mainmenu/menu.gen.css. Не править руками. */\n';
out += '.invds .ic{display:inline-block;flex:none;width:calc(var(--u) * 20);height:calc(var(--u) * 20);background-color:currentColor;-webkit-mask:var(--i) center/contain no-repeat;mask:var(--i) center/contain no-repeat;vertical-align:middle}\n';
out += '.invds .ic-sm{width:calc(var(--u) * 16);height:calc(var(--u) * 16)}\n.invds .ic-lg{width:calc(var(--u) * 32);height:calc(var(--u) * 32)}\n';
const missing = [];
for (const n of NEED) {
    const m = src.match(new RegExp('\\.mm-scr \\.ic-' + n.replace(/-/g, '\\-') + '\\{--i:(url\\("[^"]*"\\))\\}'));
    if (m) out += `.invds .ic-${n}{--i:${m[1]}}\n`; else missing.push(n);
}
fs.writeFileSync(path.join(here, 'inv-icons.css'), out);
console.log('ok; missing:', missing.length ? missing.join(' ') : 'none');
