<script>
    import { selectType, settings } from './store.js';
    import List from './list/index.svelte';

    import Create from './create/index.svelte';
    import Spawn from './spawn/index.svelte';
    import Buy from './buy/index.svelte';
    import PopupSelectPers from '../select/index.svelte';

    // Выбор места появления и покупка слота — теперь внутри карточек слотов (list/index.svelte)
    const Views = {
        [settings.create]: Create,
    }
</script>

<!-- <PopupSelectPers /> -->
<List />

{#if Views[$selectType]}
    <!-- Редактор внешности пока в старом оформлении: его стили вложены в #newauthentication (main.sass) -->
    <div id="newauthentication" class="cs-legacy"><div class="newauthentification__characters"><div class="cs-legacy__gap"></div><svelte:component this={Views[$selectType]} /></div></div>
{/if}