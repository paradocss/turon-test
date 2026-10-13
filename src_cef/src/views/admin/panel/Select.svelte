<script>
    // Обёртка над выпадающим списком дизайн-системы (SrvDropdown). API прежнее: value, options [{ value, label, sub?, off? }],
    // placeholder, width, class. Нативный <select> во встроенном браузере RAGE не раскрывается.
    import SrvDropdown from '@/ui/ds/SrvDropdown.svelte';
    export let value;
    export let options = [];
    export let placeholder = 'Выберите…';
    export let width = '';
    export let disabled = false;
    let className = '';
    export { className as class };
</script>

<SrvDropdown bind:value {options} {placeholder} {width} {disabled} class={className} on:change />
