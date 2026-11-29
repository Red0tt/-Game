"""Construction lower-bound search for R2 comb rooms; not a continuous physics solver.

A maximal straight pull or repeated same-strip deformation costs one operation.
Walking, swimming, view switches, waiting, and palette selection are relaxed to zero.
Actor access is ignored: this search gives the builder MORE freedom than the game.
The goal is only to place paper across the final comb, easier than actual completion.
"""
from pathlib import Path
from collections import deque
import json

ROOT = Path(__file__).resolve().parents[1]
CONFIG = ROOT/'Design/Learning15/Revision2/ShapeChallenges.json'

def search(room):
    mirror=room['mirror']
    solids=set()
    for r in room['solids']:
        for x in range(r['x0'],r['x1']+1):
            for z in range(r['z0'],r['z1']+1): solids.add((1-x if mirror else x,z))
    maximum=9 if room['stage']==10 else 6
    final_comb=7 if room['stage']==10 else 6
    def valid(p):
        if len(p)<2 or p[0]!=0 or p[1]!=0:return False
        if len(p)-2+sum(abs(a-b) for a,b in zip(p,p[1:]))>10:return False
        return all(-4<=4+h<18 and (x,4+h) not in solids and (x,5+h) not in solids for x,h in enumerate(p))
    def bend(p,i,d):
        q=list(p);old=q[i];q[i]+=d
        if abs(q[i])<abs(old):
            pending=[i];seen={i}
            while pending:
                at=pending.pop()
                for j in (at-1,at+1):
                    if j<0 or j>=len(q) or j in seen:continue
                    seen.add(j)
                    if q[j]!=old:continue
                    if j<2:return None
                    q[j]=q[i];pending.append(j)
        pending=[i]
        while pending:
            at=pending.pop()
            for j in (at-1,at+1):
                if j<0 or j>=len(q) or abs(q[j]-q[at])<=1:continue
                if j<2:return None
                q[j]=q[at]-(1 if q[at]>q[j] else -1);pending.append(j)
        q=tuple(q)
        return q if valid(q) else None
    start=(0,0)
    queue=deque([start]);parent={start:None};action={};depth={start:0}
    while queue:
        p=queue.popleft()
        if len(p)-1>=final_comb:
            path=[];at=p
            while parent[at] is not None:path.append(action[at]);at=parent[at]
            return {'stage':room['stage'],'relaxed_minimum':depth[p],'states':len(parent),'necessary_target':'paper reaches far side of final comb','path':list(reversed(path)),'target_offsets':list(p)}
        nexts=[]
        for end in range(len(p),maximum+1):
            q=p+(p[-1],)*(end+1-len(p))
            if valid(q):nexts.append((q,f'pull continuously to station {end}'))
        for i in range(2,len(p)):
            for d in (-1,1):
                q=p
                for repetitions in range(1,10):
                    q=bend(q,i,d)
                    if q is None:break
                    nexts.append((q,f'shift station {i} by {d*repetitions} in one continuous run'))
        # Compression is also allowed as one whole run, to avoid overstating the bound.
        q=p
        for end in range(len(p)-2,0,-1):
            values=list(q[:end]) + [q[-1]]
            pending=[end];ok=True
            while pending and ok:
                at=pending.pop()
                for j in (at-1,at+1):
                    if j<0 or j>=len(values) or abs(values[j]-values[at])<=1:continue
                    if j<2:ok=False;break
                    values[j]=values[at]-(1 if values[at]>values[j] else -1);pending.append(j)
            q=tuple(values)
            if not ok or not valid(q):break
            nexts.append((q,f'compress continuously to {end}'))
        for q,description in nexts:
            if q in parent:continue
            parent[q]=p;action[q]=description;depth[q]=depth[p]+1;queue.append(q)
    raise RuntimeError(f'No construction route for {room["stage"]}')

if __name__=='__main__':
    results=[search(room) for room in json.loads(CONFIG.read_text())['rooms']]
    for r in results:
        assert r['relaxed_minimum']>=5,r
        print(f'{r["stage"]:02}: lower bound {r["relaxed_minimum"]}, states {r["states"]}')
    output=ROOT/'Design/Learning15/Revision2/ConstructionSearch.json'
    output.write_text(json.dumps({'scope':'full two-colour connected paper, horizontal construction; not exhaustive continuous physics or other-colour reaction search','counting':'whole continuous pull/shift/compression = one; actor movement and switches = zero','results':results},ensure_ascii=False,indent=2))
