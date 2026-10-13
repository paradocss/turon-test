<script>
    import { TimeFormat } from 'api/moment'
    import { serverDateTime } from 'store/server'
    import { isInputToggled, isWaterMark, isPlayer, isHelp, isPhone } from 'store/hud'
    import keys from 'store/keys'
    import keysName from 'json/keys.js'
    import { keyLabel } from '../keyLabel.js'
    import { charFractionID, charOrganizationID, charSim } from 'store/chars'

    export let SafeSone;

    let isWorld = true;
    window.hudStore.isWorld = (value) => isWorld = value;

    let direction = "NE";
    window.hudStore.direction = (value) => direction = value;

    let greenZone = false;
    window.hudStore.greenZone = (value) => greenZone = value;

    let street = "";
    window.hudStore.street = (value) => street = value;

    let area = "";
    window.hudStore.area = (value) => area = value;

    let micIcon = "hud__icon-micoff";

    let microphone = 0;
    window.hudStore.microphone = (value) => {
        microphone = value;
        UpdateMicrophoneIcon ();
    }

    let isMute = false;
    window.hudStore.isMute = (value) => {
        isMute = value;
        UpdateMicrophoneIcon ();
    }

    const UpdateMicrophoneIcon = () => {
        if (isMute) micIcon = "hud__icon-micmute";
        else if (microphone) micIcon = "hud__icon-micon";
        else micIcon = "hud__icon-micoff";
    }

    
    let polygon = 0;
    window.hudStore.polygon = (value) => polygon = value;

    let radio = 0;
    window.hudStore.radio = (value) => radio = value;

    
    // ID и онлайн — в playerinfo (справа сверху), здесь window.serverStore не перехватываем

    const getOnlineName = (online) => {
        if(online <= 99)
            return "Низкий";
        else if(online <= 499)
            return "Средний";

        return "Высокий";
    }
    $: hasSim = $charSim !== undefined && $charSim !== null && Number($charSim) > 0;
</script>

<!-- Макет Hud.dc.html: снизу слева справа от радара — улица/район, время, ряд значков (только индикаторы) -->
<div class="srv-ui hd hd-bl">
    {#if isWorld}
        <div class="pl inf__r" title={`${street} · ${area}`}>
            <span class="inf__i num">{direction}</span>
            <div style="min-width: 0;"><div class="inf__t ell">{street || "—"}</div><div class="inf__s ell">{area}</div></div>
        </div>
    {/if}
    {#if $isPlayer}
        <div class="pl inf__r"><span class="inf__i"><i class="ic ic-sm ic-clock-3" aria-hidden="true"></i></span><div><div class="inf__t num">{TimeFormat ($serverDateTime, "H:mm")}</div><div class="inf__s">{TimeFormat ($serverDateTime, "DD.MM.YYYY")}</div></div></div>
    {/if}
    <div class="ib" role="toolbar" aria-label="Значки">
        <span class="ibt" class:is-talk={microphone && !isMute} class:is-off={!microphone && !isMute} class:is-mute={isMute} title={isMute ? "Голосовой чат заблокирован администратором" : microphone ? "Микрофон включён" : "Микрофон выключен"}>
            {#if microphone && !isMute}<span class="eq" class:is-anim={polygon} aria-hidden="true"><i></i><i></i><i></i></span>{:else}<i class="ic ic-mic-off" aria-hidden="true"></i>{/if}
            {#if isMute}<span class="cap is-red">мут</span>{/if}
            <span class="k" class:is-none={!keyLabel($keys[36])}>{keyLabel($keys[36]) || "—"}</span>
        </span>
        {#if $isHelp}
            <span class="ibt" title="Главное меню"><i class="ic ic-sliders-horizontal" aria-hidden="true"></i><span class="k" class:is-none={!keyLabel($keys[63])}>{keyLabel($keys[63]) || "—"}</span></span>
            <span class="ibt" class:is-dim={!hasSim} class:is-on={$isPhone} title={hasSim ? "Телефон" : "Телефон — нет SIM-карты"}><i class="ic ic-smartphone" aria-hidden="true"></i>{#if !hasSim}<span class="cap">нет SIM</span>{/if}<span class="k" class:is-none={!keyLabel($keys[30])}>{keyLabel($keys[30]) || "—"}</span></span>
            <span class="ibt" title="Инвентарь"><i class="ic ic-package" aria-hidden="true"></i><span class="k" class:is-none={!keyLabel($keys[12])}>{keyLabel($keys[12]) || "—"}</span></span>
            <span class="ibt" title="Магазин"><i class="ic ic-shopping-bag" aria-hidden="true"></i><span class="k" class:is-none={!keyLabel($keys[21])}>{keyLabel($keys[21]) || "—"}</span></span>
        {/if}
        <!-- рация последней: без фракции ряд не сдвигается -->
        {#if $charFractionID > 0 || $charOrganizationID > 0}
            <span class="ibt is-fac" class:is-talk={radio && !isMute} title="Рация фракции"><i class="ic ic-megaphone" aria-hidden="true"></i><span class="k" class:is-none={!keyLabel($keys[50])}>{keyLabel($keys[50]) || "—"}</span></span>
        {/if}
    </div>
    {#if greenZone}
        <div class="gz" style="margin-bottom: -{SafeSone.y}px"><span class="gz__i"><i class="ic ic-sm ic-shield-check" aria-hidden="true"></i></span><b>Вы в зелёной зоне</b><span>Стрельба и драки запрещены</span></div>
    {/if}
</div>