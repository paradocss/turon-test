<script>
    export let count = 6;
    export let tall = false;
</script>

<div class="ds-grid">
    {#each Array(count) as _}
        <div class="ds-card ds-skel" class:tall>
            <div class="ds-skel__media"></div>
            <div class="ds-skel__line w60"></div>
            <div class="ds-skel__line w90"></div>
            <div class="ds-skel__line w40"></div>
        </div>
    {/each}
</div>
