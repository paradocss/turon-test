<script>
    // HUD · подсказки клавиш слева (макет Hud.dc.html). Неназначенная клавиша — прочерк «—» в пунктирной рамке.
    // Скрыть подсказки — Настройки → Интерфейс → «Подсказки клавиш» (HudKey → isHelp), отдельной клавиши нет.
    import { translateText } from 'lang'
    import { charIsPet } from 'store/chars'
    import { fly } from 'svelte/transition';
    import { isHelp } from 'store/hud'
    import keys from 'store/keys'
    import { keyLabel } from '../keyLabel.js'

    let isHint = false;
    window.hudStore.isHint = (value) => isHint = value;

    let HideHelp = false;
    window.hudStore.HideHelp = (value) => HideHelp = value;

    // [индекс бинда, подпись]
    const ROWS = [[8, 'Анимации'], [43, 'Биндер'], [45, 'Указать пальцем'], [27, 'Скрыть HUD'], [49, 'Скрыть уведомление']];
</script>
{#if !$charIsPet && $isHelp && !HideHelp}
    <div class="srv-ui hd hd-keys" in:fly={{ x: -50, duration: 500 }} out:fly={{ x: -50, duration: 250 }}>
        {#each ROWS as r}
            <div class="pl kr" title={keyLabel($keys[r[0]]) ? "" : "Клавиша не назначена — Настройки → Клавиши"}><span class="k" class:is-none={!keyLabel($keys[r[0]])}>{keyLabel($keys[r[0]]) || "—"}</span><span>{translateText('player2', r[1])}</span></div>
        {/each}
        <div class="kr kr--foot">Скрыть подсказки — Настройки → Интерфейс</div>
    </div>
{/if}
