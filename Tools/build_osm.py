#!/usr/bin/env python3
"""Deterministic, offline OSM XML -> Unity-local Rynok geometry.

Source is the dated OSM API snapshot committed under Data/Geo. No network is used
by this converter or by the game. Coordinates use WGS84 / UTM zone 35N.
"""
import json
import math
import pathlib
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/_LvivMysteries/Data/Geo/district_osm_2026-10-31.osm"
OUTPUT = ROOT / "Assets/_LvivMysteries/Resources/rynok_world.json"
ORIGIN = (49.8418, 24.0315)


def utm35(lat, lon):
    """WGS84 UTM zone 35N, meters (standard transverse Mercator series)."""
    a, f, k0 = 6378137.0, 1 / 298.257223563, 0.9996
    e2 = f * (2 - f)
    ep2 = e2 / (1 - e2)
    phi, lam = math.radians(lat), math.radians(lon)
    lam0 = math.radians(27)
    s, c, t = math.sin(phi), math.cos(phi), math.tan(phi)
    n = a / math.sqrt(1 - e2 * s * s)
    A = c * (lam - lam0)
    M = a * ((1-e2/4-3*e2**2/64-5*e2**3/256)*phi
             -(3*e2/8+3*e2**2/32+45*e2**3/1024)*math.sin(2*phi)
             +(15*e2**2/256+45*e2**3/1024)*math.sin(4*phi)
             -(35*e2**3/3072)*math.sin(6*phi))
    east = 500000 + k0*n*(A+(1-t*t+ep2*c*c)*A**3/6
                            +(5-18*t*t+t**4+72*ep2*c*c-58*ep2)*A**5/120)
    north = k0*(M+n*t*(A*A/2+(5-t*t+9*ep2*c*c+4*ep2**2*c**4)*A**4/24
                         +(61-58*t*t+t**4+600*ep2*c*c-330*ep2)*A**6/720))
    return east, north


def roof_mesh(rings):
    """Deterministic vertical trapezoid decomposition, preserving courtyard holes."""
    xs = sorted({p[i] for p in rings for i in range(0, len(p), 2)})
    vertices, triangles = [], []
    edges = [(p[i:i+2], p[(i+2)%len(p):(i+2)%len(p)+2]) for p in rings for i in range(0,len(p),2)]
    for left, right in zip(xs, xs[1:]):
        if right-left < 0.0001: continue
        mid = (left+right)/2
        crossing = [(a,b) for a,b in edges if min(a[0],b[0]) < mid < max(a[0],b[0])]
        def z(edge, x):
            a,b=edge
            return a[1]+(x-a[0])*(b[1]-a[1])/(b[0]-a[0])
        crossing.sort(key=lambda e:z(e,mid))
        if len(crossing)%2: raise ValueError("Invalid polygon intersections")
        for low,high in zip(crossing[::2],crossing[1::2]):
            n=len(vertices)//2
            vertices += [left,round(z(low,left),3),right,round(z(low,right),3),right,round(z(high,right),3),left,round(z(high,left),3)]
            triangles += [n,n+2,n+1,n,n+3,n+2]
    return vertices, triangles


def main():
    xml = ET.parse(SOURCE).getroot()
    nodes = {n.get("id"): (float(n.get("lat")), float(n.get("lon"))) for n in xml.findall("node")}
    e0, n0 = utm35(*ORIGIN)

    def points(way):
        refs = [n.get("ref") for n in way.findall("nd")]
        if any(ref not in nodes for ref in refs):
            return None  # cropped geometry must not be capped into a fake building
        result = []
        for ref in refs:
            e, n = utm35(*nodes[ref])
            result += [round(e-e0, 3), round(n-n0, 3)]
        return result

    buildings, roads = [], []
    ways = {w.get("id"):w for w in xml.findall("way")}
    relation_members = set()
    for relation in xml.findall("relation"):
        tags={t.get("k"):t.get("v") for t in relation.findall("tag")}
        if "building" not in tags or tags.get("type")!="multipolygon": continue
        outer,inner=[],[]
        complete=True
        for member in relation.findall("member"):
            way=ways.get(member.get("ref"))
            p=points(way) if way is not None else None
            if not p or p[:2]!=p[-2:]: complete=False; break
            (inner if member.get("role")=="inner" else outer).append(p[:-2])
        if not complete or len(outer)!=1: continue
        relation_members.update(m.get("ref") for m in relation.findall("member"))
        v,t=roof_mesh(outer+inner)
        buildings.append({"id":"relation/"+relation.get("id"),"points":outer[0],"holes":[{"points":p} for p in inner],"height":float(tags.get("height",15)),"hero":relation.get("id")=="3578153","roofVertices":v,"roofTriangles":t})
    for way in xml.findall("way"):
        tags = {t.get("k"): t.get("v") for t in way.findall("tag")}
        p = points(way)
        if not p or len(p) < 4:
            continue
        if way.get("id") not in relation_members and "building" in tags and len(p) >= 8 and p[:2] == p[-2:]:
            levels = int(tags.get("building:levels", "0")) if tags.get("building:levels", "0").isdigit() else 0
            height = min(21, max(8, levels*3.3 if levels else 13.5))
            try:
                height = min(80 if way.get("id")=="683613329" else 25, max(5, float(tags.get("height", height))))
            except ValueError:
                pass
            buildings.append({"id": way.get("id"), "points": p[:-2], "height": round(height, 2),
                              "holes": [], "hero": way.get("id") in ("683613329", "40887647")})
        if "highway" in tags and len(p) >= 4:
            kind = tags["highway"]
            if kind in {"pedestrian", "footway", "path", "living_street", "residential", "service", "steps"}:
                width = {"pedestrian": 7, "footway": 2.8, "path": 2.2, "living_street": 5,
                         "residential": 5.5, "service": 3.5, "steps": 2.5}[kind]
                roads.append({"id": way.get("id"), "points": p, "width": width})
    for building in buildings:
        if "roofVertices" not in building:
            building["roofVertices"],building["roofTriangles"]=roof_mesh([building["points"]])
    buildings.sort(key=lambda x: x["id"])
    poi_names={"2926831790":"chocolate.venue","497579565":"fountain.amphitrite","497579569":"fountain.adonis","497579570":"fountain.neptune","497579571":"fountain.diana","2926831791":"coffee.venue","4061463571":"pharmacy.venue","5481331221":"gaslamp.venue"}
    pois=[]
    for id,stable in poi_names.items():
        lat,lon=nodes[id]; e,n=utm35(lat,lon)
        pois.append({"id":stable,"osmId":id,"latitude":lat,"longitude":lon,"x":round(e-e0,3),"z":round(n-n0,3)})
    # Former venue no longer has a named node: its address footprint is the anchor.
    old=ways["179263767"];refs=[nodes[n.get("ref")] for n in old.findall("nd")][:-1]
    lat=sum(v[0] for v in refs)/len(refs);lon=sum(v[1] for v in refs)/len(refs);e,n=utm35(lat,lon)
    pois.append({"id":"archive.venue","osmId":"way/179263767","latitude":lat,"longitude":lon,"x":round(e-e0,3),"z":round(n-n0,3)})
    roads.sort(key=lambda x: int(x["id"]))
    data = {"source": "OpenStreetMap contributors", "sourceDate": "2026-10-31",
            "projection": "EPSG:32635", "originLatitude": ORIGIN[0], "originLongitude": ORIGIN[1],
            "schemaVersion":2,"pois":pois,"buildings": buildings, "roads": roads}
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"{len(buildings)} complete building footprints, {len(roads)} walkable road ways -> {OUTPUT}")


if __name__ == "__main__":
    main()
