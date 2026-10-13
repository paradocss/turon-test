"""Generate src_cef/src/ui/ds/{tokens.css,bundle.css,icons.js} from the design-system export.
Usage: python3 -I gen_ds.py <ds_project_dir> <out_dir>
"""
import json, re, sys, os

src, out = sys.argv[1], sys.argv[2]
SCOPE = '.srv-ui'
REM = 'var(--srv-rem)'

def rem(text):
    # 1.5rem -> calc(1.5 * var(--srv-rem))
    return re.sub(r'(?<![\w.-])(-?\d*\.?\d+)rem\b', lambda m: 'calc(%s * %s)' % (m.group(1), REM), text)

# ---------------------------------------------------------------- tokens.css
t = json.load(open(os.path.join(src, 'tokens.json'), encoding='utf-8'))
L = []
L.append('/* SERVER NAME — токены дизайн-системы. СГЕНЕРИРОВАНО из tokens.json (artifact VobG8EtTd4atESvwxeYe9n).')
L.append('   Все переменные живут в .srv-ui (а не в :root), чтобы не задеть старые экраны.')
L.append('   Масштаб: вместо html { font-size: clamp(...) } используется --srv-rem — тот же clamp, заданный на корне .srv-ui.')
L.append('   Все размеры «N rem» из дизайн-системы записаны как calc(N * var(--srv-rem)): 1 --srv-rem = 16px на 1080p,')
L.append('   интерфейс пропорционально масштабируется от 1280×720 до 2560×1440 и не зависит от font-size у html. */')
L.append('')
L.append("@font-face { font-family: 'Tektur'; src: url('./fonts/Tektur-Variable.woff2') format('woff2'); font-weight: 400 900; font-stretch: 75% 100%; font-style: normal; font-display: swap; }")
L.append("@font-face { font-family: 'Onest'; src: url('./fonts/Onest-Variable.woff2') format('woff2'); font-weight: 100 900; font-style: normal; font-display: swap; }")
L.append('')
L.append(SCOPE + ' {')
L.append('  --srv-rem: clamp(10.67px, calc(100vh / 67.5), 21.33px);')
L.append('  /* color */')
for tok in t['color']['tokens']:
    L.append('  --%s: %s;' % (tok['name'], tok['value']))
L.append('  /* type */')
for k, v in t['type']['families'].items():
    L.append('  --font-%s: %s;' % (k, v))
for group in ('spacing', 'radius', 'shadow', 'blur', 'gradient', 'duration', 'easing', 'zIndex'):
    L.append('  /* %s */' % group)
    for tok in t[group]['tokens']:
        L.append('  --%s: %s;' % (tok['name'], rem(tok['value'])))
L.append('}')
L.append('')
L.append('/* Стили текста */')
for g in t['type']['groups']:
    fam = 'var(--font-display)' if g['family'] == 'display' else 'var(--font-text)'
    for s in g['styles']:
        extra = ''
        if s['name'] == 'overline':
            extra = ' text-transform: uppercase; color: var(--text-muted);'
        if s['name'].startswith('num'):
            extra = ' font-variant-numeric: tabular-nums; white-space: nowrap;'
        L.append('%s .t-%s { font-family: %s; font-size: %s; line-height: %s; font-weight: %s; letter-spacing: %s;%s }' % (
            SCOPE, s['name'], fam, rem(s['fontSize']), s['lineHeight'], s['fontWeight'], s['letterSpacing'], extra))
L.append('')
L.append('''/* 4 игровые редкости (канвас «Главное меню игрока», v4): синяя < жёлтая < розовая < красная.
   Цвета common…legendary из tokens.json сведены к ним: common/uncommon → синяя, rare → жёлтая, epic → розовая, legendary → красная.
   В разметке кейсов — классы r-blue / r-yellow / r-pink / r-red (индекс цвета с сервера 0…3). */
%s {
  --rarity-blue: #4f8dff; --rarity-yellow: #ffc53d; --rarity-pink: #ff5ab4; --rarity-red: #ff4848;
  --rarity-common: #4f8dff; --rarity-common-glow: rgba(79, 141, 255, 0.5); --rarity-common-deep: #15305e;
  --gradient-common: linear-gradient(180deg, #15305e 0%%, #111723 100%%);
  --glow-common: 0 0 0 1px rgba(79, 141, 255, 0.5), 0 0 24px rgba(79, 141, 255, 0.35);
  --rarity-uncommon: #4f8dff; --rarity-uncommon-glow: rgba(79, 141, 255, 0.5); --rarity-uncommon-deep: #15305e;
  --gradient-uncommon: linear-gradient(180deg, #15305e 0%%, #111723 100%%);
  --glow-uncommon: 0 0 0 1px rgba(79, 141, 255, 0.5), 0 0 24px rgba(79, 141, 255, 0.35);
  --rarity-rare: #ffc53d; --rarity-rare-glow: rgba(255, 197, 61, 0.5); --rarity-rare-deep: #5a3d0c;
  --gradient-rare: linear-gradient(180deg, #5a3d0c 0%%, #111723 100%%);
  --glow-rare: 0 0 0 1px rgba(255, 197, 61, 0.55), 0 0 28px rgba(255, 197, 61, 0.4);
  --rarity-epic: #ff5ab4; --rarity-epic-glow: rgba(255, 90, 180, 0.5); --rarity-epic-deep: #5c1545;
  --gradient-epic: linear-gradient(180deg, #5c1545 0%%, #111723 100%%);
  --glow-epic: 0 0 0 1px rgba(255, 90, 180, 0.55), 0 0 32px rgba(255, 90, 180, 0.45);
  --rarity-legendary: #ff4848; --rarity-legendary-glow: rgba(255, 72, 72, 0.55); --rarity-legendary-deep: #5c1416;
  --gradient-legendary: linear-gradient(180deg, #5c1416 0%%, #111723 100%%);
  --glow-legendary: 0 0 0 1px rgba(255, 72, 72, 0.6), 0 0 40px rgba(255, 72, 72, 0.5);
}
%s .r-blue   { --r: var(--rarity-common);    --r-glow: var(--glow-common);    --r-grad: var(--gradient-common);    --r-c: var(--rarity-common-glow); }
%s .r-yellow { --r: var(--rarity-rare);      --r-glow: var(--glow-rare);      --r-grad: var(--gradient-rare);      --r-c: var(--rarity-rare-glow); }
%s .r-pink   { --r: var(--rarity-epic);      --r-glow: var(--glow-epic);      --r-grad: var(--gradient-epic);      --r-c: var(--rarity-epic-glow); }
%s .r-red    { --r: var(--rarity-legendary); --r-glow: var(--glow-legendary); --r-grad: var(--gradient-legendary); --r-c: var(--rarity-legendary-glow); }
''' % ((SCOPE,) * 5))
open(os.path.join(out, 'tokens.css'), 'w', encoding='utf-8').write('\n'.join(L))

# ---------------------------------------------------------------- bundle.css
css = open(os.path.join(src, 'components', 'bundle.css'), encoding='utf-8').read()

def scope_sel(sel):
    sel = sel.strip()
    if sel == 'body':
        return ['BODY']
    if sel == '*':
        return [SCOPE, SCOPE + ' *']
    if sel.startswith('.pv'):
        return []  # витрина превью — в игре не нужна
    return [SCOPE + ' ' + sel]

def walk(text):
    """Scope a flat list of rules (no nesting except @media / @keyframes)."""
    res = []
    i = 0
    n = len(text)
    while i < n:
        # comments
        if text.startswith('/*', i):
            j = text.index('*/', i) + 2
            res.append(text[i:j])
            i = j
            continue
        if text[i].isspace():
            res.append(text[i]); i += 1; continue
        b = text.index('{', i)
        head = text[i:b].strip()
        if head.startswith('@keyframes'):
            depth, j = 0, b
            while True:
                if text[j] == '{': depth += 1
                elif text[j] == '}':
                    depth -= 1
                    if depth == 0: break
                j += 1
            res.append(text[i:j + 1]); i = j + 1; continue
        if head.startswith('@media'):
            depth, j = 0, b
            while True:
                if text[j] == '{': depth += 1
                elif text[j] == '}':
                    depth -= 1
                    if depth == 0: break
                j += 1
            res.append(head + ' {' + walk(text[b + 1:j]) + '}'); i = j + 1; continue
        e = text.index('}', b)
        body = text[b + 1:e]
        sels = []
        for s in head.split(','):
            sels += scope_sel(s)
        if sels == ['BODY']:
            # body → корень .srv-ui; фон не задаём (корень может лежать поверх игры или другого экрана)
            sels, body = [SCOPE], body.replace(' background: var(--bg);', '').replace(' margin: 0;', '')
        if sels:
            res.append(', '.join(sels) + ' {' + body + '}')
        i = e + 1
    return ''.join(res)

header = ('/* SERVER NAME — компоненты дизайн-системы. СГЕНЕРИРОВАНО из components/bundle.css (artifact VobG8EtTd4atESvwxeYe9n).\n'
          '   Каждый селектор ограничен корнем .srv-ui (body → .srv-ui, * → .srv-ui *), витрина .pv-* удалена,\n'
          '   «N rem» → calc(N * var(--srv-rem)). Подключать после tokens.css. */\n')
scoped = rem(walk(css))
# drop leading original header comment duplicates of whitespace
open(os.path.join(out, 'bundle.css'), 'w', encoding='utf-8').write(header + scoped.strip() + '\n')

# ---------------------------------------------------------------- icons.js
js = open(os.path.join(src, 'components', 'bundle.js'), encoding='utf-8').read()
P = json.loads(re.search(r'var P = (\{.*?\});\n', js, re.S).group(1))
A = json.loads(re.search(r'var A = (\{.*?\});\n', js, re.S).group(1))
EXTRA = {
    # Lucide 1.55.0 — нужны кейсам, но нет в bundle.js
    'package': '<path d="M11 21.73a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73z"/><path d="M12 22V12"/><path d="m3.3 7 7.703 4.734a2 2 0 0 0 1.994 0L20.7 7"/><path d="m7.5 4.27 9 5.15"/>',
    'hand-coins': '<path d="M11 15h2a2 2 0 1 0 0-4h-3c-.6 0-1.1.2-1.4.6L3 17"/><path d="m7 21 1.6-1.4c.3-.4.8-.6 1.4-.6h4c1.1 0 2.1-.4 2.8-1.2l4.6-4.4a2 2 0 0 0-2.75-2.91l-4.2 3.9"/><path d="m2 16 6 6"/><circle cx="16" cy="9" r="2.9"/><circle cx="6" cy="5" r="3"/>',
    'percent': '<line x1="19" x2="5" y1="5" y2="19"/><circle cx="6.5" cy="6.5" r="2.5"/><circle cx="17.5" cy="17.5" r="2.5"/>',
    'chevron-left': '<path d="m15 18-6-6 6-6"/>',
    'chevron-right': '<path d="m9 18 6-6-6-6"/>',
    'circle-plus': '<circle cx="12" cy="12" r="10"/><path d="M8 12h8"/><path d="M12 8v8"/>',
    'skip-forward': '<path d="M21 4v16"/><path d="M6.029 4.285A2 2 0 0 0 3 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z"/>',
}
P.update(EXTRA)

def parse(svg):
    out_ = []
    for m in re.finditer(r'<(\w+)([^>]*)/>', svg):
        attrs = dict(re.findall(r'([\w-]+)="([^"]*)"', m.group(2)))
        out_.append([m.group(1), attrs])
    return out_

icons = {k: parse(v) for k, v in P.items()}
with open(os.path.join(out, 'icons.js'), 'w', encoding='utf-8') as f:
    f.write('// Lucide 1.55.0 (ISC) — пути из components/bundle.js дизайн-системы (+ package, hand-coins, percent, chevron-*, circle-plus, skip-forward).\n')
    f.write('// СГЕНЕРИРОВАНО. Формат: имя → [[тег, атрибуты], ...]; рисует Icon.svelte.\n')
    f.write('export const ICONS = ' + json.dumps(icons, ensure_ascii=False, separators=(',', ':')) + ';\n')
    f.write('export const ALIASES = ' + json.dumps(A, ensure_ascii=False) + ';\n')
print('ok', len(icons), 'icons')
