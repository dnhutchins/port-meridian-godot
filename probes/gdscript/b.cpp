#include <cmath>
#include <cstdio>
#include <cstdint>
#include <chrono>
#include <vector>
#include <unordered_map>
#include <memory>
#include <algorithm>
using namespace std;
static double hash3(int32_t a,int32_t b,int32_t c){uint32_t h=(uint32_t)a*374761393u+(uint32_t)b*668265263u+(uint32_t)c*1442695041u;h=(h^(h>>13))*1274126177u;return(h^(h>>16))/4294967296.0;}
static double vnz(double x,double y,int s){int ix=floor(x),iy=floor(y);double fx=x-ix,fy=y-iy,sx=fx*fx*(3-2*fx),sy=fy*fy*(3-2*fy),a=hash3(ix,iy,s),b=hash3(ix+1,iy,s),c=hash3(ix,iy+1,s),d=hash3(ix+1,iy+1,s);return a+(b-a)*sx+(c-a)*sy+(a-b-c+d)*sx*sy;}
static double sm(double t){t=min(1.,max(0.,t));return t*t*(3-2*t);}
static double raw(double x,double y){int s=123456;double v=vnz(x/52000,y/52000,s^0x61)*.75+vnz(x/19000,y/19000,s^0x62)*.25,b=min(1.,max(0.,(v-.53)*1.75+.5)),d=sqrt(x*x+y*y);if(d<26000)b+=(.62-b)*(1-sm(d/26000))*.8;
 double H=b<.25?.2+.5*sm(b/.25):b<.5?.7+.8*sm((b-.25)/.25):b<.75?1.5+1.3*sm((b-.5)/.25):2.8+sm((b-.75)/.25),hill=max(0.,H-.6),ridge=max(0.,H-1.4);
 double z=72+H*55+(vnz(x/11000,y/11000,s^0x11)-.5)*300*min(1.6,.5+H*.5)+(vnz(x/4200,y/4200,s^0x22)-.5)*150*H+(vnz(x/1500,y/1500,s^0x33)-.5)*(34+75*hill)+(vnz(x/620,y/620,s^0x36)-.5)*14*hill;
 if(ridge>0){double r=1-fabs(vnz(x/1900,y/1900,s^0x44)*2-1);z+=(r*r-.35)*130*ridge+(vnz(x/700,y/700,s^0x55)-.5)*22*ridge;}return z<30?30-(30-z)*.35:z;}
static double terrain(long n){double t=0;for(long i=0;i<n;i++)t+=raw((i*7919)%200000-1e5,(i*104729)%200000-1e5);return t;}
struct O{double x,y,r;};
static double index_(long n){unordered_map<int64_t,vector<O*>>g;vector<unique_ptr<O>>all;double t=0;for(long i=0;i<n;i++){auto*o=new O{(double)((i*7919)%40000),(double)((i*104729)%40000),20};all.emplace_back(o);g[(int64_t)floor(o->x/500)*134217728+(int64_t)floor(o->y/500)].push_back(o);}
 for(long i=0;i<n;i++){double x=(i*6007)%40000,y=(i*3001)%40000,be=1e18;int64_t cx=floor(x/500),cy=floor(y/500);for(auto a=cx-1;a<=cx+1;a++)for(auto b=cy-1;b<=cy+1;b++){auto l=g.find(a*134217728+b);if(l!=g.end())for(O*o:l->second){double dx=o->x-x,dy=o->y-y,d=dx*dx+dy*dy;if(d<be)be=d;}}t+=be;}return t;}
struct R{vector<double>px,py,cum;double len;};struct C{double s,v,x,y,a;R*r;};
static double traffic(long steps){vector<R>ro(60);vector<C>ca(300);for(int i=0;i<60;i++){R&r=ro[i];double c=0;for(int k=0;k<80;k++){double x=k*60.,y=i*120.+sin(k*.2+i)*40;if(k)c+=sqrt((x-r.px[k-1])*(x-r.px[k-1])+(y-r.py[k-1])*(y-r.py[k-1]));r.px.push_back(x);r.py.push_back(y);r.cum.push_back(c);}r.len=c;}
 for(int i=0;i<300;i++){C&q=ca[i];q.r=&ro[i%60];q.s=(i*977)%4500;q.v=100+i%50;}double t=0,dt=1/60.;
 for(long n=0;n<steps;n++){for(C&q:ca){R&r=*q.r;q.s+=q.v*dt;if(q.s>r.len)q.s-=r.len;int lo=0,hi=r.cum.size()-1;while(hi-lo>1){int m=(lo+hi)>>1;if(r.cum[m]<=q.s)lo=m;else hi=m;}double f=(q.s-r.cum[lo])/(r.cum[hi]-r.cum[lo]);q.x=r.px[lo]+(r.px[hi]-r.px[lo])*f;q.y=r.py[lo]+(r.py[hi]-r.py[lo])*f;q.a=atan2(r.py[hi]-r.py[lo],r.px[hi]-r.px[lo]);}
 for(C&q:ca){double ne=1e9;for(C&o:ca){if(&o==&q)continue;double dx=o.x-q.x;if(fabs(dx)>200)continue;double dy=o.y-q.y,d=dx*dx+dy*dy;if(d<ne)ne=d;}q.v=ne<400?60:min(150.,q.v+30*dt);t+=q.v;}}return t;}
template<class F>void best(const char*n,F f,long k){double b=1e9,r=0;for(int i=0;i<3;i++){auto t=chrono::steady_clock::now();r=f(k);b=min(b,chrono::duration<double,milli>(chrono::steady_clock::now()-t).count());}printf("%s [%.2f, %.6f]\n",n,b,r);}
int main(){best("terrain",terrain,100000);best("index",index_,20000);best("traffic",traffic,60);}
