// Доступ вкладки «Фракция» главного меню к планшету фракции/организации (тот же API, что у старого планшета F7):
// события client.<g>.main.* (src_client/table/frac.js | org.js), rpc <g>.main.*, ответы — window.listernEvent('table.*').
// g = "frac", если игрок во фракции, иначе "org", если в организации; иначе null.
import { get } from 'svelte/store';
import { executeClient, executeClientAsync } from 'api/rage';
import { charFractionID, charOrganizationID } from 'store/chars';

export const groupOf = () => (get(charFractionID) > 0 ? "frac" : (get(charOrganizationID) > 0 ? "org" : null));

export const api = (g) => ({
    call: (name, ...args) => executeClient(`client.${g}.main.${name}`, ...args),
    rpc: (name, ...args) => executeClientAsync(`${g}.main.${name}`, ...args).then((r) => {
        if (typeof r !== "string") return r;
        try { return JSON.parse(r); } catch (e) { return r; }
    }),
});

export const parse = (s) => { try { return typeof s === "string" ? JSON.parse(s) : s; } catch (e) { return null; } };

// Минуты → «12 ч 05 мин»
export const hm = (m) => { m = Math.max(0, Number(m) || 0); const h = Math.floor(m / 60); return h ? `${h} ч ${String(m % 60).padStart(2, "0")} мин` : `${m} мин`; };
