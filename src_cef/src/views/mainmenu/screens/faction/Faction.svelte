<script>
    // Вкладка «Фракция» главного меню: фракция или организация игрока (fapi.js), подразделы — экраны по макетам.
    import '../../menu.gen.css';
    import '../../screens.gen.css';
    import { createEventDispatcher } from 'svelte';
    import { charFractionID, charOrganizationID } from 'store/chars';
    import FactionHome from './FactionHome.svelte';
    import FactionMembers from './FactionMembers.svelte';
    import FactionSquads from './FactionSquads.svelte';
    import FactionTasks from './FactionTasks.svelte';
    import FactionGarage from './FactionGarage.svelte';
    import FactionArmory from './FactionArmory.svelte';

    export let sub = "home";
    const dispatch = createEventDispatcher();
    const SCREENS = { home: FactionHome, members: FactionMembers, squads: FactionSquads, tasks: FactionTasks, garage: FactionGarage, armory: FactionArmory };
    $: g = $charFractionID > 0 ? "frac" : ($charOrganizationID > 0 ? "org" : null);
</script>

{#if !g}
    <div class="mm-scr mm-scr--FactionHome">
        <div class="win-body" style="flex-direction: column; align-items: center; justify-content: center;">
            <div class="ui-empty"><div class="ui-empty__art"><i class="ic ic-xl ic-flag" aria-hidden="true"></i></div><p class="ui-empty__title">Вы не состоите во фракции</p><p class="ui-empty__text">Вкладка открывается после вступления во фракцию или организацию. Узнать о наборе можно у лидеров фракций.</p></div>
        </div>
    </div>
{:else if SCREENS[sub]}
    {#key g + sub}<svelte:component this={SCREENS[sub]} {g} on:sub={(e) => dispatch("sub", e.detail)} />{/key}
{/if}
