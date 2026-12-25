window.uvr={
 async hash(login,password){
  const encode=s=>new TextEncoder().encode(s);
  const key=await crypto.subtle.importKey("raw",encode(password),"PBKDF2",false,["deriveBits"]);
  const bits=await crypto.subtle.deriveBits({name:"PBKDF2",hash:"SHA-256",salt:encode("uvr-v1-"+login),iterations:150000},key,256);
  return btoa(String.fromCharCode(...new Uint8Array(bits)));
 },
 save(name,bytes){
  if(window.AndroidFiles){
   let s="";
   for(let i=0;i<bytes.length;i+=8192)s+=String.fromCharCode(...bytes.subarray(i,i+8192));
   AndroidFiles.write(name,btoa(s));return;
  }
  const link=document.createElement("a");
  link.href=URL.createObjectURL(new Blob([bytes],{type:"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"}));
  link.download=name;link.click();setTimeout(()=>URL.revokeObjectURL(link.href),30000);
 },
 top(){window.scrollTo(0,0)}
};
