<script>
    // Мини-профиль игрока (макет «Компонент · Мини-профиль игрока»): аватар-инициалы, ник, бейдж админа,
    // строка статуса и меты. Поля, которых нет в данных, просто не выводятся (деградация до одного ника).
    // status: "on" | "afk" | "off" | "" ; size: "sm" | "md" | "lg".
    import './srv-player-mini.scss';

    export let nick = '';
    export let pid = '';
    export let lvl = '';
    export let faction = '';
    export let status = '';
    export let afk = 0;
    export let seen = '';
    export let admin = 0;
    export let size = 'md';

    $: parts = String(nick || '?').split('_');
    $: ini = ((parts[0] || '?').charAt(0) + (parts[1] ? parts[1].charAt(0) : '')).toUpperCase();
    $: S = {
        on: ['on', 'в сети'],
        afk: ['afk', `АФК ${afk || 0} мин`],
        off: ['off', seen ? `не в сети · был ${seen}` : 'не в сети'],
    }[status] || null;
    $: meta = [
        pid !== '' && pid !== null && pid !== undefined ? `ID ${pid}` : '',
        lvl !== '' && lvl !== null && lvl !== undefined ? `ур. ${lvl}` : '',
        faction || '',
    ].filter(Boolean).join(' · ');
</script>

<div class="srv-pm srv-pm--{size}">
    <span class="srv-pm__av" aria-hidden="true">{ini}</span>
    <div class="srv-pm__main">
        <div class="srv-pm__top">
            <span class="srv-pm__nick" title={nick}>{nick}</span>
            {#if admin > 0}<span class="srv-pm__adm">A{admin}</span>{/if}
            <slot name="badges" />
        </div>
        {#if S || meta}
            <div class="srv-pm__meta">
                {#if S}<span class="srv-pm__dot srv-pm__dot--{S[0]}"></span><span class="srv-pm__st srv-pm__st--{S[0]}">{S[1]}</span>{/if}
                {#if meta}<span>{S ? '· ' : ''}{meta}</span>{/if}
            </div>
        {/if}
    </div>
</div>
