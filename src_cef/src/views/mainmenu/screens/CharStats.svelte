<script>
    // Персонаж · Статистика (макет CharStats.dc.html), только реальные данные updatestats:
    // онлайн за периоды, досье (регистрация, варны, розыск, аккаунт, счёт) и лицензии.
    // В макете есть «Заработано / Потрачено / Казино», «Убийства / смерти», «Тюрьма», «Блокировки», «Достижения»,
    // «Промокоды» — сервер этих данных в CEF не отдаёт, поэтому их здесь нет.
    import Icon from '@/ui/ds/Icon.svelte';
    import moment from 'moment';
    import { fmtMinutes, fmtDate, ago } from '../util.js';
    import { LICENSES } from '../data.js';

    export let p;

    $: kpis = [
        { icon: "timer", label: "Сегодня", value: p.time.today },
        { icon: "calendar", label: "За месяц", value: p.time.month },
        { icon: "chart-column", label: "За год", value: p.time.year },
        { icon: "clock", label: "Всего", value: p.time.total },
    ];
    $: regAgo = ago(p.createDate);
    $: unwarn = p.warns > 0 && p.unwarn && moment(p.unwarn).isValid() && moment(p.unwarn).year() > 2000 ? moment(p.unwarn).format("DD.MM.YYYY HH:mm") : "";
    $: licCount = p.licenses ? p.licenses.filter(Boolean).length : 0;
</script>

<div class="mm-col">
    <div style="display: flex; align-items: center; justify-content: space-between;">
        <h2 class="mm-h2">Время в игре</h2>
        {#if !p.hasStats}<span class="t-muted mm-small">Загружаем статистику…</span>{/if}
    </div>

    <div class="mm-grid mm-grid--4">
        {#each kpis as k}
            <div class="mm-tile">
                <div class="mm-k"><Icon name={k.icon} />{k.label}</div>
                <div class="mm-big" style="margin-top: calc(0.625 * var(--srv-rem)); font-size: calc(2 * var(--srv-rem));">{p.hasStats ? fmtMinutes(k.value) : "—"}</div>
            </div>
        {/each}
    </div>

    <div class="mm-grid mm-grid--cols">
        <section class="mm-tile" style="padding: calc(0.75 * var(--srv-rem)) calc(1.25 * var(--srv-rem));">
            <div class="mm-k" style="margin: calc(0.375 * var(--srv-rem)) 0;"><Icon name="file-text" />Досье · всё время</div>
            <div class="mm-kv"><span>Регистрация</span><span>{fmtDate(p.createDate)}{#if regAgo}<span class="mm-kv__muted">&nbsp;· {regAgo}</span>{/if}</span></div>
            <div class="mm-kv"><span>Варны</span>
                {#if p.warns > 0}<span class="mm-warn">{p.warns}{#if unwarn}&nbsp;· снимется {unwarn}{/if}</span>{:else}<span>{p.hasStats ? "нет" : "—"}</span>{/if}
            </div>
            <div class="mm-kv"><span>Розыск</span>
                {#if p.wanted > 0}<span class="mm-warn">{p.wanted} ур.</span>{:else}<span>{p.hasStats ? "нет" : "—"}</span>{/if}
            </div>
            <div class="mm-kv"><span>Статус</span><span>{p.hasStats ? (p.isAdmin ? "Администрация" : "Игрок") : "—"}</span></div>
            <div class="mm-kv"><span>Аккаунт</span><span>{p.login || "—"}</span></div>
            <div class="mm-kv"><span>Банковский счёт</span><span>{p.bankAccount || "—"}</span></div>
        </section>

        <section class="mm-tile" style="padding: calc(0.75 * var(--srv-rem)) calc(1.25 * var(--srv-rem)); overflow-y: auto;">
            <div class="mm-tile__head" style="margin: calc(0.375 * var(--srv-rem)) 0;">
                <div class="mm-k"><Icon name="id-card" />Лицензии</div>
                {#if p.licenses}<span class="t-num-small t-muted">{licCount} из {LICENSES.length}</span>{/if}
            </div>
            {#if p.licenses}
                {#each LICENSES as name, i}
                    <div class="mm-lic" class:is-on={p.licenses[i]} class:is-off={!p.licenses[i]}>
                        <Icon name={p.licenses[i] ? "check" : "minus"} />
                        <span>{name}</span>
                        <span class="mm-lic__state">{p.licenses[i] ? "есть" : "нет"}</span>
                    </div>
                {/each}
            {:else}
                <div class="t-muted mm-small" style="padding: calc(0.5 * var(--srv-rem)) 0;">Загружаем…</div>
            {/if}
        </section>
    </div>
</div>
