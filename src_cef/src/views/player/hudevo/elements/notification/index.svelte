<script>
    // HUD · уведомления (макет Hud.dc.html): справа, под колонкой балансов/задания. Количество — настройка
    // «Уведомлений на экране» (notifCount, 1–5), остальные — «ещё N». Вне #hudevo: видны и при скрытом HUD (F5).
    // Данные — window.notification(json [{type information|error|success, elements, timeout, percent}]) из src_client/player/hud.js.
    import { fly } from 'svelte/transition';
    import './main.sass';
    import { format } from 'api/formatter'
    import { storeSettings } from 'store/settings'
    import { executeClient } from 'api/rage'
    import { isPhone } from 'store/hud'

    let notifications = [];

    window.notification = (json) => {
        if (json) {
            json = JSON.parse(json);
            for (let i = 0; i < json.length; i++) {
                if (typeof json [i] === "object")
                    json [i].text = format("parse", json [i].text);
            }
        }
        notifications = json || [];
    }

    window.notificationAdd = (type, _, msg, time) => {
        executeClient ("notify", type, _, msg, time);
    }

    const onDelete = (index) => {
        executeClient ("notifyClear", index);
    }

    export let night;

    const KIND = {
        success: ["var(--success)", "circle-check"],
        error: ["var(--danger)", "triangle-alert"],
        information: ["var(--info)", "info"],
    };
    const kind = (t) => KIND[t] || KIND.information;
    $: limit = Math.max(1, Math.min(5, Number($storeSettings.notifCount) || 2));
    $: more = Math.max(0, notifications.length - limit);
</script>

{#if notifications.length > 0}
    <div class="srv-ui hd hd-nts" class:night={night} class:is-phone={$isPhone} aria-live="polite">
        {#each notifications.slice(0, limit) as n, index (index)}
            <div class="pl nt" style="--nc: {kind(n.type)[0]};" role="status" in:fly={{ x: 50, duration: 350 }} out:fly={{ x: 50, duration: 250 }}>
                <span class="nt__i"><i class="ic ic-sm ic-{kind(n.type)[1]}" aria-hidden="true"></i></span>
                <div class="nt__x">{@html n.elements}</div>
                <span class="nt__bar"><i style="width: {n.percent}%; transition-duration: {n.percent === 0 ? n.timeout : 0}ms;"></i></span>
            </div>
        {/each}
        {#if more > 0}<span class="more">ещё {more}</span>{/if}
    </div>
{/if}
