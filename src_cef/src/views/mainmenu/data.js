// Данные главного меню — только то, что CEF уже получает (без изменений сервера):
//  • charData — ответ «server.gamemenu.updatestats» → client.inventory.stats (src_client/player/hud.js, getStatsData);
//    тот же источник, что у старого меню (views/player/menu/elements/stats.svelte).
//  • живые сторы char*/account* — обновляются событиями client.charStore.* / client.accountStore.* (деньги, уровень, VIP, UZC).
//  • serverDateTime — серверное время (PayDay каждый час в :00, Main.cs payDayTrigger).
import { derived } from 'svelte/store';
import { charData, charName, charUUID, charMoney, charBankMoney, charLVL, charEXP, charWorkID,
    charFractionID, charFractionLVL, charOrganizationID, charSim, charCreateDate } from 'store/chars';
import { accountRedbucks, accountVip, accountVipDate, accountSubscribe, accountSubscribeEnd, accountLogin } from 'store/account';
import fractions from 'json/fraction.js';
import jobs from 'json/jobs.js';
import vipinfo from 'json/vipinfo.js';

// Лицензии в порядке массива Licenses (как в старом меню)
export const LICENSES = [
    "Мотоцикл", "Легковой транспорт", "Грузовой транспорт", "Водный транспорт",
    "Вертолёт", "Самолёт", "Оружие", "Мед. карта", "Парамедик",
];

const num = (v) => Number(v) || 0;
const isText = (v) => typeof v === "string" && v !== "" && v !== "0" && isNaN(Number(v));
const bool = (v) => String(v).toLowerCase() === "true";

export const profile = derived(
    [charData, charName, charUUID, charMoney, charBankMoney, charLVL, charEXP, charWorkID,
        charFractionID, charFractionLVL, charOrganizationID, charSim, charCreateDate,
        accountRedbucks, accountVip, accountVipDate, accountSubscribe, accountSubscribeEnd, accountLogin],
    ([d, name, uuid, money, bank, lvl, exp, workId, fracId, fracLvl, orgId, sim, createDate,
        rb, vip, vipDate, sub, subEnd, login]) => {
        // В charData по умолчанию лежит заглушка стора — берём его только после реального ответ updatestats
        const real = !!d && d.Login !== undefined && d.TodayTime !== undefined;
        d = real ? d : {};
        const level = num(lvl) || num(d.LVL) || 1;
        const fractionId = num(fracId) || num(d.FractionID);
        const orgIdN = num(orgId) || num(d.OrganizationID);
        const vipLvl = num(vip);
        const simN = sim !== -1 && sim !== undefined && sim !== null && Number(sim) > 0 ? sim : (num(d.Sim) > 0 ? d.Sim : -1);
        return {
            name: (name || d.Name || "").replace(" ", "_"),
            uuid: num(uuid) || num(d.UUID),
            login: (typeof login === "string" && login) || d.Login || "",
            level,
            exp: num(exp) || num(d.EXP),
            expNeed: 3 + level * 3, // формула из старого меню (stats.svelte)
            money: num(money) || num(d.Money),
            bank: num(bank) || num(d.BankMoney),
            bankAccount: num(d.Bank),
            rb: num(rb),
            gender: d.Gender !== undefined ? bool(d.Gender) : null,
            isAdmin: !!d.isAdmin,
            wedding: d.WeddingName && d.WeddingName !== "Нет" ? d.WeddingName : "",
            sim: simN,
            createDate: d.CreateDate || createDate || "",
            work: jobs[num(workId) || num(d.WorkID)] || jobs[0],
            fractionId,
            fraction: fractionId > 0 ? (fractions[fractionId] || `#${fractionId}`) : "",
            fractionRank: fractionId > 0 ? (isText(d.FractionLVL) ? d.FractionLVL : isText(fracLvl) ? fracLvl : "") : "",
            orgId: orgIdN,
            orgRank: orgIdN > 0 && isText(d.OrganizationLVL) ? d.OrganizationLVL : "",
            // Media VIP (5) показывается как Diamond VIP с 999 днями
            vipMedia: vipLvl === 5,
            vipLvl: vipLvl === 5 ? 4 : vipLvl,
            vipName: vipLvl > 0 ? (vipinfo[vipLvl === 5 ? 4 : vipLvl] || `VIP ${vipLvl}`) : "",
            vipDate: vipLvl > 0 ? vipDate : "",
            // "false" — подписки нет; иначе дата следующей награды (как в донат-магазине, Premium.svelte)
            subActive: String(sub).toLowerCase() !== "false" && !!sub,
            subNext: String(sub).toLowerCase() !== "false" ? sub : "",
            subEnd: subEnd || "",
            warns: num(d.Warns),
            unwarn: d.Unwarn || "",
            wanted: num(d.Wanted),
            licenses: Array.isArray(d.Licenses) ? d.Licenses.map(Boolean) : null,
            time: {
                today: d.TodayTime, month: d.MonthTime, year: d.YearTime, total: d.TotalTime,
            },
            hasStats: real, // пришёл ответ updatestats
        };
    }
);
