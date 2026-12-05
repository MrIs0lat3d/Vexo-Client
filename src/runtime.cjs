const fs=require('node:fs/promises'),path=require('node:path'),crypto=require('node:crypto'),{createWriteStream}=require('node:fs'),{pipeline}=require('node:stream/promises'),{Readable,Transform}=require('node:stream'),{execFile}=require('node:child_process'),{promisify}=require('node:util'),compat=require('./compat.cjs');
const exec=promisify(execFile),jobs=new Map();
async function valid(java,major){try{await compat.checkJava(java,major);return true;}catch{return false;}}
async function findInside(root,major){let entries;try{entries=await fs.readdir(root,{withFileTypes:true});}catch{return null;}for(const e of entries){if(!e.isDirectory())continue;for(const tail of ['bin/java.exe','jre/bin/java.exe']){const p=path.join(root,e.name,tail);try{await fs.access(p);}catch{continue;}if(await valid(p,major))return p;}}return null;}
async function select(root,configured,major,notify=()=>{}){
 if(configured&&configured!=='auto'){await compat.checkJava(configured,major);return configured;}
 if(!Number.isInteger(major)||major<8||major>30)throw Error('Unknown Java requirement. Select Java manually.');
 if(process.platform!=='win32'||process.arch!=='x64')throw Error('Automatic Java download supports Windows x64 only.');
 const store=path.join(root,'runtimes',String(major));if(jobs.has(store))return jobs.get(store);
 const job=(async()=>{
  for(const p of [process.env.JAVA_HOME&&path.join(process.env.JAVA_HOME,'bin','java.exe'),'java'])if(p&&await valid(p,major))return p;
  for(const folder of [store,...['Eclipse Adoptium','Amazon Corretto','Java'].map(n=>path.join(process.env.ProgramFiles||'C:\\Program Files',n))]){const p=await findInside(folder,major);if(p)return p;}
  notify('Downloading Java '+major+' from Eclipse Adoptium…');
  const res=await fetch('https://api.adoptium.net/v3/assets/latest/'+major+'/hotspot?architecture=x64&image_type=jre&os=windows&vendor=eclipse',{signal:AbortSignal.timeout(30000)});if(!res.ok)throw Error('Adoptium metadata unavailable');
  const pkg=(await res.json())[0]?.binary?.package;if(!pkg||!/^[a-f0-9]{64}$/i.test(pkg.checksum)||!Number.isSafeInteger(pkg.size)||pkg.size<=0||pkg.size>500000000)throw Error('Invalid runtime metadata');
  const url=new URL(pkg.link);if(url.protocol!=='https:'||url.hostname!=='github.com'||!/^\/adoptium\/temurin\d+-binaries\/releases\/download\//.test(url.pathname)||!url.pathname.endsWith('.zip'))throw Error('Unexpected Java archive origin');
  await fs.mkdir(store,{recursive:true});const tmp=await fs.mkdtemp(path.join(store,'download-')),archive=path.join(tmp,'java.zip'),extract=path.join(tmp,'extracted');
  try{const r=await fetch(url,{signal:AbortSignal.timeout(600000)});if(!r.ok||!r.body)throw Error('Java download failed');let n=0;const hash=crypto.createHash('sha256');await pipeline(Readable.fromWeb(r.body),new Transform({transform(chunk,_,cb){n+=chunk.length;if(n>pkg.size)return cb(Error('Unexpected Java archive size'));hash.update(chunk);cb(null,chunk);}}),createWriteStream(archive,{flags:'wx'}));if(n!==pkg.size||hash.digest('hex').toLowerCase()!==pkg.checksum.toLowerCase())throw Error('Java checksum mismatch');
   notify('Extracting verified Java '+major+' runtime…');await fs.mkdir(extract);await exec('powershell.exe',['-NoProfile','-NonInteractive','-Command','Expand-Archive -LiteralPath $env:VEXO_JAVA_ZIP -DestinationPath $env:VEXO_JAVA_OUT'],{env:{...process.env,VEXO_JAVA_ZIP:archive,VEXO_JAVA_OUT:extract},timeout:180000,windowsHide:true});
   const found=await findInside(extract,major);if(!found)throw Error('Downloaded Java failed version check');const relative=path.relative(extract,found),top=relative.split(path.sep)[0],dest=path.join(store,top+'-'+crypto.randomUUID());await fs.rename(path.join(extract,top),dest);return path.join(dest,...relative.split(path.sep).slice(1));
  }finally{await fs.rm(tmp,{recursive:true,force:true});}
 })();jobs.set(store,job);try{return await job;}finally{jobs.delete(store);}
}
module.exports={select};