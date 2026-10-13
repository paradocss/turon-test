<script>
    // Числовое поле: type=text + фильтр цифр (колесо мыши значение не меняет, стрелок нет).
    // value — строка или число; min/max подсвечивают выход за диапазон (is-invalid), но не блокируют ввод.
    export let value = '';
    export let min = null;
    export let max = null;
    export let maxlength = 9;
    export let width = '';
    export let placeholder = '';
    export let disabled = false;
    export let label = '';
    let className = '';
    export { className as class };

    $: n = parseInt(value, 10);
    $: invalid = String(value) !== '' && ((min !== null && !(n >= min)) || (max !== null && !(n <= max)));

    const onInput = (e) => {
        const v = e.target.value.replace(/[^0-9]/g, '').slice(0, maxlength);
        if (v !== e.target.value) e.target.value = v;
        value = v;
    };
</script>

<input class="ain ain--num {className}" class:is-invalid={invalid} type="text" inputmode="numeric" autocomplete="off"
       {placeholder} {disabled} {maxlength} aria-label={label || placeholder} title={label}
       style={width ? `width:${width}` : ''} value={value} on:input={onInput} on:keydown />
