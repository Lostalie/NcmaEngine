// Keep the last verified envelope while the next one is written. The Douyin
// simulator can return an earlier key-value snapshot after a window restart.
function checkpointStore(api,platform,key,limit=16384) {
    const root=platform==='douyin' && api.env?.USER_DATA_PATH;
    if (!root) return {
        kind:'storage',
        read:()=>api.getStorageSync(key),
        write(value) {
            api.setStorageSync(key,value);
            if (api.getStorageSync(key)!==value) throw Error('存档读回失败');
        }
    };
    const fs=api.getFileSystemManager();
    const names=[key+'.0.dat',key+'.1.dat'];
    const path=i=>root+'/'+names[i];
    let revision=0;
    return {
        kind:'file',
        read() {
            const entries=fs.readdirSync(root);
            let best=null,found=false;
            for (let i=0;i<names.length;i++) {
                if (!entries.includes(names[i])) continue;
                found=true;
                // I/O errors must propagate. Only an incomplete record can
                // be skipped in favour of a complete previous generation.
                const text=fs.readFileSync(path(i),'utf8');
                let row;
                try { row=JSON.parse(text); } catch { continue; }
                if (!Number.isSafeInteger(row?.revision) || row.revision<=0 || row.revision%2!==i ||
                    typeof row.save!=='string' || !row.save.length || row.save.length>limit) continue;
                if (!best || row.revision>best.revision) best=row;
            }
            if (found && !best) throw Error('存档文件不完整，已保留原件');
            revision=best?.revision||0;
            // Legacy data is migrated only after C# accepts the envelope.
            return best?best.save:api.getStorageSync(key);
        },
        get needsMigration() { return revision===0; },
        write(save) {
            const next=revision+1;
            const file=path(next%2);
            const text=JSON.stringify({revision:next,save});
            fs.writeFileSync(file,text,'utf8');
            if (fs.readFileSync(file,'utf8')!==text) throw Error('存档文件读回失败');
            revision=next;
        }
    };
}

async function timed(promise,stage) {
    let timer;
    try {
        const deadline=new Promise((_,reject)=>{
            timer=setTimeout(()=>reject(new Error(stage+'超时')),30000);
        });
        return await Promise.race([promise,deadline]);
    } finally { clearTimeout(timer); }
}

async function startRuntime(adapter,bridge,log,draw) {
    const {api,wasm}=adapter;
    const {probes}=bridge;
    if (!wasm?.instantiate) throw new Error('未提供小游戏 WebAssembly 接口');
    if (!probes.module) {
        const {instance}=await timed(wasm.instantiate('bytes.wasm',{}),'WASM 模块加载');
        new Uint8Array(instance.exports.memory.buffer,0,4).set([2,7,15,76]);
        if (instance.exports.sum(4)!==100) throw new Error('WASM 字节批处理不一致');
        probes.module=true;
        log('byte-test');
        draw();
    }
    if (!bridge.start) {
        await timed(new Promise((resolve,reject)=>api.loadSubpackage({name:'engine',success:resolve,
            fail:e=>reject(new Error(e?.errMsg||e?.errorMsg||'引擎分包加载失败'))})),'引擎分包加载');
        if (!bridge.start) throw new Error('缺少引擎分包入口');
    }
    if (!bridge.starting) bridge.starting=bridge.start(adapter).catch(e=>{
        bridge.starting=null;
        throw e;
    });
    return await timed(bridge.starting,'托管运行时启动');
}
