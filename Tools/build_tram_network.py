#!/usr/bin/env python3
"""Offline tram graph, using the existing UTM projection and original OSM IDs."""
import argparse, hashlib, json, math
from pathlib import Path
import xml.etree.ElementTree as ET
from build_osm import ROOT, ORIGIN, utm35

OUTPUT=ROOT/'Assets/_LvivMysteries/Resources/Trams/network.json'
REPORT=ROOT/'Builds/QA/trams-v080/TRAM-01'
WORLD=ROOT/'Assets/_LvivMysteries/Resources/ChapterTwo/oldtown_world.json'
BINDINGS=[('tram.rynok.to_ruska','1441647835',['1133369','1133379'],['Погулянка','Пасічна']),('tram.rynok.to_doroshenka','1441821768',['10692513','2169221'],['Залізничний вокзал','Коновальця'])]

def tags(e):return {t.get('k'):t.get('v') for t in e.findall('tag')}
def clip(a,b,rect):
    dx,dz=b[0]-a[0],b[1]-a[1];lo,hi=0.,1.
    for p,q in [(-dx,a[0]-rect[0]),(dx,rect[1]-a[0]),(-dz,a[1]-rect[2]),(dz,rect[3]-a[1])]:
        if abs(p)<1e-12:
            if q<0:return None
        elif p<0:lo=max(lo,q/p)
        else:hi=min(hi,q/p)
        if lo>hi:return None
    return ((a[0]+dx*lo,a[1]+dz*lo),(a[0]+dx*hi,a[1]+dz*hi),lo,hi)

def sample(points,distances,d):
    import bisect
    d=max(0,min(d,distances[-1]));i=max(1,min(len(points)-1,bisect.bisect_left(distances,d)))
    t=(d-distances[i-1])/max(1e-9,distances[i]-distances[i-1]);a,b=points[i-1],points[i]
    return (a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t)

def inside(p,poly):
    result=False
    for a,b in zip(poly,poly[1:]+poly[:1]):
        if (a[1]>p[1])!=(b[1]>p[1]) and p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0]:result=not result
    return result

def intersects(a,b,c,d):
    def cross(u,v,w):return (v[0]-u[0])*(w[1]-u[1])-(v[1]-u[1])*(w[0]-u[0])
    return cross(a,b,c)*cross(a,b,d)<-1e-9 and cross(c,d,a)*cross(c,d,b)<-1e-9

def swept_check(world,routes):
    polygons={};grid={}
    for b in world['buildings']:
        p=list(zip(b['points'][::2],b['points'][1::2]));polygons[b['id']]=p
        for x in range(math.floor(min(v[0] for v in p)/10),math.floor(max(v[0] for v in p)/10)+1):
            for z in range(math.floor(min(v[1] for v in p)/10),math.floor(max(v[1] for v in p)/10)+1):grid.setdefault((x,z),set()).add(b['id'])
    failures={};bounds=world['bounds']
    for route in routes:
        ps=[(p['x'],p['z']) for p in route['points']];ds=route['distances']
        for s in range(10,int(ds[-1])-10,2):
            for offset in [-4.6,4.6]:
                p=sample(ps,ds,s+offset)
                if not(bounds[0]<=p[0]<=bounds[1] and bounds[2]<=p[1]<=bounds[3]):continue
                a,b=sample(ps,ds,s+offset-1.1),sample(ps,ds,s+offset+1.1);l=math.dist(a,b);f=((b[0]-a[0])/l,(b[1]-a[1])/l);r=(f[1],-f[0]);rect=[(p[0]+f[0]*u+r[0]*v,p[1]+f[1]*u+r[1]*v) for u,v in [(-4.2,-1.21),(-4.2,1.21),(4.2,1.21),(4.2,-1.21)]]
                candidates=set()
                for x in range(math.floor(min(v[0] for v in rect)/10),math.floor(max(v[0] for v in rect)/10)+1):
                    for z in range(math.floor(min(v[1] for v in rect)/10),math.floor(max(v[1] for v in rect)/10)+1):candidates.update(grid.get((x,z),()))
                for id in candidates:
                    poly=polygons[id]
                    if any(inside(v,poly) for v in rect) or any(inside(v,rect) for v in poly) or any(intersects(a,b,c,d) for a,b in zip(rect,rect[1:]+rect[:1]) for c,d in zip(poly,poly[1:]+poly[:1])):failures[(route['id'],id)]=dict(route=route['id'],building=id,distance=s,position=[round(v,2) for v in p])
    return list(failures.values())

def conflict_zones(routes):
    """Reserve only intersecting swept envelopes, not parallel track AABBs."""
    poses=[]
    for route in routes:
        ps=[(p['x'],p['z']) for p in route['points']];ds=route['distances'];items=[]
        for d in range(12,int(ds[-1])-12,3):
            for offset in [-4.6,4.6]:
                p=sample(ps,ds,d+offset);a,b=sample(ps,ds,d+offset-1.1),sample(ps,ds,d+offset+1.1);l=math.dist(a,b);f=((b[0]-a[0])/l,(b[1]-a[1])/l);r=(f[1],-f[0]);rect=[(p[0]+f[0]*u+r[0]*v,p[1]+f[1]*u+r[1]*v) for u,v in [(-4.2,-1.15),(-4.2,1.15),(4.2,1.15),(4.2,-1.15)]];items.append((d,p,rect))
        poses.append(items)
    grid={}
    for d,p,rect in poses[1]:grid.setdefault((int(p[0]//12),int(p[1]//12)),[]).append((d,p,rect))
    conflicts=[]
    for d,p,a in poses[0]:
        for x in range(int(p[0]//12)-1,int(p[0]//12)+2):
            for z in range(int(p[1]//12)-1,int(p[1]//12)+2):
                for e,q,b in grid.get((x,z),[]):
                    if math.dist(p,q)>10:continue
                    if any(inside(v,b) for v in a) or any(inside(v,a) for v in b) or any(intersects(v,w,k,l) for v,w in zip(a,a[1:]+a[:1]) for k,l in zip(b,b[1:]+b[:1])):conflicts.append((d,e))
    groups=[]
    for a,b in sorted(set(conflicts)):
        if groups and a-groups[-1]['maxA']<40:groups[-1].update(maxA=a,minB=min(b,groups[-1]['minB']),maxB=max(b,groups[-1]['maxB']))
        else:groups.append(dict(id='tram.conflict.'+str(len(groups)+1),minA=a,maxA=a,minB=b,maxB=b))
    for g in groups:
        for k in ['minA','minB']:g[k]-=4
        for k in ['maxA','maxB']:g[k]+=4
    return groups

def build():
    entities={};sources=[]
    for source in sorted((ROOT/'Assets/_LvivMysteries/Data/Geo').glob('*.osm')):
        raw=source.read_bytes();sources.append(dict(path=str(source.relative_to(ROOT)),sha256=hashlib.sha256(raw).hexdigest()))
        for e in ET.fromstring(raw):
            key=e.tag,e.get('id')
            if e.tag in ['node','way','relation'] and (key not in entities or int(e.get('version','0'))>int(entities[key].get('version','0'))):entities[key]=e
    world=json.loads(WORLD.read_text());bounds=world['bounds'];rect=[bounds[0]-150,bounds[1]+150,bounds[2]-150,bounds[3]+150];e0,n0=utm35(*ORIGIN)
    def position(id):
        n=entities['node',id];e,z=utm35(float(n.get('lat')),float(n.get('lon')));return e-e0,z-n0
    def refs(id):return[n.get('ref') for n in entities['way',id].findall('nd')]
    def members(id):return[m.get('ref') for m in entities['relation',id].findall('member') if m.get('type')=='way']
    routes=[];audit=[]
    for routeid,anchor,relations,destinations in BINDINGS:
        common=set(members(relations[0]))&set(members(relations[1]));available={i:refs(i) for i in common if ('way',i) in entities and tags(entities['way',i]).get('railway')=='tram'};chain=[anchor]
        for forward in [True,False]:
            while True:
                tip=available[chain[-1]][-1] if forward else available[chain[0]][0]
                choices=[i for i,r in available.items() if i not in chain and (r[0] if forward else r[-1])==tip]
                if not choices:break
                if len(choices)!=1:raise ValueError('Ambiguous rail branch '+routeid+': '+str(choices))
                if forward:chain.append(choices[0])
                else:chain.insert(0,choices[0])
        ids=[]
        for id in chain:
            ts=tags(entities['way',id]);assert ts.get('oneway')=='yes',('Review directional way',id,ts)
            assert ts.get('gauge')=='1000',(id,'Unexpected gauge');r=available[id];assert not ids or ids[-1]==r[0]
            ids.extend(r if not ids else r[1:])
        raw=[position(n) for n in ids];points=[];nodeids=[]
        for i,(a,b) in enumerate(zip(raw,raw[1:])):
            clipped=clip(a,b,rect)
            if clipped is None:continue
            c,d,lo,hi=clipped
            if points and math.dist(points[-1],c)>.001:
                raise ValueError('Clipping produced disconnected rail pieces; review instead of inventing a chord: '+routeid)
            for p,n in [(c,ids[i] if lo==0 else 'clip:'+ids[i]+':'+ids[i+1]),(d,ids[i+1] if hi==1 else 'clip:'+ids[i]+':'+ids[i+1])]:
                if not points or math.dist(points[-1],p)>.001:points.append(p);nodeids.append(n)
        assert len(points)>2;distances=[0.]
        for a,b in zip(points,points[1:]):distances.append(distances[-1]+math.dist(a,b))
        stops=[]
        for i,n in enumerate(nodeids):
            if ('node',n) not in entities:continue
            ts=tags(entities['node',n])
            if ts.get('railway')!='tram_stop' or not(bounds[0]<points[i][0]<bounds[1] and bounds[2]<points[i][1]<bounds[3]):continue
            t=sample(points,distances,distances[i]+1);b=sample(points,distances,distances[i]-1);l=math.dist(t,b);right=((t[1]-b[1])/l,-(t[0]-b[0])/l);platform=sample(points,distances,distances[i]-3)
            stops.append(dict(id='tram.stop.'+n,osmNodeId=n,name=ts.get('name','Зупинка'),distance=round(distances[i],3),x=round(points[i][0],3),z=round(points[i][1],3),waitingX=round(platform[0]+right[0]*2.6,3),waitingZ=round(platform[1]+right[1]*2.6,3),dwell=12))
        routes.append(dict(id=routeid,anchorWay=anchor,wayIds=chain,relationIds=relations,serviceNumbers=['1','2'],destinations=destinations,nodeIds=nodeids,points=[dict(x=round(x,3),y=.05,z=round(z,3)) for x,z in points],distances=[round(x,3) for x in distances],length=round(distances[-1],3),gates=list(range(12,int(distances[-1])-12,25)),stops=stops))
        audit.append(dict(route=routeid,completeRequiredNodeCoverage=True,chain=chain,clippedOutsidePlayableArea=True,missingWholeServiceWaysOutsideCorridor=[m for rel in relations for m in members(rel) if ('way',m) not in entities],start=routes[-1]['points'][0],end=routes[-1]['points'][-1],length=routes[-1]['length'],stops=stops))
    network=dict(schemaVersion=1,projection='EPSG:32635',originLatitude=ORIGIN[0],originLongitude=ORIGIN[1],sourceDate='2026-10-31',sourceCredit='© OpenStreetMap contributors / ODbL',sources=sources,worldBounds=bounds,routes=routes,conflicts=conflict_zones(routes))
    collisions=swept_check(world,routes);report=dict(geographicGatePassed=not collisions,sourceFootprintSweptCollisions=collisions,routes=audit,innerGaugeMetres=1,vehicleWidthMetres=2.18,vehicleLengthMetres=17.6,runtimeColliderReviewRequired=True)
    return network,report

def main():
    p=argparse.ArgumentParser();p.add_argument('--check',action='store_true');a=p.parse_args();network,report=build();raw=json.dumps(network,ensure_ascii=False,sort_keys=True,separators=(',',':'))+'\n'
    if a.check:assert OUTPUT.read_text()==raw,'Tram network regeneration changed'
    else:OUTPUT.parent.mkdir(parents=True,exist_ok=True);OUTPUT.write_text(raw);REPORT.mkdir(parents=True,exist_ok=True);(REPORT/'geometry-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n');(REPORT/'network.sha256').write_text(hashlib.sha256(raw.encode()).hexdigest()+'\n')
    print(json.dumps(dict(routes=len(network['routes']),stops=sum(len(r['stops']) for r in network['routes']),sourceFootprintCollisions=len(report['sourceFootprintSweptCollisions']),gate=report['geographicGatePassed'])))
if __name__=='__main__':main()
