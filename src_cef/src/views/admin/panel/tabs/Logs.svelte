<script>
    import { onMount } from 'svelte';
    import { init, logs, request } from '../store';

    let filter = '';
    let limit = 100;
    let source = 'db';

    $: allowed = $init && $init.access && $init.access.alog && $init.access.alog.ok;
    $: need = $init && $init.access && $init.access.alog ? $init.access.alog.min : 6;

    const load = () => {
        if (!allowed) return;
        request('logs', { filter: filter.trim(), limit: Number(limit) });
    };

    onMount(load);

    $: rows = $logs ? (source === 'db' ? $logs.db : $logs.panel) : [];
</script>

{#if !allowed}
    <div class="ap-empty">Просмотр логов доступен с {need} уровня (как /alog)</div>
{:else}
    <div class="ap-col" style="height: 100%">
        <div class="ap-row">
            <select bind:value={source}>
                <option value="db">Лог администрации (adminlog)</option>
                <option value="panel">Действия через панель (с рестарта)</option>
            </select>
            <input class="ap-grow" maxlength="48" placeholder="Фильтр: ник админа, игрока или действие" bind:value={filter} on:keydown={e => e.keyCode === 13 && load()} />
            <select bind:value={limit}>
                {#each [50, 100, 200, 300] as l}<option value={l}>{l}</option>{/each}
            </select>
            <button class="ap-btn primary" on:click={load}>Показать</button>
        </div>
        <div class="ap-scroll">
            {#if !$logs}
                <div class="ap-empty">Загрузка…</div>
            {:else}
                <table class="ap-table">
                    <thead><tr><th style="width: 120px">Время</th><th style="width: 170px">Админ</th><th>Действие</th><th style="width: 170px">Игрок</th></tr></thead>
                    <tbody>
                        {#each rows as r}
                            <tr>
                                <td class="ap-muted">{r.time}</td>
                                <td>{r.admin}</td>
                                <td class="ap-mono">{r.action}</td>
                                <td>{r.player}</td>
                            </tr>
                        {/each}
                    </tbody>
                </table>
                {#if !rows.length}<div class="ap-empty">Записей нет</div>{/if}
            {/if}
        </div>
    </div>
{/if}
