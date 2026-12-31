import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import z from 'node:zlib';
import assert from 'node:assert/strict';
import {verifiedInputs} from './Verify-MG1.mjs';

const repo=fileURLToPath(new URL('../',import.meta.url));
const root=path.join(repo,'out','mg0');
const work=process.argv[5]?path.resolve(process.argv[5]):root;
const player=process.argv[5]?verifiedInputs(path.join(work,'inputs'),process.argv[6]):null;
const tools=path.join(work,'tooling');
const require=createRequire(path.join(tools,'package.json'));
const wabt=await require('wabt')();
const esbuild=require('esbuild');
const src=path.join(repo,'platforms','MiniGame','probe');
const published=path.resolve(process.argv[2]);
const dest=path.resolve(process.argv[3]);
const platforms=[
    {platform:'wechat',prefix:'wx',wasm:'WXWebAssembly',packages:'subpackages'},
    {platform:'douyin',prefix:'tt',wasm:'TTWebAssembly',packages:'subPackages'},
    {platform:'kuaishou',packages:'subpackages'}
];
const selection=process.argv[4]??'all';
const selected=platforms.filter(p=>selection==='all'||selection===p.platform);
assert.ok(selected.length,'Unknown MiniGame platform');
if (player) assert.equal(selection,player.review.Target.Platform);
const hash=b=>createHash('sha256').update(b).digest('hex');
const read=f=>fs.readFileSync(path.join(published,f));
const json=v=>JSON.stringify(v,null,2)+'\n';
if(fs.existsSync(dest)) throw Error('Choose a fresh MG.0 output directory');
const config=JSON.parse(read('blazor.boot.json'));
const resources=config.resources;
const entry=config.mainAssemblyName;
assert.equal(entry,player?'Ncma.MiniGame.Player':'Ncma.MiniGame.Probe');
const files=[];
const blobs=[];
let size=0;
function checked(name, integrity) {
    if (!/^[\w.-]+\.(js|wasm)$/.test(name)) throw Error('Invalid runtime input');
    const bytes=read(name);
    assert.equal('sha256-'+createHash('sha256').update(bytes).digest('base64'),integrity,name);
    return bytes;
}
for (const [name,integrity] of Object.entries({...resources.coreAssembly,...resources.assembly})) {
    const bytes=checked(name,integrity);
    files.push({name,offset:size,length:bytes.length});
    size+=bytes.length;
    blobs.push(bytes);
}
assert.ok(files.some(f=>f.name===entry+'.wasm') && size<16*1024*1024);
const all=Buffer.concat(blobs);
const packed=z.deflateSync(all,{level:9});
assert.ok(z.inflateSync(packed).equals(all));
const native=checked('dotnet.native.wasm',resources.wasmNative['dotnet.native.wasm']);
function packBrotli() {
    const cache=path.join(root,'cache');
    fs.mkdirSync(cache,{recursive:true});
    const cached=path.join(cache,hash(native)+'.wasm.br');
    const sdkBr=path.join(published,'dotnet.native.wasm.br');
    let compressed, nativeSource;
    // Prefer SDK output on a fresh machine. Ignore stale files left by an older publish.
    for (const [file,label] of [[sdkBr,'sdk'],[cached,'cache']]) {
        if (!fs.existsSync(file)) continue;
        const candidate=fs.readFileSync(file);
        if (compressed && compressed.length<=candidate.length) continue;
        if (!z.brotliDecompressSync(candidate,{maxOutputLength:native.length}).equals(native)) continue;
        compressed=candidate;
        nativeSource=label;
    }
    if (!compressed) {
        nativeSource='local';
        compressed=z.brotliCompressSync(native,{params:{[z.constants.BROTLI_PARAM_QUALITY]:10}});
        fs.writeFileSync(cached,compressed,{flag:'wx'});
    }
    assert.ok(z.brotliDecompressSync(compressed).equals(native),'corrupt cached runtime');
    return {compressed,nativeSource};
}
const {compressed,nativeSource}=selection==='kuaishou'?{}:packBrotli();
const wat=wabt.parseWat('bytes.wat',fs.readFileSync(path.join(src,'bytes.wat'),'utf8'));
wat.validate();
const tiny=Buffer.from(wat.toBinary({}).buffer);
wat.destroy();
const inputs={
    'dotnet.js':read('dotnet.js').toString(),
    'dotnet.native.js':checked('dotnet.native.js',resources.jsModuleNative['dotnet.native.js']).toString(),
    'dotnet.runtime.js':checked('dotnet.runtime.js',resources.jsModuleRuntime['dotnet.runtime.js']).toString()
};
// .NET 8 tests SIMD and exception handling with in-memory validation. Extract the
// SDK's own feature tests for hosts which only accept package-relative paths.
const checks=Array.from(inputs['dotnet.js'].matchAll(/async\s*\(\)\s*=>\s*WebAssembly\.validate\(new Uint8Array\(\[([\d, ]+)\]\)\)/g),
    ([,values],i)=>({file:'engine/check'+i+'.wasm',feature:i?'SIMD':'EH',bytes:values.split(',').map(Number)}));
assert.equal(checks.length,2,'Review SDK WASM feature probes before changing runtime version');
for (const check of checks) assert.ok(WebAssembly.validate(Uint8Array.from(check.bytes)));
inputs['assemblies.json']=JSON.stringify({entry,files,size,checks});
// Keep native and runtime modules static. The project has no remote module loading or debug eval.
const result=await esbuild.build({
    entryPoints:[path.join(src,'runtime.js')],bundle:true,write:false,minify:true,
    nodePaths:[path.join(tools,'node_modules')],target:'es2020',format:'iife',platform:'browser',
    define:{'import.meta.url':'"file:///engine/dotnet.js"',process:'undefined',window:'scope',self:'scope',
        globalThis:'scope',WebAssembly:'platformWasm',URL:'scope.URL',crypto:'scope.crypto',performance:'scope.performance'},
    plugins:[{name:'static-dotnet',setup(build) {
        build.onResolve({filter:/^\.\/(dotnet.*\.js|assemblies\.json)$/},({path})=>({path:path.slice(2),namespace:'runtime'}));
        build.onLoad({filter:/.*/,namespace:'runtime'},({path})=>{
            const contents=inputs[path].replace(/\bimport\(/g,'denyImport(').replace(/new Function\(/g,'denyEval(');
            return {contents,loader:path.endsWith('.json')?'json':'js'};
        });
    }}],
    banner:{js:fs.readFileSync(path.join(src,'environment.js'),'utf8')}
});
const engine=Buffer.from(result.outputFiles[0].contents);
const raw=size+native.length+Object.keys(inputs).filter(x=>x.endsWith('.js')).reduce((a,b)=>a+Buffer.byteLength(inputs[b]),0)+read('blazor.boot.json').length;
assert.ok(!/\b(?:eval|import)\s*\(|\bnew\s+Function\s*\(/.test(engine.toString()),'Dynamic JS in engine bundle');
const report={entry,rawFrameworkBytes:raw,nativeBytes:native.length,nativeBrotliBytes:compressed?.length,nativeSource,
    managedBytes:size,managedDeflateBytes:packed.length,assemblies:files.length,targets:{}};
let host=fs.readFileSync(path.join(src,'shared.js'),'utf8');
if (player) {
    const r=player.review;
    const game={project:r.Project,slot:r.Slot,title:r.Title,width:r.Width,height:r.Height,
        version:r.Target.Version,progressFormat:r.Target.ProgressFormat,content:r.ContentHash};
    report.game={...game,plan:process.argv[6].toUpperCase(),source:r.SourceHash,recipe:r.Recipe,
        profile:r.Target.Profile,entry:r.Entry,scenes:r.Scenes,scripts:r.Scripts,items:r.Items};
    host+='\nconst gameConfig='+JSON.stringify(game)+';\n';
}
host+=fs.readFileSync(path.join(src,player?'../Player/host.js':'host.js'),'utf8');
const restore=JSON.parse(fs.readFileSync(path.join(work,'build8','obj',entry,'project.assets.json')));
const mono=restore.project.frameworks['net8.0'].downloadDependencies.find(d=>d.name==='Microsoft.NETCore.App.Runtime.Mono.browser-wasm');
const version=/^\[(8\.0\.\d+),\s*\1\]$/.exec(mono.version)?.[1];
assert.ok(version,'Review Mono runtime version');
report.runtimeVersion=version;
const notice=path.join(root,'packages',mono.name.toLowerCase(),version);
for(const {platform,prefix,wasm,packages} of selected) {
    const ks=platform==='kuaishou';
    const target=path.join(dest,platform);
    const out={};
    const put=(name,value)=>{
        const b=Buffer.from(value);
        const p=path.join(target,name);
        fs.mkdirSync(path.dirname(p),{recursive:true});
        fs.writeFileSync(p,b,{flag:'wx'});
        out[name]={bytes:b.length,sha256:hash(b)};
    };
    if (ks) {
        // IDE 2.0.6 requires this file before import and rewrites it on open.
        // Match its native configuration and default project directory name.
        put('project.config.json',JSON.stringify({projectname:platform,compileType:'game',
            appid:'kwai_game_test_appid',description:'快手小游戏项目配置文件',engine_type:'frog'},null,4)+'\n');
        put('game.js',fs.readFileSync(path.join(src,'kuaishou.js')));
    } else {
        const wx=platform==='wechat';
        const appid=process.env[wx?'NCMA_WECHAT_APPID':'NCMA_DOUYIN_APPID'];
        if (appid && !new RegExp('^'+prefix+'[A-Za-z0-9]{8,40}$').test(appid)) throw Error('Unexpected AppID');
        const project={projectname:(player?'Ncma-MG1-':'Ncma-MG0-')+platform,compileType:'game',
            ...(appid||wx?{appid:appid||'touristappid'}:{}),setting:{es6:true,minified:false}};
        // Douyin IDE compacts this file on import.
        put('project.config.json',wx?json(project):JSON.stringify(project));
        put('game.js',"require('./host.js')({platform:'"+platform+"',api:"+prefix+
            ",wasm:typeof "+wasm+"!=='undefined'?"+wasm+":undefined});\n");
    }
    put('game.json',json({deviceOrientation:player && player.review.Height>player.review.Width?'portrait':'landscape',
        [packages]:[{name:'engine',root:'engine/'}]}));
    put('host.js',host);
    put('bytes.wasm',tiny);
    put('engine/game.js',engine);
    for (const check of checks) put(check.file,Buffer.from(check.bytes));
    // Both Kuaishou loaders consume the same raw module. No Brotli dependency.
    if (ks) put('engine/dotnet.native.wasm',native);
    else put('engine/dotnet.native.wasm.br',compressed);
    put('engine/assemblies.bin',packed);
    if (player) for (const [name,bytes] of player.inputs) {
        if (name.startsWith('Assets/') && name!=='Assets/content.ncma') put('engine/'+name,bytes);
    }
    put('engine/LICENSE.txt',Buffer.concat([fs.readFileSync(path.join(notice,'LICENSE.TXT')),Buffer.from('\nfflate\n'),
        fs.readFileSync(path.join(tools,'node_modules/fflate/LICENSE')),Buffer.from('\n'),
        fs.readFileSync(path.join(notice,'THIRD-PARTY-NOTICES.TXT'))]));
    const total=Object.values(out).reduce((a,f)=>a+f.bytes,0);
    const main=Object.entries(out).filter(([f])=>!f.startsWith('engine/')).reduce((a,[,f])=>a+f.bytes,0);
    if (ks) assert.ok(main<=6000000 && total<=30000000,'Kuaishou raw project exceeds the 6 MB main / 30 MB total preflight budget');
    report.targets[platform]={total,main,engine:total-main,files:out};
    console.log(platform,{main,engine:total-main,total,rawFrameworkBytes:raw});
}
fs.writeFileSync(path.join(dest,'build.json'),json(report));
