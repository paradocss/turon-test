/*import axios from 'axios';
import { accountLogin, accountData } from 'store/account'

let data = {};
accountData.subscribe(value => {
	data = value;
}); 


let loginUser = "";
accountLogin.subscribe(value => {
	loginUser = value;
});

const code = 'UA-138889592-2';
const ec = 'ra_game';

window.inAdvertisement = (event1, event2) => {
    try {
        console.log("inAdvertisement")
        console.log(loginUser)
        let url = `https://www.google-analytics.com/collect?v=1&tid=${code}&cid=${data.Login}&el=${data.Email}&t=event&ec=${ec}`;
        console.log(url)
        url += `&ea=${event1}`
        if (event2) 
            url += `&ev=${event2}`
        console.log(url)
    
        axios.get(url);
    } catch (err) {
        //return false;
    }
}*/

// Отправка событий в Google Analytics (с e-mail игрока) удалена.
window.inAdvertisement = (event1, event2) => {};
