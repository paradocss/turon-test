// Иконки одежды для client_packages: 658px PNG (D:/redage/cdn) -> 160px WebP. Нужен sharp (npm i sharp@0.33.5 во временной папке).
// node clothes-icons-webp.js D:/redage/cdn/cloud/inventoryItems/clothes D:/redage/cdn-webp/cloud/inventoryItems/clothes 160 80
// Затем: robocopy D:/redage/cdn-webp/cloud/inventoryItems/clothes E:/redage/server/client_packages/interface/cloud/inventoryItems/clothes /E
const fs = require('fs'), path = require('path'), sharp = require('sharp');
const [src, dst, size = 160, q = 80] = process.argv.slice(2);
const files = [];
(function walk(d) { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, e.name); if (e.isDirectory()) walk(p); else if (/\.png$/i.test(e.name)) files.push(p); } })(src);
let i = 0, done = 0, failed = 0, bytes = 0;
sharp.concurrency(4);
async function worker() {
    while (i < files.length) {
        const f = files[i++];
        const out = path.join(dst, path.relative(src, f)).replace(/\.png$/i, '.webp');
        try {
            fs.mkdirSync(path.dirname(out), { recursive: true });
            const info = await sharp(f).resize(+size, +size, { fit: 'inside', withoutEnlargement: true }).webp({ quality: +q, alphaQuality: 90, effort: 4 }).toFile(out);
            bytes += info.size; done++;
        } catch (e) { failed++; }
    }
}
const t = Date.now();
Promise.all(Array.from({ length: 8 }, worker)).then(() => console.log(`files=${files.length} done=${done} failed=${failed} MB=${(bytes / 1048576).toFixed(0)} s=${((Date.now() - t) / 1000).toFixed(0)}`));
