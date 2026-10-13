-- =====================================================================================================
-- Wipe of phone numbers before the Uzbek format (+998 KK XXX-XX-XX, stored as 9-digit int, see
-- dotnet/resources/NeptuneEvo/Players/Phone/Sim/Repository.cs). Old 4..7-digit numbers are removed:
--   * characters.sim -> -1, characters.contacts -> '{}'
--   * SIM-card items (item_id 271, item_data = number) deleted everywhere (inventory, warehouses, houses...)
--   * pending case wins "Сим-карта" deleted (their amount is the old number)
--   * SMS (phonemessage) deleted; phoneinfo contacts / blackList / recents reset (settings and gallery kept)
--   * advertised.AuthorSIM (ads author number) -> 0
-- Players buy a new SIM in 24/7 (operators 90/93/95/97) or a premium number in the donate shop (99/88/77/66/55).
--
-- Run through scripts/deploy-full.ps1 -Migrate (server stopped, tables dumped first). Feed via stdin with
-- --default-character-set=utf8mb4. Re-run protection: marker row 'phones-2026-10' in ra3_main.uzc_migration.
-- =====================================================================================================

CREATE TABLE IF NOT EXISTS ra3_main.uzc_migration (
  `step`       varchar(64) NOT NULL,
  `applied_at` datetime    NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`step`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

SET autocommit = 0;
START TRANSACTION;

INSERT INTO ra3_main.uzc_migration (`step`) VALUES ('phones-2026-10');

SELECT
  (SELECT COUNT(*) FROM ra3_main.characters WHERE sim <> -1)                 AS chars_with_sim,
  (SELECT COUNT(*) FROM ra3_main.items_data WHERE item_id = 271)             AS sim_items,
  (SELECT COUNT(*) FROM ra3_main.case_wins WHERE name = 'Сим-карта')         AS sim_case_wins,
  (SELECT COUNT(*) FROM ra3_main.phonemessage)                               AS sms,
  (SELECT COUNT(*) FROM ra3_main.advertised WHERE AuthorSIM <> 0)            AS ads_with_sim;

UPDATE ra3_main.characters SET sim = -1, contacts = '{}' WHERE sim <> -1 OR sim IS NULL OR contacts <> '{}' OR contacts IS NULL;
DELETE FROM ra3_main.items_data WHERE item_id = 271;
DELETE FROM ra3_main.case_wins WHERE name = 'Сим-карта';
DELETE FROM ra3_main.phonemessage;
UPDATE ra3_main.phoneinfo SET contacts = '{}', blackList = '[]', recents = '[]';
UPDATE ra3_main.advertised SET AuthorSIM = 0 WHERE AuthorSIM <> 0;

COMMIT;

SELECT 'phones-2026-10 committed' AS result;
