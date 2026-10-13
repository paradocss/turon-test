<script>
    // Раздел «Цены» (только директор): все цены и суммы в UZC по разделам settings/*.json.
    // Данные: request('prices') → $prices = { currency, sections: [{ id, title, file, note, fields: [{ key, label, value, unit, min, max }] }] }.
    // Правка: поле Num → «Сохранить» → подтверждение → action('prices.set', { key, value }); сервер проверяет диапазон,
    // пишет файл, применяет в памяти и присылает обновлённый список.
    import { onMount } from 'svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { DONATE, DONATE_NAME } from '@/ui/ds/currency.js';
    import Num from '../Num.svelte';
    import Btn from '../Btn.svelte';
    import { init, prices, action, request } from '../store';

    onMount(() => { if (acc.ok) request('prices'); });

    $: acc = ($init && $init.access && $init.access.prices) || { ok: false, min: -1 };
    $: sections = ($prices && $prices.sections) || [];

    let filter = '';
    let currentId = '';
    $: if (sections.length && !sections.find(s => s.id === currentId)) currentId = sections[0].id;
    $: section = sections.find(s => s.id === currentId) || null;
    $: q = filter.trim().toLowerCase();
    $: rows = section ? section.fields.filter(f => !q || f.label.toLowerCase().indexOf(q) >= 0 || f.key.toLowerCase().indexOf(q) >= 0) : [];

    // Черновики: key → строка из поля. Заполняются текущими значениями при каждом приходе данных с сервера.
    let drafts = {};
    let confirmKey = '';
    let confirmTimer = null;
    $: if ($prices) {
        const d = {};
        for (const s of ($prices.sections || [])) for (const f of (s.fields || [])) d[f.key] = String(f.value);
        drafts = d;
        confirmKey = '';
    }

    const draftOf = (f) => (drafts[f.key] !== undefined ? drafts[f.key] : String(f.value));
    const isDirty = (f) => drafts[f.key] !== undefined && drafts[f.key] !== '' && String(drafts[f.key]) !== String(f.value);
    const valid = (f) => {
        const n = parseInt(draftOf(f), 10);
        return !isNaN(n) && n >= (f.min || 0) && n <= (f.max || 10000000);
    };
    const reset = (f) => { drafts = { ...drafts, [f.key]: String(f.value) }; if (confirmKey === f.key) confirmKey = ''; };

    const save = (f) => {
        if (!isDirty(f) || !valid(f)) return;
        if (confirmKey !== f.key) {
            confirmKey = f.key;
            clearTimeout(confirmTimer);
            confirmTimer = setTimeout(() => { if (confirmKey === f.key) confirmKey = ''; }, 5000);
            return;
        }
        confirmKey = '';
        action('prices.set', { key: f.key, value: parseInt(draftOf(f), 10) });
    };

    let dirtyCount = 0;
    $: dirtyCount = (drafts, section) ? section.fields.filter(isDirty).length : 0;
    const unitOf = (f) => f.unit === 'UZC' ? DONATE : (f.unit || '');
</script>

{#if !acc.ok}
    <div class="amain">
        <div class="box box--fill agrow"><div class="aempty"><Icon name="crown" /><div class="aempty__t">Только для директора</div><div class="aempty__x">Раздел «Цены» меняет settings/*.json на сервере и доступен логинам из DirectorLogins.</div></div></div>
    </div>
{:else}
    <div class="amain amain--col">
        <div class="arow">
            <span class="box__h" style="margin: 0"><Icon name="hand-coins" /><span>Цены в {DONATE} ({DONATE_NAME})</span></span>
            <span class="agrow"></span>
            <input class="ain" style="width: calc(12 * var(--srv-rem))" maxlength="40" placeholder="Поиск по полю" aria-label="Поиск по полю" bind:value={filter} />
            <button class="abtn abtn--icon" type="button" title="Обновить" aria-label="Обновить" on:click={() => request('prices')}><Icon name="refresh-cw" /></button>
        </div>
        <div class="arow pr-chips">
            {#each sections as s}
                <button class="achip" class:is-selected={s.id === currentId} type="button" on:click={() => { currentId = s.id; filter = ''; }}>{s.title}<b class="pr-chip__n">{s.fields.length}</b></button>
            {/each}
        </div>
        {#if !$prices}
            <div class="box box--fill agrow"><div class="aload"><span class="aspin"></span><span>Получение цен с сервера…</span></div></div>
        {:else if section}
            <div class="box box--fill box--flush agrow">
                <div class="pr-head">
                    <span class="box__h" style="margin: 0"><Icon name="save" /><span>{section.title}</span><span class="agrow"></span><span class="box__note amono">settings/{section.file}</span></span>
                    {#if section.note}<div class="ahint">{section.note}</div>{/if}
                    {#if dirtyCount}<div class="ahint" style="color: var(--warning)">Несохранённых изменений: {dirtyCount}. Каждое поле сохраняется отдельно, после подтверждения.</div>{/if}
                </div>
                <div class="ascroll">
                    <table class="atable">
                        <thead><tr><th>Поле</th><th class="num">Сейчас</th><th>Новое значение</th><th></th></tr></thead>
                        <tbody>
                            {#each rows as f (f.key)}
                                <tr class:is-selected={drafts && isDirty(f)}>
                                    <td class="is-wrap"><div>{f.label}</div><div class="ahint amono">{f.key}</div></td>
                                    <td class="num"><b>{fmt(f.value)}</b>{#if unitOf(f)}&nbsp;<span class="amuted">{unitOf(f)}</span>{/if}</td>
                                    <td>
                                        <span class="arow">
                                            <Num bind:value={drafts[f.key]} min={f.min || 0} max={f.max || 10000000} maxlength={8} width="calc(6 * var(--srv-rem))" label={f.label} />
                                            {#if unitOf(f)}<span class="amuted" style="margin-left: calc(0.375 * var(--srv-rem))">{unitOf(f)}</span>{/if}
                                        </span>
                                    </td>
                                    <td class="num">
                                        {#if drafts && isDirty(f)}
                                            <span class="arow" style="justify-content: flex-end">
                                                <Btn cmd="prices" kind={confirmKey === f.key ? 'confirm' : 'primary'} icon="save" disabled={!(drafts && valid(f))} on:click={() => save(f)}>{confirmKey === f.key ? 'Подтвердить' : 'Сохранить'}</Btn>
                                                <button class="abtn abtn--ghost abtn--icon" type="button" title="Отменить" aria-label="Отменить" style="margin-left: calc(0.25 * var(--srv-rem))" on:click={() => reset(f)}><Icon name="undo-2" /></button>
                                            </span>
                                        {/if}
                                    </td>
                                </tr>
                            {:else}
                                <tr><td colspan="4"><div class="aempty"><Icon name="search" /><div class="aempty__t">Ничего не найдено</div><div class="aempty__x">Измените запрос или выберите другой раздел.</div></div></td></tr>
                            {/each}
                        </tbody>
                    </table>
                </div>
            </div>
        {/if}
    </div>
{/if}

<style>
    .pr-chips { flex-wrap: wrap; }
    .pr-chips > * + * { margin-left: calc(0.375 * var(--srv-rem)); }
    .pr-chip__n { margin-left: calc(0.375 * var(--srv-rem)); font-weight: 700; opacity: 0.7; }
    .pr-head { padding: calc(0.75 * var(--srv-rem)) calc(0.875 * var(--srv-rem)) calc(0.5 * var(--srv-rem)); border-bottom: 1px solid var(--border); }
    .pr-head > * + * { margin-top: calc(0.375 * var(--srv-rem)); }
</style>
