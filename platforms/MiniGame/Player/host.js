// The packager prefixes this file with shared.js and the reviewed gameConfig.
// All hit testing, labels, game flow and simulation belong to the managed player.
module.exports=function boot(adapter) {
    const {api,platform,wasm}=adapter;
    const {project,slot,width,height,title,content}=gameConfig;
    const scope=typeof GameGlobal!=='undefined'?GameGlobal:globalThis;
    const probes={platform,visible:true,module:false,managed:false,storage:false,wasmMode:adapter.wasmMode};
    const bridge=scope.__ncmaMG0={probes,wasm};
    const start=Date.now();
    const log=(event,extra={})=>console.log('[MG1]',JSON.stringify({event,ms:Date.now()-start,...probes,...extra}));
    const canvas=api.createCanvas(),ctx=canvas.getContext('2d');
    const key='ncma.mg1.'+platform+'.'+project+'.'+slot;
    const sounds=new Map();
    let engine,saves,state,fault='',loading=false,lastTime,queued=false,editing=false;
    let viewport;
    function resize() {
        const info=api.getWindowInfo?api.getWindowInfo():api.getSystemInfoSync();
        const w=info.windowWidth,h=info.windowHeight,ratio=Math.min(2,info.pixelRatio||1);
        let safe=info.safeArea;
        if (w>h && safe?.height>h && safe.width<=h && safe.height<=w) {
            const x=Math.max(safe.top,w-safe.top-safe.height),y=Math.max(safe.left,h-safe.left-safe.width);
            safe={left:x,top:y,width:w-2*x,height:h-2*y};
        }
        if (!(safe?.left>=0 && safe.top>=0 && safe.width>0 && safe.height>0 &&
              safe.left+safe.width<=w && safe.top+safe.height<=h)) safe={left:0,top:0,width:w,height:h};
        const scale=Math.min(safe.width/width,safe.height/height);
        const dx=safe.left+(safe.width-width*scale)/2,dy=safe.top+(safe.height-height*scale)/2;
        viewport={w,h,scale,dx,dy};
        canvas.width=Math.round(w*ratio);
        canvas.height=Math.round(h*ratio);
        ctx.scale(ratio,ratio);
        ctx.translate(dx,dy);
        ctx.scale(scale,scale);
    }
    function color(n) {
        return 'rgba('+[(n>>>16)&255,(n>>>8)&255,n&255,(n>>>24)/255].join(',')+')';
    }
    function rect(x,y,w,h,r,fill) {
        ctx.fillStyle=fill;
        r=Math.min(r,w/2,h/2);
        if (!(r>0)) return ctx.fillRect(x,y,w,h);
        ctx.beginPath();
        ctx.moveTo(x+r,y);
        ctx.arcTo(x+w,y,x+w,y+h,r);
        ctx.arcTo(x+w,y+h,x,y+h,r);
        ctx.arcTo(x,y+h,x,y,r);
        ctx.arcTo(x,y,x+w,y,r);
        ctx.closePath();
        ctx.fill();
    }
    function draw() {
        if (!probes.visible) return;
        const {dx,dy,scale,w,h}=viewport;
        ctx.globalAlpha=1;
        rect(-dx/scale,-dy/scale,w/scale,h/scale,0,'#0a1928');
        if (fault || !state) {
            ctx.fillStyle='#e4f5ff';
            ctx.textAlign='center';
            ctx.textBaseline='middle';
            ctx.font='bold 30px sans-serif';
            ctx.fillText(title,width/2,height*.34,width*.86);
            ctx.font='19px sans-serif';
            ctx.fillText(fault||'正在加载游戏…',width/2,height*.51,width*.90);
            if (fault) ctx.fillText('轻触屏幕重试',width/2,height*.72,width*.9);
            return;
        }
        ctx.textAlign='left';
        for (const {Box:b,Label,Enabled,Pressed,Value} of state.Items) {
            const {X:x,Y:y,Width:w,Height:h,Radius:r}=b;
            ctx.globalAlpha=!Enabled ? 0.43 : Pressed ? 0.68 : 1;
            if (b.Fill>>>24) rect(x,y,w,h,r,color(b.Fill));
            if (b.Kind==='Slider') {
                rect(x,y,w*Value,h,r,color(b.Foreground));
                rect(x+w*Value-9,y+h/2-9,18,18,9,color(b.Foreground));
            }
            if (!Label) continue;
            ctx.fillStyle=color(b.Foreground);
            ctx.font=b.Size+'px sans-serif';
            ctx.textBaseline=b.Kind==='Text'?'top':'middle';
            ctx.fillText(Label,x+b.Left,b.Kind==='Text'?y:y+h/2,Math.max(1,w-b.Left-3));
        }
        ctx.globalAlpha=1;
    }
    function play(cue) {
        if (!probes.visible || !api.createInnerAudioContext) return;
        try {
            let audio=sounds.get(cue.Key);
            if (!audio) {
                audio=api.createInnerAudioContext();
                audio.src='engine/Assets/'+cue.Key+'.wav';
                sounds.set(cue.Key,audio);
            } else audio.stop();
            audio.volume=cue.Volume;
            audio.play();
        } catch { log('sound-unavailable'); }
    }
    function fail(e) {
        fault=String(e?.message||e).slice(0,160);
        lastTime=undefined;
        editing=false;
        log('failure',{reason:fault});
        draw();
    }
    function apply(raw) {
        if (!raw) return;
        const next=JSON.parse(raw);
        if (next.Save) {
            probes.storage=false;
            saves.write(next.Save);
            probes.storage=true;
            delete next.Save;
        }
        state=next;
        for (const cue of next.Cues) play(cue);
        if (next.Edit!=null && api.showKeyboard && api.onKeyboardConfirm) {
            editing=true;
            api.showKeyboard({defaultValue:next.Edit,maxLength:32,multiple:false,confirmType:'done',
                fail:()=>{editing=false;}});
        }
        draw();
    }
    const ready=()=>!!state && !loading && !fault;
    bridge.snapshot=()=>({...probes,ready:ready(),failed:!!fault,version:gameConfig.version,
        page:state?.Page,level:state?.Level,checkpoint:state?.Checkpoint,completed:state?.Completed,
        tick:state?.Tick,notice:state?.Notice});
    function input(action,id=0,x=0,y=0) {
        if (!ready()) return;
        try { apply(engine.Input(action,id,x,y)); }
        catch(e) { fail(e); }
        schedule();
    }
    function schedule() {
        if (!ready() || !probes.visible || state.Paused) {lastTime=undefined;return;}
        if (queued) return;
        queued=true;
        if (typeof requestAnimationFrame==='function') requestAnimationFrame(frame);
        else setTimeout(()=>frame(Date.now()),16);
    }
    function frame(time) {
        queued=false;
        if (!ready() || !probes.visible || state.Paused) return;
        const now=Number.isFinite(time)?time:Date.now();
        const elapsed=lastTime==null?1/60:Math.max(0,(now-lastTime)/1000);
        lastTime=now;
        input('frame',0,elapsed);
    }
    function touch(action,e) {
        if (!probes.visible || loading) return;
        if (fault) { if (action==='up') return load(); return; }
        if (e.touches?.length>1 || e.changedTouches?.length!==1) return input('cancel');
        const t=e.changedTouches[0],{dx,dy,scale}=viewport;
        const x=platform==='douyin'?t.screenX??t.clientX:t.clientX;
        const y=platform==='douyin'?t.screenY??t.clientY:t.clientY;
        if (!Number.isFinite(x) || !Number.isFinite(y)) return input('cancel');
        input(action,t.identifier??0,(x-dx)/scale,(y-dy)/scale);
    }
    api.onTouchStart(e=>touch('down',e));
    api.onTouchMove(e=>touch('move',e));
    api.onTouchEnd(e=>touch('up',e));
    api.onTouchCancel(()=>input('cancel'));
    api.onHide(()=>{
        probes.visible=false;
        editing=false;
        input('hide');
        for(const audio of sounds.values()) audio.stop();
    });
    api.onShow(()=>{probes.visible=true;input('show');draw();});
    api.onWindowResize?.(()=>{input('cancel');resize();draw();});
    api.onKeyboardConfirm?.(e=>{
        if (!editing || !ready() || !probes.visible) return;
        editing=false;
        try {apply(engine.SetName(e.value));api.hideKeyboard?.({});} catch(e){fail(e);}
    });
    api.onKeyboardComplete?.(()=>{editing=false;});
    async function load() {
        if (loading) return;
        loading=true;
        state=null;
        fault='';
        probes.storage=false;
        try {
            draw();
            engine=await startRuntime(adapter,bridge,log,draw);
            if (engine.Identity()!==content) throw Error('引擎分包与当前游戏版本不一致');
            probes.managed=true;
            saves=checkpointStore(api,platform,key,1024*1024);
            probes.backend=saves.kind;
            const stored=saves.read()??'';
            if (typeof stored!=='string') throw Error('存档类型异常');
            apply(engine.Start(stored));
            if (stored && saves.needsMigration) saves.write(stored);
            probes.storage=true;
            if (!probes.visible) apply(engine.Input('hide',0,0,0));
            log('ready',{version:gameConfig.version});
        } catch(e) { fail(e); }
        finally { loading=false;schedule(); }
    }
    resize();
    bridge.ready=load();
    return bridge;
};
