import type { DirectorProvider } from './director.ts';
/** Optional trusted JSON gateway; never puts game/player credentials into its input. */
export function configuredDirector():DirectorProvider|undefined {
 const endpoint=process.env.CR_DIRECTOR_ENDPOINT;if(!endpoint)return undefined;
 let url:URL;try{url=new URL(endpoint);if(url.protocol!=='https:'||url.username||url.password||url.search||url.hash)return undefined;}catch{return undefined;}
 return async(input,signal)=>{
  const response=await fetch(url,{method:'POST',signal,redirect:'error',headers:{'Content-Type':'application/json',...(process.env.CR_DIRECTOR_API_KEY?{Authorization:'Bearer '+process.env.CR_DIRECTOR_API_KEY}:{})},body:JSON.stringify(input)});
  if(!response.ok)throw Error('DIRECTOR_UNAVAILABLE');
  const reader=response.body?.getReader();if(!reader)throw Error('DIRECTOR_EMPTY');let text='',bytes=0;const decoder=new TextDecoder();
  try{while(true){const part=await reader.read();if(part.done)break;bytes+=part.value.length;if(bytes>1024)throw Error('DIRECTOR_TOO_LARGE');text+=decoder.decode(part.value,{stream:true});}return text+decoder.decode();}finally{await reader.cancel();}
 };
}
