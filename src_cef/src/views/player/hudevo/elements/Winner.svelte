<script>
    // HUD · баннер редкого выигрыша из кейса (макет Hud.dc.html, «jp»): сверху по центру, 5 с.
    // window.updateWin(title «<приз> из <кейс>!», name, image, desc = ник игрока) ← client.roullete.updateWin (Chars.Repository.SupperWin).
    import { fly } from 'svelte/transition';
    let isOpened = false, title = "", name = "", image = "", desc = "";
    let timerId = 0;
    let imgOk = true;

    window.updateWin = (_title, _name, _image, _desc) => {
        title = String(_title || "");
        name = String(_name || "");
        image = String(_image || "");
        desc = String(_desc || "");
        imgOk = true;
        isOpened = true;
        if (timerId != 0) clearTimeout(timerId);
        timerId = setTimeout(() => { isOpened = false; timerId = 0; }, 1000 * 5);
    }
</script>
{#if isOpened}
    <div class="srv-ui hd hd-jp r-legendary" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
        <span class="jp__a">{#if image && imgOk}<img src={`${document.cloud}img/roulette/${image}.png`} alt="" on:error={() => imgOk = false}>{:else}<i class="ic ic-lg ic-gift" aria-hidden="true"></i>{/if}</span>
        <div style="flex: 1; min-width: 0;">
            <span class="jp__tag">Редкий выигрыш</span>
            <div class="jp__t"><span>{desc} выбил </span><em>{title}</em></div>
            <div class="jp__s">только что</div>
        </div>
        <i class="ic ic-lg ic-sparkles" aria-hidden="true" style="color: var(--r, #ff5a63);"></i>
    </div>
{/if}
