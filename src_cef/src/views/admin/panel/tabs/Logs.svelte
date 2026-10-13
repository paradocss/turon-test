<script>
    import { onMount } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { init, logs, request } from '../store';

    let filter = '';
    let limit = 100;
    let source = 'db';
    let loading = false;

    $: allowed = $init && $init.access && $init.access.alog && $init.access.alog.ok;
    $: need = $init && $init.access && $init.access.alog ? $init.access.alog.min : 6;

    let shownLogs = null;
    const load = () => {
        if (!allowed) return;
        loading = true;
        shownLogs = $logs;
        request('logs', { filter: filter.trim(), limit: Number(limit) });
    };
    // Ответ пришёл — новый объект в сторе
    $: if (loading && $logs && $logs !== shownLogs) loading = false;

    onMount(load);

    $: rows = $logs ? (source === 'db' ? $logs.db : $logs.panel) || [] : [];
    const sources = [{ value: 'db', label: 'Лог администрации' }, { value: 'panel', label: 'Действия через панель' }];
    const limits = [50, 100, 200, 300];
    const pickLimit = (l) => { limit = l; load(); };
</script>

{#if !allowed}
    <div class="amain">
        <div class="box box--fill agrow"><div class="aempty"><Icon name="lock" /><div class="aempty__t">Нет доступа</div><div class="aempty__x">Просмотр логов доступен {need < 0 ? 'только директору' : `с ${need} уровня`} (как /alog)</div></div></div>
    </div>
{:else}
    <div class="amain amain--col">
        <div class="arow">
            <div class="ui-seg aseg aseg--tall">
                {#each sources as s}<button class="ui-seg__item" class:is-selected={source === s.value} type="button" on:click={() => source = s.value}>{s.label}</button>{/each}
            </div>
            <input class="ain ain--grow" maxlength="48" placeholder="Фильтр: ник админа, игрока или действие (Enter — применить)" aria-label="Фильтр логов"
                   bind:value={filter} on:keydown={e => e.keyCode === 13 && load()} />
            <span class="alabel">Лимит</span>
            <div class="ui-seg aseg aseg--tall">
                {#each limits as l}<button class="ui-seg__item" class:is-selected={limit === l} type="button" on:click={() => pickLimit(l)}>{l}</button>{/each}
            </div>
            <button class="abtn abtn--primary" type="button" on:click={load}><Icon name="refresh-cw" /><span>Показать</span></button>
        </div>
        <div class="box box--flush ascroll">
            <table class="atable">
                <thead><tr><th style="width: calc(9 * var(--srv-rem))">Время</th><th style="width: calc(13 * var(--srv-rem))">Админ</th><th>Действие</th><th style="width: calc(13 * var(--srv-rem))">Игрок</th></tr></thead>
                <tbody>
                    {#if !$logs || loading}
                        {#each Array(12) as _, i}
                            <tr><td><span class="askel" style="width: 70%"></span></td><td><span class="askel" style="width: 80%"></span></td><td><span class="askel" style="width: {40 + (i * 37) % 50}%"></span></td><td><span class="askel" style="width: 70%"></span></td></tr>
                        {/each}
                    {:else}
                        {#each rows as r}
                            <tr>
                                <td class="amono amuted">{r.time}</td>
                                <td><b style="font-weight: 600">{r.admin}</b></td>
                                <td class="amono is-wrap">{r.action}</td>
                                <td>{r.player}</td>
                            </tr>
                        {/each}
                    {/if}
                </tbody>
            </table>
            {#if $logs && !loading && !rows.length}
                <div class="aempty">
                    <Icon name="search" />
                    <div class="aempty__t">Записей нет</div>
                    <div class="aempty__x">По этому фильтру ничего не найдено. Измените фильтр или источник.</div>
                    {#if filter}<div class="arow"><button class="abtn" type="button" on:click={() => { filter = ''; load(); }}>Сбросить фильтр</button></div>{/if}
                </div>
            {/if}
        </div>
        <div class="ahint">{$logs && !loading ? `Показано ${rows.length} · ${source === 'db' ? 'лог администрации (adminlog)' : 'действия через панель с последнего рестарта'}` : 'Загрузка…'}</div>
    </div>
{/if}
