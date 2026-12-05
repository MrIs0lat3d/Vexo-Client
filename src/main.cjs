const {app,BrowserWindow,ipcMain,dialog,shell,Menu,desktopCapturer}=require('electron'),fs=require('node:fs/promises'),path=require('node:path'),os=require('node:os'),crypto=require('node:crypto'),catalog=require('./catalog.cjs'),auth=require('./auth.cjs'),project=require('../config/project.json');
const updates=require('./updates.cjs'),compat=require('./compat.cjs'),cosmetics=require('./cosmetics.cjs'),runtime=require('./runtime.cjs'),performance=require('./performance.cjs'),curseforge=require('./curseforge.cjs'),social=require('./social.cjs');
let win,root,state,session=null,logging=false,restoring=true;const running=new Set();
const manifest='https://piston-meta.mojang.com/mc/game/version_manifest_v2.json';
const defaults={instances:[],servers:[],accent:'#ff7c1d',java:'auto',ram:4096,render:12,simulation:8,clientId:project.microsoftClientId,autoRotate:true,multiplayerCosmetics:false};
async function json(url){const r=await fetch(url,{signal:AbortSignal.timeout(30000)});if(!r.ok)throw Error('HTTP '+r.status);return r.json();}
function snapshot(){const p=session?.profile;return {...state,restoring,version:app.getVersion(),update:updates.state(),authConfigured:!!state.clientId,memory:Math.floor(os.totalmem()/1048576),cpu:os.cpus()[0]?.model,profile:p?{...p,role:project.owner.uuid&&p.id.replace(/-/g,'')===project.owner.uuid.replace(/-/g,'')?project.owner.role:null}:null,owner:project.owner};}
async function save(){const temp=path.join(root,crypto.randomUUID()+'.tmp');await fs.writeFile(temp,JSON.stringify(state,null,2));await fs.rename(temp,path.join(root,'state.json'));}
const send=(event,value)=>{if(win&&!win.isDestroyed())win.webContents.send(event,value);};
const accountFile=()=>path.join(root,'account.enc');
function get(id){const i=state.instances.find(x=>x.id===id);if(!i)throw Error('Select an instance');return i;}
const dir=i=>path.join(root,'instances',i.id);
function handle(name,fn){ipcMain.handle(name,async(e,...args)=>{if(e.sender!==win.webContents||e.senderFrame!==win.webContents.mainFrame)throw Error('Untrusted request');return fn(...args);});}
function writable(i){if(running.has(i.id))throw Error('Close Minecraft first');}
async function files(i,t){if(!catalog.folders[t])throw Error('Invalid content type');const d=path.join(dir(i),catalog.folders[t]);await fs.mkdir(d,{recursive:true});return (await fs.readdir(d,{withFileTypes:true})).filter(x=>x.isFile()).map(x=>x.name);}
async function launch(id){const i=get(id);writable(i);running.add(id);let started=false,socialSession=null;try{
 if(!session||session.expires<Date.now()+60000)session=await auth.restore(accountFile(),state.clientId);
 if(!session)throw Error('Sign in with Microsoft first. Minecraft Java ownership is required.');
 const core=require('@xmcl/core'),installer=require('@xmcl/installer'),location=dir(i);
 await fs.rm(path.join(location,'config','vexo-social-session.json'),{force:true});
 const m=await json(manifest),v=m.versions.find(x=>x.id===i.version);if(!v)throw Error('Version missing from manifest');
 const metadata=await json(v.url);const java=await runtime.select(root,state.java,metadata.javaVersion?.majorVersion||8,t=>send('status',t));if(!compat.loaderAllowed(i.version,i.loader))throw Error('This loader does not support this Minecraft version.');
 send('status','Installing Minecraft…');await installer.install(v,location);
 let version=i.version;
 if(i.loader==='fabric'||i.loader==='quilt'){const base=i.loader==='fabric'?'https://meta.fabricmc.net/v2':'https://meta.quiltmc.org/v3';const rows=await json(base+'/versions/loader/'+encodeURIComponent(i.version));const e=i.loaderVersion?rows.find(x=>x.loader.version===i.loaderVersion):rows.find(x=>x.loader.stable)||rows[0];if(!e)throw Error('No compatible loader');const p=await json(base+'/versions/loader/'+encodeURIComponent(i.version)+'/'+encodeURIComponent(e.loader.version)+'/profile/json');version=catalog.segment(p.id);const folder=path.join(location,'versions',version);await fs.mkdir(folder,{recursive:true});await fs.writeFile(path.join(folder,version+'.json'),JSON.stringify(p));}
 if(i.loader==='forge'){let v=i.loaderVersion;if(!v){const p=await json('https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json');v=p.promos[i.version+'-recommended']||p.promos[i.version+'-latest'];}if(!v)throw Error('No Forge version; specify a compatible loader version');version=await installer.installForge({version:v,mcversion:i.version},location,{java:java});}
 if(i.loader==='neoforge'){if(!i.loaderVersion)throw Error('Specify a compatible NeoForge version');version=await installer.installNeoForged('neoforge',i.loaderVersion,location,{java:java});}
 if(version!==i.version)await installer.installDependencies(await core.Version.parse(location,version),{});
 if(!session||session.expires<Date.now()+60000)throw Error('Session expired during install. Try again.');
 const options=path.join(location,'options.txt');let lines=[];try{lines=(await fs.readFile(options,'utf8')).split(/\r?\n/);}catch(e){if(e.code!=='ENOENT')throw e;}const values={renderDistance:state.render,simulationDistance:state.simulation};lines=lines.filter(x=>x&&!Object.keys(values).some(k=>x.startsWith(k+':')));for(const [k,v] of Object.entries(values))lines.push(k+':'+v);await fs.writeFile(options,lines.join('\n')+'\n');
 const module=compat.moduleFile(i.version,i.loader);
 if(module){
 const bundled=path.join(__dirname,'../assets/client',module);
 let available=true;try{await fs.access(bundled);}catch(e){if(e.code!=='ENOENT')throw e;available=false;}
 if(available){if(i.loader==='fabric')await catalog.install(i,'mod','P7dR8mSH',location);const d=path.join(location,'mods');await fs.mkdir(d,{recursive:true});await fs.copyFile(bundled,path.join(d,module));}
 else send('status','Vexo module not bundled; launching base '+i.loader+' instance.');
 }
 if(i.loader==='fabric'&&i.version==='1.21.1'&&state.multiplayerCosmetics&&project.cosmeticServiceUrl){try{socialSession=await social.connect(project.cosmeticServiceUrl,session,location);}catch(e){send('status','Cosmetic sync unavailable; using local cosmetics.');}}
 send('status','Launching '+i.name+'…');const start=Date.now();const p=await core.launch({gamePath:location,resourcePath:location,javaPath:java,version,gameProfile:{id:session.profile.id,name:session.profile.name},accessToken:session.accessToken,maxMemory:state.ram,minMemory:512,launcherName:'Vexo Client'});started=true;p.stdout?.resume();p.stderr?.resume();p.once('error',()=>{running.delete(id);social.disconnect(socialSession);send('status','Minecraft failed to start.');});p.once('exit',async code=>{running.delete(id);await social.disconnect(socialSession);i.seconds+=Math.round((Date.now()-start)/1000);await save().catch(()=>{});send('changed',snapshot());send('status','Minecraft exited ('+code+')');});return 'Minecraft process started';
 }finally{if(!started){running.delete(id);await social.disconnect(socialSession);}}
}
const locked=app.requestSingleInstanceLock();
if(!locked)app.quit();
app.on('second-instance',()=>{if(win&&!win.isDestroyed()){if(win.isMinimized())win.restore();win.show();win.focus();}});
async function boot(){
 Menu.setApplicationMenu(null);
 root=path.join(app.getPath('userData'),'vexo-data');await fs.mkdir(root,{recursive:true});try{state={...defaults,...JSON.parse(await fs.readFile(path.join(root,'state.json'),'utf8'))};}catch(e){if(e.code!=='ENOENT'){await fs.copyFile(path.join(root,'state.json'),path.join(root,'state-recovery-'+Date.now()+'.json')).catch(()=>{});}state=structuredClone(defaults);}
 if(state.java==='java')state.java='auto';
 if(project.microsoftClientId)state.clientId=project.microsoftClientId;
 win=new BrowserWindow({width:1330,height:820,minWidth:960,minHeight:650,show:false,backgroundColor:'#111319',title:'Vexo Client',titleBarStyle:'hidden',titleBarOverlay:{color:'#16191f',symbolColor:'#c9cbd2',height:37},webPreferences:{preload:path.join(__dirname,'preload.cjs'),contextIsolation:true,nodeIntegration:false,sandbox:true}});
 win.once('ready-to-show',()=>win.show());
 win.webContents.on('did-fail-load',(_e,code,description)=>{if(code!==-3){win.show();dialog.showErrorBox('Vexo Client startup','Launcher UI could not load: '+description);}});
 win.webContents.on('render-process-gone',(_e,details)=>{dialog.showErrorBox('Vexo Client','Renderer stopped: '+details.reason);});
 win.webContents.setWindowOpenHandler(()=>({action:'deny'}));win.webContents.on('will-navigate',e=>e.preventDefault());
 handle('state',snapshot);
 let captureSource=null;
 win.webContents.session.setDisplayMediaRequestHandler((req,cb)=>{const s=captureSource;captureSource=null;if(!s||!req.userGesture||req.frame!==win.webContents.mainFrame||Date.now()>s.until)return cb({});cb({video:s.source});});
 handle('capture-list',async()=>{const sources=await desktopCapturer.getSources({types:['window'],thumbnailSize:{width:0,height:0}});return sources.filter(s=>/^Minecraft\b/i.test(s.name)).map(s=>({id:s.id,name:s.name}));});
 handle('capture-select',async id=>{const sources=await desktopCapturer.getSources({types:['window'],thumbnailSize:{width:0,height:0}});const source=sources.find(s=>s.id===id&&/^Minecraft\b/i.test(s.name));if(!source)throw Error('Select a running Minecraft window.');captureSource={source,until:Date.now()+15000};return true;});
 handle('clip-save',async bytes=>{if(!(bytes instanceof Uint8Array)||bytes.byteLength<4||bytes.byteLength>150000000||Buffer.from(bytes.subarray(0,4)).toString('hex')!=='1a45dfa3')throw Error('Expected a WebM clip under 150 MB.');const result=await dialog.showSaveDialog(win,{defaultPath:'Vexo-clip-'+Date.now()+'.webm',filters:[{name:'WebM video',extensions:['webm']}]});if(result.canceled)return 'Save cancelled';await fs.writeFile(result.filePath,Buffer.from(bytes));return 'Clip saved';});
 handle('preset-plan',(id,p)=>performance.plan(get(id),p));
 handle('preset-install',async(id,p)=>{const i=get(id);writable(i);return performance.install(i,p,dir(i));});
 handle('curseforge-search',(id,t,q)=>curseforge.search(get(id),t,q));
 handle('curseforge-install',(id,t,p)=>{const i=get(id);writable(i);return curseforge.install(i,t,p,dir(i));});
 handle('open-curseforge',()=>shell.openExternal('https://www.curseforge.com/minecraft'));
 handle('compatibility',async id=>{const i=get(id),module=compat.moduleFile(i.version,i.loader);let bundled=false;if(module)try{await fs.access(path.join(__dirname,'../assets/client',module));bundled=true;}catch{}return {module,bundled,allowed:compat.loaderAllowed(i.version,i.loader)};});
 handle('cosmetics-read',async id=>cosmetics.read(path.join(dir(get(id)),'config')));
 handle('cosmetics-save',async(id,v,png)=>{const i=get(id);writable(i);return cosmetics.equip(path.join(dir(i),'config'),v,png);});
 handle('update-check',updates.check);
 handle('update-install',()=>updates.install(!running.size&&!logging));
 handle('open-releases',()=>shell.openExternal('https://github.com/MrIs0lat3d/Vexo-Client/releases/latest'));
 handle('news',async()=>{const data=await json('https://launchercontent.mojang.com/v2/javaPatchNotes.json');return (data.entries||[]).slice(0,12).map(e=>({title:String(e.title||e.version||'Minecraft update').slice(0,120),version:String(e.version||''),image:typeof e.image?.url==='string'?new URL(e.image.url,'https://launchercontent.mojang.com').href:''}));});
 handle('open-news',()=>shell.openExternal('https://www.minecraft.net/en-us/articles'));handle('versions',async()=> (await json(manifest)).versions.filter(x=>x.type==='release'&&compat.inRange(x.id)).map(x=>x.id));
 handle('create',async v=>{if(typeof v.name!=='string'||!v.name.trim()||v.name.length>60||!['vanilla','fabric','forge','neoforge','quilt'].includes(v.loader))throw Error('Invalid instance');const m=await json(manifest);if(!m.versions.some(x=>x.id===v.version&&x.type==='release')||!compat.loaderAllowed(v.version,v.loader))throw Error('Unsupported Minecraft version and loader combination.');const i={id:crypto.randomUUID(),name:v.name.trim(),version:v.version,loader:v.loader,loaderVersion:String(v.loaderVersion||'').slice(0,80),seconds:0};await fs.mkdir(dir(i),{recursive:true});state.instances.push(i);await save();return snapshot();});
 handle('settings',async v=>{if(typeof v.java==='string')state.java=v.java.slice(0,1000);if(typeof v.clientId==='string'&&v.clientId!==state.clientId){if(logging||running.size)throw Error('Sign-in or game in progress');session=null;await fs.rm(accountFile(),{force:true});state.clientId=v.clientId.slice(0,64);}if(typeof v.multiplayerCosmetics==='boolean')state.multiplayerCosmetics=v.multiplayerCosmetics;if(typeof v.autoRotate==='boolean')state.autoRotate=v.autoRotate;if(/^#[0-9a-f]{6}$/i.test(v.accent||''))state.accent=v.accent;for(const [k,min,max] of [['ram',1024,Math.max(1024,Math.floor(os.totalmem()/1048576*.75))],['render',2,32],['simulation',2,16]])if(Number.isFinite(v[k]))state[k]=Math.max(min,Math.min(max,Math.round(v[k])));await save();return snapshot();});
 handle('login',async()=>{if(logging)throw Error('Sign-in already running');logging=true;try{session=await auth.signIn(state.clientId);await auth.persist(accountFile(),session);return snapshot();}finally{logging=false;}});
 handle('logout',async()=>{if(logging||running.size)throw Error('Sign-in in progress');session=null;await fs.rm(accountFile(),{force:true});return snapshot();});
 handle('play',launch);handle('catalog',(id,t,q)=>catalog.search(get(id),t,q));handle('install',(id,t,p)=>{const i=get(id);writable(i);return catalog.install(i,t,p,dir(i));});
 handle('files',(id,t)=>files(get(id),t));handle('toggle',async(id,n)=>{const i=get(id);writable(i);catalog.segment(n);if(!/\.jar(\.disabled)?$/i.test(n))throw Error('Invalid mod');const d=path.join(dir(i),'mods'),to=n.endsWith('.disabled')?n.slice(0,-9):n+'.disabled';await fs.copyFile(path.join(d,n),path.join(d,to),require('node:fs').constants.COPYFILE_EXCL);await fs.unlink(path.join(d,n));return files(i,'mod');});
 handle('import',async(id,t)=>{const i=get(id);writable(i);if(!catalog.folders[t])throw Error('Invalid type');const result=await dialog.showOpenDialog(win,{properties:['openFile','multiSelections'],filters:[{name:'Minecraft content',extensions:t==='mod'?['jar']:['zip']}]});const d=path.join(dir(i),catalog.folders[t]);await fs.mkdir(d,{recursive:true});for(const src of result.filePaths){const n=catalog.segment(path.basename(src));if(!n.toLowerCase().endsWith(t==='mod'?'.jar':'.zip'))throw Error('Wrong file type');await fs.copyFile(src,path.join(d,n),require('node:fs').constants.COPYFILE_EXCL);}return files(i,t);});
 handle('folder',async(id,t)=>{const i=get(id);if(t&&!catalog.folders[t]&&t!=='screenshots')throw Error('Invalid folder');const d=path.join(dir(i),catalog.folders[t]||t||'');await fs.mkdir(d,{recursive:true});return shell.openPath(d);});
 handle('server',async host=>{host=String(host).trim();if(!/^[a-z0-9.-]+(:[0-9]{1,5})?$/i.test(host))throw Error('Invalid server address');if(!state.servers.includes(host))state.servers.push(host);await save();return snapshot();});
 handle('media',async id=>{const d=path.join(dir(get(id)),'screenshots');await fs.mkdir(d,{recursive:true});return (await fs.readdir(d,{withFileTypes:true})).filter(x=>x.isFile()&&/\.png$/i.test(x.name)).map(x=>x.name);});
 logging=true;
 await win.loadFile(path.join(__dirname,'index.html'));
 if(!win.isVisible())win.show();
 updates.init(v=>send('update',v));
 try{if(state.clientId)session=await auth.restore(accountFile(),state.clientId);}finally{logging=false;restoring=false;send('changed',snapshot());}
}
if(locked)app.whenReady().then(boot).catch(async e=>{try{await fs.appendFile(path.join(app.getPath('userData'),'startup-error.log'),new Date().toISOString()+' '+String(e.stack||e)+'\n');}catch{}dialog.showErrorBox('Vexo Client startup',String(e.message||e));app.quit();});
app.on('window-all-closed',()=>app.quit());