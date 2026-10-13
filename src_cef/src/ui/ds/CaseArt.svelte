<script>
    // Иллюстрация кейса (макет CaseArt.dc.html): картинка темы с режимом наложения screen.
    // Заполняет родителя (у родителя должны быть размеры); картинка чуть больше рамки, как в макете (112% × 116%).
    // name — название кейса (тема берётся из caseArt.js) или явно theme.
    import { CASE_ART, caseTheme } from './caseArt.js';

    export let name = "";
    export let theme = "";
    export let alt = "";

    $: t = theme || caseTheme(name)[0];
    $: src = CASE_ART[t] || CASE_ART.special;
</script>

<div class="srv-case-art">
    <img {src} alt={alt || name || "Кейс"} draggable="false" />
</div>

<style>
    .srv-case-art {
        position: relative;
        width: 100%;
        height: 100%;
        overflow: visible;
    }
    .srv-case-art img {
        position: absolute;
        left: -6%;
        top: -8%;
        width: 112%;
        height: 116%;
        object-fit: contain;
        mix-blend-mode: screen;
        pointer-events: none;
    }
</style>
