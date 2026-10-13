<script>
    // Лента открытия: трек прокручивается transform'ом (duration-reel 6 с, ease-reel) и останавливает
    // выигрышную плитку (результат сервера) под указателем со случайным смещением внутри неё (±30%).
    import { onMount, onDestroy, createEventDispatcher } from 'svelte';
    import { rarity } from '../store.js';
    import Art from './Art.svelte';

    export let pool = [];        // предметы кейса [{ name, image, rarity, chance }]
    export let win;              // выигрыш { name, image, rarity }

    const dispatch = createEventDispatcher();
    const TILES = 52, WIN_AT = 44, SPIN_MS = 6000, SKIP_MS = 400;

    const pick = () => {
        if (!pool.length) return win;
        const total = pool.reduce((a, i) => a + Math.max(0.0001, Number(i.chance) || 0), 0);
        let roll = Math.random() * total;
        for (const i of pool) { roll -= Math.max(0.0001, Number(i.chance) || 0); if (roll <= 0) return i; }
        return pool[pool.length - 1];
    };
    const tiles = Array.from({ length: TILES }, (_, i) => i === WIN_AT ? win : pick());

    let box, track, x = 0, transition = "none", stopped = false, timer;

    const target = () => {
        const tile = track && track.children[WIN_AT];
        if (!tile || !box) return 0;
        const jitter = (Math.random() * 0.6 - 0.3) * tile.offsetWidth;
        return tile.offsetLeft + tile.offsetWidth / 2 - box.clientWidth / 2 + jitter;
    };

    let finalX = 0;
    onMount(() => {
        finalX = target();
        // трек сначала стоит в нуле без перехода; со следующего тика — плавный прокрут.
        // Таймер остановки считаем от фактического старта, а в stop() трек всё равно доводится до цели.
        timer = setTimeout(() => {
            transition = `transform ${SPIN_MS}ms var(--ease-reel)`;
            x = finalX;
            timer = setTimeout(stop, SPIN_MS + 80);
        }, 30);
    });
    onDestroy(() => clearTimeout(timer));

    function stop() {
        if (stopped) return;
        stopped = true;
        clearTimeout(timer);
        transition = "none";
        x = finalX;
        timer = setTimeout(() => dispatch("done"), 700);
    }

    export function skip() {
        if (stopped) return;
        // докручиваем за duration-slow с текущей позиции
        const m = track && getComputedStyle(track).transform;
        const cur = m && m !== "none" ? -Number(m.split(",")[4]) : x;
        clearTimeout(timer);
        transition = "none";
        x = cur;
        timer = setTimeout(() => {
            transition = `transform ${SKIP_MS}ms var(--ease-standard)`;
            x = finalX;
            timer = setTimeout(stop, SKIP_MS + 40);
        }, 30);
    }
</script>

<div class="ui-reel" bind:this={box}>
    <div class="ui-reel__pointer"></div>
    <div class="ui-reel__track" bind:this={track} style="transform: translateX({-x}px); transition: {transition};">
        {#each tiles as t, i}
            <div class="ui-reel-tile {rarity(t.rarity).cls}" class:is-win={stopped && i === WIN_AT}>
                <div class="ui-reel-tile__art"><Art image={t.image} alt={t.name} /></div>
                <div class="ui-reel-tile__name">{t.name}</div>
            </div>
        {/each}
    </div>
</div>
