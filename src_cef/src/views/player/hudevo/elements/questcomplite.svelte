<script>
    // HUD · итог/награда (hud.info → window.missionComplite(title, desc, header, image)), 5 с. Стиль .hd-an.
    import { fly } from 'svelte/transition';

    let isOpened = false, title = "", desc = "", header = "", image = "", imgOk = true;
    let timerId = 0;

    window.missionComplite = (_title, _desc, _header, _image) => {
        title = String(_title || "");
        desc = String(_desc || "");
        header = String(_header || "");
        image = String(_image || "").replace(/^https?:\/\/cloud\.redage\.net\/cloud\//i, document.cloud);
        imgOk = true;
        isOpened = true;

        if (timerId != 0)
            clearTimeout (timerId);

        timerId = setTimeout(() => {
            isOpened = false;
            timerId = 0;
        }, 1000 * 5)
    }
    $: src = /^(https?|package):\/\//i.test(image) ? image : "";
</script>
{#if isOpened}
    <div class="srv-ui hd hd-an is-success" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
        <span class="an__a">{#if src && imgOk}<img {src} alt="" on:error={() => imgOk = false}>{:else}<i class="ic ic-lg ic-circle-check" aria-hidden="true"></i>{/if}</span>
        <div class="an__b">
            {#if header}<span class="an__tag">{header}</span>{/if}
            <div class="an__t">{title}</div>
            {#if desc}<div class="an__s">{desc}</div>{/if}
        </div>
    </div>
{/if}
