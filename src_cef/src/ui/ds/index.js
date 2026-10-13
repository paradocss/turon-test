// Дизайн-система SERVER NAME для CEF. Импортируйте один раз в корневом компоненте нового экрана
// и оберните разметку в <div class="srv-ui">…</div> — все токены и стили компонентов действуют только внутри.
import './tokens.css';
import './bundle.css';
export { fmt, pct, plural, minutesToClock } from './fmt.js';
export { default as Icon } from './Icon.svelte';
