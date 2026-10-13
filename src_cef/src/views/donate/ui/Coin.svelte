<script>
    // Иконка донат-валюты (UZC, UzCoin): буква U. Нейтральная, без брендинга.
    export let size = null;
    const id = "dsCoin" + Math.random().toString(36).slice(2, 8);
</script>

<svg class="ds-coin" viewBox="0 0 24 24" style={size ? `width:${size};height:${size}` : ""} aria-hidden="true">
    <defs>
        <linearGradient id={id} x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stop-color="#ff5a7a"/>
            <stop offset="1" stop-color="#d81b43"/>
        </linearGradient>
    </defs>
    <circle cx="12" cy="12" r="11" fill="url(#{id})"/>
    <circle cx="12" cy="12" r="8.2" fill="none" stroke="rgba(255,255,255,.35)" stroke-width="1"/>
    <path d="M8.4 7.5h1.9v5.4c0 1.3.7 2 1.7 2s1.7-.7 1.7-2V7.5h1.9v5.5c0 2.3-1.4 3.7-3.6 3.7S8.4 15.3 8.4 13z" fill="#fff"/>
</svg>
