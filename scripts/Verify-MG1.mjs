import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createHash} from 'node:crypto';
import {pathToFileURL} from 'node:url';

const hash=b=>createHash('sha256').update(b).digest('hex').toUpperCase();
export function verifiedInputs(root,approval) {
    const inputs=new Map();
    function read(file,limit) {
        const full=path.join(root,file);
        const info=fs.lstatSync(full);
        assert.ok(info.isFile() && info.size>0 && info.size<=limit,'Invalid input '+file);
        const bytes=fs.readFileSync(full);
        inputs.set(file,bytes);
        return bytes;
    }
    for (const dir of [root,path.join(root,'Scripts'),path.join(root,'Assets')])
        assert.ok(fs.lstatSync(dir).isDirectory(),'Invalid input directory');
    const receipt=read('review.json',1024*1024);
    assert.equal(hash(receipt),approval.toUpperCase(),'Unapproved review');
    const {Review:r,Files:files}=JSON.parse(receipt);
    assert.equal(r.Recipe,'ncma.minigame.flat.canvas.v1');
    assert.ok(['wechat','douyin','kuaishou','all'].includes(r.Target.Platform));
    assert.ok(Number.isInteger(r.Scripts) && r.Scripts>0 && r.Scripts<=2048);
    for(const {Path:file,Size:size,Digest:digest} of files) {
        assert.match(file,/^(GameLink\.cs|Scripts\/Game\d{4}\.cs|Assets\/(content\.ncma|[a-z][a-z0-9_]{0,47}\.wav(?:\.license)?))$/);
        assert.ok(!inputs.has(file),'Duplicate input');
        const bytes=read(file,16*1024*1024);
        assert.equal(bytes.length,size,file);
        assert.equal(hash(bytes),digest,file);
    }
    const content=inputs.get('Assets/content.ncma');
    assert.equal(hash(content),r.ContentHash);
    const data=JSON.parse(content);
    for(const key of ['Project','Slot','Recipe','Entry','Title','Width','Height']) assert.equal(data[key],r[key],key);
    for(const key of ['Version','ProgressFormat','Profile']) assert.equal(data[key],r.Target[key],key);
    const expected=['review.json','GameLink.cs','Assets/content.ncma'];
    for(let i=0;i<r.Scripts;i++) expected.push('Scripts/Game'+String(i).padStart(4,'0')+'.cs');
    for(const file of data.Files) {
        const name='Assets/'+file.Name;
        const bytes=inputs.get(name);
        assert.equal(hash(bytes),file.Digest);
        assert.equal(bytes.length,file.Size);
        expected.push(name);
    }
    assert.deepEqual([...inputs.keys()].sort(),expected.sort(),'Unexpected manifest');
    const disk=['Assets','Scripts'].flatMap(dir=>fs.readdirSync(path.join(root,dir)).map(name=>dir+'/'+name));
    disk.push(...fs.readdirSync(root).filter(name=>name!=='Assets' && name!=='Scripts'));
    assert.deepEqual(disk.sort(),expected,'Unreviewed input');
    return {inputs,review:r};
}

if (import.meta.url===pathToFileURL(process.argv[1]).href) {
    const [root,approval,dest]=process.argv.slice(2);
    const {inputs}=verifiedInputs(root,approval);
    fs.mkdirSync(path.dirname(dest),{recursive:true});
    fs.mkdirSync(dest);
    for (const dir of ['Scripts','Assets']) fs.mkdirSync(path.join(dest,dir));
    for (const [name,bytes] of inputs) fs.writeFileSync(path.join(dest,name),bytes,{flag:'wx'});
}
