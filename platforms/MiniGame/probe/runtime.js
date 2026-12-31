// Bundled into the engine subpackage. Only local files from the reviewed build are used.
import { unzlibSync } from 'fflate';
import { dotnet } from './dotnet.js';
import * as nativeModule from './dotnet.native.js';
import * as runtimeModule from './dotnet.runtime.js';
import manifest from './assemblies.json';

// Mono uses synchronous random bytes (including for temporary save filenames).
// Some hosts offer only an asynchronous system source. Never synthesize bytes.
async function prepareRandom(api) {
    if (typeof scope.crypto?.getRandomValues==='function') return;
    if (typeof api.getRandomValues!=='function') throw Error('缺少系统随机数接口');
    const length=32768;
    const read=()=>new Promise((resolve,reject)=>api.getRandomValues({length,
        success:res=>{
            if (res?.randomValues?.byteLength!==length) return reject(Error('系统随机数长度错误'));
            resolve(new Uint8Array(res.randomValues));
        },
        fail:()=>reject(Error('系统随机数请求失败'))
    }));
    let bytes=await read(),offset=0,refilling=false;
    scope.crypto={getRandomValues(view) {
        const end=offset+view.byteLength;
        if (end>bytes.length) throw Error('系统随机数暂不可用');
        new Uint8Array(view.buffer,view.byteOffset,view.byteLength).set(bytes.subarray(offset,end));
        bytes.fill(0,offset,end);
        offset=end;
        if (!refilling && end>=length/2) {
            refilling=true;
            read().then(next=>{bytes=next;offset=0;},()=>{}).finally(()=>{refilling=false;});
        }
        return view;
    }};
}

scope.__ncmaMG0.start = async function (adapter) {
    await prepareRandom(adapter.api);
    // Fail before Mono creates any pending startup promises. On path-only hosts
    // verify the exact SDK probes and accept only those same bytes afterwards.
    // A standard WebAssembly.validate cannot establish support in a separate
    // KSWebAssembly runtime. Run both probes through the selected path loader.
    const viaPath=adapter.wasmMode==='ks-path' || typeof platformWasm.validate!=='function';
    for (const check of manifest.checks) {
        try {
            const ok=viaPath?(await adapter.wasm.instantiate(check.file,{}))?.instance:
                platformWasm.validate(Uint8Array.from(check.bytes));
            if (!ok) throw Error('unsupported');
        } catch { throw Error('当前宿主未通过 WASM '+check.feature+' 检测'); }
    }
    if (viaPath) Object.defineProperty(platformWasm,'validate',{value:bytes=>manifest.checks.some(
        c=>c.bytes.length===bytes.length && c.bytes.every((b,i)=>bytes[i]===b)),configurable:true});
    const data = new Uint8Array(adapter.api.getFileSystemManager().readFileSync('engine/assemblies.bin'));
    const decoded = unzlibSync(data, { out: new Uint8Array(manifest.size) });
    if (decoded.length !== manifest.size) throw new Error('Assembly data length');
    // Keep the Mono loader in charge of setting up the JS interop imports.
    // Only the bundle-local WASM adapter maps this path descriptor to native I/O.
    const nativeFile=adapter.nativeFile||'dotnet.native.wasm.br';
    const path='engine/'+nativeFile;
    const descriptor=Uint8Array.from(path,c=>c.charCodeAt(0));
    Object.defineProperty(platformWasm,'instantiate',{value:(bytes,imports)=>{
        const view=new Uint8Array(bytes);
        if (view.length===descriptor.length && view.every((v,i)=>v===descriptor[i]))
            return adapter.wasm.instantiate(path,imports);
        throw new Error('Unexpected dynamic WASM module');
    },configurable:true});
    const assets = [
        { name:nativeFile, behavior:'dotnetwasm', buffer:descriptor },
        { name:'dotnet.runtime.js', behavior:'js-module-runtime', moduleExports:runtimeModule },
        { name:'dotnet.native.js', behavior:'js-module-native', moduleExports:nativeModule },
        ...manifest.files.map(f => ({
            name:f.name, behavior:'assembly', buffer:decoded.subarray(f.offset, f.offset + f.length)
        }))
    ];
    const runtime = await dotnet.withConfig({
        mainAssemblyName:manifest.entry, assets, globalizationMode:'invariant',
        cacheBootResources:false, debugLevel:0, runtimeOptions:['--no-jiterpreter-traces-enabled',
            '--no-jiterpreter-interp-entry-enabled', '--no-jiterpreter-jit-call-enabled']
    }).create();
    const exports = await runtime.getAssemblyExports(manifest.entry);
    if (!exports.Ncma) throw Error('Missing exports '+manifest.entry+' '+Object.keys(exports).join(','));
    return manifest.entry==='Ncma.MiniGame.Player'?exports.Ncma.Mobile.Player:exports.Ncma.Mobile.Probe;
};
