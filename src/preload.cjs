const {contextBridge,ipcRenderer}=require('electron');
const methods=['state','versions','create','settings','login','logout','play','catalog','install','files','toggle','import','folder','server','media'];
const api=Object.fromEntries(methods.map(n=>[n,(...args)=>ipcRenderer.invoke(n,...args)]));
for(const e of ['status','changed'])api['on'+e[0].toUpperCase()+e.slice(1)]=fn=>{ipcRenderer.on(e,(_ev,v)=>fn(v));};
contextBridge.exposeInMainWorld('vexo',api);