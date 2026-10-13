// Подпись клавиши для HUD: неназначенная (код 0 и прочие «Нет» в json/keys.js) → "" — HUD рисует прочерк «—».
import keysName from 'json/keys.js';
export const keyLabel = (code) => { const n = keysName[code]; return n && n !== "Нет" ? n : ""; };
