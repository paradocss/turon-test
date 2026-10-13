-- =====================================================================================================
-- RB (RedBucks) -> UZC (UzCoin), one-time migration of live DB values.  F = 0.14018 UZC per 1 RB.
-- Run ONLY through scripts/migrate-uzc.ps1 -Apply (server stopped, backups taken). See docs/UZC-CONVERSION.md.
--
-- Two databases on the same server: main DB `ra3_main` and config DB `ra3_mainconfig` (= main + "config",
-- see Main.cs). Names are fully qualified; migrate-uzc.ps1 rewrites them if mainDB.json uses another name.
-- The file must be fed through stdin with --default-character-set=utf8mb4 (it contains Cyrillic text).
--
-- Rules (identical to docs/UZC-CONVERSION.md and to Get-UzcPrice / Get-UzcAmount in migrate-uzc.ps1):
--   price  (what is charged):  v = x*F;  v < 10 -> ROUND(v), min 1;  10..99 -> ...5 / ...9 (tie -> lower,
--                              i.e. t-1 / t+5 / t+9 with t = FLOOR(v/10)*10);  100..999 -> nearest ...9 step 10;
--                              >= 1000 -> nearest ...99 step 100 (ties -> lower).  x <= 0 is kept as is.
--   amount (what is granted):  ROUND(x*F) half-up, min 1 when x > 0.  x <= 0 is kept as is.
-- x*0.14018 is exact DECIMAL arithmetic in MariaDB, so results equal the Python/PowerShell reference.
--
-- Price examples (self-tested below, the transaction aborts on any mismatch):
--   SELECT 499 -> 69;  999 -> 139;  2499 -> 349;  7777 -> 1099;  99 -> 15;  12500 -> 1799 (1752.25 is nearer
--   to 1799 than to 1699; the "1749" figure in the task text is not on the ...99 grid);  160000 -> 22399;
--   250 -> 35;  50 -> 7;  1 -> 1;  71 -> 10;  5000 -> 699;  19999 -> 2799.
-- Amount examples:  4497240 -> 630423;  1000 -> 140;  250 -> 35;  35 -> 5;  30 -> 4;  1 -> 1;  99 -> 14.
--
-- Re-run protection: marker row in ra3_main.uzc_migration (PRIMARY KEY) is inserted first inside the
-- transaction, so a second run fails with "Duplicate entry" before touching any data.
-- =====================================================================================================

CREATE TABLE IF NOT EXISTS ra3_main.uzc_migration (
  `step`       varchar(64) NOT NULL,
  `applied_at` datetime    NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`step`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

SET autocommit = 0;
START TRANSACTION;

INSERT INTO ra3_main.uzc_migration (`step`) VALUES ('uzc-2026-10');

-- ---------------------------------------------------------------------------------------------------
-- Price map: every distinct price that must be converted with the "pretty" rule.
-- ---------------------------------------------------------------------------------------------------
DROP TEMPORARY TABLE IF EXISTS uzc_price;
CREATE TEMPORARY TABLE uzc_price (x INT NOT NULL PRIMARY KEY, p INT NULL) ENGINE=MEMORY;

-- self-test values
INSERT IGNORE INTO uzc_price (x) VALUES (1),(50),(71),(99),(250),(499),(999),(2499),(5000),(7777),(12500),(19999),(160000);

INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_bugs                WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_masks               WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_accessories  WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_bodyarmors   WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_bracelets    WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_decals       WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_ears         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_glasses      WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_hats         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_legs         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_masks        WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_shoes        WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_tops         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_torsos       WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_female_watches      WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_accessories    WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_bodyarmors     WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_bracelets      WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_decals         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_ears           WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_glasses        WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_hats           WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_legs           WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_masks          WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_shoes          WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_tops           WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_torsos         WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT donate FROM ra3_mainconfig.clothes_male_watches        WHERE donate > 0;
INSERT IGNORE INTO uzc_price (x) SELECT otherPrice FROM ra3_mainconfig.bus_products WHERE `type` = -2 AND otherPrice > 0;

-- The two formulas below are also extracted by migrate-uzc.ps1 (-DryRun) between the @...-begin/end
-- markers and compared with the PowerShell implementation. Keep them on the column name `x`.
UPDATE uzc_price SET p =
-- @price-formula-begin
CASE
  WHEN x <= 0 THEN x
  WHEN x * 0.14018 < 10 THEN GREATEST(1, ROUND(x * 0.14018))
  WHEN x * 0.14018 < 100 THEN FLOOR(x * 0.14018 / 10) * 10 + CASE
         WHEN x * 0.14018 - FLOOR(x * 0.14018 / 10) * 10 <= 2 THEN -1
         WHEN x * 0.14018 - FLOOR(x * 0.14018 / 10) * 10 <= 7 THEN 5
         ELSE 9 END
  WHEN x * 0.14018 < 1000 THEN CEILING((x * 0.14018 + 1) / 10 - 0.5) * 10 - 1
  ELSE CEILING((x * 0.14018 + 1) / 100 - 0.5) * 100 - 1
END
-- @price-formula-end
;

-- Amount rule, written inline below as:
-- @amount-formula-begin
-- CASE WHEN x <= 0 THEN x ELSE GREATEST(1, ROUND(x * 0.14018)) END
-- @amount-formula-end

DELIMITER $$
BEGIN NOT ATOMIC
  IF (SELECT COUNT(*) FROM uzc_price WHERE
        (x = 1 AND p <> 1) OR (x = 50 AND p <> 7) OR (x = 71 AND p <> 10) OR (x = 99 AND p <> 15) OR
        (x = 250 AND p <> 35) OR (x = 499 AND p <> 69) OR (x = 999 AND p <> 139) OR (x = 2499 AND p <> 349) OR
        (x = 5000 AND p <> 699) OR (x = 7777 AND p <> 1099) OR (x = 12500 AND p <> 1799) OR
        (x = 19999 AND p <> 2799) OR (x = 160000 AND p <> 22399) OR p IS NULL) > 0
     OR (SELECT CASE WHEN 4497240 <= 0 THEN 4497240 ELSE GREATEST(1, ROUND(4497240 * 0.14018)) END) <> 630423
     OR (SELECT GREATEST(1, ROUND(1 * 0.14018))) <> 1
  THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'uzc: rounding self-test failed, nothing changed';
  END IF;
END$$
DELIMITER ;

-- ---------------------------------------------------------------------------------------------------
-- Main DB: balances and pending payouts (amount rule)
-- ---------------------------------------------------------------------------------------------------
UPDATE ra3_main.accounts
   SET redbucks = CASE WHEN redbucks <= 0 THEN redbucks ELSE GREATEST(1, ROUND(redbucks * 0.14018)) END
 WHERE redbucks > 0;

UPDATE ra3_main.accounts
   SET ReceivedAwardDonate = CASE WHEN ReceivedAwardDonate <= 0 THEN ReceivedAwardDonate
                                  ELSE GREATEST(1, ROUND(ReceivedAwardDonate * 0.14018)) END
 WHERE ReceivedAwardDonate > 0;

UPDATE ra3_main.compensation
   SET Donate = GREATEST(1, ROUND(Donate * 0.14018))
 WHERE Donate > 0;

-- case_wins.price = sell-back value (copied from roulette.returnRB) -> amount rule;
-- case_wins.amount is a currency amount only for RedBucks/UzCoin prizes.
UPDATE ra3_main.case_wins
   SET price = GREATEST(1, ROUND(price * 0.14018))
 WHERE price > 0;

UPDATE ra3_main.case_wins
   SET amount = GREATEST(1, ROUND(amount * 0.14018))
 WHERE amount > 0 AND name IN ('RedBucks', 'UzCoin');

-- ---------------------------------------------------------------------------------------------------
-- Config DB: case prizes
-- ---------------------------------------------------------------------------------------------------
UPDATE ra3_mainconfig.roulette
   SET returnRB = GREATEST(1, ROUND(returnRB * 0.14018))
 WHERE returnRB > 0;

UPDATE ra3_mainconfig.roulette
   SET valueMin = CASE WHEN valueMin <= 0 THEN valueMin ELSE GREATEST(1, ROUND(valueMin * 0.14018)) END,
       valueMax = CASE WHEN valueMax <= 0 THEN valueMax ELSE GREATEST(1, ROUND(valueMax * 0.14018)) END
 WHERE name = 'RedBucks';

-- desc uses the values already converted above (MariaDB evaluates SET left to right on the updated row)
UPDATE ra3_mainconfig.roulette
   SET `desc` = CONCAT('от ', valueMin, ' до ', valueMax, ' UZC'),
       name   = 'UzCoin'
 WHERE name = 'RedBucks';

-- ---------------------------------------------------------------------------------------------------
-- Config DB: premium clothes and donate car dealership (price rule via uzc_price)
-- ---------------------------------------------------------------------------------------------------
UPDATE ra3_mainconfig.clothes_bugs               t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_masks              t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_accessories t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_bodyarmors  t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_bracelets   t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_decals      t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_ears        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_glasses     t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_hats        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_legs        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_masks       t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_shoes       t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_tops        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_torsos      t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_female_watches     t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_accessories   t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_bodyarmors    t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_bracelets     t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_decals        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_ears          t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_glasses       t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_hats          t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_legs          t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_masks         t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_shoes         t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_tops          t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_torsos        t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;
UPDATE ra3_mainconfig.clothes_male_watches       t JOIN uzc_price m ON m.x = t.donate SET t.donate = m.p WHERE t.donate > 0;

-- only type -2 (donate dealership) holds RB in otherPrice; other types are $ and stay untouched
UPDATE ra3_mainconfig.bus_products t JOIN uzc_price m ON m.x = t.otherPrice
   SET t.otherPrice = m.p
 WHERE t.`type` = -2 AND t.otherPrice > 0;

-- ---------------------------------------------------------------------------------------------------
-- Config DB: granted rewards (amount rule). type 3 = Donate.
-- ---------------------------------------------------------------------------------------------------
UPDATE ra3_mainconfig.bpawards        SET `count` = GREATEST(1, ROUND(`count` * 0.14018)) WHERE `type` = 3 AND `count` > 0;
UPDATE ra3_mainconfig.bpawardspremium SET `count` = GREATEST(1, ROUND(`count` * 0.14018)) WHERE `type` = 3 AND `count` > 0;

UPDATE ra3_mainconfig.everydayaward
   SET `count` = GREATEST(1, ROUND(`count` * 0.14018))
 WHERE `type` = 3 AND `count` > 0;
UPDATE ra3_mainconfig.everydayaward
   SET `desc` = CONCAT(`count`, ' UZC')
 WHERE `type` = 3;

DROP TEMPORARY TABLE IF EXISTS uzc_price;

COMMIT;

SELECT 'uzc-2026-10 committed' AS result;
