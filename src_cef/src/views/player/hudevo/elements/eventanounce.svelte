<script>
    // HUD · анонс события (AirDrop и др.) — hud.event(visible, subTitle, title, desc, image). Стиль .hd-an (hud-ds.scss).
    import { fly } from 'svelte/transition';
    import { addListernEvent } from "api/functions";

    let visible = false, subTitle, title, desc, image, imgOk = true;

    addListernEvent ("hud.event", (_visible, _subTitle, _title, _desc, _image) => {
        if (_visible) {
            subTitle = _subTitle;
            title = _title;
            desc = _desc;
            image = _image;
            imgOk = true;
        }
        visible = _visible;
    });
    // image может быть именем файла из cloud/events или заглушкой «png»
    $: src = image && /\.(png|jpe?g|webp)$/i.test(image) ? `${document.cloud}events/${image}` : "";
</script>
{#if visible}
    <div class="srv-ui hd hd-an is-warn" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
        <span class="an__a">{#if src && imgOk}<img {src} alt="" on:error={() => imgOk = false}>{:else}<i class="ic ic-lg ic-megaphone" aria-hidden="true"></i>{/if}</span>
        <div class="an__b">
            {#if subTitle}<span class="an__tag">{subTitle}</span>{/if}
            <div class="an__t">{title}</div>
            {#if desc}<div class="an__s">{desc}</div>{/if}
        </div>
    </div>
{/if}
