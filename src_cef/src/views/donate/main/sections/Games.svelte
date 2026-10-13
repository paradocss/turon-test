<script>
    import ProductCard from '../../ui/ProductCard.svelte';
    import ImgSapper from '../img/sapper.png';
    import { serverDonatePrices } from 'store/server';
    import { fmt } from '@/ui/ds/fmt.js';
    $: betMin = Number($serverDonatePrices.SapperBetMin) || 1;
    $: betMax = Number($serverDonatePrices.SapperBetMax) || 699;
    const onSapper = () => window.router.setView('DonateSapper');
</script>

<div class="ds-grid">
    <ProductCard img={ImgSapper} icon="bomb" title="Сапёр" tone="255, 149, 64"
        desc="Делайте ставку в UZC и проходите поле ряд за рядом — чем дальше, тем выше множитель выигрыша."
        perks={[`Ставка от ${fmt(betMin)} до ${fmt(betMax)} UZC`, "Множитель до ×3", "Забрать выигрыш можно в любой момент"]}
        cta="Играть" on:open={onSapper} on:buy={onSapper}>
        <span slot="price" class="ds-muted">Ставка от {fmt(betMin)} UZC</span>
    </ProductCard>
</div>
