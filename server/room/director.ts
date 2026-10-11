export interface DirectorInput {map_id:string;phase:number;aggregate_population:number;recent_rule_ids:string[];candidate_ids:string[];budget:number;}
export type DirectorProvider=(input:DirectorInput,signal:AbortSignal)=>Promise<unknown>;
interface Choice {at:number;effective:number;kind:'rule'|'boss';fallback:string;selected:string;attempted:boolean;frozen:boolean;abort?:AbortController;timer?:ReturnType<typeof setTimeout>;}
/** No raw wishes, identities or positions cross this boundary. */
export class Director {
 private choices:Choice[];private now=0;private count=0;
 constructor(ruleFallback:(effective:number)=>string,bossFallback:string,privateProvider?:DirectorProvider){
  this.provider=privateProvider;
  this.choices=[50000,110000,170000,210000].map((at,i)=>{const effective=i===3?240000:at+30000,kind=i===3?'boss':'rule',fallback=i===3?bossFallback:ruleFallback(effective);return {at,effective,kind,fallback,selected:fallback,attempted:false,frozen:false};});
 }
 private provider?:DirectorProvider;
 get requests(){return this.count;}
 private finish(c:Choice){c.frozen=true;if(c.timer)clearTimeout(c.timer);c.abort?.abort();}
 advance(now:number,population:number,recent:string[],bossCandidates:readonly string[]){
  this.now=now;
  for(const c of this.choices){
   if(c.frozen)continue;
   if(now>=c.at+1500){this.finish(c);continue;}
   if(now<c.at||c.attempted)continue;c.attempted=true;
   if(!this.provider){this.finish(c);continue;}
   const candidates=c.kind==='rule'?['R000','R001','R002','R003','R004']:[...bossCandidates];
   if(!candidates.includes(c.fallback)){this.finish(c);continue;}
   this.count++;c.abort=new AbortController();const wall=performance.now();
   c.timer=setTimeout(()=>this.finish(c),1500);c.timer.unref?.();
   const input:DirectorInput={map_id:'M001',phase:c.at/1000,aggregate_population:population,recent_rule_ids:recent.slice(-3),candidate_ids:candidates,budget:4-this.count};
   Promise.resolve().then(()=>this.provider!(structuredClone(input),c.abort!.signal)).then(raw=>{
    if(c.frozen||this.now>=c.at+1500||performance.now()-wall>=1500)return;
    let v=raw;if(typeof v==='string'){if(v.length>1024)return;try{v=JSON.parse(v);}catch{return;}}
    if(!v||typeof v!=='object'||Array.isArray(v)||Object.keys(v).sort().join(',')!=='kind,reason_code,selection_id')return;
    const r=v as Record<string,unknown>;
    if(r.kind===c.kind&&typeof r.selection_id==='string'&&candidates.includes(r.selection_id)&&['VARIETY','DENSITY','FALLBACK'].includes(r.reason_code as string))c.selected=r.selection_id;
   }).catch(()=>{}).finally(()=>this.finish(c));
  }
 }
 select(effective:number,fallback:string){const c=this.choices.find(v=>v.effective===effective&&v.kind==='rule');if(!c)return fallback;this.finish(c);return c.selected;}
 boss(fallback:string){const c=this.choices[3];this.finish(c);return c.selected||fallback;}
 dispose(){for(const c of this.choices)this.finish(c);}
}
