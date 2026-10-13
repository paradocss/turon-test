<script>
    import { autohide } from '../access';
    import Btn from '../Btn.svelte';
    import { init, action } from '../store';
    import { reportsData } from '@/views/player/reports/index';

    let selectedId = -1;
    let answer = '';

    $: reports = $reportsData || [];
    $: selected = reports.find(r => r.id === selectedId) || null;
    $: myName = $init ? $init.name : '';
    $: mine = selected && selected.blocked && selected.blockedBy === myName;

    const take = (r) => {
        selectedId = r.id;
        if (!r.blocked) action('report.take', { rid: r.id });
    };
    const release = () => {
        if (!selected) return;
        action('report.take', { rid: selected.id });
    };
    const send = () => {
        if (!selected || !answer.trim()) return;
        action('report.answer', { rid: selected.id, text: answer });
        answer = '';
        selectedId = -1;
    };
    const closeReport = () => {
        if (!selected) return;
        action('report.close', { rid: selected.id });
        selectedId = -1;
    };
</script>

<div class="ap-split">
    <div class="ap-col" style="width: 440px; min-width: 440px;">
        <div class="ap-muted" style="margin-bottom: 8px">Открытых репортов: {reports.length}</div>
        <div class="ap-scroll">
            {#each reports as r (r.id)}
                <div class="ap-list-item selectable" class:selected={r.id === selectedId} on:click={() => take(r)}>
                    <div style="min-width: 0">
                        <div>№{r.id} · {r.author}</div>
                        <div class="ap-muted" style="white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 300px">{r.text}</div>
                    </div>
                    {#if r.blocked}<span class="ap-badge gold">{r.blockedBy}</span>{/if}
                </div>
            {:else}
                <div class="ap-empty">Репортов нет</div>
            {/each}
        </div>
    </div>
    <div class="ap-col ap-grow">
        {#if !selected}
            <div class="ap-empty">Выберите репорт — он будет взят на вас (как в старом меню репортов)</div>
        {:else}
            <div class="ap-card" use:autohide>
                <h3>Репорт №{selected.id}</h3>
                <div style="margin-bottom: 6px">{selected.author}</div>
                <div class="ap-muted" style="font-size: 14px; white-space: pre-wrap">{selected.text}</div>
                {#if selected.blocked && !mine}
                    <div style="margin-top: 8px"><span class="ap-badge gold">Взят: {selected.blockedBy}</span></div>
                {/if}
            </div>
            <div class="ap-card" use:autohide>
                <h3>Действия с автором</h3>
                <div class="ap-row">
                    <Btn cmd="tp" on:click={() => action('report.tp', { rid: selected.id })}>К нему (tp)</Btn>
                    <Btn cmd="metp" on:click={() => action('report.metp', { rid: selected.id })}>К себе (metp)</Btn>
                    <Btn cmd="sp" on:click={() => action('report.sp', { rid: selected.id })}>Следить (sp)</Btn>
                </div>
            </div>
            <div class="ap-card" use:autohide>
                <h3>Ответ</h3>
                <textarea class="w-full" rows="4" maxlength="290" placeholder="Текст ответа игроку…" bind:value={answer}></textarea>
                <div class="ap-row" style="margin-top: 8px">
                    <button class="ap-btn primary" disabled={!answer.trim()} on:click={send}>Ответить и закрыть</button>
                    <button class="ap-btn" on:click={closeReport}>Закрыть без ответа</button>
                    {#if mine}<button class="ap-btn" on:click={release}>Вернуть в очередь</button>{/if}
                </div>
            </div>
        {/if}
    </div>
</div>
