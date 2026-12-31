import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import {simulate} from './simulate.mjs';

const root=path.resolve(process.argv[2]);
const report=JSON.parse(fs.readFileSync(path.join(root,'build.json')));
const supported=['wechat','douyin','kuaishou'];
const selection=process.argv[3];
const targets=selection==='all'?supported:selection?[selection]:Object.keys(report.targets);
assert.ok(targets.length && targets.every(t=>supported.includes(t) && report.targets[t]),'Missing or unknown MG.0 test platform');
// Optional local rendering. The packages themselves use only the platform's Canvas 2D.
const render=process.env.MG0_RENDER==='1';
const canvasLib=render && createRequire(new URL('../../out/mg0/canvas/package.json',import.meta.url))('@napi-rs/canvas');
if (render) {
    fs.mkdirSync(path.join(root,'frames'),{recursive:true});
    if (process.env.MG0_FONT) canvasLib.GlobalFonts.registerFromPath(process.env.MG0_FONT,'sans-serif');
}
// Keep the original two-platform time budget and allow the same time per added host.
const realTimeout=setTimeout(()=>{console.error('MG0 timed out');process.exit(1);},Math.max(2,targets.length)*17500);
process.on('uncaughtException',e=>{console.error(String(e).slice(0,240),e.stack?.split('\n').filter(l=>l.length<250).slice(0,7));process.exit(1);});

async function run(platform,storage,{failFirst=false,limited=false,failure,device,userFiles,bothWasm=false}={}) {
    const {api,events,logs,texts,requested,touch,tap,at,canvas,snap,snapshot,bridge,ks,nativeFile}=
        await simulate(root,report,platform,storage,{failFirst,limited,failure,device,userFiles,bothWasm},canvasLib);
    if(failFirst) {
        assert.equal(logs.at(-1).reason,'interrupted');
        touch('TouchStart',0);
        await touch('TouchEnd',0);
    }
    if (failure) {
        assert.equal(logs.at(-1).event,'failure');
        assert.equal(snapshot().ready,false);
        assert.equal(snapshot().failed,true);
        assert.ok(!logs.some(l=>l.event==='ready'));
        if (failure==='feature') assert.match(logs.at(-1).reason,/SIMD/);
        if (failure==='eh') assert.match(logs.at(-1).reason,/WASM EH/);
        if (failure==='missing') assert.match(logs.at(-1).reason,/WebAssembly/);
        if (failure==='read-wasm') assert.match(logs.at(-1).reason,/WASM 文件读取失败/);
        if (failure==='random') assert.match(logs.at(-1).reason,/随机数/);
        if (failure==='save') assert.match(logs.at(-1).reason,/Unreadable checkpoint/);
        if (failure==='quota') assert.match(logs.at(-1).reason,/storage full/);
        if (failure==='readback') assert.match(logs.at(-1).reason,/存档读回失败/);
        if (failure==='corrupt-files') assert.match(logs.at(-1).reason,/存档文件不完整/);
        return;
    }
    if(logs.at(-1).event!=='ready') throw Error('Boot failed: '+JSON.stringify(logs.at(-1)));
    assert.equal(snapshot().ready,true);
    assert.equal(snapshot().storage,true);
    assert.ok(!('Save' in snapshot()) && !('save' in snapshot()));
    assert.equal(snapshot().platform,platform);
    if (ks) {
        assert.equal(snapshot().wasmMode,limited||bothWasm?'ks-path':'standard-bytes');
        assert.equal(snapshot().backend,'storage');
        if (!canvas) assert.ok(texts.includes('NCMA    /    快手小游戏'));
    }
    assert.deepEqual(requested,limited||bothWasm?
        ['bytes.wasm','engine/check0.wasm','engine/check1.wasm',nativeFile]:
        ['bytes.wasm',nativeFile]);
    const last=()=>logs.filter(x=>x.event==='state').at(-1);
    if (canvas) assert.ok(canvas.toBuffer('image/png').length>5000);
    else assert.ok(texts.includes('灯塔控制台'));
    console.log(platform,'ready',logs.at(-1).ms,'ms',last().progress);
    return {last,tap,touch,at,events,logs,snap,snapshot,api,bridge};
}

for (const target of targets) {
    const storage=new Map();
    const first=await run(target,storage,{failFirst:true,limited:true});
    first.snap('start');
    assert.equal(first.last().progress,'0  /  3');
    first.touch('TouchStart',0);
    first.events.Hide();
    first.events.Show();
    first.touch('TouchEnd',0);
    assert.equal(first.last().checkpoint,null);
    first.touch('TouchStart',0);
    first.touch('TouchEnd',1);
    assert.equal(first.last().checkpoint,null);
    first.at('TouchStart',140,295);
    first.at('TouchStart',140,295,2);
    first.at('TouchEnd',140,295);
    first.at('TouchEnd',140,295,2);
    assert.equal(first.last().checkpoint,null);
    const beforeAmber=first.logs.filter(row=>row.event==='state').length;
    first.tap(0);
    assert.equal(first.logs.filter(row=>row.event==='state').length,beforeAmber+1);
    assert.equal(first.last().checkpoint,'amber');
    assert.deepEqual(first.last().data,[1]);
    const amber=first.snapshot();
    assert.equal(amber.checkpoint,'amber');
    assert.equal(amber.tick,first.last().tick);
    first.bridge.snapshot().data[0]=255;
    assert.deepEqual(first.snapshot(),amber);
    assert.equal(storage.size,1);
    first.tap(2);
    first.snap('pause');
    assert.equal(first.last().page,'menu.pause');
    first.tap(0);
    assert.equal(first.last().progress,'1  /  3');
    const second=await run(target,storage);
    second.snap('restore');
    assert.equal(second.snapshot().checkpoint,'amber');
    assert.equal(second.last().progress,'1  /  3');
    second.tap(1);
    second.tap(2);
    assert.equal(second.last().progress,'3  /  3');
    second.tap(3);
    second.snap('complete');
    assert.equal(second.last().completed,true);
    const third=await run(target,storage,{limited:true});
    third.snap('reopen');
    assert.equal(third.last().completed,true);
    assert.equal(third.snapshot().completed,true);
    third.tap(0);
    assert.equal(third.last().progress,'0  /  3');
    const [key]=storage.keys();
    const original=storage.get(key);
    third.api.setStorageSync=()=>{throw Error('storage full');};
    third.tap(0);
    assert.equal(third.snapshot().ready,false);
    assert.equal(third.snapshot().storage,false);
    assert.equal(storage.get(key),original);
    console.log('PASS',target,'single dispatch, distinct touch rejection, read-only snapshot, cold restart and write failure after startup');
    assert.ok(key.startsWith('ncma.mg0.'+target+'.'));
    storage.set(key,'e30=');
    await run(target,storage,{failure:'save'});
    assert.equal(storage.get(key),'e30=');
    await run(target,new Map(),{limited:true,failure:'random'});
    await run(target,new Map(),{limited:true,failure:'feature'});
    console.log('PASS',target,'engine retry, lifecycle, amber [1], retry, cold restore, completion, replay, corrupt save, missing RNG and unsupported SIMD');
    if (target==='douyin') {
        const legacy=new Map([[key,original]]);
        const userFiles=new Map();
        const game=await run(target,legacy,{userFiles,limited:true});
        assert.equal(game.snapshot().backend,'file');
        assert.equal(game.last().progress,'0  /  3');
        assert.equal(userFiles.size,1);
        game.tap(0);
        assert.equal(userFiles.size,2);
        assert.equal(legacy.get(key),original);
        // Reopen with a stale key-value cache. The file must win.
        const restored=await run(target,legacy,{userFiles});
        assert.equal(restored.last().checkpoint,'amber');
        restored.tap(1);
        restored.tap(2);
        const disk=restored.api.getFileSystemManager();
        const write=disk.writeFileSync;
        disk.writeFileSync=(name,value,encoding)=>write(name,value.slice(0,12),encoding);
        restored.tap(3);
        assert.equal(restored.snapshot().storage,false);
        const recovered=await run(target,legacy,{userFiles});
        assert.equal(recovered.last().checkpoint,'amber');
        recovered.tap(1);
        recovered.tap(2);
        recovered.tap(3);
        const finished=await run(target,legacy,{userFiles});
        assert.equal(finished.last().completed,true);
        const broken=new Map([[key+'.1.dat','{'],[key+'.0.dat','{']]);
        await run(target,legacy,{userFiles:broken,failure:'corrupt-files'});
        assert.deepEqual([...broken.values()],['{','{']);
        const empty=new Map();
        await run(target,storage,{userFiles:empty,failure:'save'});
        assert.equal(empty.size,0);
        console.log('PASS douyin file migration, stale cache, interrupted write, completion, invalid data preserved');
    }
    if (target==='kuaishou') {
        const otherKeys=['wechat','douyin'].map(name=>key.replace('.kuaishou.','.'+name+'.'));
        const shared=new Map([[otherKeys[0],'wechat'],[otherKeys[1],'douyin']]);
        const pathGame=await run(target,shared,{bothWasm:true});
        pathGame.tap(0);
        assert.deepEqual([...shared.keys()],[...otherKeys,key]);
        const bytesGame=await run(target,shared);
        assert.equal(bytesGame.snapshot().checkpoint,'amber');
        assert.deepEqual([...shared.values()].slice(0,2),['wechat','douyin']);
        await run(target,new Map(),{failure:'read-wasm'});
        await run(target,new Map(),{bothWasm:true,failure:'eh'});
        console.log('PASS kuaishou KSWebAssembly path priority, standard byte loading, missing bytes, engine probe isolation and save compatibility');
    }
    if (target==='douyin' || target==='kuaishou') {
        for (const failure of ['eh','missing']) await run(target,new Map(),{limited:true,failure});
        for (const failure of ['quota','readback']) await run(target,new Map(),{failure});
        const device={windowWidth:844,windowHeight:390,pixelRatio:3,
            safeArea:{left:0,top:47,width:390,height:763,right:390,bottom:810}};
        const phone=await run(target,new Map(),{limited:true,device});
        phone.snap('landscape');
        // Logical screen coordinates on a landscape phone with a portrait safe area.
        const press=(x,endId=1)=>{
            phone.at('TouchStart',x,240);
            phone.at('TouchEnd',x,240,endId);
        };
        press(15);
        press(175,2);
        phone.at('TouchStart',175,240);
        phone.events.TouchCancel();
        phone.at('TouchEnd',175,240);
        assert.equal(phone.last().checkpoint,null);
        press(175);
        assert.equal(phone.last().checkpoint,'amber');
        press(340);
        press(500);
        press(665);
        assert.equal(phone.last().completed,true);
        const coords=target==='douyin'?'screenX/Y':'clientX/Y';
        const wasmName=target==='douyin'?'TTWebAssembly':'KSWebAssembly';
        console.log('PASS',target,coords,'landscape safe area, touch cancel, mismatched id, quota, readback, missing',wasmName,'and EH');
    }
}
clearTimeout(realTimeout);
process.exit(0);
