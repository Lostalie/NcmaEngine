import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
import assert from 'node:assert/strict';
import {verifiedInputs} from '../../scripts/Verify-MG1.mjs';

const [tool,examples]=process.argv.slice(2).map(p=>path.resolve(p));
const repo=fileURLToPath(new URL('../../',import.meta.url));
const scratch=path.join(repo,'out','mg1');
fs.mkdirSync(scratch,{recursive:true});
const root=fs.mkdtempSync(path.join(scratch,'export-test-'));
const project=path.join(root,'source','Relay.ncmaproject');
fs.cpSync(path.join(examples,'Console'),path.dirname(project),{recursive:true,filter:f=>path.basename(f)!=='out'});
const target=path.join(repo,'tests','MG1','Console-B.ncexport');
const config=JSON.parse(fs.readFileSync(target));
const dest=path.join(root,'stage');
const spec=[project,target,dest];
function command(success,...args) {
    const result=spawnSync('dotnet',[tool,...args],{encoding:'utf8',cwd:repo});
    assert.equal(result.status,success?0:1,result.stderr||args[0]);
    if (success) return JSON.parse(result.stdout);
    assert.match(result.stderr,/MiniGame:/);
}
command(false,'plan',path.join(examples,'Guard','Relay.ncmaproject'),target,dest);
command(false,'plan',project,path.join(repo,'tests','M15','Console-A.ncexport'),dest);
const override=path.join(root,'invalid.ncexport');
for(const change of [{platform:'other'},{progressFormat:3},{versionCode:0},{command:'ignored'}]) {
    fs.writeFileSync(override,JSON.stringify({...config,...change}));
    command(false,'plan',project,override,dest);
}
const review=command(true,'plan',...spec);
assert.equal(review.Recipe,'ncma.minigame.flat.canvas.v1');
assert.equal(review.Target.Platform,'all');
assert.equal(review.Scripts,1);
assert.equal(review.Scenes,2);
assert.ok(!fs.existsSync(dest));
command(false,'stage',...spec,'0'.repeat(64));
const source=path.join(root,'source','Scripts','Session.cs');
fs.appendFileSync(source,'\n// changed after the review\n');
command(false,'stage',...spec,review.Hash);
assert.ok(!fs.existsSync(dest));
const updated=command(true,'plan',...spec);
assert.notEqual(updated.Hash,review.Hash);
assert.notEqual(updated.ContentHash,review.ContentHash);
command(true,'stage',...spec,updated.Hash);
command(false,'stage',...spec,updated.Hash);
const check=()=>verifiedInputs(dest,updated.Hash);
assert.ok(check().inputs.get('Scripts/Game0000.cs').equals(fs.readFileSync(source)));
assert.throws(()=>verifiedInputs(dest,review.Hash),/Unapproved review/);
const script=path.join(dest,'Scripts','Game0000.cs');
const original=fs.readFileSync(script);
fs.appendFileSync(script,' ');
assert.throws(check,/Game0000.cs/);
fs.writeFileSync(script,original);
fs.writeFileSync(path.join(dest,'Scripts','Extra.cs'),'// extra');
assert.throws(check,/Unreviewed input/);
console.log('PASS MG.1 profile, read-only plan, changed content, stale approval, output collision, wrong hash, modified and extra files');
