// Набор CSS-иконок (маски) для экрана вне главного меню — из views/mainmenu/menu.gen.css (макет Claude Design).
// Usage: node gen_icons.mjs <корневой класс> <выходной .css> <иконка> [иконка…]   (путь вывода — от текущей папки)
//   node gen_icons.mjs .au-ds ../../views/player/newauthentication/start/auth-icons.css user lock eye …
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const here = path.dirname(fileURLToPath(import.meta.url));
const [root, outFile, ...names] = process.argv.slice(2);
if (!root || !outFile || !names.length) { console.log('usage: node gen_icons.mjs <root> <out.css> <icons...>'); process.exit(1); }
const src = fs.readFileSync(path.resolve(here, '../../views/mainmenu/menu.gen.css'), 'utf8');
let out = `/* Иконки ${root} — СГЕНЕРИРОВАНО ui/ds/gen_icons.mjs из views/mainmenu/menu.gen.css. Не править руками. */\n`;
out += `${root} .ic{display:inline-block;flex:none;width:20px;height:20px;background-color:currentColor;-webkit-mask:var(--i) center/contain no-repeat;mask:var(--i) center/contain no-repeat;vertical-align:middle}\n`;
out += `${root} .ic-sm{width:16px;height:16px}\n${root} .ic-lg{width:32px;height:32px}\n`;
const missing = [];
for (const n of names) {
    const key = '.mm-scr .ic-' + n + '{--i:';
    const i = src.indexOf(key);
    if (i < 0) { missing.push(n); continue; }
    const end = src.indexOf('")}', i);
    out += `${root} .ic-${n}{--i:${src.slice(i + key.length, end + 2)}}\n`;
}
fs.writeFileSync(path.resolve(process.cwd(), outFile), out);
console.log('ok; missing:', missing.length ? missing.join(' ') : 'none');
