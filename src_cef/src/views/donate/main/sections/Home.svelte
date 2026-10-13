<script>
    import { getContext } from 'svelte';
    import { executeClient, executeClientAsync } from 'api/rage';
    import { accountUnique } from 'store/account';
    import Img from '../../ui/Img.svelte';
    import Icon from '../../ui/Icon.svelte';
    import Price from '../../ui/Price.svelte';
    import { toast } from '../../ui/toast.js';
    import { uniquePrice, tone } from '../../ui/pricing.js';

    const ds = getContext("donate");

    let ItemList = { packages: false, cases: false };
    let selected = null;
    let category = "";
    let isBuy = true;

    executeClientAsync("donate.getPack").then((result) => {
        if (result && typeof result === "string") {
            ItemList.packages = JSON.parse(result);
            getUnique();
        }
    });
    executeClientAsync("donate.roulette.getList").then((result) => {
        if (result && typeof result === "string") {
            ItemList.cases = JSON.parse(result).caseData;
            getUnique();
        }
    });

    const getUnique = () => {
        if (!ItemList.packages || !ItemList.cases) return;
        selected = null;
        isBuy = true;
        if ($accountUnique) {
            const d = $accountUnique.split("_");
            const list = ItemList[d[0]];
            if (list && list[d[1]]) {
                selected = list[d[1]];
                category = d[0];
                isBuy = !!Number(d[2]);
            }
        }
    };
    $: $accountUnique, getUnique();

    $: heroImg = !selected ? "" : category === "cases"
        ? document.cloud + `img/roulette/${selected.image}.png`
        : document.cloud + `donate/personal/${selected.id + 1}.png`;
    $: heroPerks = selected ? (selected.list && selected.list.length ? selected.list : (selected.desc ? [selected.desc] : [])) : [];

    const onHero = () => {
        getUnique();
        if (isBuy) return toast.error("Вы уже использовали данное предложение");
        if (category === "cases") ds.openCase(selected.index);
        else ds.buyPack(selected);
    };

    const onBattlePass = () => {
        executeClient("client.donate.close");
        executeClient("client.battlepass.open");
    };

    const TILES = [
        { id: "packs", title: "Наборы", text: "Деньги, транспорт, VIP и кейсы в одном пакете", icon: "box" },
        { id: "premium", title: "VIP и подписка", text: "Бонусы к зарплате, опыт и ежедневные награды", icon: "crown" },
        { id: "cases", title: "Кейсы", text: "Испытайте удачу — автомобили, одежда, оружие", icon: "gift" },
        { id: "services", title: "Персонаж", text: "Смена имени, внешности, снятие предупреждения", icon: "user" },
        { id: "numbers", title: "Номера", text: "Уникальный номер авто и SIM-карты", icon: "car" },
        { id: "exchange", title: "Обмен валюты", text: "Конвертация UZC в игровые деньги", icon: "exchange" },
    ];
</script>

<div class="ds-home">
    <div class="ds-hero-row">
        {#if selected}
            <div class="ds-hero" class:used={isBuy} style="--tone:255, 45, 85">
                <div class="ds-hero__info">
                    <div class="ds-badges static">
                        <span class="ds-badge sale">Предложение дня · −30%</span>
                        {#if isBuy}<span class="ds-badge muted">Использовано</span>{/if}
                    </div>
                    <div class="ds-hero__title">{selected.name}</div>
                    {#if heroPerks.length}
                        <ul class="ds-perks" class:cols={heroPerks.length > 3}>
                            {#each heroPerks.slice(0, 6) as p}<li><Icon name="check" /><span>{p}</span></li>{/each}
                        </ul>
                    {/if}
                    <div class="ds-hero__foot">
                        <Price price={Math.round(selected.price * 0.7)} oldPrice={selected.price} size="xl" />
                        <button class="ds-btn primary lg" disabled={isBuy} on:click={onHero}>
                            {isBuy ? "Предложение использовано" : category === "cases" ? "К кейсу" : "Купить со скидкой"}
                        </button>
                    </div>
                </div>
                <div class="ds-hero__media">
                    <div class="ds-card__glow big"></div>
                    <Img src={heroImg} alt={selected.name} icon={category === "cases" ? "gift" : "box"} />
                </div>
            </div>
        {:else if !ItemList.packages || !ItemList.cases}
            <div class="ds-hero ds-skel"><div class="ds-skel__line w40"></div><div class="ds-skel__line w60"></div></div>
        {/if}

        <div class="ds-promo" class:wide={!selected && ItemList.packages && ItemList.cases} style="--tone:175, 110, 255">
            <div class="ds-card__glow"></div>
            <div class="ds-promo__media"><Img src="" alt="Боевой пропуск" icon="ticket" /></div>
            <div class="ds-badges static"><span class="ds-badge new">Новинка</span></div>
            <div class="ds-promo__title">Боевой пропуск</div>
            <ul class="ds-perks">
                <li><Icon name="check" /><span>Более 300 уникальных заданий</span></li>
                <li><Icon name="check" /><span>Эксклюзивная одежда</span></li>
                <li><Icon name="check" /><span>Два уникальных автомобиля</span></li>
            </ul>
            <button class="ds-btn secondary" on:click={onBattlePass}>Перейти <Icon name="arrow" /></button>
        </div>
    </div>

    <div class="ds-section-title">Разделы магазина</div>
    <div class="ds-tiles">
        {#each TILES as t, i}
            <div class="ds-tile" style="--tone:{tone(i)}" on:click={() => ds.go(t.id)}>
                <div class="ds-tile__icon"><Icon name={t.icon} /></div>
                <div class="ds-tile__text">
                    <div class="ds-tile__title">{t.title}</div>
                    <div class="ds-tile__sub">{t.text}</div>
                </div>
                <div class="ds-tile__arrow"><Icon name="arrow" /></div>
            </div>
        {/each}
    </div>
</div>
