# Админ-команды RedAge

Формат: `/команда аргументы`. `id` — ID игрока онлайн (виден над головой и в `/id ник`). Аргумент с `…` — текст до конца строки, с `?` — необязательный.
У тебя уровень **9**: доступно всё.

## Выдать себе донат
- `/id Mark_Tomas` — узнать свой ID (или смотри над головой)
- `/givereds ID сумма` — RedBucks (донат-валюта), например `/givereds 0 10000`
- `/givevip ID уровень дни` — VIP
- `/givemoney ID сумма` — наличные $


## Уровень 1

| Команда | Аргументы | Что делает |
|---|---|---|
| `/a` | message… | админ-чат |
| `/admins` | — | кто из админов онлайн |
| `/agm` | — | режим бога (админ) |
| `/asms` | id msg… | личное сообщение игроку от админа |
| `/checkdim` | id | измерение игрока |
| `/checkwanted` | id | розыск игрока |
| `/flip` | id | перевернуть машину игрока |
| `/fz` | id | заморозить игрока |
| `/getvip` | id | VIP игрока |
| `/hp` | — | вылечить себя |
| `/id` | target | найти ID по нику |
| `/inv` | — | невидимость |
| `/kl` | — | лог убийств |
| `/mute` | id time reason… | мут (мин, причина) |
| `/mypos` | — | координаты |
| `/nhistory` | id uuid? | история наказаний |
| `/offmute` | target time reason… | мут оффлайн |
| `/offstats` | Name | статистика оффлайн |
| `/offunmute` | target… |  |
| `/ptime` | id | время игры |
| `/redname` | — |  |
| `/setdim` | id dim | сменить измерение игрока |
| `/setdimcar` | id newDimensionNumber |  |
| `/slap` | id |  |
| `/sp` | id | следить за игроком |
| `/stats` | id | статистика игрока |
| `/takemask` | id |  |
| `/tpc` | cords… | телепорт на координаты |
| `/tpcarnumber` | veh_number |  |
| `/unfz` | id | разморозить |
| `/unmute` | id |  |

## Уровень 2

| Команда | Аргументы | Что делает |
|---|---|---|
| `/carnumber` | number |  |
| `/check` | id |  |
| `/checkkill` | id |  |
| `/fixcar` | — | починить машину |
| `/fixcarid` | id |  |
| `/jail` | id time reason… | тюрьма (мин, причина) |
| `/kick` | id reason… | кикнуть |
| `/offjail` | targetName time reason… |  |
| `/offunjail` | targetName… |  |
| `/spawn` | id | отправить на спавн |
| `/spveh` | — | заспавнить машину игроку |
| `/spvehid` | id |  |
| `/tp` | id | телепорт к игроку |
| `/unjail` | id | выпустить |

## Уровень 3

| Команда | Аргументы | Что делает |
|---|---|---|
| `/ban` | id time reason… | бан (дни, причина) |
| `/checkmoney` | id |  |
| `/clear` | id | очистить чат |
| `/delad` | id reason |  |
| `/gm` | id | бессмертие |
| `/kill` | id |  |
| `/metp` | id | игрока к себе |
| `/metpcar` | id |  |
| `/mpo` | text… |  |
| `/mpplayers` | — |  |
| `/mppos` | — |  |
| `/sethp` | id hp | выставить здоровье |
| `/startmp` | — |  |
| `/tpbiz` | id |  |
| `/tpcar` | id | телепорт к машине |
| `/tphouse` | id |  |
| `/warn` | id reason… | варн |

## Уровень 4

| Команда | Аргументы | Что делает |
|---|---|---|
| `/delmyveh` | — |  |
| `/delobj` | — |  |
| `/delveh` | — | удалить машину |
| `/delvehall` | — |  |
| `/delvehid` | id |  |
| `/global` | message… | объявление всем |
| `/hardban` | id time reason… |  |
| `/offban` | name time reason… | бан оффлайн |
| `/offhardban` | name time reason… |  |
| `/offwarn` | targetName reason… |  |
| `/revive` | id | поднять игрока |
| `/sendcreator` | id |  |
| `/veh` | name a b | заспавнить машину (модель) |

## Уровень 5

| Команда | Аргументы | Что делает |
|---|---|---|
| `/accept` | id |  |
| `/afuel` | fuel |  |
| `/delfrac` | id | выгнать из фракции |
| `/delgun` | id |  |
| `/deljob` | id |  |
| `/delleader` | id | снять лидера |
| `/getlogin` | id |  |
| `/giveammo` | ID type amount? |  |
| `/givegun` | id wname serial | выдать оружие |
| `/offdelfrac` | name |  |
| `/offunwarn` | targetName |  |
| `/sban` | id time reason… |  |
| `/setar` | id ar | изменить уровень админки |
| `/setleader` | id fracid | сделать лидером фракции |
| `/setname` | id newName… | сменить имя |
| `/setnameoff` | curient newName… |  |
| `/skipquest` | id |  |
| `/stopmatwars` | — |  |
| `/unban` | name… | разбан |
| `/unbanip` | ip… |  |
| `/unwarn` | id | снять варн |

## Уровень 6

| Команда | Аргументы | Что делает |
|---|---|---|
| `/acancel` | id |  |
| `/agl` | id |  |
| `/alog` | — |  |
| `/bonussync` | — |  |
| `/delobjects` | locationName |  |
| `/getrb` | id |  |
| `/givehc` | id amount |  |
| `/givehcrad` | radius amount |  |
| `/goadditem` | Name Value Data |  |
| `/hideme` | — | спрятаться из списка |
| `/ishard` | id |  |
| `/medialist` | — |  |
| `/nalog` | — |  |
| `/pa` | dict anim flag |  |
| `/promosync` | — |  |
| `/sa` | — |  |
| `/sac` | id draw texture |  |
| `/sc` | id draw texture |  |
| `/setbizmafia` | mafia |  |
| `/setcolour` | gangid |  |
| `/setskin` | id pedModel | сменить скин |
| `/setvehcord` | — |  |
| `/skick` | id | тихий кик |
| `/skin` | pedModel |  |
| `/startmatwars` | — |  |
| `/szstate` | sz |  |
| `/tsc` | — |  |
| `/unhardban` | name… |  |

## Уровень 7

| Команда | Аргументы | Что делает |
|---|---|---|
| `/aclear` | target reason… |  |
| `/arank` | id rank |  |
| `/banlogin` | login time reason… |  |
| `/deladmin` | id | снять админа |
| `/enablefunc` | name toogled |  |
| `/fclear` | fraction |  |
| `/giveexp` | id exp | выдать опыт |
| `/givelvl` | id lvl | выдать уровень |
| `/givevip` | id rank days | выдать VIP (уровень, дни) |
| `/offarank` | target rank |  |
| `/offdeladmin` | target |  |
| `/offgivevip` | rank days login |  |
| `/payday` | — | выдать зарплату всем |
| `/restart` | — | перезапуск сервера |
| `/save` | name |  |
| `/setadmin` | id | назначить админа |
| `/setfamily` | orgId status |  |
| `/setfractun` | cat? id? | назначить во фракцию |
| `/setfracveh` | vehname rank c1 c2 |  |
| `/spvehs` | — |  |
| `/stt` | power? torque? | время сервера |
| `/svh` | health? | сохранить позицию машины |
| `/svm` | type index |  |
| `/svn` | r g b alpha |  |
| `/vehs` | name a b count | список машин игрока |

## Уровень 8

| Команда | Аргументы | Что делает |
|---|---|---|
| `/additem` | Name Value Data | выдать предмет |
| `/carcoupon` | id vehicle |  |
| `/changestock` | fractionId item amount add? |  |
| `/creategarage` | type |  |
| `/delbliporg` | orgId |  |
| `/fsetcmd` | cmd fractionId access |  |
| `/givecarnumber` | oldNum newNum |  |
| `/giveclothes` | id wname serial | выдать одежду |
| `/givemoney` | id money | выдать наличные $ |
| `/givereds` | id amount | выдать донат-валюту (RedBucks) |
| `/offgivemoney` | name money |  |
| `/offgivereds` | name amount |  |
| `/setbliporg` | orgId sprite color |  |
| `/setmicrophone` | id value |  |
| `/setprod` | id | склад бизнеса |
| `/takeoffbiz` | bizid byaclear? |  |
| `/vehchange` | newmodel |  |
| `/vlist` | — |  |

## Уровень 9

| Команда | Аргументы | Что делает |
|---|---|---|
| `/changebizprice` | newPrice |  |
| `/changebiztax` | bizid taxes? |  |
| `/changehouseprice` | newPrice |  |
| `/createbusiness` | govPrice type taxes? | создать бизнес |
| `/createhouse` | type price |  |
| `/createsafe` | id distance min max address… |  |
| `/createunloadpoint` | bizid |  |
| `/deletebusiness` | bizid | удалить бизнес |
| `/deleteproducts` | id |  |
| `/delhouseowner` | — |  |
| `/dmgmodif` | id dmg |  |
| `/givecase` | id caseid | выдать кейс |
| `/giveredsall` | amount | RedBucks всем онлайн |
| `/hidenick` | — | скрыть ник |
| `/housechange` | newOwner |  |
| `/housetypeprice` | type newPrice |  |
| `/loadipl` | ipl |  |
| `/loadprop` | str inttype? |  |
| `/muted` | id |  |
| `/newsimcard` | id newnumber |  |
| `/removegarage` | — |  |
| `/removehouse` | id withgarage? |  |
| `/removesafe` | — |  |
| `/setgarage` | ID |  |
| `/setparkplace` | price |  |
| `/setproductbyindex` | id index product |  |
| `/setvehdirt` | dirt |  |
| `/sl` | toggle |  |
| `/st` | hours minutes seconds | время |
| `/starteffect` | effect dur? loop? |  |
| `/stopeffect` | effect |  |
| `/sw` | weather | погода |
| `/unloadipl` | ipl |  |
| `/unloadprop` | str inttype? |  |
| `/vehcustom` | cat? id? |  |
| `/vehcustompcolor` | r g b mod? |  |
| `/vehcustomscolor` | r g b mod? |  |
