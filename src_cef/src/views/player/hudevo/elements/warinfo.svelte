<script>
    // HUD · забита война за влияние (hud.war.info из table/war.js). Стиль .hd-an.
    import { fly } from 'svelte/transition';
    import { addListernEvent } from "api/functions";
    import { typeBattle, composition, weaponsCategory } from '@/popups/war/data'

    let visible = false;
    let isAttack = false;
    let mapName = "";
    let selectTypeBattle = 0;
    let time = "";
    let selectComposition = 0;
    let selectWeaponsCategory = 0;
    addListernEvent ("hud.war.info", (_visible, _isAttack, _mapName, _selectTypeBattle, _time, _selectComposition, _selectWeaponsCategory) => {
        if (_visible) {
            isAttack = _isAttack;
            mapName = _mapName;
            selectTypeBattle = _selectTypeBattle;
            time = _time;
            selectComposition = _selectComposition;
            selectWeaponsCategory = _selectWeaponsCategory;
        }
        visible = _visible;
    });
</script>

{#if visible}
<div class="srv-ui hd hd-an is-danger" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
    <span class="an__a"><i class="ic ic-lg ic-flag" aria-hidden="true"></i></span>
    <div class="an__b">
        <span class="an__tag">Война за влияние</span>
        <div class="an__t">{isAttack ? 'Вы забили войну' : 'Вам забили войну'}</div>
        <div class="an__kv">
            {#if mapName && mapName.length > 1}<span>Зона: <b>{mapName}</b></span>{/if}
            <span>Тип: <b>{typeBattle[selectTypeBattle]}</b></span>
            <span>Время: <b>{time}</b></span>
            <span>Состав: <b>{selectComposition == -1 ? composition [0] : composition [selectComposition]}</b></span>
            <span>Оружие: <b>{weaponsCategory [selectWeaponsCategory]}</b></span>
        </div>
    </div>
</div>
{/if}
