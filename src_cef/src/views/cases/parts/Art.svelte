<script>
    // Кейс (kind="case") — иллюстрация из макета Claude Design (ui/ds/CaseArt.svelte, тема по названию кейса).
    // Предмет — картинка из облака (img/roulette/<image>.png) с заглушкой-иконкой, если картинки нет.
    import Icon from '@/ui/ds/Icon.svelte';
    import CaseArt from '@/ui/ds/CaseArt.svelte';
    import { img } from '../store.js';
    export let image = "";
    export let alt = "";
    export let icon = "gift";
    export let kind = "";   // "case" — тень под кейсом
    let cls = "";
    export { cls as class };

    let failed = false;
    $: src = img(image);
    $: src, failed = false;
</script>

<div class="cs-art {kind ? 'cs-art--' + kind : ''} {cls}" title={alt}>
    {#if kind === "case"}
        <CaseArt name={alt} />
    {:else if src && !failed}
        <img {src} {alt} draggable="false" on:error={() => failed = true} />
    {:else}
        <Icon name={icon} />
    {/if}
</div>
