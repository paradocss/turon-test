<script>
    // HUD · справа сверху (макет Hud.dc.html): ID, онлайн, логотип, розыск, наличные / банк / UZC, оружие.
    // ID и онлайн — единственный владелец window.serverStore.serverPlayerId / serverOnline (раньше их перехватывал
    // и нижний блок placetime — в одном из мест всегда оставался 0). Изменение денег — «+N / −N» на 5 с, затем
    // плавный счётчик (CountUp), как в старом HUD.
    import { itemsInfo } from 'json/itemsInfo.js'
    import { serverDonatMultiplier } from 'store/server'
    import { charWanted, charMoney, charBankMoney } from 'store/chars'
    import { accountRedbucks } from 'store/account'
    import { isPlayer, isWaterMark } from 'store/hud'
    import { fly } from 'svelte/transition';
    import { format } from 'api/formatter'
    import CountUp from 'api/countup';
    import logoUrl from '@/ui/ds/brand/logo.svg';
    import { onMount } from 'svelte';
    export let SafeSone;

    let userData = {
        targetMoney: 0, changeMoney: 0, timerIdMoney: 0, Money: 0,
        targetBank: 0, changeBank: 0, timerIdBank: 0, Bank: 0,
    };

    onMount(() => {
        charMoney.subscribe(value => { if (userData.Money !== value) CounterUpdate("Money", value); });
        charBankMoney.subscribe(value => { if (userData.Bank !== value) CounterUpdate("Bank", value); });
    });

    const CounterUpdate = (args, value) => {
        if (userData["timerId" + args]) clearTimeout(userData["timerId" + args]);
        userData["change" + args] = userData[args] > value ? (0 - (userData[args] - value)) : (value - userData[args]);
        userData[args] = value;
        userData["timerId" + args] = setTimeout(() => {
            userData["timerId" + args] = 0;
            userData["change" + args] = 0;
            if (!userData["target" + args]) userData["target" + args] = new CountUp("target" + args, value);
            else userData["target" + args].update(value);
        }, !userData["target" + args] ? 0 : 5000);
    };

    let serverPlayerId = 0;
    window.serverStore.serverPlayerId = (value) => serverPlayerId = value;
    let serverOnline = 0;
    window.serverStore.serverOnline = (value) => serverOnline = value;
    let serverName = "";
    window.setServerName = (name) => serverName = name;

    let weaponItemId = 0;
    window.hudStore.weaponItemId = (value) => weaponItemId = value;
    let clipSize = 0;
    window.hudStore.clipSize = (value) => clipSize = value;
    let ammo = 0;
    window.hudStore.ammo = (value) => ammo = value;

    let isShow = false;
    let multiplier = 1;
    serverDonatMultiplier.subscribe(value => {
        multiplier = value;
        if (value > 1) { isShow = true; setTimeout(() => isShow = false, 1000 * 30); }
    });

    const STARS = 6;
    $: rb = Number($accountRedbucks) || 0;
    const nf = (n) => format("money", n);
</script>

<div class="srv-ui hd hd-tr">
    <div class="tr__row">
        <span class="pl chip" title="Ваш ID"><i class="ic ic-sm ic-user" aria-hidden="true"></i><span>ID</span><span class="num">{serverPlayerId}</span></span>
        {#if $isWaterMark}        <span class="pl chip" title="Игроков на сервере"><i class="ic ic-sm ic-users" aria-hidden="true"></i><span class="num">{nf(serverOnline)}</span><span>онлайн</span></span>{/if}
        <span class="pl logo"><img src={logoUrl} alt="TURON UZ RP" /></span>
    </div>

    {#if $charWanted > 0 && $isPlayer}
        <div class="pl wst" title={`Розыск: ${$charWanted} из ${STARS}`}>
            <b>Розыск</b>
            {#each Array(STARS) as _, i}<span class={i < $charWanted ? "on" : "off"} in:fly={{ y: 10, duration: 50 * i }}><i class="ic ic-sm ic-star" aria-hidden="true"></i></span>{/each}
        </div>
    {/if}

    <!-- «Деньги и персонаж» (HudStats → isPlayer): балансы скрываются; class:is-hidden, а не #if — CountUp держит элементы targetMoney/targetBank -->
    <div class="hd-bals" class:is-gone={!$isPlayer}>
    <div class="pl bal" title="Наличные">
        <span class="bal__v num" class:is-zero={!userData.Money} class:is-hidden={userData.changeMoney !== 0} style="color: var(--money);"><span id="targetMoney">0</span>&nbsp;$</span>
        {#if userData.changeMoney !== 0}<span class="bal__d num" in:fly={{ x: (userData.changeMoney > 0 ? -5 : 5), duration: 250 }} style="color: {userData.changeMoney > 0 ? 'var(--success)' : 'var(--danger)'};">{userData.changeMoney > 0 ? "+" : "−"}{nf(Math.abs(userData.changeMoney))}&nbsp;$</span>{/if}
        <span class="bal__i" style="background: var(--money-soft); color: var(--money);"><i class="ic ic-sm ic-banknote" aria-hidden="true"></i></span>
    </div>
    <div class="pl bal" title="Банковский счёт">
        <span class="bal__v num" class:is-zero={!userData.Bank} class:is-hidden={userData.changeBank !== 0}><span id="targetBank">0</span>&nbsp;$</span>
        {#if userData.changeBank !== 0}<span class="bal__d num" in:fly={{ x: 5, duration: 250 }} style="color: {userData.changeBank > 0 ? 'var(--success)' : 'var(--danger)'};">{userData.changeBank > 0 ? "+" : "−"}{nf(Math.abs(userData.changeBank))}&nbsp;$</span>{/if}
        <span class="bal__i" style="background: var(--info-soft); color: var(--text-primary);"><i class="ic ic-sm ic-landmark" aria-hidden="true"></i></span>
    </div>
    <div class="pl bal" title="Донат-валюта UZC">
        <span class="bal__v num" class:is-zero={!rb} style="color: var(--donate);">{nf(rb)}&nbsp;UZC</span>
        <span class="bal__i" style="background: var(--donate-soft); color: var(--donate);"><i class="ic ic-sm ic-gem" aria-hidden="true"></i></span>
    </div>

    </div>

    {#if ammo > 0 && $isPlayer}
        <div class="pl wpn" title={itemsInfo[weaponItemId] ? itemsInfo[weaponItemId].Name : ""}>
            <span class="wpn__img" style="background-image: url('{document.cloud}inventoryItems/items/{weaponItemId}.png')"></span>
            <span class="wpn__n ell">{itemsInfo[weaponItemId] ? itemsInfo[weaponItemId].Name : ""}</span>
            <span class="wpn__a num">{ammo}{#if clipSize > 0 && clipSize < 1000}<small>&nbsp;/ {clipSize}</small>{/if}</span>
        </div>
    {/if}

    {#if isShow}
        <div class="pl x-don" in:fly={{ x: -50, duration: 500 }} out:fly={{ x: 50, duration: 250 }}>Бонус к пополнению ×{multiplier}</div>
    {/if}
</div>
