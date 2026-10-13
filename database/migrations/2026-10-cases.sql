-- Система кейсов: купленные кейсы, невыданные выигрыши, игровое время и гарант.
-- Применять к основной БД (ra3_main).
CREATE TABLE IF NOT EXISTS `case_owned` (
  `login`  varchar(50) NOT NULL,
  `caseid` int(11)     NOT NULL,
  `count`  int(11)     NOT NULL DEFAULT 0,
  PRIMARY KEY (`login`, `caseid`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `case_wins` (
  `id`        char(32)     NOT NULL,
  `login`     varchar(50)  NOT NULL,
  `caseid`    int(11)      NOT NULL,
  `itemindex` int(11)      NOT NULL,
  `name`      varchar(100) NOT NULL,
  `amount`    int(11)      NOT NULL,
  `price`     int(11)      NOT NULL,
  `created`   datetime     NOT NULL,
  PRIMARY KEY (`id`),
  KEY `login` (`login`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `case_state` (
  `login`    varchar(50)   NOT NULL,
  `playtime` int(11)       NOT NULL DEFAULT 0,
  `pity`     varchar(1024) NOT NULL DEFAULT '{}',
  PRIMARY KEY (`login`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
