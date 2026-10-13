<script>
    import { onMount } from 'svelte';
    import { executeClient } from 'api/rage';
    import Icon from '@/ui/ds/Icon.svelte';
    import { init, state, local, action, localToggle, request } from '../store';

    onMount(() => {
        request('state');
        executeClient('client.adminpanel.getLocal');
    });

    const accOf = (cmd) => ($init && $init.access && $init.access[cmd]) || { ok: false, min: 9 };
    const lockText = (a) => a.min < 0 ? 'Только директор' : `с ${a.min} ур.`;

    // noclip и esp — локальные режимы клиента (как F8 / F12); agm/hideme/hidenick — серверные действия
    $: toggles = [
        { cmd: 'noclip', label: 'Полёт / NoClip', desc: 'Тот же режим, что на F8 (FlyCam)', icon: 'navigation', key: 'F8', on: !!$local.noclip, go: () => localToggle('noclip') },
        { cmd: 'agm', label: 'Бессмертие', desc: 'Админ-годмод: урон не проходит', icon: 'shield', key: '', on: !!$state.agm, go: () => action('agm') },
        { cmd: 'hideme', label: 'Невидимость', desc: 'Скрывает вас от /tp, /metp и списков у младших администраторов', icon: 'eye-off', key: '', on: !!$state.hideme, go: () => action('hideme') },
        { cmd: 'hidenick', label: 'Скрыть ник', desc: 'Ник над головой не отображается', icon: 'ghost', key: '', on: !!$state.hidenick, go: () => action('hidenick') },
    ].map(t => ({ ...t, a: accOf(t.cmd) }));
    $: onCount = toggles.filter(t => t.on && t.a.ok).length;
    $: espAcc = accOf('esp');

    const espModes = [
        { v: 0, n: 'Выкл' },
        { v: 1, n: 'Игроки' },
        { v: 2, n: 'Транспорт' },
        { v: 3, n: 'Игроки и транспорт' },
        { v: 4, n: 'Мебель и предметы' },
    ];
</script>

<div class="amain">
    <section class="acol is-grow" style="max-width: calc(48 * var(--srv-rem))">
        <div class="box">
            <div class="box__h"><Icon name="sliders-horizontal" /><span>Режимы администратора</span><span class="agrow"></span><span class="box__note">Включено: {onCount}</span></div>
            {#each toggles as t}
                <button class="tg" class:is-on={t.on && t.a.ok} type="button" role="switch" aria-checked={t.on ? 'true' : 'false'}
                        disabled={!t.a.ok} data-cmd={t.cmd} data-denied={t.a.ok ? null : '1'}
                        title={!t.a.ok ? (t.a.min < 0 ? 'Только для директора' : `Требуется ${t.a.min} уровень администратора`) : ''}
                        on:click={t.go}>
                    <span class="tg__ic"><Icon name={t.icon} /></span>
                    <span class="agrow"><span class="tg__t">{t.label}</span><span class="tg__d">{t.desc}</span></span>
                    {#if !t.a.ok}<span class="abtn__lock" class:abtn__lock--dir={t.a.min < 0}><Icon name={t.a.min < 0 ? 'crown' : 'lock'} />{lockText(t.a)}</span>{/if}
                    {#if t.key}<span class="ui-kbd">{t.key}</span>{/if}
                    <span class="tg__cmd amono">{t.cmd}</span>
                    <span class="tg__sw"></span>
                </button>
            {/each}
        </div>
        <div class="box">
            <div class="box__h"><Icon name="eye" /><span>ESP — подсветка объектов</span><span class="agrow"></span><span class="ui-kbd">F12</span>
                {#if !espAcc.ok}<span class="abtn__lock" class:abtn__lock--dir={espAcc.min < 0}><Icon name={espAcc.min < 0 ? 'crown' : 'lock'} />{lockText(espAcc)}</span>{/if}
            </div>
            <div class="ui-seg aseg aseg--fill aseg--tall">
                {#each espModes as m}
                    <button class="ui-seg__item" class:is-selected={$local.esp === m.v} type="button" disabled={!espAcc.ok}
                            data-cmd="esp" data-denied={espAcc.ok ? null : '1'} on:click={() => localToggle('esp', m.v)}>{m.n}</button>
                {/each}
            </div>
            <div class="ahint" style="margin-top: calc(0.5 * var(--srv-rem))">Тот же режим, что на F12.</div>
        </div>
    </section>
    <section class="acol" style="width: calc(22 * var(--srv-rem)); flex: none">
        <div class="box">
            <div class="box__h"><Icon name="keyboard" /><span>Управление NoClip</span></div>
            <div class="keys">
                <span><span class="ui-kbd">W</span><span class="ui-kbd">A</span><span class="ui-kbd">S</span><span class="ui-kbd">D</span></span><span>движение</span>
                <span><span class="ui-kbd">Space</span> / <span class="ui-kbd">Ctrl</span></span><span>вверх / вниз</span>
                <span><span class="ui-kbd">ЛКМ</span></span><span>быстрее, пока зажата</span>
                <span><span class="ui-kbd">F8</span></span><span>включить / выключить</span>
            </div>
        </div>
        <div class="box">
            <div class="box__h"><Icon name="info" /><span>Важно</span></div>
            <ul class="alist">
                <li>Режимы действуют только на вас.</li>
                <li>У бессмертия, невидимости и скрытия ника горячих клавиш нет — только здесь.</li>
            </ul>
        </div>
    </section>
</div>
