// What the browser game's drawing is given in place of gl-renderer.js: it keeps every mesh it is handed, and draws nothing
export function createGLBackend(texs){texs.forEach((t,i)=>{t.glIndex=i;});const out=globalThis.__out={texs,mesh:new Map(),n:0,freed:0,calls:{},inst:[],tree:[],lamp:[],tris:0,kinds:{}};let id=0;
const any=()=>new Proxy(function(){},{get:(t,k)=>k===Symbol.toPrimitive?()=>0:k==='then'?undefined:k===Symbol.iterator?function*(){}:any(),apply:()=>undefined});
const o={meshCreate(m,obj){const M={id:++id,ox:m.ox,oy:m.oy,box:m.box,opaque:m.opaque,trans:m.trans,obj,bytes:m.verts.byteLength+m.idx.byteLength,verts:m.verts,idx:m.idx};out.mesh.set(M.id,M);out.n++;return M;},meshFree(m){if(m){out.mesh.delete(m.id);out.freed++;}},
instCreate(p){out.inst.push(p);return{p,bytes:0,count:0,kinds:[]};},treeCreate(p){out.tree.push(p);return{p,bytes:0,count:p.n,kinds:[]};},lampCreate(p){out.lamp.push(p);return{p,bytes:0,count:0};},instFree(){},treeFree(){},
tri(){out.tris++;},modelInfo:{},personInfo:{},treeInfo:{},propInfo:{},postInfo:{},meshes:{},instances:{},triangles:0,shadowsOK:false,shadowInfo:{},canvas:{width:480,height:270,style:{},addEventListener(){}},renderer:'none'};
return new Proxy(o,{get:(t,k)=>k in t?t[k]:(t[k]=()=>{}),set:(t,k,v)=>{t[k]=v;return true;}});}
