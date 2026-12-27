// Runs the browser game's whole client with no page and a stand-in renderer, and writes the city round the starting place
// for Godot to draw: node --stack-size=4000 make-city.mjs <folder of dnhutchins/port-meridian> (about 25 s)
import { build } from 'esbuild';
import { writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const R=resolve(process.argv[2]||'../../../port-meridian')+'/', here=fileURLToPath(new URL('.',import.meta.url));
const entry=`import './no-page.js';import{start}from'${R}apps/client/src/game.js';import cart from'${R}cartridges/free-roam/client.js';globalThis.__start=()=>start(cart,{games:[],normal:'free-roam'});`;
await build({stdin:{contents:entry,resolveDir:here},bundle:true,format:'iife',outfile:here+'client.js',logLevel:'warning',define:{'import.meta.env':'{}','import.meta.url':'"http://x/"'},plugins:[{name:'game',setup(b){
  b.onResolve({filter:/gl-renderer\.js$/},()=>({path:here+'renderer-stand-in.js'}));
  b.onResolve({filter:/^#/},({path:p})=>({path:R+(p==='#engine'?'packages/engine/src/index':p.startsWith('#engine/')?'packages/engine/src/'+p.slice(8):'packages/kits/src/'+p.slice(6))+'.js'}));}}]});
await import('./client.js');const t0=performance.now();globalThis.__start();const pm=globalThis.__pm;console.log('started ms',Math.round(performance.now()-t0));
document.getElementById('startButton').click();
const waiting=()=>!!(pm.ground?.pending||pm.bldGPU?.pending||pm.propGPU?.pending||pm.treeGPU?.pending);
const t1=performance.now();let i=0;for(;i<4000&&performance.now()-t1<45000;i++){pm.step(i<30?1/30:1e-6);if(i>90&&!waiting())break;}
const o=globalThis.__out,ms=[...o.mesh.values()],S=f=>ms.reduce((a,m)=>a+f(m),0);
console.log('frames',i,'ms',Math.round(performance.now()-t1),'pending',pm.ground?.pending,pm.bldGPU?.pending,pm.propGPU?.pending,pm.treeGPU?.pending);
console.log('meshes',ms.length,'created',o.n,'ground',ms.filter(m=>!m.obj).length,'obj',ms.filter(m=>m.obj).length,'MB',(S(m=>m.bytes)/1e6).toFixed(1),'triangles',Math.round(S(m=>m.opaque+m.trans)/3),'tree tiles',o.tree.length,'far town packs',o.inst.length);
console.log('per-frame triangles left (last run avg)',Math.round(o.tris/i));
console.log('camera',JSON.stringify(pm.camera||pm.cam||null)?.slice(0,200),'me',pm.me?.x,pm.me?.y,'mem MB',Math.round(process.memoryUsage().rss/1e6));

{const {Session}=await import('node:inspector/promises'),I=new Session();I.connect();await I.post('Profiler.enable');await I.post('Profiler.start');
const T=[],a=o.tris;for(let k=0;k<200;k++){const t=performance.now();pm.step(1/60);T.push(performance.now()-t);}T.sort((a,b)=>a-b);
console.log('a frame of the whole client once settled, ms: middle',T[100].toFixed(1),'19 in 20 under',T[190].toFixed(1),'longest',T[199].toFixed(1),'| triangles still made every frame',Math.round((o.tris-a)/200));
const {profile:Q}=await I.post('Profiler.stop'),by=new Map(),dt=new Map();Q.samples.forEach((n,k)=>dt.set(n,(dt.get(n)||0)+Q.timeDeltas[k]/2e5));
const node=new Map(Q.nodes.map(n=>[n.id,n])),up=new Map();for(const n of Q.nodes)for(const c of n.children||[])up.set(c,n.id);
for(const[n,ms]of dt){const seen=new Set();for(let k=n;k;k=up.get(k)){const f=node.get(k).callFrame.functionName;if(f&&!seen.has(f)){seen.add(f);by.set(f,(by.get(f)||0)+ms);}}}
console.log('ms a frame, with what they call:',[...by].sort((x,y)=>y[1]-x[1]).slice(0,34).map(([f,v])=>f+' '+v.toFixed(1)).join(', '));
const U=[];for(let k=0;k<200;k++){const t=performance.now();pm.sim.tick(1/60);U.push(performance.now()-t);}U.sort((x,y)=>x-y);console.log('the simulation alone, ms: middle',U[100].toFixed(1),'19 in 20 under',U[190].toFixed(1));}
{const W=pm.W,C=pm.camera,TS=o.texs[0].gl.size,bufs=[];const L=o.texs.length;const hdr=[TS,L];const t2=performance.now();
for(const t of o.texs)bufs.push(Buffer.from(t.gl.color.buffer,t.gl.color.byteOffset,t.gl.color.byteLength));const metas=[];let tris=0;
for(const m of ms){const S=m.obj?56:40,n=m.verts.byteLength/S,f=new Float32Array(m.verts.buffer,m.verts.byteOffset,m.verts.byteLength/4),u=m.verts,s8=new Int8Array(u.buffer,u.byteOffset,u.byteLength),q=S/4;
 const ok=new Uint8Array(n).fill(1);if(m.obj)for(let i=0;i<n;i++){const t=u[i*S+48],dc=Math.hypot(f[i*q+10]+m.ox-C.x,f[i*q+11]+m.oy-C.y);let h;if(m.sum)h=((t&128)?((t&1)?dc>=700:(dc<700||dc>=1500)):((t&1)&&dc>=1500)||((t&2)&&dc<1500))||(t&8);else h=dc>=u[i*S+50]+u[i*S+51]*256||dc<f[i*q+13]||(t&8);if(h)ok[i]=0;}
 const idx=[];for(let i=0;i<m.opaque;i+=3)if(ok[m.idx[i]])idx.push(m.idx[i],m.idx[i+1],m.idx[i+2]);if(!idx.length)continue;tris+=idx.length/3;
 const P=new Float32Array(n*3),N=new Float32Array(n*3),U=new Float32Array(n*2),V=new Float32Array(n*2),K=new Float32Array(n*4);
 for(let i=0;i<n;i++){const a=i*q,b=i*S;P[i*3]=(f[a]+m.ox-C.x)*.1;P[i*3+1]=(f[a+2]-C.z)*.1;P[i*3+2]=(f[a+1]+m.oy-C.y)*.1;N[i*3]=s8[b+32]/127;N[i*3+1]=s8[b+34]/127;N[i*3+2]=s8[b+33]/127;if(!N[i*3]&&!N[i*3+1]&&!N[i*3+2])N[i*3+1]=1;U[i*2]=f[a+3];U[i*2+1]=f[a+4];V[i*2]=u[b+24];V[i*2+1]=u[b+25]&15;for(let k=0;k<4;k++)K[i*4+k]=u[b+20+k]/255;}
 metas.push([n,idx.length]);bufs.push(...[P,N,U,V,K,Int32Array.from(idx)].map(A=>Buffer.from(A.buffer)));}
writeFileSync(new URL('godot/city.bin',import.meta.url),Buffer.concat(bufs));writeFileSync(new URL('godot/city.json',import.meta.url),JSON.stringify({ts:TS,layers:L,meshes:metas,cam:{x:C.x,y:C.y,z:C.z,yaw:C.yaw,pitch:C.pitch}}));console.log('shown triangles',tris,'convert ms',Math.round(performance.now()-t2));}
process.exit(0);
