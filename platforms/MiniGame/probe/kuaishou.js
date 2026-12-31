// Select one loader per boot. Never retry a failed module in a different runtime.
const root=typeof GameGlobal!=='undefined'?GameGlobal:globalThis;
const packaged=typeof KSWebAssembly!=='undefined'?KSWebAssembly:root.KSWebAssembly;
const standard=typeof WebAssembly!=='undefined'?WebAssembly:root.WebAssembly;
const byPath=typeof packaged?.instantiate==='function';
let wasm;
if (byPath) {
    wasm=packaged;
} else if (typeof standard?.instantiate==='function') {
    wasm={
        instantiate(file,imports) {
            const bytes=ks.getFileSystemManager().readFileSync(file);
            if (!bytes?.byteLength) throw Error('快手 WASM 文件读取失败 '+file);
            return standard.instantiate(bytes,imports);
        }
    };
}
require('./host.js')({
    platform:'kuaishou',api:ks,wasm,nativeFile:'dotnet.native.wasm',
    wasmMode:byPath?'ks-path':wasm?'standard-bytes':'unavailable'
});
