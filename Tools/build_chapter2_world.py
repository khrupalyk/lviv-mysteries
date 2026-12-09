#!/usr/bin/env python3
"""Offline, deterministic expansion. Existing world geometry/styles remain the baseline."""
import json, math, hashlib, pathlib, xml.etree.ElementTree as ET
from build_osm import ROOT, ORIGIN, utm35, roof_mesh

DATA=ROOT/'Assets/_LvivMysteries/Data/ChapterTwo'
OUT=ROOT/'Assets/_LvivMysteries/Resources/ChapterTwo'
SOURCE=ROOT/'Assets/_LvivMysteries/Data/Geo/chapter2_osm_2026-10-31.osm'
OLD=ROOT/'Assets/_LvivMysteries/Resources/rynok_world.json'

def contains(x,z,p):
    inside=False
    for i in range(0,len(p),2):
        a,b=p[i:i+2];c,d=p[(i+2)%len(p)],p[(i+3)%len(p)]
        if (b>z)!=(d>z) and x<(c-a)*(z-b)/(d-b)+a:inside=not inside
    return inside

def join_rings(parts):
    """Join/reverse split member ways by node IDs; never close an incomplete ring."""
    parts=[list(p) for p in parts];rings=[]
    while parts:
        ring=parts.pop(0)
        while ring[-1]!=ring[0]:
            match=next(((i,False) for i,p in enumerate(parts) if p[0]==ring[-1]),None)
            if match is None:match=next(((i,True) for i,p in enumerate(parts) if p[-1]==ring[-1]),None)
            if match is None:raise ValueError('unclosed member chain')
            i,reverse=match;p=parts.pop(i);ring+=(p[::-1] if reverse else p)[1:]
        rings.append(ring)
    return rings

def closest(point,a,b):
    dx,dz=b[0]-a[0],b[1]-a[1];s=dx*dx+dz*dz
    t=max(0,min(1,((point[0]-a[0])*dx+(point[1]-a[1])*dz)/s)) if s else 0
    return a[0]+dx*t,a[1]+dz*t

def run():
    xml=ET.parse(SOURCE).getroot();old=json.loads(OLD.read_text());styles=json.loads((DATA/'legacy-style-indices.json').read_text())
    nodes={n.get('id'):n for n in xml.findall('node')};ways={w.get('id'):w for w in xml.findall('way')};e0,n0=utm35(*ORIGIN)
    def tags(el):return {t.get('k'):t.get('v') for t in el.findall('tag')}
    def coord(id):
        n=nodes[id];e,n=utm35(float(n.get('lat')),float(n.get('lon')));return round(e-e0,3),round(n-n0,3)
    def points(refs):return [v for id in refs for v in coord(id)]
    def refs(w):return [n.get('ref') for n in w.findall('nd')]
    def style(id):return styles.get(id,int(hashlib.sha256(id.encode()).hexdigest()[:7],16))
    buildings={b['id']:dict(b,styleIndex=style(b['id'])) for b in old['buildings']};roads={r['id']:r for r in old['roads']};areas={};passages=[];issues=[];members=set()
    def building(id,p,holes,ts):
        if id in buildings:return
        try:h=float(ts.get('height',float(ts.get('building:levels','4'))*3.3))
        except ValueError:h=13.5
        v,t=roof_mesh([p]+holes)
        buildings[id]={'id':id,'points':p,'holes':[{'points':h} for h in holes],'height':max(5,min(80,h)),'hero':id=='459807007','roofVertices':v,'roofTriangles':t,'styleIndex':style(id)}
    for rel in sorted(xml.findall('relation'),key=lambda r:int(r.get('id'))):
        ts=tags(rel)
        if ts.get('type')!='multipolygon' or 'building' not in ts:continue
        try:
            ids=[m.get('ref') for m in rel.findall('member') if m.get('type')=='way'];members.update(ids)
            outer=join_rings([refs(ways[m.get('ref')]) for m in rel.findall('member') if m.get('type')=='way' and m.get('role')!='inner'])
            inner=join_rings([refs(ways[m.get('ref')]) for m in rel.findall('member') if m.get('type')=='way' and m.get('role')=='inner'])
            for i,ring in enumerate(outer):
                p=points(ring[:-1]);holes=[points(r[:-1]) for r in inner if contains(*coord(r[0]),p)]
                id='relation/'+rel.get('id')+('/part'+str(i) if i else '')
                building(id,p,holes,ts)
        except (KeyError,ValueError) as e:issues.append('relation/'+rel.get('id')+': '+str(e))
    for id,w in sorted(ways.items(),key=lambda it:int(it[0])):
        ts=tags(w);rr=refs(w)
        try:p=points(rr)
        except KeyError:
            if 'building' in ts or 'highway' in ts:issues.append('way/'+id+': incomplete node coverage')
            continue
        if len(p)<4:continue
        if 'building' in ts and id not in members and rr[0]==rr[-1]:building(id,p[:-2],[],ts)
        kind=ts.get('highway')
        if kind not in ['pedestrian','footway','path','living_street','residential','service','steps','primary','secondary','tertiary','unclassified']:continue
        if ts.get('area')=='yes' and rr[0]==rr[-1]:
            v,t=roof_mesh([p[:-2]]);areas[id]={'id':id,'points':p[:-2],'roofVertices':v,'roofTriangles':t};roads.pop(id,None)
        elif id not in roads:roads[id]={'id':id,'points':p,'width':{'pedestrian':7,'footway':2.8,'path':2.2,'steps':2.5}.get(kind,5)}
        if id in roads and kind in ['primary','secondary','tertiary','unclassified']:
            lanes=int(ts.get('lanes','2').split(';')[0]);width=float(ts['width']) if ts.get('width','').replace('.','',1).isdigit() else max(5,min(12,lanes*3.2))
            roads[id].update(width=width,highway=kind,name=ts.get('name',''),lanes=lanes,oneway=ts.get('oneway','no'),widthSource='OSM width' if 'width' in ts else 'inferred from OSM lanes')
        if ts.get('tunnel')=='building_passage':passages.append({'id':id,'points':p,'width':2.8})
    def within(p,bounds):return any(bounds[0]<=p[i]<=bounds[1] and bounds[2]<=p[i+1]<=bounds[3] for i in range(0,len(p),2))
    def world(bounds,keepold=False):
        return dict(source=old['source'],sourceDate='2026-10-31',projection=old['projection'],originLatitude=ORIGIN[0],originLongitude=ORIGIN[1],schemaVersion=3,
          bounds=bounds,buildings=[b for id,b in sorted(buildings.items()) if within(b['points'],bounds) or keepold and id in styles],
          roads=[r for id,r in sorted(roads.items()) if within(r['points'],bounds)],areas=[r for id,r in sorted(areas.items()) if within(r['points'],bounds)],
          passages=[r for r in passages if within(r['points'],bounds)],pois=old['pois'] if keepold else [])
    town=world([-450,500,-340,300],True);opera=world([-650,-170,140,570]);
    for id,key,geo in [('163710693','mytna.fountain',town),('41236379','opera.fountain',opera)]:
        rr=refs(ways[id])[:-1];xy=[coord(n) for n in rr];geo['pois'].append({'id':key,'osmId':'way/'+id,'x':sum(p[0] for p in xy)/len(xy),'z':sum(p[1] for p in xy)/len(xy)})
    avenue=[r for r in roads.values() if r.get('name')=='проспект Свободи']
    segments=[(r['points'][i:i+2],r['points'][i+2:i+4]) for r in avenue for i in range(0,len(r['points'])-2,2)]
    def avenue_distance(p):return min(math.dist(p,closest(p,a,b)) for a,b in segments)
    trees=[];greens=[];benches=[]
    for id,node in sorted(nodes.items(),key=lambda item:int(item[0])):
        if tags(node).get('natural')=='tree' and avenue_distance(coord(id))<32:
            x,z=coord(id);trees.append(dict(id='node/'+id,x=x,z=z))
    for id,node in sorted(nodes.items(),key=lambda item:int(item[0])):
        ts=tags(node)
        if ts.get('amenity')!='bench' or avenue_distance(coord(id))>=30:continue
        x,z=coord(id);a,b=min(segments,key=lambda segment:math.dist((x,z),closest((x,z),*segment)));near=closest((x,z),a,b)
        yaw=math.degrees(math.atan2(near[0]-x,near[1]-z));benches.append(dict(id='node/'+id,x=x,z=z,yaw=round(yaw,2),orientationSource='authored inward orientation from road geometry'))
    for id,w in sorted(ways.items(),key=lambda item:int(item[0])):
        ts=tags(w);rr=refs(w)
        if ts.get('landuse') not in ['grass','flowerbed'] or rr[0]!=rr[-1] or not all(n in nodes for n in rr):continue
        pp=points(rr[:-1]);center=(sum(pp[::2])/(len(pp)/2),sum(pp[1::2])/(len(pp)/2))
        if avenue_distance(center)>32:continue
        v,t=roof_mesh([pp]);greens.append(dict(id='way/'+id,points=pp,roofVertices=v,roofTriangles=t))
    monument=dict(id='shevchenko.monument',osmId='node/503932854',x=coord('503932854')[0],z=coord('503932854')[1])
    town['pois'].append(monument)
    OUT.mkdir(parents=True,exist_ok=True)
    (OUT/'svobody.json').write_text(json.dumps(dict(sourceDate='2026-10-31',source='local OSM vector snapshot',roads=avenue,trees=trees,greens=greens,benches=benches,monument=monument),ensure_ascii=False,separators=(',',':')))

    for name,data in [('oldtown_world',town),('opera_world',opera)]: (OUT/(name+'.json')).write_text(json.dumps(data,ensure_ascii=False,separators=(',',':')))
    # Addresses identify footprints; venue nodes are not assumed to be street entrances.
    specifications={
      'LV_FEDOROV_MARKET':('node','1630048641','OldTown'), 'LV_DIANA_CAFE':('node','497579571','OldTown'),
      'LV_VIRMENKA':('node','4362372096','VirmenkaCafe'), 'LV_ITALIAN_COURTYARD':('way','40887654','ItalianCourtyard'),
      'LV_DZYGA':('node','2444386713','DzygaGallery'), 'LV_ANDREOLLI':('node','2159777356','NaBambetli'),
      'LV_KOLIY':('way','967576475','OldTown'), 'LV_MYTNA':('way','199529327','OldTown'),
      'LV_CHOCOLATE':('node','2926831790','ChocolateShop'), 'LV_OPERA':('way','459807007','OperaPlaza'),
      'LV_BOIM':('way','40793097','OldTown'), 'LV_ARSENAL':('way','41265856','ArsenalExhibit')}
    locations=json.loads((DATA/'locations-contract.json').read_text())['locations'];records=[]
    roadsegments=[(r['points'][i:i+2],r['points'][i+2:i+4]) for r in town['roads']+opera['roads'] for i in range(0,len(r['points'])-2,2)]
    def road_distance(p):return min(math.dist(p,closest(p,a,b)) for a,b in roadsegments)
    def blocked(p):return any(contains(*p,b['points']) and not any(contains(*p,h['points']) for h in b['holes']) for b in buildings.values())
    for loc in locations:
        rec={'id':loc['id'],'title':loc['name'],'address':loc['address'],'enabled':loc['id'] in specifications,'sourceDate':'2026-10-31','fiction':loc['fiction']}
        if rec['enabled']:
            typ,id,scene=specifications[loc['id']];p=coord(id) if typ=='node' else tuple(sum(points(refs(ways[id]))[j::2])/len(refs(ways[id])) for j in [0,1])
            rec.update(osmId=typ+'/'+id,x=p[0],z=p[1],scene=scene,spawnId='ch2.'+loc['id'].lower(),yaw=0,buildingId='',edge=-1,wallX=p[0],wallZ=p[1],width=0)
            if scene in ['VirmenkaCafe','ItalianCourtyard','DzygaGallery','NaBambetli','ArsenalExhibit']:
                candidates=[]
                for b in town['buildings']:
                    poly=b['points'];area=sum(poly[i]*poly[(i+3)%len(poly)]-poly[(i+2)%len(poly)]*poly[i+1] for i in range(0,len(poly),2));sign=1 if area>0 else -1
                    inside=contains(*p,poly)
                    for i in range(0,len(poly),2):
                        a=poly[i:i+2];c=[poly[(i+2)%len(poly)],poly[(i+3)%len(poly)]];d=(c[0]-a[0],c[1]-a[1]);length=math.hypot(*d)
                        if length<3:continue
                        center=((a[0]+c[0])/2,(a[1]+c[1])/2);normal=(d[1]/length*sign,-d[0]/length*sign);entry=(center[0]+normal[0]*2.3,center[1]+normal[1]*2.3)
                        if math.dist(p,center)>45 or blocked(entry):continue
                        score=road_distance(entry)*3+math.dist(p,center)+(0 if inside or typ=='way' and b['id']==id else 40)
                        candidates.append((score,b['id'],i//2,center,normal,entry,length))
                if not candidates:raise ValueError('No street frontage for '+loc['id'])
                _,host,edge,center,n,entry,length=min(candidates)
                rec.update(x=round(entry[0],3),z=round(entry[1],3),wallX=round(center[0],3),wallZ=round(center[1],3),yaw=round(math.degrees(math.atan2(n[0],n[1])),3),buildingId=host,edge=edge,width=round(length,3))
        records.append(rec)
    overrides=DATA/'entrance-overrides.json'
    if overrides.exists():
        for record in records:record.update(json.loads(overrides.read_text()).get(record['id'],{}))
    for record in records:record['area']='OperaPlaza' if record.get('scene')=='OperaPlaza' else 'OldTown'
    western=DATA/'western-map-input.json'
    if western.exists():
        western_data=json.loads(western.read_text())
        for record in records:record.update(western_data['locations'].get(record['id'],{}))
        (OUT/'western_world.json').write_text(json.dumps(western_data['world'],ensure_ascii=False,separators=(',',':'))+'\n')
        (OUT/'western_details.json').write_text(json.dumps({'approach':western_data['approach']},ensure_ascii=False,separators=(',',':'))+'\n')
    high=DATA/'high-castle-map-input.json'
    if high.exists():
        high_data=json.loads(high.read_text())
        for record in records:
            if record['id']==high_data['location']['id']:record.update(high_data['location'])
        for key,value in [('high_castle_world',high_data['world']),('high_castle_details',high_data['details'])]:
            (OUT/(key+'.json')).write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'))+'\n')
    folk=DATA/'folk-museum-map-input.json'
    if folk.exists():
        data=json.loads(folk.read_text())
        for record in records:
            if record['id']==data['location']['id']:record.update(data['location'])
        for key,value in [('museum_approach_world',data['world']),('folk_museum_details',data['details'])]:
            (OUT/(key+'.json')).write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'))+'\n')
    park=DATA/'stryiskyi-map-input.json'
    if park.exists():
        data=json.loads(park.read_text())
        for record in records:
            if record['id']==data['location']['id']:record.update(data['location'])
        for key,value in [('stryiskyi_world',data['world']),('stryiskyi_details',data['details'])]:
            (OUT/(key+'.json')).write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'))+'\n')
    archive=DATA/'lychakiv-map-input.json'
    if archive.exists():
        data=json.loads(archive.read_text())
        for record in records:
            if record['id']==data['location']['id']:record.update(data['location'])
        for key,value in [('lychakiv_approach_world',data['world']),('lychakiv_details',data['details'])]:
            (OUT/(key+'.json')).write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'))+'\n')
    overview=DATA/'overview-map-input.json'
    if overview.exists():
        overview_data=json.loads(overview.read_text())
        for record in records:
            if not record['enabled']:record.update(overview_data['futureAnchors'].get(record['id'],{}))
        (OUT/'city_overview.json').write_text(json.dumps(overview_data['world'],ensure_ascii=False,separators=(',',':'))+'\n')
    circus=DATA/'circus-map-input.json'
    if circus.exists():
        circus_data=json.loads(circus.read_text())
        records.append(circus_data['location'])
        from circus_map_091 import apply_definition
        (OUT/'circus_world.json').write_text(json.dumps(apply_definition(circus_data['world']),ensure_ascii=False,indent=2)+'\n')
    (OUT/'locations.json').write_text(json.dumps({'locations':records},ensure_ascii=False,indent=2))
    report={'source':str(SOURCE.relative_to(ROOT)),'sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'oldTownBuildings':len(town['buildings']),'operaBuildings':len(opera['buildings']),'pedestrianAreas':len(areas),'passages':passages,'incompleteFeatures':issues,'locations':records}
    path=ROOT/'Builds/QA/current-geography';path.mkdir(parents=True,exist_ok=True);(path/'geography-manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
    print('Old Town:',len(town['buildings']),'Opera:',len(opera['buildings']),'areas:',len(areas),'passages:',len(passages),'incomplete:',len(issues))
    for rec in records:
        if rec['enabled']:print(rec['id'],rec['x'],rec['z'],rec['buildingId'],rec['edge'],rec['yaw'])

if __name__=='__main__':run()
