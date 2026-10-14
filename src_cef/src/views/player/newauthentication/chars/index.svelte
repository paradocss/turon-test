<script>
    import { translateText } from 'lang'
    import {executeClient, executeClientAsync} from 'api/rage'
	import Chars from './chars.svelte';
	import Merger from './merger/index.svelte';
    import { isInput } from '@/views/player/newauthentication/store.js';
    import { accountRedbucks } from 'store/account'
    import { format } from 'api/formatter'
    import { accountLogin } from 'store/account'
    import { selectType, settings } from './store.js';
    import '@/ui/ds/tokens.css';
    import './chars-icons.css';
    import './chars-ds.scss';
    import logoUrl from '@/ui/ds/brand/logo.svg';
	//import Registration from './registration/index.svelte';
    let PagesSorted = ["Chars"];

    const Views = {
        Chars,
        Merger,
    }

    let SelectViews = "Chars";


    let isMerger = true;

    const SetMerger = (toggled) => {
        isMerger = toggled;
    }

    const OnSelectViews = (view) => {
        if (!isMerger) 
            return;
        if ($isInput)
            return;
        if (SelectViews === view)
            return;
        
        SelectViews = view;
    }

    function onClickQ() {
        if (!isMerger) 
            return;
        let index = PagesSorted.findIndex (p => p === SelectViews)
        
        if(--index >= 0) {
            SelectViews = PagesSorted [index];
        }
    }

    function onClickE() {
        if (!isMerger) 
            return;
        let index = PagesSorted.findIndex (p => p === SelectViews)

        if (++index < PagesSorted.length) {
            SelectViews = PagesSorted [index];
        }
    }
    
    const onKeyUp = (event) => {
        if (!isMerger) 
            return;
        if ($isInput)
            return;
        const { keyCode } = event;
        
        if(keyCode == 81) {
            onClickQ ();
        } else if(keyCode == 69) { 
            onClickE ();
        }
    }

    const MouseUse = (toggled) => {
        executeClient ("client.camera.toggled", toggled);
    }

    let isMergerToggled = false;
    executeClientAsync("isMerger").then((result) => {
        isMergerToggled = result;
        if (isMergerToggled)
            PagesSorted = ["Chars", "Merger"];
        else
            PagesSorted = ["Chars"];
    });
</script>
<svelte:window on:keyup={onKeyUp} />

<!-- Шапка по макету CharSelect.dc.html; старые вкладки Q/E «Новости / Авторизация» убраны (новостей RedAge нет) -->
<div class="srv-ui cs-ds" class:is-create={$selectType === settings.create}>
    <div class="top" on:mouseenter={() => MouseUse (false)} on:mouseleave={() => MouseUse (true)}>
        <img src={logoUrl} alt="TURON UZ RP">
        <span class="top__t">{SelectViews === "Merger" ? 'Перенос персонажей' : $selectType === settings.create ? 'Создание персонажа' : 'Выбор персонажа'}</span>
        {#if isMergerToggled}
            <button class="btn btn--ghost" type="button" on:click={() => OnSelectViews (SelectViews === "Merger" ? "Chars" : "Merger")}>{SelectViews === "Merger" ? '← К персонажам' : 'Перенести персонажей'}</button>
        {/if}
        <span class="top__acc"><span class="top__uzc"><i class="ic ic-sm ic-gem" aria-hidden="true"></i>{format("money", $accountRedbucks)} UZC</span><span>Аккаунт</span><b>{$accountLogin}</b></span>
    </div>
    <div class="newauthentification__characters">
        <svelte:component this={Views[SelectViews]} {SetMerger} {isMerger} />
    </div>
</div>
