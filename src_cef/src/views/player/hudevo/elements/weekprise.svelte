<script>
    // HUD · недельная награда при входе (hud.award из player/auth.js: {desc, type, itemId, data, image, time}). Стиль .hd-an.
    import { addListernEvent } from 'api/functions';
    import { fly } from 'svelte/transition';
    import { getPngUrl, getTimeFromMinsText } from "@/views/player/menu/elements/rewardslist/elements/data";

    let award = {}
    let visible = false;
    let imgOk = true;
    addListernEvent ("hud.award", (_visible, _award) => {
        if (_visible) {
            award = JSON.parse(_award)
            imgOk = true;
        }
        visible = _visible;
    });
    const src = (a) => { try { return getPngUrl (a) || ""; } catch (e) { return ""; } }
</script>
{#if visible}
    <div class="srv-ui hd hd-an is-donate" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
        <span class="an__a">{#if src(award) && imgOk}<img src={src(award)} alt="" on:error={() => imgOk = false}>{:else}<i class="ic ic-lg ic-gift" aria-hidden="true"></i>{/if}</span>
        <div class="an__b">
            <span class="an__tag">Недельная награда</span>
            <div class="an__t">Отыграй 70 часов за неделю — получи приз</div>
            <div class="an__s">{award.desc || ""}</div>
            {#if award.time > 0}<div class="an__f">Осталось {getTimeFromMinsText (award.time)} · Меню → Награды → Ежедневные</div>{/if}
        </div>
    </div>
{/if}
