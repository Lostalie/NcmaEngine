import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {simulate} from '../MG0/simulate.mjs';

const [a,b]=process.argv.slice(2).map(dir=>path.resolve(dir));
const report=dir=>JSON.parse(fs.readFileSync(path.join(dir,'build.json')));
const A=report(a),B=report(b);
assert.equal(A.entry,'Ncma.MiniGame.Player');
assert.equal(A.game.project,B.game.project);
assert.equal(A.game.slot,B.game.slot);
assert.equal(A.game.progressFormat,1);
assert.equal(B.game.progressFormat,2);
assert.ok(A.game.version<B.game.version);
assert.notEqual(A.game.content,B.game.content);
const canvas=process.env.MG1_RENDER==='1' && createRequire(new URL('../../out/mg0/canvas/package.json',import.meta.url))('@napi-rs/canvas');
if (canvas) {
    if (process.env.MG1_FONT) canvas.GlobalFonts.registerFromPath(process.env.MG1_FONT,'sans-serif');
    for (const dir of [a,b]) fs.mkdirSync(path.join(dir,'frames'),{recursive:true});
}
const device={windowWidth:1060,windowHeight:600,pixelRatio:1,safeArea:{left:50,top:30,width:960,height:540}};
const timeout=setTimeout(()=>{console.error('MG.1 timeout');process.exit(1);},90000);
process.on('uncaughtException',e=>{console.error(String(e).slice(0,350),e.stack?.split('\n').filter(l=>l.length<270).slice(0,7));process.exit(1);});

for(const platform of Object.keys(A.targets)) {
    const storage=new Map();
    const userFiles=platform==='douyin'?new Map():undefined;
    const key='ncma.mg1.'+platform+'.'+A.game.project+'.'+A.game.slot;
    const save=()=>userFiles?JSON.parse([...userFiles.values()].map(t=>JSON.parse(t)).sort((a,b)=>b.revision-a.revision)[0].save):
        JSON.parse(storage.get(key));
    const checkpoint=()=>JSON.parse(Buffer.from(save()['checkpoint.dat'],'base64'));
    async function boot(dir,options={}) {
        const game=await simulate(dir,dir===a?A:B,platform,storage,{device,userFiles,...options},canvas);
        const {at,frame,snapshot,logs}=game;
        if (options.failFirst) {
            assert.equal(logs.at(-1).reason,'interrupted');
            await at('TouchEnd',100,100);
        }
        if (options.reject) {
            assert.ok(snapshot().failed && !snapshot().ready);
            assert.equal(logs.at(-1).event,'failure');
            return;
        }
        assert.ok(snapshot().ready,JSON.stringify(logs.at(-1)));
        assert.equal(snapshot().page,'menu.title');
        assert.equal(snapshot().backend,userFiles?'file':'storage');
        assert.ok(!('Save' in snapshot()));
        function tap(x,y) {
            at('TouchStart',x+50,y+30);
            if (platform==='douyin') at('TouchStart',x+50,y+30);
            at('TouchEnd',x+50,y+30);
            frame();
            assert.ok(snapshot().ready,JSON.stringify(logs.at(-1)));
        }
        return {...game,tap};
    }
    const first=await boot(a,{limited:true,failFirst:true});
    first.snap('title');
    first.tap(120,358);
    first.tap(120,163);
    first.events.KeyboardConfirm({value:'阿灯'});
    first.tap(820,50);
    first.tap(120,255);
    assert.equal(first.snapshot().page,'menu.play');
    assert.ok(save()['options.dat']);
    first.at('TouchStart',200,340);
    first.events.Hide();
    first.events.Show();
    first.at('TouchEnd',200,340);
    first.frame();
    assert.equal(first.snapshot().checkpoint,null);
    first.at('TouchStart',200,340);
    first.at('TouchMove',500,340);
    first.at('TouchEnd',200,340);
    first.frame();
    assert.equal(first.snapshot().checkpoint,null);
    first.tap(150,310);
    assert.equal(first.snapshot().checkpoint,'amber');
    assert.ok(first.sounds.some(([src,volume])=>src==='engine/Assets/tap.wav' && volume>0));
    assert.equal(checkpoint().Format,1);
    first.snap('amber');
    const original=save()['checkpoint.dat'];
    const second=await boot(b);
    second.tap(150,307);
    assert.equal(second.snapshot().notice,'旧进度已迁移');
    assert.equal(second.snapshot().checkpoint,'amber');
    assert.equal(checkpoint().Format,2);
    assert.equal(checkpoint().Version,B.game.version);
    assert.ok(JSON.parse(Buffer.from(checkpoint().Data,'base64')).ScriptState==='AQ==');
    second.snap('continue');
    const protectedSave=save();
    await boot(a,{reject:true});
    assert.deepEqual(save(),protectedSave,'A must not overwrite B');
    second.tap(730,310);
    assert.equal(second.snapshot().page,'menu.pause');
    second.snap('retry');
    second.tap(460,230);
    assert.equal(second.snapshot().checkpoint,'amber');
    second.tap(440,310);
    second.tap(730,310);
    second.tap(750,415);
    assert.ok(second.snapshot().completed);
    const third=await boot(b);
    assert.ok(third.snapshot().completed);
    third.snap('completed');
    third.tap(120,255);
    assert.equal(third.snapshot().page,'menu.confirm');
    third.tap(600,285);
    assert.equal(third.snapshot().completed,false);
    assert.ok(save()['checkpoint.dat.previous']);
    assert.notEqual(save()['checkpoint.dat'],original);
    if (!userFiles) {
        const prior=storage.get(key);
        storage.set(key,'{"checkpoint.dat":"broken"}');
        await boot(b,{reject:true});
        assert.equal(storage.get(key),'{"checkpoint.dat":"broken"}');
        storage.set(key,prior);
        const blocked=await boot(b,{failure:'quota'});
        blocked.at('TouchStart',170,388);
        blocked.at('TouchEnd',170,388);
        blocked.at('TouchStart',150,460);
        blocked.at('TouchEnd',150,460);
        assert.ok(blocked.snapshot().failed);
        assert.equal(storage.get(key),prior);
    }
    console.log('PASS',platform,'project UI, keyboard, cue, touch cancellation, A -> B, downgrade guard, retry, finish, restart');
}
clearTimeout(timeout);
console.log('MG.1 PASS',Object.keys(A.targets).length,'local hosts');
