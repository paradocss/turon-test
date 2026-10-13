<script>
    // Пополнение UZC. Внешний платёжный шлюз отключён — только информация, без сетевых запросов.
    import { serverDonatMultiplier } from 'store/server';
    import Modal from '../ui/Modal.svelte';
    import Icon from '../ui/Icon.svelte';
    import Coin from '../ui/Coin.svelte';
    export let close;
</script>

<Modal {close} width="calc(var(--u) * 620)">
    <div class="ds-topup">
        <div class="ds-topup__icon"><Coin /></div>
        <div class="ds-eyebrow">Пополнение баланса</div>
        <div class="ds-buy__title">Пополнение UZC</div>
        <div class="ds-note info"><Icon name="clock" />Пополнение через администрацию / сайт проекта — скоро. Следите за новостями сервера.</div>
        {#if $serverDonatMultiplier > 1}
            <div class="ds-note ok"><Icon name="sparkle" />Сейчас действует бонус ×{$serverDonatMultiplier} к пополнению.</div>
        {/if}
        <div class="ds-buy__label">Как получить UZC уже сейчас</div>
        <ul class="ds-perks">
            <li><Icon name="check" /><span>Подписка — UZC каждый день, забирайте награду раз в 24 часа</span></li>
            <li><Icon name="check" /><span>VIP Platinum и Diamond — UZC на счёт каждый PayDay</span></li>
            <li><Icon name="check" /><span>Выигрыши в кейсах и мини-играх</span></li>
        </ul>
        <div class="ds-buy__actions">
            <button class="ds-btn primary" on:click={close}>Понятно</button>
        </div>
    </div>
</Modal>
