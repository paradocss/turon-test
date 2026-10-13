<script>
    // Персонаж · Основное (макет Main.dc.html): состояние, PayDay, документы, организация, VIP и подписка.
    import { createEventDispatcher, onDestroy } from 'svelte';
    import moment from 'moment';
    import Icon from '@/ui/ds/Icon.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { formatPhone } from 'api/phone';
    import { serverDateTime } from 'store/server';
    import { executeClient } from 'api/rage';
    import { fmtDate, daysLeft, daysWord } from '../util.js';

    export let p;
    const dispatch = createEventDispatcher();

    // ── Состояние: наличные + банк (UZC отдельно, не суммируется) ──
    $: total = p.money + p.bank;
    $: cashPct = total > 0 ? Math.max(p.money > 0 ? 1 : 0, Math.round(p.money / total * 1000) / 10) : 0;

    // ── PayDay: сервер платит каждый час в :00 по своему времени (Main.cs, таймер payday) ──
    // Серверное время приходит строкой (событие DateTime); дальше тикаем локально от момента получения.
    let srvBase = null, srvAt = 0, now = Date.now();
    const unsubTime = serverDateTime.subscribe((v) => {
        if (typeof v === "string" && moment.parseZone(v).isValid()) { srvBase = v; srvAt = Date.now(); }
    });
    const tick = setInterval(() => now = Date.now(), 1000);
    onDestroy(() => { clearInterval(tick); unsubTime(); });

    $: srvNow = srvBase ? moment.parseZone(srvBase).add(now - srvAt, "ms") : null;
    $: payLeft = srvNow ? 3600 - (srvNow.minutes() * 60 + srvNow.seconds()) : null;
    $: payClock = payLeft === null ? "—" : `${Math.floor(payLeft / 60)}:${String(payLeft % 60).padStart(2, "0")}`;
    $: payPct = payLeft === null ? 0 : Math.round((3600 - payLeft) / 36);

    // ── VIP и подписка ──
    $: vipLeft = p.vipMedia ? 999 : (p.vipLvl > 0 ? daysLeft(p.vipDate) : 0);
    $: vipActive = p.vipLvl > 0 && vipLeft > 0;
    $: subLeft = p.subActive && p.subEnd ? daysLeft(p.subEnd) : 0;
    $: subMs = p.subActive && p.subNext && moment(p.subNext).isValid() ? moment(p.subNext).diff(moment(now)) : 0;
    $: subReady = p.subActive && subMs <= 0;
    $: subClock = subMs > 0 ? moment.utc(subMs).format("H:mm") : "";

    let claiming = false;
    const claim = () => {
        if (claiming) return;
        claiming = true;
        executeClient("client.donate.reward");
        setTimeout(() => { executeClient("client.donate.status"); claiming = false; }, 800);
    };

    $: genderText = p.gender === null ? "—" : p.gender ? "Мужской" : "Женский";
</script>

<div class="mm-bento">
    <section class="mm-tile mm-span2 mm-tile--flex mm-stack--l">
        <div class="mm-k"><Icon name="wallet" />Состояние</div>
        <div class="mm-big mm-money" style="font-size: calc(3 * var(--srv-rem));">{fmt(total)} $</div>
        <div class="mm-hbar mm-hbar--split" title="Наличные / банк">
            {#if total > 0}
                <span style="width: {cashPct}%; background: var(--money);"></span>
                <span style="flex: 1; background: var(--info);"></span>
            {/if}
        </div>
        <div class="mm-grid mm-grid--3">
            <div>
                <div class="mm-legend"><span class="mm-dot" style="background: var(--money);"></span>Наличные</div>
                <div class="mm-mid">{fmt(p.money)} $</div>
            </div>
            <div>
                <div class="mm-legend"><span class="mm-dot" style="background: var(--info);"></span>Банк{#if p.bankAccount}&nbsp;· счёт {p.bankAccount}{/if}</div>
                <div class="mm-mid">{fmt(p.bank)} $</div>
            </div>
            <div>
                <div class="mm-legend"><Icon name="gem" size="sm" class="mm-donate" />Донат-валюта</div>
                <div class="mm-mid mm-donate">{fmt(p.rb)} UZC</div>
            </div>
        </div>
    </section>

    <section class="mm-tile mm-tile--flex" style="align-items: center; justify-content: center; text-align: center;">
        <div class="mm-k mm-self-start"><Icon name="hand-coins" />Зарплата</div>
        <div class="mm-ring" style="margin-top: calc(0.75 * var(--srv-rem)); background: conic-gradient(var(--accent) {payPct}%, var(--surface-3) 0);">
            <div>
                <div class="mm-big" style="font-size: calc(1.75 * var(--srv-rem));">{payClock}</div>
                <div class="t-muted" style="font-size: calc(0.6875 * var(--srv-rem));">мин : сек</div>
            </div>
        </div>
        <div class="t-secondary mm-small" style="margin-top: calc(0.75 * var(--srv-rem));">PayDay — в начале каждого часа</div>
    </section>

    <section class="mm-tile" style="padding-top: calc(1 * var(--srv-rem)); padding-bottom: calc(0.75 * var(--srv-rem));">
        <div class="mm-tile__head">
            <div class="mm-k"><Icon name="file-text" />Документы</div>
            <button class="ui-btn ui-btn--ghost ui-btn--s" type="button" on:click={() => dispatch("go", "stats")}><span>Лицензии</span><Icon name="chevron-right" size="sm" /></button>
        </div>
        <div class="mm-kv mm-kv--tight"><span>Имя</span><span>{p.name ? p.name.replace("_", " ") : "—"}</span></div>
        <div class="mm-kv mm-kv--tight"><span>Пол</span><span>{genderText}</span></div>
        <div class="mm-kv mm-kv--tight"><span>Регистрация</span><span>{fmtDate(p.createDate)}</span></div>
        <div class="mm-kv mm-kv--tight"><span>ID-карта</span><span>{p.uuid ? "№ " + p.uuid : "—"}</span></div>
        <div class="mm-kv mm-kv--tight"><span>Телефон</span>{#if p.sim > 0}<span>{formatPhone(p.sim)}</span>{:else}<span class="mm-kv__muted">нет сим-карты</span>{/if}</div>
        <div class="mm-kv mm-kv--tight"><span>Брак</span>{#if p.wedding}<span>с {p.wedding}</span>{:else}<span class="mm-kv__muted">нет</span>{/if}</div>
    </section>

    <section class="mm-tile mm-tile--flex">
        <div class="mm-k"><Icon name="building-2" />Организация</div>
        <div class="mm-stack" style="margin-top: calc(0.875 * var(--srv-rem));">
            {#if p.fraction}
                <div>
                    <div class="mm-mid">{p.fraction}</div>
                    <div class="t-secondary mm-small">{p.fractionRank || "Ранг не указан"}</div>
                </div>
            {/if}
            {#if p.orgId > 0}
                <div>
                    <div class="mm-mid">Семья #{p.orgId}</div>
                    <div class="t-secondary mm-small">{p.orgRank || "Ранг не указан"}</div>
                </div>
            {/if}
            {#if !p.fraction && !(p.orgId > 0)}
                <div>
                    <div class="mm-mid t-secondary">Не состоит</div>
                    <div class="t-muted mm-small">Вступить можно через анкету фракции или у лидера.</div>
                </div>
            {/if}
        </div>
    </section>

    <section class="mm-tile mm-tile--flex mm-tile--gold">
        <div class="mm-k mm-k--gold"><Icon name="crown" />VIP и подписка</div>
        <div class="mm-stack mm-tile--flex" style="flex: 1; margin-top: calc(0.75 * var(--srv-rem));">
            {#if vipActive}
                <div class="mm-big">{p.vipName}</div>
                <div class="t-secondary mm-small">{#if p.vipMedia}ещё {daysWord(999)}{:else}до {fmtDate(p.vipDate)} · ещё {daysWord(vipLeft)}{/if}</div>
            {:else}
                <div class="mm-big t-secondary">Нет VIP</div>
                <div class="t-muted mm-small">VIP-статус и подписка оформляются в магазине.</div>
            {/if}
            {#if p.subActive}
                <div class="t-secondary mm-small">
                    Подписка{#if subLeft}&nbsp;до {fmtDate(p.subEnd)}{/if}:&nbsp;{#if subReady}<span class="mm-ok">награда готова</span>{:else}следующая награда через {subClock}{/if}
                </div>
            {:else}
                <div class="t-muted mm-small">Подписка не оформлена</div>
            {/if}
            <div class="mm-push" style="padding-top: calc(0.5 * var(--srv-rem));">
                {#if p.subActive && subReady}
                    <button class="ui-btn ui-btn--secondary" class:is-loading={claiming} type="button" on:click={claim}>Забрать награду</button>
                {:else if !vipActive}
                    <button class="ui-btn ui-btn--secondary" type="button" on:click={() => dispatch("shop")}>Посмотреть VIP</button>
                {:else}
                    <button class="ui-btn ui-btn--ghost" type="button" on:click={() => dispatch("shop")}>Подробнее в магазине</button>
                {/if}
            </div>
        </div>
    </section>
</div>
