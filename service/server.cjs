// Private, opt-in cosmetic directory. No Microsoft or Minecraft access token is sent here.
const http=require('node:http'),crypto=require('node:crypto'),fs=require('node:fs/promises'),path=require('node:path');
const UUID=/^[a-f0-9]{32}$/i,NAME=/^[a-zA-Z0-9_]{3,16}$/;
const uuid=s=>typeof s==='string'?s.replaceAll('-','').toLowerCase():'';
const allowed=new Set((process.env.VEXO_ALLOWED_UUIDS||'').split(',').map(uuid).filter(s=>UUID.test(s)));
const owner=uuid(process.env.VEXO_OWNER_UUID||''),sessions=new Map(),challenges=new Map(),profiles=new Map(),limits=new Map();
const CAPES=new Set(['none','ember','midnight','solar']),ACCESS=new Set(['none','ember-crown','midnight-crown','solar-crown']),EMOTES=new Set(['wave','cheer','dance']);
function token(){return crypto.randomBytes(32).toString('hex');}
function clean(v){return {cape:CAPES.has(v.cape)?v.cape:'none',accessory:ACCESS.has(v.accessory)?v.accessory:'none'};}
const now=()=>Date.now();
function sweep(){for(const map of [sessions,challenges,limits])for(const [k,v] of map)if(v.until<=now()){map.delete(k);if(map===sessions)profiles.delete(v.uuid);}}
const cleanup=setInterval(sweep,30000);cleanup.unref();
function reply(res,code,body){res.writeHead(code,{'Content-Type':'application/json','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'});res.end(JSON.stringify(body));}
async function body(req){if(!String(req.headers['content-type']||'').startsWith('application/json'))throw Object.assign(Error('JSON required'),{status:415});let n=0,parts=[];for await(const chunk of req){n+=chunk.length;if(n>8192)throw Object.assign(Error('Request too large'),{status:413});parts.push(chunk);}const v=JSON.parse(Buffer.concat(parts).toString('utf8'));if(!v||typeof v!=='object'||Array.isArray(v))throw Error('Invalid JSON');return v;}
function checkRate(req){const ip=req.socket.remoteAddress||'unknown';let l=limits.get(ip);if(!l||l.until<=now()){l={until:now()+60000,count:0};limits.set(ip,l);}return ++l.count<=240;}
function authenticate(req){const m=/^Bearer ([a-f0-9]{64})$/.exec(req.headers.authorization||'');const s=m&&sessions.get(m[1]);return s&&s.until>now()?s:null;}
function createServer(verify=async(name,id)=>{const u='https://sessionserver.mojang.com/session/minecraft/hasJoined?'+new URLSearchParams({username:name,serverId:id});const r=await fetch(u,{signal:AbortSignal.timeout(10000),redirect:'error'});return r.ok?await r.json():null;}){
 return http.createServer({requestTimeout:15000,maxHeaderSize:8192},async(req,res)=>{
  try{
   if(!checkRate(req))return reply(res,429,{error:'Rate limited'});
   if(req.method==='GET'&&req.url==='/health')return reply(res,200,{ok:true,protocol:1});
   if(req.method!=='POST')return reply(res,405,{error:'POST required'});
   if(req.url==='/v1/challenge'){
    const v=await body(req),id=uuid(v.uuid);if(!allowed.has(id)||!NAME.test(v.name))return reply(res,403,{error:'Not in this private service allowlist'});
    if(challenges.size>=1000)return reply(res,503,{error:'Busy'});const c=crypto.randomBytes(20).toString('hex');challenges.set(c,{uuid:id,name:v.name,until:now()+90000});return reply(res,200,{challenge:c});
   }
   if(req.url==='/v1/verify'){
    const v=await body(req),c=typeof v.challenge==='string'&&challenges.get(v.challenge);if(!c||c.until<=now())return reply(res,401,{error:'Challenge expired'});challenges.delete(v.challenge);
    const p=await verify(c.name,v.challenge);if(!p||uuid(p.id)!==c.uuid||String(p.name).toLowerCase()!==c.name.toLowerCase())return reply(res,401,{error:'Minecraft session proof failed'});
    for(const [k,s] of sessions)if(s.uuid===c.uuid)sessions.delete(k);
    const key=token();sessions.set(key,{uuid:c.uuid,until:now()+2*3600000});return reply(res,200,{token:key,expires:now()+2*3600000});
   }
   const s=authenticate(req);if(!s)return reply(res,401,{error:'Authentication required'});
   if(req.url==='/v1/publish'){
    const v=await body(req),prev=profiles.get(s.uuid)||{};const data={...clean(v),emote:prev.emote||null,emoteAt:prev.emoteAt||0,badge:s.uuid===owner?'Project Owner':'Vexo'};
    profiles.set(s.uuid,data);return reply(res,200,{ok:true});
   }
   if(req.url==='/v1/emote'){
    const v=await body(req);if(!EMOTES.has(v.emote))return reply(res,400,{error:'Invalid emote'});
    const p=profiles.get(s.uuid);if(!p)return reply(res,409,{error:'Publish cosmetic choice first'});if(now()-p.emoteAt<1000)return reply(res,429,{error:'Emote cooldown'});p.emote=v.emote;p.emoteAt=now();return reply(res,200,{ok:true});
   }
   if(req.url==='/v1/lookup'){
    const v=await body(req);if(!Array.isArray(v.uuids)||v.uuids.length>48)return reply(res,400,{error:'Up to 48 player IDs'});
    const result={};for(const id of v.uuids.map(uuid)){const p=profiles.get(id);if(allowed.has(id)&&p)result[id]={cape:p.cape,accessory:p.accessory,badge:p.badge,emote:now()-p.emoteAt<4000?p.emote:null,emoteAge:Math.max(0,now()-p.emoteAt)};}return reply(res,200,{players:result});
   }
   if(req.url==='/v1/revoke'){sessions.forEach((v,k)=>{if(v.uuid===s.uuid)sessions.delete(k);});profiles.delete(s.uuid);return reply(res,200,{ok:true});}
   return reply(res,404,{error:'Not found'});
  }catch(e){if(!res.headersSent)reply(res,e.status||400,{error:'Request could not be completed'});}
 });
}
if(require.main===module){if(!allowed.size){console.error('Set VEXO_ALLOWED_UUIDS to a comma-separated private UUID allowlist.');process.exit(1);}const port=Number(process.env.PORT||8787);createServer().listen(port,'127.0.0.1',()=>console.log('Vexo private cosmetics service on localhost:'+port));}
module.exports={createServer,clean,uuid};