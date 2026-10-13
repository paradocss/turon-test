<script>
    // DoubleConfirm (дизайн-система): шаг 1 — сводка и «Продолжить», шаг 2 — сумма в заголовке,
    // кнопка «Продать» неактивна 2 секунды (таймер (2) → (1) и тающая полоска). «Назад» перезапускает таймер.
    import { onDestroy, tick } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { rarity } from '../store.js';
    import { itemTitle } from '../util.js';
    import Art from './Art.svelte';

    export let win;
    export let onConfirm = () => {};
    export let onCancel = () => {};

    const WAIT = 2000;
    let step = 1;
    let left = 0;
    let bar;
    let iv;

    const run = async () => {
        clearInterval(iv);
        left = Math.ceil(WAIT / 1000);
        await tick();
        if (bar) {
            bar.style.transition = "none";
            bar.style.transform = "scaleX(1)";
            void bar.offsetWidth;
            bar.style.transition = `transform ${WAIT}ms linear`;
            bar.style.transform = "scaleX(0)";
        }
        const t0 = Date.now();
        iv = setInterval(() => {
            const l = Math.ceil((WAIT - (Date.now() - t0)) / 1000);
            if (l <= 0) { clearInterval(iv); left = 0; } else left = l;
        }, 100);
    };
    const next = () => { step = 2; run(); };
    const back = () => { step = 1; clearInterval(iv); };
    const confirm = () => { if (step === 2 && left <= 0) onConfirm(); };
    onDestroy(() => clearInterval(iv));

    $: r = rarity(win.rarity);
</script>

<div class="ui-overlay" style="z-index: var(--z-modal);">
    {#if step === 1}
        <div class="ui-modal" role="alertdialog" aria-label="Продать предмет">
            <div class="ui-modal__step t-overline">Шаг 1 из 2</div>
            <div class="ui-modal__head">
                <h2 class="ui-modal__title">Продать приз?</h2>
                <button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s ui-modal__close" type="button" aria-label="Закрыть" on:click={onCancel}><Icon name="x" /></button>
            </div>
            <div class="ui-modal__body">
                <p>Продажа необратима — приз нельзя будет вернуть. Он дороже кейса, поэтому подтвердите продажу дважды.</p>
                <div class="ui-summary {r.cls}">
                    <div class="ui-summary__thumb"><Art image={win.image} alt={win.name} /></div>
                    <div class="ui-summary__main">
                        <div class="t-clamp" style="font-weight: 700;">{itemTitle(win)}</div>
                        <div class="r-text" style="font-size: 0.75em; font-weight: 700; letter-spacing: 0.08em; text-transform: uppercase;">{r.name}</div>
                    </div>
                    <div style="text-align: right;">
                        <div class="t-muted" style="font-size: 0.75em;">Вы получите</div>
                        <span class="ui-price ui-price--donate"><Icon name="gem" />{fmt(win.sell)}</span>
                    </div>
                </div>
            </div>
            <div class="ui-modal__foot">
                <button class="ui-btn ui-btn--ghost" type="button" on:click={onCancel}>Отмена</button>
                <button class="ui-btn ui-btn--danger" type="button" on:click={next}>Продолжить</button>
            </div>
        </div>
    {:else}
        <div class="ui-modal" role="alertdialog" aria-label="Подтверждение продажи">
            <div class="ui-modal__icon ui-modal__icon--danger"><Icon name="triangle-alert" /></div>
            <div class="ui-modal__step t-overline">Шаг 2 из 2 · подтверждение</div>
            <h2 class="ui-modal__title">Точно продать за {fmt(win.sell)} UZC?</h2>
            <div class="ui-modal__body {r.cls}">
                <p>Вы продаёте <b style="color: var(--r);">{itemTitle(win)}</b> за <b style="color: var(--donate);">{fmt(win.sell)} UZC</b>.</p>
            </div>
            <div class="ui-modal__foot">
                <button class="ui-btn ui-btn--secondary" type="button" on:click={back}>Назад</button>
                <button class="ui-btn ui-btn--danger ui-countdown" type="button" disabled={left > 0} on:click={confirm}>
                    <span>Продать</span>
                    {#if left > 0}<span class="ui-countdown__num">({left})</span>{/if}
                    <span class="ui-countdown__bar" bind:this={bar} style="display: {left > 0 ? 'block' : 'none'};"></span>
                </button>
            </div>
        </div>
    {/if}
</div>
