<script>
    import { autohide } from '../access';
    import copy from 'copy-to-clipboard';
    import Btn from '../Btn.svelte';
    import { init, points, mypos, action } from '../store';

    let x = '', y = '', z = '';
    let pointName = '';
    let copied = false;

    const paste = (text) => {
        const parts = String(text || '').replace(/[^0-9\-\.,\s]/g, ' ').split(/[\s,]+/).filter(Boolean);
        if (parts.length >= 3) {
            x = parts[0]; y = parts[1]; z = parts[2];
        }
    };

    $: posText = $mypos ? `${$mypos.x}, ${$mypos.y}, ${$mypos.z}` : '';

    const copyPos = () => {
        if (!posText) return;
        copy(posText);
        copied = true;
        setTimeout(() => copied = false, 1500);
    };

    $: coordsOk = [x, y, z].every(v => v !== '' && v !== null && !isNaN(parseFloat(String(v).replace(',', '.'))));
</script>

<div class="ap-split">
    <div class="ap-col ap-grow">
        <div class="ap-card" use:autohide>
            <h3>Точки</h3>
            <div class="ap-grid">
                {#each ($init.presets || []) as p}
                    <Btn cmd="tpc" on:click={() => action('tppreset', { index: p.index })}>{p.name}</Btn>
                {/each}
            </div>
        </div>

        <div class="ap-card" use:autohide>
            <h3>По координатам</h3>
            <div class="ap-row">
                <input class="w100" placeholder="X" bind:value={x} on:paste={e => { const t = e.clipboardData.getData('text'); if (/[\s,]/.test(t.trim())) { e.preventDefault(); paste(t); } }} />
                <input class="w100" placeholder="Y" bind:value={y} />
                <input class="w100" placeholder="Z" bind:value={z} />
                <Btn cmd="tpc" kind="primary" disabled={!coordsOk} on:click={() => action('tpc', { x: String(x), y: String(y), z: String(z) })}>Телепорт (tpc)</Btn>
            </div>
            <div class="ap-muted">Можно вставить строку «x, y, z» в поле X целиком.</div>
        </div>

        <div class="ap-card" use:autohide>
            <h3>Моя позиция (mypos)</h3>
            <div class="ap-row">
                <Btn cmd="mypos" on:click={() => action('mypos')}>Получить</Btn>
                {#if $mypos}
                    <span class="ap-mono">{posText} · heading {$mypos.h} · dim {$mypos.dim}</span>
                    <button class="ap-btn" on:click={copyPos}>{copied ? 'Скопировано' : 'Копировать'}</button>
                {/if}
            </div>
        </div>
    </div>

    <div class="ap-col" style="width: 380px; min-width: 380px;">
        <div class="ap-card ap-col" style="height: 100%">
            <h3>Мои точки ({($points || []).length}/30)</h3>
            <div class="ap-row">
                <input class="ap-grow" maxlength="32" placeholder="Название текущей позиции" bind:value={pointName} />
                <Btn cmd="tpc" disabled={!pointName.trim()} on:click={() => { action('savepoint', { name: pointName }); pointName = ''; }}>Сохранить</Btn>
            </div>
            <div class="ap-scroll">
                {#each ($points || []) as p, i}
                    <div class="ap-list-item">
                        <div>
                            <div>{p.Name}</div>
                            <div class="ap-muted ap-mono">{p.X.toFixed(1)}, {p.Y.toFixed(1)}, {p.Z.toFixed(1)}</div>
                        </div>
                        <div class="ap-row" style="margin: 0">
                            <Btn cmd="tpc" on:click={() => action('tppoint', { index: i })}>ТП</Btn>
                            <button class="ap-btn danger" on:click={() => action('delpoint', { index: i })}>✕</button>
                        </div>
                    </div>
                {:else}
                    <div class="ap-empty">Сохранённых точек нет</div>
                {/each}
            </div>
        </div>
    </div>
</div>
