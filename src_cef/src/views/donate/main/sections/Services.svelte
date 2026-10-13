<script>
    import { getContext } from 'svelte';
    import { executeClient } from 'api/rage';
    import { validate } from 'api/validation';
    import ProductCard from '../../ui/ProductCard.svelte';
    import { toast } from '../../ui/toast.js';
    import { serverDonatePrices } from 'store/server';

    import ImgP_1 from '../img/p_1.svg';
    import ImgP_2 from '../img/p_2.svg';
    import ImgP_3 from '../img/p_3.svg';

    const ds = getContext("donate");

    const baseList = [
        {
            id: 0, isName: true, icon: "idcard", img: ImgP_1, key: "ChangeName", price: 109, tone: "64, 156, 255",
            name: "Смена имени",
            text: "Позволяет один раз сменить имя одного вашего персонажа. Персонаж забудет о совершённых ранее рукопожатиях, инвентарь и статистика не изменятся — только никнейм.",
        },
        {
            id: 1, icon: "face", img: ImgP_2, key: "ChangeAppearance", price: 139, tone: "175, 110, 255",
            name: "Смена внешности",
            text: "Персонаж будет отправлен в редактор внешности (как при создании), где вы сможете заново настроить его облик. Инвентарь и татуировки сохранятся.",
        },
        {
            id: 2, icon: "shield", img: ImgP_3, key: "Unwarn", price: 139, tone: "52, 199, 120",
            name: "Снятие предупреждения",
            text: "Снимает 1 warn от администрации. При двух предупреждениях услугу нужно оплатить дважды. При трёх warn персонаж автоматически блокируется на 30 дней.",
        },
    ];
    // Цены в UZC — из settings/donatePrices.json (client.donatePrices); значения выше — запасные
    $: list = baseList.map((item) => ({ ...item, price: Number($serverDonatePrices[item.key]) > 0 ? Number($serverDonatePrices[item.key]) : item.price }));

    let FirstName = "";
    let LastName = "";

    const onBuy = (item) => {
        let newName = "";
        if (item.isName) {
            let check = validate("name", FirstName);
            if (!check.valid) return toast.error(check.text);
            check = validate("surname", LastName);
            if (!check.valid) return toast.error(check.text);
            newName = `${FirstName}_${LastName}`;
        }
        ds.openBuy({
            title: item.name,
            img: item.img,
            icon: item.icon,
            tone: item.tone,
            desc: item.text,
            perks: item.isName ? [`Новое имя: ${newName}`] : [],
            price: item.price,
            onConfirm: () => executeClient("client.donate.buy.char", item.id, newName),
        });
    };
</script>

<div class="ds-grid wide">
    {#each list as item}
        <ProductCard img={item.img} icon={item.icon} title={item.name} desc={item.text} price={item.price} tone={item.tone}
            on:buy={() => onBuy(item)}>
            {#if item.isName}
                <div class="ds-fields" on:click|stopPropagation>
                    <input class="ds-input" placeholder="Имя" type="text" bind:value={FirstName} maxlength="25" />
                    <input class="ds-input" placeholder="Фамилия" type="text" bind:value={LastName} maxlength="25" />
                </div>
            {/if}
        </ProductCard>
    {/each}
</div>
