const {contextBridge,ipcRenderer}=require('electron');
const methods=['state','versions','create','settings','login','logout','play','catalog','install','files','toggle','import','folder','server','media','update-check','update-install','open-releases','news','open-news','compatibility','cosmetics-read','cosmetics-save','preset-plan','preset-install','curseforge-search','curseforge-install','open-curseforge','capture-list','capture-select','clip-save'];
const api=Object.fromEntries(methods.map(n=>[n,(...args)=>ipcRenderer.invoke(n,...args)]));
for(const e of ['status','changed','update'])api['on'+e[0].toUpperCase()+e.slice(1)]=fn=>{ipcRenderer.on(e,(_ev,v)=>fn(v));};
contextBridge.exposeInMainWorld('vexo',api);