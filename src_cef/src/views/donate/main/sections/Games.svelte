<script>
    import ProductCard from '../../ui/ProductCard.svelte';
    import ImgSapper from '../img/sapper.png';
    const onSapper = () => window.router.setView('DonateSapper');
</script>

<div class="ds-grid">
    <ProductCard img={ImgSapper} icon="bomb" title="Сапёр" tone="255, 149, 64"
        desc="Делайте ставку в RB и проходите поле ряд за рядом — чем дальше, тем выше множитель выигрыша."
        perks={["Ставка от 10 до 5 000 RB", "Множитель до ×3", "Забрать выигрыш можно в любой момент"]}
        cta="Играть" on:open={onSapper} on:buy={onSapper}>
        <span slot="price" class="ds-muted">Ставка от 10 RB</span>
    </ProductCard>
</div>
