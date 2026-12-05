const {app}=require('electron');
let updater=null,ready=false,checking=false,last={phase:'idle',message:'Updates not checked'},send=()=>{};
function report(phase,message,extra={}){last={phase,message,...extra};send(last);}
function init(notify){
 send=notify;
 if(!app.isPackaged){report('disabled','Automatic updates are available in installed builds.');return;}
 try{
  updater=require('electron-updater').autoUpdater;
  updater.autoDownload=true;updater.autoInstallOnAppQuit=false;updater.allowPrerelease=false;updater.allowDowngrade=false;
  updater.on('checking-for-update',()=>report('checking','Checking GitHub Releases…'));
  updater.on('update-available',i=>report('available','Downloading Vexo '+i.version,{version:i.version}));
  updater.on('update-not-available',()=>report('current','You are up to date.'));
  updater.on('download-progress',p=>report('downloading','Downloading update…',{percent:Math.round(p.percent)}));
  updater.on('update-downloaded',i=>{ready=true;report('ready','Vexo '+i.version+' is ready to install.',{version:i.version});});
  updater.on('error',()=>report('error','Update unavailable. Check your connection or GitHub Releases.'));
  check().catch(()=>{});
 }catch{report('error','Updater initialization failed.');}
}
async function check(){if(!updater||checking||ready)return last;checking=true;try{await updater.checkForUpdates();}catch{report('error','No update feed available. Publish the release assets first.');}finally{checking=false;}return last;}
function install(canQuit){if(!ready||!updater)throw Error('No downloaded update');if(!canQuit)throw Error('Close Minecraft before updating.');updater.quitAndInstall(false,true);}
module.exports={init,check,install,state:()=>last};