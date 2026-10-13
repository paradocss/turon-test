<script>
    // Верхний слой экрана кейсов: шансы, двойное подтверждение продажи, «Продать всё?»
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt, pct, plural } from '@/ui/ds/fmt.js';
    import { state, items, sell, rarity, toast } from '../store.js';
    import { modal, closeModal } from '../nav.js';
    import { sortItems, itemTitle } from '../util.js';
    import DoubleConfirm from './DoubleConfirm.svelte';

    $: m = $modal;
    $: oddsCase = m && m.type === "odds" && $state ? $state.cases.find(c => c.id === m.caseId) : null;
    $: oddsList = m && m.type === "odds" ? sortItems($items[m.caseId]) : [];

    const confirmSell = () => {
        const { win, onDone } = m;
        sell(win.id, true);
        closeModal();
        toast("success", "Продано", `${itemTitle(win)} · +${fmt(win.sell)} UZC`);
        if (onDone) onDone();
    };
    const confirmAll = () => {
        const { onDone } = m;
        sell("all", false);
        closeModal();
        if (onDone) onDone();
    };
    const overlayClick = (e) => { if (e.target === e.currentTarget) closeModal(); };
</script>

{#if m && m.type === "odds"}
    <div class="ui-overlay" style="z-index: var(--z-modal);" on:click={overlayClick}>
        <div class="ui-modal cs-odds" role="dialog">
            <div class="ui-modal__head">
                <h2 class="ui-modal__title" style="font-size: 1.25em;">Шансы{oddsCase ? ` · «${oddsCase.name}»` : ""}</h2>
                <button class="ui-btn ui-btn--ghost ui-btn--icon ui-btn--s ui-modal__close" type="button" aria-label="Закрыть" on:click={closeModal}><Icon name="x" /></button>
            </div>
            <div class="ui-modal__body">
                <table class="ui-table">
                    <thead><tr><th>Предмет</th><th>Редкость</th><th class="is-num">Шанс</th><th class="is-num">Продажа</th></tr></thead>
                    <tbody>
                        {#each oddsList as i (i.index)}
                            <tr class={rarity(i.rarity).cls}>
                                <td class="t-clamp" title={i.name}><span class="cs-sw"></span>{i.name}</td>
                                <td style="color: var(--r);">{rarity(i.rarity).name}</td>
                                <td class="is-num">{pct(i.chance)}</td>
                                <td class="is-num t-secondary">{i.sell > 0 ? fmt(i.sell) + " UZC" : "только забрать"}</td>
                            </tr>
                        {/each}
                    </tbody>
                </table>
                {#if oddsCase && oddsCase.pityEvery > 0}
                    <p class="t-muted" style="font-size: 0.75em; margin-top: 0.75em;">
                        Гарант: если за {oddsCase.pityEvery} {plural(oddsCase.pityEvery, "открытие", "открытия", "открытий")} подряд не выпала {rarity(oddsCase.pityRarity).low} редкость,
                        следующее открытие даёт приз этой редкости или выше. Счётчик свой для каждого кейса.
                    </p>
                {/if}
            </div>
            <div class="ui-modal__foot"><button class="ui-btn ui-btn--primary" type="button" on:click={closeModal}>Понятно</button></div>
        </div>
    </div>
{:else if m && m.type === "sell"}
    <DoubleConfirm win={m.win} onConfirm={confirmSell} onCancel={closeModal} />
{:else if m && m.type === "sellAll"}
    <div class="ui-overlay" style="z-index: var(--z-modal);">
        <div class="ui-modal" role="alertdialog">
            <div class="ui-modal__icon ui-modal__icon--danger"><Icon name="hand-coins" /></div>
            <h2 class="ui-modal__title" style="font-size: 1.25em;">Продать всё?</h2>
            <div class="ui-modal__body">
                <p>Будет продано {m.count} шт. за {fmt(m.sum)} UZC.{m.skipped ? ` Дорогие призы (${m.skipped}) и призы без цены продажи останутся в списке.` : " Призы без цены продажи останутся в списке."}</p>
            </div>
            <div class="ui-modal__foot">
                <button class="ui-btn ui-btn--ghost" type="button" on:click={closeModal}>Отмена</button>
                <button class="ui-btn ui-btn--danger" type="button" on:click={confirmAll}>Продать за {fmt(m.sum)} UZC</button>
            </div>
        </div>
    </div>
{/if}
