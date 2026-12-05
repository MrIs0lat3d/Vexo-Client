// Pixel-accurate vanilla skin UVs, rendered with six-face CSS cuboids.
(function(){
 const allowed=u=>{try{const p=new URL(u);return p.protocol==='https:'&&p.hostname==='textures.minecraft.net';}catch{return false;}};
 const parts=[
  {x:-4,y:-32,z:0,w:8,h:8,d:8,u:0,v:0,overlay:[32,0]},
  {x:-4,y:-24,z:0,w:8,h:12,d:4,u:16,v:16,overlay:[16,32]},
  {x:-8,y:-24,z:0,w:4,h:12,d:4,u:40,v:16,overlay:[40,32]},
  {x:4,y:-24,z:0,w:4,h:12,d:4,u:32,v:48,overlay:[48,48]},
  {x:-4,y:-12,z:0,w:4,h:12,d:4,u:0,v:16,overlay:[0,32]},
  {x:0,y:-12,z:0,w:4,h:12,d:4,u:16,v:48,overlay:[0,48]}
 ];
 function cube(p,url,outer=false,slim=false){
  const k=8,w=p.w*k,h=p.h*k,d=p.d*k,extra=outer?2:0;
  const node=document.createElement('div');node.className='cube';node.style.width=w+'px';node.style.height=h+'px';node.style.transform='translate3d('+p.x*k+'px,'+p.y*k+'px,'+p.z*k+'px)';
  let [u,v]=outer?p.overlay:[p.u,p.v];
  const faces=[
   ['front',w,h,u+p.d,v+p.d,'translateZ('+(d/2+extra)+'px)'],
   ['back',w,h,u+p.d+p.w+p.d,v+p.d,'rotateY(180deg) translateZ('+(d/2+extra)+'px)'],
   ['right',d,h,u+p.d+p.w,v+p.d,'translateX('+((w-d)/2)+'px) rotateY(90deg) translateZ('+(w/2+extra)+'px)'],
   ['left',d,h,u,v+p.d,'translateX('+((w-d)/2)+'px) rotateY(-90deg) translateZ('+(w/2+extra)+'px)'],
   ['top',w,d,u+p.d,v,'translateY('+((h-d)/2)+'px) rotateX(90deg) translateZ('+(h/2+extra)+'px)'],
   ['bottom',w,d,u+p.d+p.w,v,'translateY('+((h-d)/2)+'px) rotateX(-90deg) translateZ('+(h/2+extra)+'px)']
  ];
  for(const [name,fw,fh,sx,sy,t] of faces){
    const face=document.createElement('div');face.className='skinface '+name+(outer?' skinouter':'');face.style.width=fw+'px';face.style.height=fh+'px';face.style.transform=t;
    face.style.backgroundImage='url("'+url+'")';face.style.backgroundSize=64*k+'px '+64*k+'px';face.style.backgroundPosition=(-sx*k)+'px '+(-sy*k)+'px';
    if(outer)face.style.scale='1.035';
    node.append(face);
  }return node;
 }
 window.createSkinPreview=(profile,auto)=>{
  const stage=document.createElement('div');stage.className='skinstage';stage.setAttribute('aria-label','Rotatable Minecraft skin preview');
  const raw=profile?.skins?.find(s=>s.state==='ACTIVE')||profile?.skins?.[0],url=raw?.url?.replace(/^http:/,'https:');
  if(!allowed(url)){const mark=document.createElement('img');mark.src='../assets/logo.svg';mark.className='skinplaceholder';mark.alt='Sign in to load your Minecraft skin';stage.append(mark);return stage;}
  const model=document.createElement('div');model.className='skinmodel'+(auto?' spin':'');let yaw=-25,pitch=-6;
  for(let i=0;i<parts.length;i++){let p={...parts[i]};if(raw.variant==='SLIM'&&(i===2||i===3)){p.w=3;if(i===2)p.x=-7;}model.append(cube(p,url),cube(p,url,true));}
  stage.append(model);let start=null;
  stage.addEventListener('pointerdown',e=>{model.classList.remove('spin');start=[e.clientX,e.clientY,yaw,pitch];stage.setPointerCapture(e.pointerId);});
  stage.addEventListener('pointermove',e=>{if(!start)return;yaw=start[2]+(e.clientX-start[0])*.65;pitch=Math.max(-28,Math.min(28,start[3]-(e.clientY-start[1])*.35));model.style.transform='translate(-50%,0) rotateX('+pitch+'deg) rotateY('+yaw+'deg)';});
  for(const ev of ['pointerup','pointercancel','lostpointercapture'])stage.addEventListener(ev,()=>start=null);
  return stage;
 };
})();