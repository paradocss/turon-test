<script>
    // Табличка номера РУз: регион | номер | флаг UZ. Белый фон, чёрный шрифт.
    // size: "s" (списки), "m" (карточки), "l" (окно номеров). number — без пробелов (01D899RB / 01899UZB);
    // не по формату (служебный транспорт, старые номера) — показывается одной группой без региона.
    import { parsePlate, normalizePlate } from '@/ui/ds/plate.js';

    export let number = "";
    export let size = "m";
    // Переопределение текста (анимация прокрутки): показывается вместо разбора number
    export let region = null;
    export let main = null;
    let cls = "";
    export { cls as class };

    $: parsed = parsePlate(number);
    $: showRegion = region != null ? region : (parsed ? parsed.region : "");
    $: showMain = main != null ? main : (parsed ? parsed.main : normalizePlate(number));
</script>

<span class="pl-plate pl-plate--{size} {cls}" title={showRegion ? `${showRegion} ${showMain}` : showMain}>
    {#if showRegion}<span class="pl-plate__region">{showRegion}</span>{/if}
    <span class="pl-plate__main">{showMain}</span>
    <span class="pl-plate__flag" aria-label="UZ">
        <span class="pl-plate__stripes"><i></i><i></i><i></i></span>
        <span class="pl-plate__uz">UZ</span>
    </span>
</span>
