
// Only input, presentation and storage live here. Gameplay transitions come from Relay.Session.
module.exports = function boot(adapter) {
    const {api, wasm, platform} = adapter;
    const title={wechat:'微信小游戏',douyin:'抖音小游戏',kuaishou:'快手小游戏'}[platform];
    const clock = Date.now();
    const canvas = api.createCanvas();
    const context = canvas.getContext('2d');
    const info = api.getWindowInfo ? api.getWindowInfo() : api.getSystemInfoSync();
    const w = info.windowWidth, h = info.windowHeight;
    const ratio = Math.min(2,info.pixelRatio || 1);
    canvas.width = Math.round(w*ratio);
    canvas.height = Math.round(h*ratio);
    let safe=info.safeArea;
    // Douyin and Kuaishou can report the safe rectangle in portrait coordinates even when
    // the game window is landscape. Both rotations must clear the notch.
    if ((platform==='douyin'||platform==='kuaishou') && w>h && safe?.height>h && safe.width<=h && safe.height<=w) {
        const x=Math.max(safe.top,w-safe.top-safe.height);
        const y=Math.max(safe.left,h-safe.left-safe.width);
        safe={left:x,top:y,width:w-2*x,height:h-2*y};
    }
    if (!(safe?.left>=0 && safe.top>=0 && safe.width>0 && safe.height>0 &&
          safe.left+safe.width<=w && safe.top+safe.height<=h))
        safe={left:0,top:0,width:w,height:h};
    const scale=Math.min(safe.width/900,safe.height/480);
    const dx=safe.left+(safe.width-900*scale)/2, dy=safe.top+(safe.height-480*scale)/2;
    context.scale(ratio,ratio);
    context.translate(dx,dy);
    context.scale(scale,scale);
    const key='ncma.mg0.'+platform+'.921e2b21-dcbb-4921-af31-e391876a3352.game';
    const probes={platform, visible:true, module:false, managed:false, storage:false};
    if (adapter.wasmMode) probes.wasmMode=adapter.wasmMode;
    const global=typeof GameGlobal!=='undefined'?GameGlobal:globalThis;
    const bridge=global.__ncmaMG0={probes,wasm};
    const log=(event,extra={})=>console.log('[MG0]',JSON.stringify({event,ms:Date.now()-clock,...probes,...extra}));
    let state, engine, saves, fault='', pending, retained='', loading=false;
    // The simulator can inspect the same public state as the MG.0 log without
    // calling the player, advancing ticks or exposing the stored envelope.
    const summary=()=>state?{page:state.Page,checkpoint:state.Checkpoint,data:state.Data.slice(),
        progress:state.Progress,completed:state.Completed,tick:state.Tick}:{};
    bridge.snapshot=()=>({...probes,...summary(),loading,failed:!!fault,
        ready:!loading && !fault && probes.managed && probes.storage && !!state});
    function box(x,y,width,height,color) { context.fillStyle=color; context.fillRect(x,y,width,height); }
    function text(line,x,y,size,color='#eef6fc',align='left') {
        context.fillStyle=color;
        context.textAlign=align;
        context.font=size+'px sans-serif';
        context.fillText(line,x,y);
    }
    const lamps=[
        {action:'amber',title:'琥珀',color:'#ffc358'},
        {action:'mint',title:'薄荷绿',color:'#59dfbe'},
        {action:'blue',title:'天蓝',color:'#68baff'}
    ];
    const buttons = () => fault ? [{action:'reload',title:'重试加载'}] :
        !state ? [] : state.Completed ? [{action:'new',title:'再玩一次'}] :
        state.Page==='menu.pause' ? [{action:'retry',title:'重试本关'}] :
        [...lamps,{action:'send',title:'发送信号'}];
    function draw() {
        if (!probes.visible) return;
        box(-dx/scale,-dy/scale,w/scale,h/scale,'#0a1928');
        text('NCMA    /    '+title,56,54,18,'#78dcc5');
        text('MG.0     '+(probes.managed?'C#  ·  WASM':probes.module?'WASM':'JS'),842,54,17,'#96adbd','right');
        box(56,78,786,1,'#274358');
        text('灯塔控制台',54,153,46);
        text(state?.Progress || '',842,148,32,'#ffcd7b','right');
        const paused=state?.Page==='menu.pause';
        const headline=state?.Completed?'已通关':paused?state.Notice:state?.Mission;
        text(fault?'加载未完成':headline || state?.Notice || '正在加载运行时…',56,204,22,'#b3c8d5');
        const lit=parseInt(state?.Progress,10)||0;
        buttons().forEach((b,i)=>{
            const x=56+i*201;
            box(x,248,182,96,pending?.action===b.action?'#31546a':'#183146');
            box(x,248,182,4,b.color||'#dfeef5');
            text(b.title,x+91,306,24,b.color||'#dfeef5','center');
            if (b.color && i<lit) box(x+76,326,30,3,b.color);
        });
        const hint=state?.Completed?'选择「再玩一次」将重置本局进度':
            paused?(state.Checkpoint?'重试后将从最近的检查点继续':'重试后将从头开始'):state?.Notice;
        text((fault||hint||'点击信号灯，按提示完成航道校验').slice(0,52),56,401,18,fault?'#ffa48c':'#a5bac9');
        text('模块 '+(probes.module?'已验证':'待验证')+'    存档 '+(probes.storage?'已读回':'待验证'),56,445,15,'#7c98ad');
    }
    function fail(e) {
        fault=String(e?.message||e).slice(0,160);
        pending=null;
        log('failure',{reason:fault});
        draw();
    }
    function apply(result) {
        const next=JSON.parse(result);
        if (next.Save && (next.Save!==retained || !probes.storage)) {
            probes.storage=false;
            if (next.Save!==retained || saves.needsMigration) saves.write(next.Save);
            retained=next.Save;
            probes.storage=true;
        }
        state=next;
        log('state',summary());
        draw();
    }
    function hit(touch) {
        if (!touch) return;
        const tx=platform==='douyin'?touch.screenX??touch.clientX:touch.clientX;
        const ty=platform==='douyin'?touch.screenY??touch.clientY:touch.clientY;
        if (!Number.isFinite(tx) || !Number.isFinite(ty)) return;
        const x=(tx-dx)/scale-56, y=(ty-dy)/scale;
        if (x<0 || y<248 || y>344 || x%201>182) return;
        return buttons()[Math.floor(x/201)];
    }
    api.onTouchStart(e=>{
        if (!probes.visible || loading || e.touches?.length>1 || e.changedTouches?.length!==1) {
            pending=null;
            draw();
            return;
        }
        const t=e.changedTouches[0],button=hit(t);
        // A simulator tap may repeat the same down before its up. Keep the
        // original press, but cancel it if another contact or button intervenes.
        if (pending) {
            if (pending.id!==t.identifier || pending.action!==button?.action) {
                pending=null;
                draw();
            }
            return;
        }
        if (button) pending={id:t.identifier,action:button.action};
        draw();
    });
    api.onTouchCancel(()=>{pending=null;draw();});
    api.onTouchEnd(e=>{
        const press=pending, t=e.changedTouches[0];
        pending=null;
        if (!probes.visible || !press || press.id!==t?.identifier || press.action!==hit(t)?.action) return draw();
        if (press.action==='reload') return load();
        try { apply(engine.Step(press.action)); } catch(e) { fail(e); }
    });
    api.onHide(()=>{pending=null;probes.visible=false;try {engine?.Step('hide');log('hide');}catch(e){fail(e);}});
    api.onShow(()=>{probes.visible=true;try {engine?.Step('show');log('show');draw();}catch(e){fail(e);}});
    async function load() {
        if (loading) return;
        loading=true;
        fault='';
        probes.storage=false;
        try {
            draw();
            engine=await startRuntime(adapter,bridge,log,draw);
            if (engine.Hello()!=='Ncma.MG0/1') throw new Error('托管接口版本不匹配');
            probes.managed=true;
            saves=checkpointStore(api,platform,key);
            probes.backend=saves.kind;
            const stored=saves.read();
            if (stored!=null && typeof stored!=='string') throw new Error('存档类型异常');
            retained=stored||'';
            apply(engine.Start(retained));
            if (!probes.visible) engine.Step('hide');
            log('ready');
            draw();
        } catch(e) { fail(e); }
        finally { loading=false; }
    }
    log('canvas');
    bridge.ready=load();
    return bridge;
};
