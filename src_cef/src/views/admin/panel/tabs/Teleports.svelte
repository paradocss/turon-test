<script>
    import { autohide } from '../access';
    import copy from 'copy-to-clipboard';
    import Btn from '../Btn.svelte';
    import Icon from '@/ui/ds/Icon.svelte';
    import { init, points, mypos, action } from '../store';

    let x = '', y = '', z = '';
    let pointName = '';
    let copied = false;
    let pasted = false;

    const paste = (text) => {
        const parts = String(text || '').replace(/[^0-9\-\.,\s]/g, ' ').split(/[\s,]+/).filter(Boolean);
        if (parts.length >= 3) {
            x = parts[0]; y = parts[1]; z = parts[2];
            pasted = true;
        }
    };
    const onPasteX = (e) => {
        const t = e.clipboardData.getData('text');
        if (/[\s,]/.test(t.trim())) { e.preventDefault(); paste(t); }
    };

    $: posText = $mypos ? `${$mypos.x}, ${$mypos.y}, ${$mypos.z}` : '';

    const copyPos = () => {
        if (!posText) return;
        copy(posText);
        copied = true;
        setTimeout(() => copied = false, 1500);
    };

    const isNum = (v) => v !== '' && v !== null && !isNaN(parseFloat(String(v).replace(',', '.')));
    $: coordsOk = [x, y, z].every(isNum);

    // Точки хранятся на сервере (AdminPanelPoint: Name, X, Y, Z)
    const pf = (v) => (Number(v) || 0).toFixed(1);
    $: myPoints = ($points || []).map(p => ({ name: p.Name !== undefined ? p.Name : p.name, x: p.X !== undefined ? p.X : p.x, y: p.Y !== undefined ? p.Y : p.y, z: p.Z !== undefined ? p.Z : p.z }));

    let confirmDel = -1;
    let confirmTimer;
    const del = (i) => {
        if (confirmDel !== i) {
            confirmDel = i;
            clearTimeout(confirmTimer);
            confirmTimer = setTimeout(() => confirmDel = -1, 3000);
            return;
        }
        confirmDel = -1;
        action('delpoint', { index: i });
    };
</script>

<div class="amain">
    <section class="acol is-grow">
        <div class="box box--fill" use:autohide>
            <div class="box__h"><Icon name="map-pin" /><span>Готовые точки</span><span class="agrow"></span><span class="box__note">{($init.presets || []).length} точек сервера</span></div>
            <div class="ascroll">
                <div class="tpl">
                    {#each ($init.presets || []) as p}
                        <Btn cmd="tpc" icon="map-pin" block title={p.name} on:click={() => action('tppreset', { index: p.index })}>{p.name}</Btn>
                    {/each}
                </div>
                {#if !($init.presets || []).length}<div class="aempty"><span class="aempty__x">Точек сервера нет</span></div>{/if}
            </div>
            <div class="ahint" style="margin-top: calc(0.625 * var(--srv-rem))">Свои места сохраняйте в «Мои точки» справа.</div>
        </div>
    </section>

    <section class="acol" style="width: calc(25 * var(--srv-rem)); flex: none">
        <div class="box" use:autohide>
            <div class="box__h"><Icon name="crosshair" /><span>По координатам</span></div>
            <div class="arow">
                <span class="alabel">X</span><input class="ain ain--num amono" class:is-invalid={x !== '' && !isNum(x)} style="flex: 2; width: 0" aria-label="X или строка x, y, z"
                       bind:value={x} on:input={() => pasted = false} on:paste={onPasteX} />
                <span class="alabel">Y</span><input class="ain ain--num amono" class:is-invalid={y !== '' && !isNum(y)} style="flex: 1; width: 0" aria-label="Y" bind:value={y} />
                <span class="alabel">Z</span><input class="ain ain--num amono" class:is-invalid={z !== '' && !isNum(z)} style="flex: 1; width: 0" aria-label="Z" bind:value={z} />
            </div>
            <div class="arow">
                <span class="ahint agrow">{pasted ? 'Строка «x, y, z» разобрана по полям' : 'Можно вставить строку «x, y, z» прямо в поле X — она разложится по полям'}</span>
                <Btn cmd="tpc" kind="primary" icon="navigation" disabled={!coordsOk} on:click={() => action('tpc', { x: String(x), y: String(y), z: String(z) })}>Телепорт</Btn>
            </div>
        </div>

        <div class="box" use:autohide>
            <div class="box__h"><Icon name="navigation" /><span>Моя позиция</span></div>
            <div class="arow">
                <span class="posbox amono" style="color: {$mypos ? 'var(--text-primary)' : 'var(--text-muted)'}"
                      title={$mypos ? `${posText} · heading ${$mypos.h} · dim ${$mypos.dim}` : ''}>
                    {$mypos ? `${posText} · ${$mypos.h} · dim ${$mypos.dim}` : 'Нажмите «Получить»'}
                </span>
                <Btn cmd="mypos" icon="refresh-cw" on:click={() => action('mypos')}>Получить</Btn>
                <button class="abtn" type="button" disabled={!$mypos} on:click={copyPos}><Icon name={copied ? 'check' : 'copy'} /><span>{copied ? 'Скопировано' : 'Копировать'}</span></button>
            </div>
            <div class="ahint" style="margin-top: calc(0.375 * var(--srv-rem))">Формат: x, y, z · heading · dim</div>
        </div>

        <div class="box box--fill" use:autohide>
            <div class="box__h"><Icon name="star" /><span>Мои точки</span><span class="agrow"></span><span class="box__note">{myPoints.length} / 30</span></div>
            <div class="arow">
                <input class="ain ain--grow" maxlength="32" placeholder="Название текущей позиции" aria-label="Название точки" bind:value={pointName} />
                <Btn cmd="tpc" icon="save" disabled={!pointName.trim() || myPoints.length >= 30} on:click={() => { action('savepoint', { name: pointName }); pointName = ''; }}>Сохранить</Btn>
            </div>
            <div class="ascroll" style="margin-top: calc(0.5 * var(--srv-rem))">
                {#each myPoints as p, i}
                    <div class="mp">
                        <span class="agrow"><b class="aclamp">{p.name}</b><span class="amono amuted">{pf(p.x)}, {pf(p.y)}, {pf(p.z)}</span></span>
                        <Btn cmd="tpc" on:click={() => action('tppoint', { index: i })}>Перейти</Btn>
                        <button class="abtn {confirmDel === i ? 'abtn--confirm' : 'abtn--ghost'}" type="button" aria-label="Удалить точку" on:click={() => del(i)}>
                            <Icon name="trash-2" />{#if confirmDel === i}<span>Точно?</span>{/if}
                        </button>
                    </div>
                {:else}
                    <div class="aempty"><span class="aempty__x">Точек пока нет. Встаньте в нужное место и сохраните позицию.</span></div>
                {/each}
            </div>
        </div>
    </section>
</div>
