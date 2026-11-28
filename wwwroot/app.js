const stateKey="swimburger.json.state.v1",rememberKey="swimburger.json.remember.v1";
globalThis.jsonLab={
  focus(id){requestAnimationFrame(()=>document.getElementById(id)?.focus({preventScroll:false}))},
  async copyText(text){try{await navigator.clipboard.writeText(text);return true}catch{return false}},
  getInitialState(){const payload=readSharedPayload(),remember=localStorage.getItem(rememberKey)==="true";if(payload)return{payload,source:"share",remember};return{payload:remember?localStorage.getItem(stateKey):null,source:"saved",remember}},
  async copyShareUrl(payload){const bytes=new TextEncoder().encode(payload);if(bytes.byteLength>18000)return"too-large";const url=new URL(location.href);url.search="";url.hash=`state=${bytesToBase64Url(bytes)}`;try{await navigator.clipboard.writeText(url.href);return"copied"}catch{return"failed"}},
  saveState(payload){localStorage.setItem(rememberKey,"true");localStorage.setItem(stateKey,payload)},
  clearSavedState(){localStorage.removeItem(rememberKey);localStorage.removeItem(stateKey)},
  clearShareFragment(){if(location.hash.startsWith("#state="))history.replaceState(null,"",`${location.pathname}${location.search}`)}
};
function bytesToBase64Url(bytes){let binary="";for(let index=0;index<bytes.length;index+=0x8000)binary+=String.fromCharCode(...bytes.subarray(index,index+0x8000));return btoa(binary).replaceAll("+","-").replaceAll("/","_").replace(/=+$/u,"")}
function readSharedPayload(){if(!location.hash.startsWith("#state="))return null;try{const encoded=location.hash.slice(7);if(!encoded||encoded.length>30000)return null;const base64=encoded.replaceAll("-","+").replaceAll("_","/").padEnd(Math.ceil(encoded.length/4)*4,"=");const binary=atob(base64),bytes=Uint8Array.from(binary,character=>character.charCodeAt(0));return new TextDecoder("utf-8",{fatal:true}).decode(bytes)}catch{return null}}
