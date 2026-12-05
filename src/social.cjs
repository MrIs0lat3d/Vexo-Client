const fs=require('node:fs/promises'),path=require('node:path');
function endpoint(value){const u=new URL(value);if(u.username||u.password||u.search||u.hash||u.pathname!=='/')throw Error('Invalid cosmetic service URL');if(u.protocol!=='https:'&&!(u.protocol==='http:'&&['127.0.0.1','localhost'].includes(u.hostname)))throw Error('Cosmetic service requires HTTPS (localhost HTTP is allowed)');return u.origin;}
async function call(base,route,value,key){const r=await fetch(base+route,{method:'POST',headers:{'Content-Type':'application/json',...(key?{Authorization:'Bearer '+key}:{})},body:JSON.stringify(value),signal:AbortSignal.timeout(10000),redirect:'error'});if(!r.ok)throw Error('Cosmetic service HTTP '+r.status);return r.json();}
async function connect(base,s,dir){
 base=endpoint(base);const {challenge}=await call(base,'/v1/challenge',{name:s.profile.name,uuid:s.profile.id});
 if(!/^[a-f0-9]{64}$/.test(challenge))throw Error('Invalid service challenge');
 // The Minecraft access token is sent ONLY to Mojang's official session server.
 const proof=await fetch('https://sessionserver.mojang.com/session/minecraft/join',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({accessToken:s.accessToken,selectedProfile:s.profile.id.replaceAll('-',''),serverId:challenge}),signal:AbortSignal.timeout(10000),redirect:'error'});if(!proof.ok)throw Error('Minecraft proof failed');
 const auth=await call(base,'/v1/verify',{challenge});if(!/^[a-f0-9]{64}$/.test(auth.token)||!Number.isFinite(auth.expires)||auth.expires<=Date.now())throw Error('Invalid cosmetic session');
 const file=path.join(dir,'config','vexo-social-session.json');await fs.mkdir(path.dirname(file),{recursive:true});await fs.writeFile(file,JSON.stringify({base,token:auth.token,expires:auth.expires}),{mode:0o600});return {base,token:auth.token,file};
}
async function disconnect(s){if(!s)return;await fs.rm(s.file,{force:true}).catch(()=>{});await call(s.base,'/v1/revoke',{},s.token).catch(()=>{});}
module.exports={endpoint,connect,disconnect};