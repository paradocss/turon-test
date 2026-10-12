<script>
    // Иконка донат-валюты (RB). Нейтральная, без брендинга.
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
    <path d="M9.6 16.5V7.5h3.2c1.9 0 3 1 3 2.6 0 1.2-.7 2.1-1.8 2.4l2.1 4h-1.9l-1.9-3.8H11.3v3.8z M11.3 11.3h1.4c.9 0 1.4-.4 1.4-1.2 0-.7-.5-1.1-1.4-1.1h-1.4z" fill="#fff"/>
</svg>
