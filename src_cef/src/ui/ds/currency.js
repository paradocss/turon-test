// Донат-валюта интерфейса. Единственное место, где задаётся её подпись:
// DONATE — короткая метка в ценах и балансах («UZC»), DONATE_NAME — полное имя («UzCoin», 1 UZC = 1 000 сум).
// Имена сторов/полей (accountRedbucks, Redbucks, PriceRB) и события сервера не меняются — это только отображение.
export const DONATE = "UZC";
export const DONATE_NAME = "UzCoin";
// Сервер и старые данные могут присылать валюту как "RB" — считаем её той же донат-валютой.
export const isDonateCurrency = (cur) => cur !== "$" && cur !== "money";
