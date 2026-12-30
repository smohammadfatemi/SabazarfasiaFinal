const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const ts=require('typescript');
const Module=require('node:module');
const sourcePath=path.join(__dirname,'..','src','app','system-dynamics-model-core.ts');
const js=ts.transpileModule(fs.readFileSync(sourcePath,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText;
const loaded=new Module(sourcePath,module);
loaded.filename=sourcePath;
loaded.paths=Module._nodeModulePaths(path.dirname(sourcePath));
loaded._compile(js,sourcePath);
const m=loaded.exports;
const piece={piece:1}, rate={piece:1,day:-1}, day={day:1};
const constant=(value,unit)=>({kind:'constant',value,unit});
const model={id:'test',version:'1',timeUnit:'day',variables:[
{id:'raw',label:'Raw stock',kind:'stock',unit:piece,initialValue:10},
{id:'finished',label:'Finished stock',kind:'stock',unit:piece,initialValue:0}
],flows:[{id:'transfer',label:'Transfer',fromStock:'raw',toStock:'finished',unit:rate,equation:constant(2,rate)}],links:[]};
assert.equal(m.validateSystemDynamicsModel(model).filter(x=>x.severity==='error').length,0);
const points=m.simulateSystemDynamics(model,{start:0,stop:2,step:1});
assert.deepEqual(points.map(p=>p.stocks.raw),[10,8,6]);
assert.deepEqual(points.map(p=>p.stocks.finished),[0,2,4]);
assert.throws(()=>m.inferEquationUnit({kind:'add',left:constant(2,piece),right:constant(1,day)},new Map()),/Unit mismatch/);
const loops=m.detectCausalLoops([{from:'A',to:'B',polarity:1},{from:'B',to:'A',polarity:-1},{from:'A',to:'C',polarity:1},{from:'C',to:'A',polarity:1}]);
assert.equal(loops.length,2);
assert.equal(loops.find(x=>x.nodes.includes('B'))?.type,'balancing');
assert.equal(loops.find(x=>x.nodes.includes('C'))?.type,'reinforcing');
const bad={...model,flows:[{...model.flows[0],unit:{piece:2},equation:constant(2,{piece:2})}]};
assert.ok(m.validateSystemDynamicsModel(bad).some(x=>x.code==='FLOW_STOCK_DIMENSION_MISMATCH'));
console.log('PASS: stock-flow Euler integration, flow conservation, dimensional mismatch, undefined-safe equation units, reinforcing/balancing loop polarity.');
