ï»¿export type UnitDimension = Readonly<Record<string, number>>;
export type EquationNode =
  | { kind: 'constant'; value: number; unit: UnitDimension }
  | { kind: 'variable'; name: string }
  | { kind: 'negate'; value: EquationNode }
  | { kind: 'add' | 'subtract' | 'multiply' | 'divide'; left: EquationNode; right: EquationNode };

export type ModelVariable = {
  id: string;
  label: string;
  kind: 'stock' | 'auxiliary' | 'parameter';
  unit: UnitDimension;
  equation?: EquationNode;
  initialValue?: number;
};
export type ModelFlow = {
  id: string;
  label: string;
  fromStock?: string;
  toStock?: string;
  unit: UnitDimension;
  equation: EquationNode;
};
export type CausalLink = { from: string; to: string; polarity: 1 | -1; delay?: number };
export type SystemDynamicsModel = {
  id: string;
  version: string;
  timeUnit: string;
  variables: ModelVariable[];
  flows: ModelFlow[];
  links: CausalLink[];
};
export type ModelDiagnostic = { code: string; severity: 'error' | 'warning'; message: string; subject?: string };
export type ModelLoop = { nodes: string[]; polarity: 1 | -1; type: 'reinforcing' | 'balancing' };

const EPS = 1e-10;
function cleanUnit(unit: UnitDimension): Record<string, number> {
  const result: Record<string, number> = {};
  for (const [key, exponent] of Object.entries(unit)) {
    if (!key || !Number.isFinite(exponent)) throw new Error('Invalid unit dimension');
    if (Math.abs(exponent) > EPS) result[key] = exponent;
  }
  return result;
}
function sameUnit(a: UnitDimension, b: UnitDimension): boolean {
  const x = cleanUnit(a), y = cleanUnit(b);
  const keys = new Set([...Object.keys(x), ...Object.keys(y)]);
  return [...keys].every(k => Math.abs((x[k] || 0) - (y[k] || 0)) <= EPS);
}
function combineUnits(a: UnitDimension, b: UnitDimension, sign: 1 | -1): UnitDimension {
  const x = cleanUnit(a), y = cleanUnit(b);
  for (const [key, exponent] of Object.entries(y)) x[key] = (x[key] || 0) + sign * exponent;
  return cleanUnit(x);
}
function scaleUnit(a: UnitDimension, factor: number): UnitDimension {
  const x = cleanUnit(a);
  for (const key of Object.keys(x)) x[key] *= factor;
  return cleanUnit(x);
}
export function inferEquationUnit(node: EquationNode, symbols: Map<string, UnitDimension>): UnitDimension {
  switch (node.kind) {
    case 'constant':
      if (!Number.isFinite(node.value)) throw new Error('Constant must be finite');
      return cleanUnit(node.unit);
    case 'variable': {
      const unit = symbols.get(node.name);
      if (!unit) throw new Error('Undefined variable: ' + node.name);
      return unit;
    }
    case 'negate': return inferEquationUnit(node.value, symbols);
    case 'add':
    case 'subtract': {
      const left = inferEquationUnit(node.left, symbols);
      const right = inferEquationUnit(node.right, symbols);
      if (!sameUnit(left, right)) throw new Error('Unit mismatch in ' + node.kind);
      return left;
    }
    case 'multiply':
      return combineUnits(inferEquationUnit(node.left, symbols), inferEquationUnit(node.right, symbols), 1);
    case 'divide':
      return combineUnits(inferEquationUnit(node.left, symbols), inferEquationUnit(node.right, symbols), -1);
  }
}
function dependencies(node: EquationNode, result = new Set<string>()): Set<string> {
  if (node.kind === 'variable') result.add(node.name);
  else if (node.kind === 'negate') dependencies(node.value, result);
  else if (node.kind !== 'constant') { dependencies(node.left, result); dependencies(node.right, result); }
  return result;
}
export function validateSystemDynamicsModel(model: SystemDynamicsModel): ModelDiagnostic[] {
  const out: ModelDiagnostic[] = [];
  const vars = new Map<string, ModelVariable>();
  for (const v of model.variables) {
    if (!v.id || vars.has(v.id)) out.push({code:'DUPLICATE_VARIABLE',severity:'error',message:'Variable IDs must be unique.',subject:v.id});
    vars.set(v.id,v);
    try { cleanUnit(v.unit); } catch { out.push({code:'INVALID_UNIT',severity:'error',message:'Variable unit is invalid.',subject:v.id}); }
    if (v.kind === 'stock' && (!Number.isFinite(v.initialValue) || (v.initialValue as number) < 0))
      out.push({code:'INVALID_STOCK_INITIAL',severity:'error',message:'Stock initial value must be finite and non-negative.',subject:v.id});
    if (v.kind === 'auxiliary' && !v.equation)
      out.push({code:'MISSING_EQUATION',severity:'error',message:'Auxiliary variable needs an equation.',subject:v.id});
  }
  const symbols = new Map([...vars].map(([id,v])=>[id,v.unit]));
  const aux = model.variables.filter(v=>v.kind==='auxiliary' && v.equation);
  const stockIds = new Set(model.variables.filter(v=>v.kind==='stock').map(v=>v.id));
  const flowIds = new Set<string>();
  for (const v of aux) {
    try {
      const inferred = inferEquationUnit(v.equation!,symbols);
      if (!sameUnit(inferred,v.unit)) out.push({code:'EQUATION_UNIT_MISMATCH',severity:'error',message:'Equation result unit does not match variable unit.',subject:v.id});
    } catch (e) { out.push({code:'EQUATION_INVALID',severity:'error',message:e instanceof Error?e.message:'Invalid equation.',subject:v.id}); }
  }
  for (const f of model.flows) {
    if (!f.id || flowIds.has(f.id)) out.push({code:'DUPLICATE_FLOW',severity:'error',message:'Flow IDs must be unique.',subject:f.id});
    flowIds.add(f.id);
    if (f.fromStock && !stockIds.has(f.fromStock)) out.push({code:'UNKNOWN_SOURCE_STOCK',severity:'error',message:'Flow source stock does not exist.',subject:f.id});
    if (f.toStock && !stockIds.has(f.toStock)) out.push({code:'UNKNOWN_TARGET_STOCK',severity:'error',message:'Flow target stock does not exist.',subject:f.id});
    if (!f.fromStock && !f.toStock) out.push({code:'UNCONNECTED_FLOW',severity:'warning',message:'Flow has no stock endpoint.',subject:f.id});
    try {
      const inferred = inferEquationUnit(f.equation,symbols);
      if (!sameUnit(inferred,f.unit)) out.push({code:'FLOW_EQUATION_UNIT_MISMATCH',severity:'error',message:'Flow equation result unit does not match flow unit.',subject:f.id});
      const timeUnit: UnitDimension = {[model.timeUnit]:1};
      const expected = combineUnits(f.unit,timeUnit,-1);
      if (f.toStock) {
        const stock=vars.get(f.toStock)!;
        if (!sameUnit(stock.unit,combineUnits(f.unit,timeUnit,1))) out.push({code:'FLOW_STOCK_DIMENSION_MISMATCH',severity:'error',message:'Inflow unit multiplied by time must match stock unit.',subject:f.id});
      }
      if (f.fromStock) {
        const stock=vars.get(f.fromStock)!;
        if (!sameUnit(stock.unit,combineUnits(f.unit,timeUnit,1))) out.push({code:'FLOW_STOCK_DIMENSION_MISMATCH',severity:'error',message:'Outflow unit multiplied by time must match stock unit.',subject:f.id});
      }
      void expected;
    } catch (e) { out.push({code:'FLOW_EQUATION_INVALID',severity:'error',message:e instanceof Error?e.message:'Invalid flow equation.',subject:f.id}); }
  }
  const graph = new Map<string,string[]>();
  for (const v of aux) graph.set(v.id,[...dependencies(v.equation!)].filter(id=>vars.get(id)?.kind==='auxiliary'));
  const visiting=new Set<string>(),visited=new Set<string>();
  const visit=(id:string)=>{if(visiting.has(id)){out.push({code:'ALGEBRAIC_LOOP',severity:'error',message:'Auxiliary equation dependency cycle detected.',subject:id});return;}if(visited.has(id))return;visiting.add(id);for(const d of graph.get(id)||[])visit(d);visiting.delete(id);visited.add(id);};
  for(const id of graph.keys())visit(id);
  for(const link of model.links){if(!vars.has(link.from)&&!flowIds.has(link.from))out.push({code:'LINK_UNKNOWN_SOURCE',severity:'error',message:'Causal link source does not exist.',subject:link.from});if(!vars.has(link.to)&&!flowIds.has(link.to))out.push({code:'LINK_UNKNOWN_TARGET',severity:'error',message:'Causal link target does not exist.',subject:link.to});if(link.delay!==undefined&&(!Number.isFinite(link.delay)||link.delay<0))out.push({code:'INVALID_LINK_DELAY',severity:'error',message:'Link delay must be non-negative.',subject:link.from+'->'+link.to});}
  return out;
}
function evaluate(node:EquationNode,values:Map<string,number>):number {
  switch(node.kind){
    case 'constant':return node.value;
    case 'variable':{const v=values.get(node.name);if(v===undefined)throw new Error('Missing runtime value: '+node.name);return v;}
    case 'negate':return -evaluate(node.value,values);
    case 'add':return evaluate(node.left,values)+evaluate(node.right,values);
    case 'subtract':return evaluate(node.left,values)-evaluate(node.right,values);
    case 'multiply':return evaluate(node.left,values)*evaluate(node.right,values);
    case 'divide':{const d=evaluate(node.right,values);if(Math.abs(d)<EPS)throw new Error('Division by zero');return evaluate(node.left,values)/d;}
  }
}
function orderedAuxiliaries(model:SystemDynamicsModel):ModelVariable[]{
  const byId=new Map(model.variables.map(v=>[v.id,v])),done=new Set<string>(),active=new Set<string>(),order:ModelVariable[]=[];
  const visit=(v:ModelVariable)=>{if(done.has(v.id))return;if(active.has(v.id))throw new Error('Algebraic loop at '+v.id);active.add(v.id);for(const d of dependencies(v.equation!)){const dep=byId.get(d);if(dep?.kind==='auxiliary')visit(dep);}active.delete(v.id);done.add(v.id);order.push(v);};
  for(const v of model.variables.filter(x=>x.kind==='auxiliary'))visit(v);
  return order;
}
export type SimulationPoint={time:number;stocks:Record<string,number>;flows:Record<string,number>;variables:Record<string,number>};
export function simulateSystemDynamics(model:SystemDynamicsModel,options:{start:number;stop:number;step:number}):SimulationPoint[]{
  const diagnostics=validateSystemDynamicsModel(model).filter(x=>x.severity==='error');
  if(diagnostics.length)throw new Error('Model validation failed: '+diagnostics.map(x=>x.code).join(','));
  if(![options.start,options.stop,options.step].every(Number.isFinite)||options.step<=0||options.stop<=options.start||((options.stop-options.start)/options.step)>10000)throw new Error('Invalid simulation time range');
  const stocks=model.variables.filter(v=>v.kind==='stock'),aux=orderedAuxiliaries(model);
  const state=new Map<string,number>(stocks.map(s=>[s.id,s.initialValue!]));
  const points:SimulationPoint[]=[];
  const count=Math.ceil((options.stop-options.start)/options.step);
  for(let i=0;i<=count;i++){
    const time=options.start+i*options.step,values=new Map(state);
    for(const v of model.variables.filter(x=>x.kind==='parameter'))values.set(v.id,v.initialValue??0);
    for(const v of aux)values.set(v.id,evaluate(v.equation!,values));
    const flowValues=new Map<string,number>();
    for(const f of model.flows){const rate=evaluate(f.equation,values);if(!Number.isFinite(rate)||rate<0)throw new Error('Flow rate must be finite and non-negative: '+f.id);flowValues.set(f.id,rate);}
    points.push({time,stocks:Object.fromEntries(state),flows:Object.fromEntries(flowValues),variables:Object.fromEntries(values)});
    if(i===count)break;
    const delta=new Map(stocks.map(s=>[s.id,0]));
    for(const f of model.flows){const amount=flowValues.get(f.id)!*options.step;if(f.fromStock)delta.set(f.fromStock,delta.get(f.fromStock)!-amount);if(f.toStock)delta.set(f.toStock,delta.get(f.toStock)!+amount);}
    for(const s of stocks){const next=state.get(s.id)!+delta.get(s.id)!;if(next < -EPS)throw new Error('Stock became negative: '+s.id);state.set(s.id,Math.max(0,next));}
  }
  return points;
}
export function detectCausalLoops(links:CausalLink[],maxLoops=500):ModelLoop[]{
  if(!Number.isInteger(maxLoops)||maxLoops<1||maxLoops>5000)throw new Error('Invalid loop limit');
  const graph=new Map<string,CausalLink[]>();
  for(const link of links){const list=graph.get(link.from)||[];list.push(link);graph.set(link.from,list);}
  const found=new Map<string,ModelLoop>();
  const canonical=(nodes:string[])=>{const ring=nodes.slice(0,-1),variants=ring.map((_,i)=>ring.slice(i).concat(ring.slice(0,i)));variants.sort((a,b)=>a.join('|').localeCompare(b.join('|')));return variants[0].join('|');};
  const walk=(start:string,current:string,path:string[],polarity:1|-1)=>{
    if(found.size>=maxLoops)return;
    for(const edge of graph.get(current)||[]){
      if(edge.to===start&&path.length>1){const nodes=[...path,start],key=canonical(nodes);if(!found.has(key)){const p=(polarity*edge.polarity) as 1|-1;found.set(key,{nodes,polarity:p,type:p===1?'reinforcing':'balancing'});}continue;}
      if(path.includes(edge.to)||edge.to<start)continue;
      walk(start,edge.to,[...path,edge.to],(polarity*edge.polarity) as 1|-1);
    }
  };
  for(const start of [...graph.keys()].sort())walk(start,start,[start],1);
  return [...found.values()];
}

