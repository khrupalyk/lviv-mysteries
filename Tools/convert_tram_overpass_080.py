#!/usr/bin/env python3
"""Editor preview conversion; shares the project's exact UTM origin and projection."""
import argparse,json
from pathlib import Path
from build_osm import ORIGIN,utm35
def convert(payload):
    e0,n0=utm35(*ORIGIN)
    def point(lon,lat):
        e,n=utm35(lat,lon);return dict(x=round(e-e0,3),y=.05,z=round(n-n0,3))
    segments=[];stops=[]
    for element in payload.get('elements',[]):
        t=element.get('tags',{})
        if element.get('type')=='way' and t.get('railway')=='tram':
            geometry=element.get('geometry',[])
            if len(geometry)<2:raise ValueError('Missing track geometry for way/'+str(element['id']))
            segments.append(dict(osmWayId=str(element['id']),tags=json.dumps(t,ensure_ascii=False),points=[point(p['lon'],p['lat']) for p in geometry]))
        elif element.get('type')=='node' and (t.get('railway')=='tram_stop' or t.get('public_transport')=='platform' and t.get('tram')=='yes'):
            stops.append(dict(osmNodeId=str(element['id']),name=t.get('name',''),point=point(element['lon'],element['lat'])))
    return dict(schemaVersion=1,projection='EPSG:32635',originLat=ORIGIN[0],originLon=ORIGIN[1],coordinateConvention='Project UTM east/north offsets, metres',segments=segments,stops=stops,note='Preview fragments only; no automatic route joins or dispatch.')
def main():
    p=argparse.ArgumentParser();p.add_argument('--input',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args();data=convert(json.loads(a.input.read_text()));a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n');print({'segments':len(data['segments']),'stops':len(data['stops']),'projection':data['projection']})
if __name__=='__main__':main()
