import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import z from 'node:zlib';

export async function simulate(root,report,platform,storage,options={},canvasLib) {
    const {failFirst=false,limited=false,failure,device,userFiles,bothWasm=false}=options;
    const render=!!canvasLib;
    const frames=[],sounds=[];
    let clock=0;
    function frame() {
        const pending=frames.splice(0);
        assert.ok(pending.length<=1,'Duplicate frame loops');
        for (const task of pending) task(clock+=20);
    }
    const dir=path.join(root,platform);
    const read=name=>fs.readFileSync(path.join(dir,name));
    const game=JSON.parse(read('game.json'));
    assert.equal(game.deviceOrientation,report.game?.height>report.game?.width?'portrait':'landscape');
    const wx=platform==='wechat',tt=platform==='douyin',ks=platform==='kuaishou';
    const nativeFile=ks?'engine/dotnet.native.wasm':'engine/dotnet.native.wasm.br';
    const project=JSON.parse(read('project.config.json'));
    assert.equal(project.compileType,'game');
    if (ks) {
        assert.ok(report.targets.kuaishou.files['project.config.json']);
        assert.equal(project.appid,'kwai_game_test_appid');
        assert.equal(project.engine_type,'frog');
        assert.equal(project.projectname,'kuaishou');
        assert.ok(!fs.existsSync(path.join(dir,nativeFile+'.br')));
        assert.equal(read(nativeFile).length,report.nativeBytes);
        assert.ok(report.targets.kuaishou.main<=6000000 && report.targets.kuaishou.total<=30000000);
    }
    assert.deepEqual(game[tt?'subPackages':'subpackages'],[{name:'engine',root:'engine/'}]);
    for(const [file,record] of Object.entries(report.targets[platform].files))
        assert.equal(crypto.createHash('sha256').update(read(file)).digest('hex'),record.sha256);
    const events={},logs=[],texts=[],requested=[];
    const canvas=render && canvasLib.createCanvas(900,480);
    const snap=name=>{
        if (canvas) fs.writeFileSync(path.join(root,'frames',platform+'-'+name+'.png'),canvas.toBuffer('image/png'));
    };
    let failed=failFirst, mounted=false;
    const api={
        createInnerAudioContext:()=>({play(){sounds.push([this.src,this.volume]);},stop(){}}),
        showKeyboard(){},hideKeyboard(){},
        [wx?'getWindowInfo':'getSystemInfoSync']:()=>device||{windowWidth:900,windowHeight:480,pixelRatio:render?1:2},
        createCanvas:()=>canvas||({getContext:()=>({scale(){},translate(){},fillRect(){},
            beginPath(){},moveTo(){},arcTo(){},closePath(){},fill(){},fillText(t){texts.push(t);}})}),
        getFileSystemManager:()=>({readFileSync(name){
            if (ks && name.endsWith('.wasm')) {
                assert.ok(!limited && !bothWasm,'Path loader must use its own WASM API');
                assert.ok(name==='bytes.wasm'||mounted);
                requested.push(name);
                if (failure==='read-wasm' && name==='bytes.wasm') return new ArrayBuffer(0);
                return Uint8Array.from(read(name)).buffer;
            }
            assert.ok(mounted);
            assert.equal(name,'engine/assemblies.bin');
            return Uint8Array.from(read(name)).buffer;
        }}),
        loadSubpackage({name,success,fail}) {
            assert.equal(name,'engine');
            if(failed){failed=false;fail(ks?{code:1,errorMsg:'interrupted'}:{errMsg:'interrupted'});return;}
            mounted=true;
            load(name+'/game.js');
            success();
        },
        getStorageSync:k=>storage.get(k)??'',
        setStorageSync:(k,v)=>{
            if (failure==='quota') throw Error('storage full');
            if (failure!=='readback') storage.set(k,v);
        }
    };
    if (userFiles) {
        const root='ttfile://user';
        api.env={USER_DATA_PATH:root};
        const pkg=api.getFileSystemManager();
        const file=name=>{
            assert.ok(name.startsWith(root+(report.game?'/ncma.mg1.douyin.':'/ncma.mg0.douyin.')));
            return name.slice(root.length+1);
        };
        const disk={
            readdirSync(dir){assert.equal(dir,root);return [...userFiles.keys()];},
            readFileSync(name,encoding) {
                if (!name.startsWith(root+'/')) return pkg.readFileSync(name);
                assert.equal(encoding,'utf8');
                return userFiles.get(file(name));
            },
            writeFileSync(name,value,encoding) {
                assert.equal(encoding,'utf8');
                userFiles.set(file(name),value);
            }
        };
        api.getFileSystemManager=()=>disk;
    }
    for (const e of ['TouchStart','TouchEnd','TouchCancel','TouchMove','Hide','Show','KeyboardConfirm','KeyboardComplete','WindowResize']) api['on'+e]=f=>{events[e]=f;};
    // Node supplies the CPU, WASM implementation and memory. No DOM, HTTP or Node APIs
    // are exposed to the game. Platform package reads and storage below are test doubles.
    const wasm={
        instantiate:async(file,imports)=>{
            assert.ok(file==='bytes.wasm'||mounted);
            requested.push(file);
            if (failure==='eh' && file==='engine/check0.wasm') throw Error('unsupported');
            if (failure==='feature' && file==='engine/check1.wasm') throw Error('unsupported');
            const bytes=read(file);
            return WebAssembly.instantiate(file.endsWith('.br')?z.brotliDecompressSync(bytes):bytes,imports);
        }
    };
    const globals={
        requestAnimationFrame:f=>frames.push(f),
        [wx?'wx':tt?'tt':'ks']:api,
        setTimeout,clearTimeout,setInterval,clearInterval,
        console:{...console,log:(m,line)=>{if(m==='[MG0]'||m==='[MG1]')logs.push(JSON.parse(line));else if(process.env.MG_TRACE)console.log(m,line??'');}},
        require:p=>{assert.equal(p,'./host.js');return load('host.js');}
    };
    const wasmGlobal=wx?'WXWebAssembly':tt?'TTWebAssembly':'KSWebAssembly';
    if (!ks || limited || bothWasm) globals[wasmGlobal]=wasm;
    if (limited) {
        // Force path-only feature tests, system-provided bytes and the local URL resolver.
        globals.GameGlobal={};
        globals.WebAssembly=undefined;
        if(failure==='missing') delete globals[wasmGlobal];
        if (failure!=='random') api.getRandomValues=({length,success})=>
            queueMicrotask(()=>success({randomValues:crypto.webcrypto.getRandomValues(new Uint8Array(length)).buffer}));
    } else Object.assign(globals,{performance,TextEncoder,TextDecoder,crypto:crypto.webcrypto,URL});
    const context=vm.createContext(globals,{codeGeneration:{strings:false,wasm:true}});
    function load(file){
        return vm.runInContext('(function(){const module={exports:{}};\n'+read(file)+'\n;return module.exports;})()',context,{filename:file});
    }
    const at=(name,x,y,id=1)=>{
        const point=tt?{identifier:id,screenX:x,screenY:y}:{identifier:id,clientX:x,clientY:y};
        return events[name]({touches:name==='TouchStart'?[point]:[],changedTouches:[point]});
    };
    const touch=(name,index)=>at(name,140+index*201,295);
    const tap=i=>{
        touch('TouchStart',i);
        // Douyin IDE 4.5.7 / base library 4.33.0 reports two identical downs
        // for a coordinate tap, followed by a single up with the same id.
        if (tt) touch('TouchStart',i);
        touch('TouchEnd',i);
    };
    load('game.js');
    const bridge=(globals.GameGlobal||globals).__ncmaMG0;
    const snapshot=()=>JSON.parse(JSON.stringify(bridge.snapshot()));
    await bridge.ready;
    return {api,events,logs,texts,requested,touch,tap,at,canvas,snap,snapshot,bridge,ks,nativeFile,frame,sounds};
}
