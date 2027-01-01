<script>
    import { translateText } from 'lang'
    import { fly } from 'svelte/transition';
    import { getQuest } from 'json/quests/quests.js';
    import { storeQuests, selectQuest } from 'store/quest'
    import keys from 'store/keys'
    import keysName from 'json/keys.js'
    import { keyLabel } from '../keyLabel.js'
    import { executeClient } from 'api/rage'
    import { isHelp } from 'store/hud'

    let QuestsList = [];
    let OldQuest = [];

    let quest = false;
    const onSelectQuest = (actorName) => {

        const listIndex = QuestsList.findIndex(q => q.ActorName == actorName);
        if (QuestsList [listIndex]) {
            quest = QuestsList [listIndex];
            return;
        }
        quest = false;
    }

    storeQuests.subscribe((value) => {
        if (value && value.length && OldQuest != value) {
            executeClient ("client.quest.selectQuest.Clear");

            OldQuest = value;
            QuestsList = [];

            value.forEach(questData => {
                const questInfo = getQuest(questData.ActorName, questData.Line);

                if (questInfo && questInfo.Title && questInfo.Tasks && questInfo.Tasks [questData.Stage]) {
                    executeClient ("client.quest.selectQuest.Add", questData.ActorName, (questInfo.Tasks.length - 1) === questData.Stage);

                    QuestsList.push ({
                        ActorName: questData.ActorName,
                        Title: questInfo.Title,
                        Text: questInfo.Tasks [questData.Stage],
                        Stage: questData.Stage,
                        Total: questInfo.Tasks.length
                    });
                }
            });
            QuestsList = QuestsList;

            if (!quest && QuestsList.length && typeof QuestsList [0] === "object" && typeof $selectQuest !== "string") {
                quest = QuestsList [0];
                selectQuest.set (quest.ActorName);
                return;
            }

            onSelectQuest ($selectQuest);
        }
    });

    selectQuest.subscribe((value) => {
        onSelectQuest (value);
    });
</script>
{#if quest && quest.Title && $isHelp}
    <!-- Макет Hud.dc.html: задание справа под балансами; I открывает меню с вкладкой «Квесты» -->
    <div class="srv-ui hd hd-q" in:fly={{ y: 50, duration: 500 }} out:fly={{ y: 50, duration: 250 }}>
        <div class="pl q" role="status" title="Окно по I, вкладка «Квесты»">
            <div class="q__h"><i class="ic ic-sm ic-flag" aria-hidden="true"></i><span class="clamp2">{@html quest.Title}</span></div>
            <div class="q__s clamp2">{#if quest.Total > 1}{quest.Stage + 1}/{quest.Total} · {/if}{@html quest.Text}</div>
            {#if quest.Total > 1}<div class="q__bar" aria-hidden="true">{#each Array(quest.Total) as _, i}<i class:on={i <= quest.Stage}></i>{/each}</div>{/if}
            <div class="q__f"><span class="k" class:is-none={!keyLabel($keys[12])}>{keyLabel($keys[12]) || "—"}</span><span>Меню → Задания</span></div>
        </div>
    </div>
{/if}