// Runs before the SDK modules. Keep globals private to this engine subpackage.
const rootScope=typeof GameGlobal!=='undefined'?GameGlobal:globalThis;
const scope=Object.create(globalThis);
scope.__ncmaMG0=rootScope.__ncmaMG0;
const platformWasm=Object.create(rootScope.WebAssembly||globalThis.WebAssembly||rootScope.__ncmaMG0.wasm);
Object.defineProperty(platformWasm,'instantiateStreaming',{value:undefined});

// MG.0 uses only local resources. The SDK calls new URL(file, import.meta.url).
if (!scope.URL) scope.URL=rootScope.URL||class PackageURL {
    constructor(file,base='file:///engine/') {
        const dir=String(base).replace(/[^/]*$/,'');
        const href=file.startsWith('file:///')?file:dir+file.replace(/^\.\//,'');
        if (!/^file:\/\/\/engine\/[\w.-]*$/.test(href) || href.endsWith('/..'))
            throw Error('MG0: unsupported package URL');
        this.href=href;
    }
    toString() {return this.href;}
};
if (!scope.performance?.now) {
    const origin=Date.now();
    let last=0;
    scope.performance=rootScope.performance||{now:()=>last=Math.max(last,Date.now()-origin)};
}
if (!scope.crypto && rootScope.crypto) scope.crypto=rootScope.crypto;
function denyImport(){throw Error("MG0: no dynamic module loading")}
function denyEval(){throw Error("MG0: debugger expressions disabled")}
