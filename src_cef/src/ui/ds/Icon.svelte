<script>
    // Иконка Lucide из дизайн-системы (без lucide-svelte): <Icon name="gem" size="sm" />
    // size: "" (24px → 1.5rem) | "sm" | "md" | "lg"; цвет — currentColor.
    import { ICONS, ALIASES } from './icons.js';
    export let name = "";
    export let size = "";
    let cls = "";
    export { cls as class };

    $: shapes = ICONS[name] || ICONS[ALIASES[name]] || [];
</script>

<svg class="ui-icon {size ? 'ui-icon--' + size : ''} {cls}" viewBox="0 0 24 24" fill="none" stroke="currentColor"
     stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
    {#each shapes as s}
        {#if s[0] === 'path'}<path {...s[1]} />
        {:else if s[0] === 'circle'}<circle {...s[1]} />
        {:else if s[0] === 'rect'}<rect {...s[1]} />
        {:else if s[0] === 'line'}<line {...s[1]} />
        {:else if s[0] === 'polyline'}<polyline {...s[1]} />{/if}
    {/each}
</svg>
