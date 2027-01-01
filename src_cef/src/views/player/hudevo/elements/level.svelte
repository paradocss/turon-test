<script>
    import { fly } from 'svelte/transition';
    import { charLVL, charEXP } from 'store/chars'
    let visible = false;

    let level = -1;
    let maxExp = 0;
    let progress = 0;

    const GetMaxExp = (lvl) => {
        maxExp = 3 + lvl * 3;
    }

    const GetProgress = (exp) => {
        progress = exp * 100 / maxExp;
        
        if (progress > 100) progress = 100;
        else if (level != $charLVL) progress = 100;
    }

    window.updateLevel = async () => {
        onInit ();
        visible = true;
        await window.wait(500);
        GetProgress ($charEXP);
        await window.wait(5000);
        visible = false;
        if (level != $charLVL) {
            level = $charLVL;
            progress = 0;
            GetMaxExp (level);
            await window.wait(250);
            window.NewLvl ()
        }
    }

	const onInit = () => {
        if (level === -1) {
            level = $charLVL;
            GetMaxExp (level);
            GetProgress ($charEXP);
        }
    }
</script>
{#if visible}
    <div class="srv-ui hd hd-an" role="status" in:fly={{ y: -30, duration: 400 }} out:fly={{ y: -30, duration: 250 }}>
        <span class="an__lv"><span>{level}</span><em>→</em><span class="is-next">{level + 1}</span></span>
        <div class="an__b">
            <span class="an__tag">Опыт +1</span>
            <div class="an__t">До {level + 1} уровня — {Math.max(0, (3 + level * 3) - $charEXP)} EXP</div>
            <div class="an__bar"><i style="width: {progress}%"></i></div>
        </div>
    </div>
{/if}
