<script>
    import { autohide } from '../access';
    import { createEventDispatcher } from 'svelte';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvPlayerMini from '@/ui/ds/SrvPlayerMini.svelte';
    import { init, players, card, selectedId, action, request, reportThread } from '../store';
    import { afterUpdate } from 'svelte';
    import { reportsData } from '@/views/player/reports/index';

    const dispatch = createEventDispatcher();

    let selectedRid = -1;
    let answer = '';

    $: reports = $reportsData || [];
    $: selected = reports.find(r => r.id === selectedRid) || null;
    $: myName = $init ? $init.name : '';
    $: mine = selected && selected.blocked && selected.blockedBy === myName;
    $: other = selected && selected.blocked && !mine;

    // Как в старом меню репортов: выбор свободного репорта сразу берёт его на вас
    // Лента диалога выбранного репорта (сервер ReportDialogs, живые сообщения — reportMsg)
    $: if (selectedRid >= 0 && (!$reportThread || $reportThread.rid !== selectedRid)) { reportThread.set(null); request('reportThread', { rid: selectedRid }); }
    $: msgs = $reportThread && $reportThread.rid === selectedRid ? $reportThread.msgs : null;
    const pad = (n) => String(n).padStart(2, '0');
    const hm = (s) => { const d = new Date(s); return isNaN(d) ? '' : pad(d.getHours()) + ':' + pad(d.getMinutes()); };
    let feedEl, lastLen = -1;
    afterUpdate(() => { const n = msgs ? msgs.length : 0; if (feedEl && n !== lastLen) { feedEl.scrollTop = feedEl.scrollHeight; lastLen = n; } });

    const take = (r) => {
        selectedRid = r.id;
        if (!r.blocked) action('report.take', { rid: r.id });
    };
    const takeSelected = () => {
        if (selected && !selected.blocked) action('report.take', { rid: selected.id });
    };
    const release = () => {
        if (!selected) return;
        action('report.take', { rid: selected.id });
    };
    const send = () => {
        if (!selected || !answer.trim()) return;
        action('report.answer', { rid: selected.id, text: answer });
        answer = ''; // диалог остаётся открытым
    };
    let confirmClose = false;
    const closeReport = () => {
        if (!selected) return;
        if (!confirmClose) { confirmClose = true; setTimeout(() => confirmClose = false, 3000); return; }
        confirmClose = false;
        action('report.close', { rid: selected.id });
        selectedRid = -1;
    };
    const onAnswerKey = (e) => {
        if (e.keyCode === 13 && !e.shiftKey) { e.preventDefault(); send(); }
    };

    const quick = ['Уже лечу к вам', 'Ожидайте, разбираемся', 'Напишите подробнее', 'Это не нарушение', 'Обратитесь на форум'];

    // Автор онлайн → можно открыть его карточку в «Игроках»
    $: author = selected ? ($players || []).find(p => p.name === selected.author) : null;
    const openPlayers = () => {
        if (author) {
            selectedId.set(author.id);
            card.set(null);
            request('player', { id: author.id });
        }
        dispatch('goto', 'players');
    };
</script>

<div class="amain">
    <section class="acol" style="width: 26%; max-width: calc(21 * var(--srv-rem)); flex: none">
        <div class="box__h" style="margin: 0"><Icon name="message-square" /><span>Очередь · {reports.length}</span></div>
        <div class="ascroll">
            {#each reports as r (r.id)}
                <button class="rq" class:is-selected={r.id === selectedRid} class:is-taken={r.blocked} type="button" on:click={() => take(r)}>
                    <span class="rq__t"><span class="aclamp">#{r.id} · {r.author}</span><span class="rq__s">{r.blocked ? (r.blockedBy === myName ? 'взят · вы' : `взят · ${r.blockedBy}`) : 'новый'}</span></span>
                    <span class="rq__x" style="display: block">{r.text}</span>
                </button>
            {:else}
                <div class="aempty"><Icon name="circle-check" /><div class="aempty__t">Очередь пуста</div><div class="aempty__x">Новые репорты появятся здесь</div></div>
            {/each}
        </div>
        <div class="ahint">Ответ не закрывает диалог. Из очереди он уходит, когда его закроете вы или игрок.</div>
    </section>

    {#if !selected}
        <section class="acol is-grow">
            <div class="box box--fill"><div class="aempty">
                <Icon name="message-square" />
                <div class="aempty__t">{reports.length ? 'Репорт не выбран' : 'Нет открытых репортов'}</div>
                <div class="aempty__x">Выберите репорт — он будет взят на вас (как в старом меню репортов)</div>
            </div></div>
        </section>
    {:else}
        <section class="acol is-grow">
            <div class="box p-card-head">
                <div class="agrow">
                    <div style="font-weight: 700; font-size: calc(0.9375 * var(--srv-rem))">Репорт #{selected.id}</div>
                    <div class="ahint">{mine ? 'Взят вами' : other ? `Взят: ${selected.blockedBy}` : 'Свободен · возьмите, чтобы ответить'}</div>
                </div>
                {#if !selected.blocked}<button class="abtn abtn--primary" type="button" on:click={takeSelected}><Icon name="user-check" /><span>Взять</span></button>{/if}
                {#if mine}<button class="abtn" type="button" on:click={release}><Icon name="undo-2" /><span>Вернуть в очередь</span></button>{/if}
            </div>
            <div class="box box--fill">
                <div class="alabel" style="margin-bottom: calc(0.625 * var(--srv-rem))">От {selected.author}</div>
                <div class="ascroll" bind:this={feedEl}>
                    {#if !msgs}<div class="msg">{selected.text}</div>
                    {:else}
                        {#each msgs as m, i (i)}
                            {#if m.k === 2}<div class="ahint" style="text-align: center; margin: calc(0.375 * var(--srv-rem)) 0">{m.t} · {hm(m.at)}</div>
                            {:else}<div class="msg" style="margin-bottom: calc(0.375 * var(--srv-rem)); {m.k === 1 ? 'margin-left: 18%; background: var(--accent-soft)' : 'margin-right: 18%'}"><div class="ahint" style="margin-bottom: calc(0.125 * var(--srv-rem))">{m.k === 1 ? (m.a || 'Администратор') : selected.author} · {hm(m.at)}</div>{m.t}</div>{/if}
                        {/each}
                    {/if}
                </div>
                {#if other}<div style="margin-top: calc(0.625 * var(--srv-rem))"><span class="pill-warn"><Icon name="lock" /><span>Репорт уже взял {selected.blockedBy}</span></span></div>{/if}
            </div>
            <div class="awrap">
                <span class="alabel">Быстрый ответ — подставит текст:</span>
                {#each quick as q}<button class="achip" type="button" on:click={() => answer = q}>{q}</button>{/each}
            </div>
            <div class="box">
                <textarea class="ain" rows="3" maxlength="290" placeholder="Ответ игроку — Enter отправит (диалог останется открытым), Shift+Enter — новая строка" aria-label="Ответ игроку"
                          bind:value={answer} on:keydown={onAnswerKey}></textarea>
                <div class="arow" style="margin-top: calc(0.5 * var(--srv-rem))">
                    <span class="ahint anum" style="white-space: nowrap">{answer.length} / 290</span>
                    <span class="agrow"></span>
                    <button class="abtn {confirmClose ? 'abtn--confirm' : ''}" type="button" on:click={closeReport}>{confirmClose ? 'Точно закрыть?' : 'Закрыть диалог'}</button>
                    <button class="abtn abtn--primary" type="button" disabled={!answer.trim()} on:click={send}><Icon name="message-square" /><span>Ответить</span></button>
                </div>
            </div>
        </section>
        <section class="acol" style="width: 22%; max-width: calc(18 * var(--srv-rem)); flex: none">
            <div class="box" use:autohide>
                <div class="box__h"><span>Автор</span></div>
                <SrvPlayerMini nick={selected.author} pid={author ? author.id : ''} lvl={author ? author.lvl : ''}
                               faction={author && author.fracName !== '-' ? author.fracName : ''} status={author ? 'on' : ''} admin={author ? author.admin : 0} />
                <div class="acol" style="margin-top: calc(0.625 * var(--srv-rem))">
                    <Btn cmd="sp" icon="scan-eye" block on:click={() => action('report.sp', { rid: selected.id })}>Следить</Btn>
                    <Btn cmd="tp" icon="arrow-up-right" block on:click={() => action('report.tp', { rid: selected.id })}>К нему</Btn>
                    <Btn cmd="metp" icon="move" block on:click={() => action('report.metp', { rid: selected.id })}>К себе</Btn>
                </div>
            </div>
            <div class="box">
                <div class="box__h"><span>Наказать по репорту</span></div>
                <div class="ahint" style="margin-bottom: calc(0.5 * var(--srv-rem))">Цель наказания указывается в разделе «Игроки».{author ? ' Автор онлайн — карточка откроется сразу.' : ''}</div>
                <button class="abtn abtn--block" type="button" on:click={openPlayers}><Icon name="gavel" /><span>Открыть «Игроки»</span></button>
            </div>
        </section>
    {/if}
</div>
