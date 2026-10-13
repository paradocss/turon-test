<script>
    // Окно «Регистрация автономеров» (точка у Mission Row PD, оплата $). View 'PlateShop'.
    // Открытие: сервер → client.plates.open(json) (src_client/vehicle/plates.js) → setView('PlateShop', json).
    // Обновления: cef.plates.update(json). Действия: client.plates.request.<region|spin|save|install|close>.
    // viewData: { draft, regions[], prices{spinDigits, spinLetters, regionChange, registration}, money, myCars[], myPlates[] }
    import '@/ui/ds/tokens.css';
    import '@/ui/ds/bundle.css';
    import './plates.scss';
    import { onMount, onDestroy } from 'svelte';
    import { executeClient } from 'api/rage';
    import 'api/events';
    import Icon from '@/ui/ds/Icon.svelte';
    import SrvDropdown from '@/ui/ds/SrvDropdown.svelte';
    import { fmt } from '@/ui/ds/fmt.js';
    import { formatPlate } from '@/ui/ds/plate.js';
    import Plate from './Plate.svelte';
    import PlateEditor from './PlateEditor.svelte';

    export let viewData = null;

    const parse = (json) => {
        if (!json) return null;
        if (typeof json !== "string") return json;
        try { return JSON.parse(json); } catch (e) { return null; }
    };

    let state = parse(viewData);
    let busy = false;
    let busyTimer = null;
    let pick = "";          // какой номер-предмет ставить (если их несколько)
    let models = {};        // sqlId → отображаемое имя модели

    const setBusy = () => {
        busy = true;
        clearTimeout(busyTimer);
        busyTimer = setTimeout(() => busy = false, 3000);
    };

    onMount(() => {
        window.events.addEvent("cef.plates.update", (json) => {
            const next = parse(json);
            if (next) state = next;
            busy = false;
            clearTimeout(busyTimer);
        });
    });
    onDestroy(() => {
        window.events.removeEvent("cef.plates.update");
        clearTimeout(busyTimer);
    });

    $: myCars = (state && state.myCars) || [];
    $: myPlates = (state && state.myPlates) || [];
    $: money = state ? Number(state.money) || 0 : 0;
    $: plateOptions = myPlates.map(p => ({ value: p, label: formatPlate(p) }));
    $: if (myPlates.length && !myPlates.includes(pick)) pick = myPlates[0];
    $: if (!myPlates.length) pick = "";

    const close = () => executeClient("client.plates.request.close");
    const onRegion = (e) => { setBusy(); executeClient("client.plates.request.region", e.detail); };
    const onSpin = (e) => { setBusy(); executeClient("client.plates.request.spin", e.detail); };
    const onSave = () => { setBusy(); executeClient("client.plates.request.save"); };
    const install = (car) => {
        if (!pick || busy) return;
        setBusy();
        executeClient("client.plates.request.install", car.sqlId, pick);
    };

    const modelName = (car) => {
        const m = String(car.model || "");
        if (window.mp && window.mp.invoke && /^\d+$/.test(m)) return m; // хэш — имя даст клиент при необходимости
        return m.charAt(0).toUpperCase() + m.slice(1);
    };

    const onKey = (e) => {
        const tag = (e.target && e.target.tagName) || "";
        if (tag === "INPUT" || tag === "TEXTAREA") return;
        if (e.keyCode === 27) close();
    };
</script>

<svelte:window on:keyup={onKey} />

<div class="srv-ui pl-root">
    <div class="pl-win" role="dialog" aria-label="Регистрация автономеров">
        <header class="pl-head">
            <span class="pl-head__icon"><Icon name="car" /></span>
            <div class="pl-head__text">
                <div class="pl-head__title">Регистрация автономеров</div>
                <div class="pl-head__sub">Номер физлица · 01 D 899 RB · оплата наличными</div>
            </div>
            <span class="ui-balance ui-balance--money" title="Наличные">
                <span class="ui-price ui-price--money"><Icon name="banknote" size="sm" />{fmt(money)} $</span>
            </span>
            <button class="ui-btn ui-btn--ghost ui-btn--icon" type="button" aria-label="Закрыть (Esc)" title="Закрыть (Esc)" on:click={close}><Icon name="x" /></button>
        </header>

        <div class="pl-body">
            <section class="pl-main">
                <PlateEditor mode="private" {state} {busy} on:region={onRegion} on:spin={onSpin} on:save={onSave} />
            </section>

            <aside class="pl-side">
                <div class="pl-side__head"><Icon name="car" size="sm" /><span>Мои машины</span><span class="ui-badge ui-badge--count">{myCars.length}</span></div>

                {#if myPlates.length > 1}
                    <div class="pl-side__pick">
                        <span>Поставить номер:</span>
                        <SrvDropdown bind:value={pick} options={plateOptions} width="calc(11 * var(--srv-rem))" />
                    </div>
                {:else if myPlates.length === 1}
                    <div class="pl-side__pick"><span>Поставить номер:</span><Plate size="s" number={myPlates[0]} /></div>
                {:else}
                    <div class="pl-side__pick is-muted"><Icon name="info" size="sm" /><span>Сохраните номер — он появится в инвентаре, и его можно будет поставить</span></div>
                {/if}

                <div class="pl-cars">
                    {#each myCars as car (car.sqlId)}
                        <div class="pl-car">
                            <div class="pl-car__info">
                                <div class="pl-car__model">{modelName(car)}</div>
                                <Plate size="s" number={car.number} />
                            </div>
                            <button class="ui-btn ui-btn--secondary ui-btn--s" type="button" disabled={!pick || busy} on:click={() => install(car)}>Поставить</button>
                        </div>
                    {/each}
                    {#if !myCars.length}
                        <div class="ui-empty pl-cars__empty">
                            <div class="ui-empty__title">У вас нет машин</div>
                            <div class="ui-empty__text">Номер всё равно можно сохранить в инвентарь — и поставить позже или продать</div>
                        </div>
                    {/if}
                </div>
                <div class="pl-side__hint">Старый номер машины вернётся в инвентарь предметом. Поставить можно и из инвентаря — сидя за рулём своей машины.</div>
            </aside>
        </div>

        <footer class="pl-foot"><span class="ui-kbd">Esc</span><span>закрыть</span></footer>
    </div>
</div>
