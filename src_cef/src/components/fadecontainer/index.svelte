<script>
    // Экран загрузки — макет Claude Design LoadingScreen.dc.html (стили loading-ds.scss).
    // window.FadeScreen(toggled, speed): при первом показе (подключение к серверу, до входа) — полный экран
    // с городом, этапами и советами; дальше — короткое затемнение (телепорт, вход в дом): логотип и кружок.
    import { fade } from 'svelte/transition';
    import { onDestroy } from 'svelte';
    import '@/ui/ds/tokens.css';
    import './loading-ds.scss';
    import logoUrl from '@/ui/ds/brand/logo.svg';

    let inDuration = 0, outDuration = 0;
    let visible = true;
    let full = true;          // первый показ — полный экран загрузки

    window.FadeScreen = (toggled, speed) => {
        visible = toggled;
        if (toggled) inDuration = speed / 3;
        else outDuration = speed / 3;
        if (!visible && full) full = false;
    };

    // Сколько ждём — после 25 с показываем «загрузка может занять пару минут»
    let sec = 0;
    const t = setInterval (() => { if (visible && full) sec++; }, 1000);
    onDestroy (() => clearInterval (t));

    const STEPS = ["Загрузка ресурсов", "Подключение к серверу", "Загрузка персонажа"];
    const cur = 1; // интерфейс уже загружен = ресурсы скачаны, идёт подключение
    const TIPS = [
        "Главное меню — клавиша M: персонаж, фракция, магазин и награды.",
        "Инвентарь — клавиша I. Перетащите предмет за окно, чтобы выбросить.",
        "Налог за дом списывается каждый час со счёта дома — пополняйте его в банкомате.",
        "Номер на машину оформляют у полиции в Mission Row PD.",
        "F5 — скрыть HUD, если хотите сделать красивый скриншот.",
        "Работу можно найти в центре занятости — метка в меню «Персонаж → Работы».",
    ];

    // Город: те же «случайные» дома, что в макете (детерминированно)
    let seed = 7;
    const rnd = () => { seed = (seed * 9301 + 49297) % 233280; return seed / 233280; };
    const blds = [];
    for (let x = 0; x < 1920;) {
        const bw = 60 + Math.round (rnd () * 90);
        let bh = 120 + Math.round (rnd () * 320);
        if (x > 1440 && x < 1720) bh = Math.min (bh, 110);
        const win = [];
        for (let j = 0; j < 4; j++) if (rnd () > 0.35) win.push ({ x: 8 + Math.round (rnd () * (bw - 20)), y: 12 + Math.round (rnd () * (bh - 30)) });
        blds.push ({ x, w: bw, h: bh, win });
        x += bw + 4;
    }
</script>

{#if visible}
<div class="srv-ui ls-ds" class:is-fade={!full} in:fade={{ duration: inDuration }} out:fade={{ duration: outDuration }}>
    {#if full}
        <div class="ls__sky" aria-hidden="true"></div>
        <div class="moon" aria-hidden="true"></div>
        <div class="city" aria-hidden="true">
            {#each blds as b}<div class="b" style="left: calc(var(--u) * {b.x}); width: calc(var(--u) * {b.w}); height: calc(var(--u) * {b.h});">{#each b.win as o}<i style="left: calc(var(--u) * {o.x}); top: calc(var(--u) * {o.y});"></i>{/each}</div>{/each}
            <div class="dome" style="left: calc(var(--u) * 1500); width: calc(var(--u) * 160); height: calc(var(--u) * 150);"></div>
            <div class="min" style="left: calc(var(--u) * 1460); height: calc(var(--u) * 260);"></div>
            <div class="min" style="left: calc(var(--u) * 1678); height: calc(var(--u) * 260);"></div>
            <div class="tower"></div>
        </div>
        <div class="road" aria-hidden="true"></div><div class="lights" aria-hidden="true"></div>
        <div class="shade" aria-hidden="true"></div>
        <div class="brand"><img src={logoUrl} alt="TURON UZ RP"><p>O'zbek roleplay serveri</p></div>
        <div class="prog" role="status" aria-live="polite">
            <div class="prog__h"><span class="prog__t">{STEPS[cur]}…</span><span class="prog__p">{sec > 0 ? `${Math.floor (sec / 60)}:${String (sec % 60).padStart (2, '0')}` : ''}</span></div>
            <div class="bar" aria-hidden="true"><i></i></div>
            <div class="steps">{#each STEPS as s, i}<span class:is-done={i < cur} class:is-cur={i === cur}><b>{i < cur ? '✓' : i + 1}</b><span>{s}</span></span>{/each}</div>
            {#if sec >= 25}<div class="long">Не сворачивайте игру — подключение может занять пару минут.</div>{/if}
        </div>
        <div class="tips" aria-label="Подсказки"><div class="tips__h">Совет</div>{#each TIPS as tip, i}<div class="tip" style="animation-delay: {i * 7}s; animation-duration: {TIPS.length * 7}s;">{tip}</div>{/each}</div>
        <div class="foot">
            <span>TURON UZ RP · RAGE:MP</span>
            <span class="keys"><span class="k"><b>M</b>меню</span><span class="k"><b>↑</b>телефон</span><span class="k"><b>I</b>инвентарь</span><span class="k"><b>F9</b>магазин</span></span>
        </div>
    {:else}
        <div class="fade"><img src={logoUrl} alt="TURON UZ RP"><div class="ring" aria-hidden="true"></div></div>
    {/if}
</div>
{/if}
