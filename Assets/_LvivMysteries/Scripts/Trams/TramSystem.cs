using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries.Trams
{
    public enum TramPhase { Inactive, Moving, Braking, Opening, Dwelling, Closing, Departing, AwaitRetirement }
    public sealed class TramSystem:MonoBehaviour
    {
        public const int BodyLayer=10,BodyMask=1<<BodyLayer;
        public const string VolumeKey="lviv_tram_volume";
#if UNITY_EDITOR
        public static bool ReviewEnabled;
        public bool ReviewFreeze;
        public void ReviewStep(float seconds){bool old=ReviewFreeze;ReviewFreeze=false;Tick(seconds);ReviewFreeze=old;}
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool ReviewDispatchEnabled=true;
        public void EndDiagnostics(){foreach(var v in vehicles)if(v.phase!=TramPhase.Inactive)Retire(v.direction);ReviewDispatchEnabled=true;due=clock+settings.firstDelay;}
        public void Preview(int direction,float distance)
        {
            foreach(var old in vehicles)if(old.phase!=TramPhase.Inactive)Retire(old.direction);
            var v=vehicles[direction];var route=network.routes[direction];v.model.gameObject.SetActive(true);v.model.ResetModel(route.serviceNumbers[0],route.destinations[0],master);v.distance=v.entry=distance;v.speed=0;v.stop=0;while(v.stop<route.stops.Length&&route.stops[v.stop].distance-8.8f<distance-.05f)v.stop++;v.phase=TramPhase.Moving;GreatestConnectorGap=Mathf.Max(GreatestConnectorGap,v.model.SetPose(route,distance,0));Physics.SyncTransforms();
        }
        public void PreviewBoth(float distanceA,float distanceB){Preview(0,distanceA);var a=vehicles[0];var b=vehicles[1];var route=network.routes[1];b.model.gameObject.SetActive(true);b.model.ResetModel("2",route.destinations[1],master);b.distance=b.entry=distanceB;b.speed=0;b.stop=0;while(b.stop<route.stops.Length&&route.stops[b.stop].distance-8.8f<distanceB-.05f)b.stop++;b.phase=TramPhase.Moving;b.model.SetPose(route,distanceB,0);a.phase=TramPhase.Moving;Physics.SyncTransforms();}
#endif
        sealed class Vehicle
        {public TramModel model;public TramPhase phase;public int direction,service,stop;public float distance,speed,dwell,entry;public bool held;}
        GameRoot game;TramNetworkCatalog network;TramTrafficSettings settings;readonly Vehicle[] vehicles=new Vehicle[2];readonly Plane[] planes=new Plane[6];
        readonly List<Transform> pedestrians=new();readonly List<Passenger> passengers=new();int[] reservations;System.Random random;
        bool focus=true,appPaused,suspended;float clock,due,master;int nextDirection;readonly int[] nextService={0,1};
        struct Passenger {public Transform transform;public Vector3 home;public float seed;}
        public float ActiveSeconds=>clock;
        public float NextDue=>due;
        public int LastDepartedDirection{get;private set;}=-1;public bool LastDispatchUsedFallback{get;private set;}
        public int Departures{get;private set;}public int Retirements{get;private set;}public int Bells{get;private set;}
        public bool Suspended=>suspended;
        public int ActiveCount{get{int n=0;foreach(var v in vehicles)if(v!=null&&v.phase!=TramPhase.Inactive)n++;return n;}}
        public int PassengerCount=>passengers.Count;
        public int VehicleService(int direction)=>vehicles[direction].service;
        public bool VehicleHeld(int direction)=>vehicles[direction].held;
        public int ReservationCount{get{int count=0;foreach(int owner in reservations)if(owner>=0)count++;return count;}}
        public float GreatestConnectorGap{get;private set;}
        public static TramSystem Create(GameRoot root)
        {
            if(root.sceneKind!=SceneKind.OldTown||root.Trams)return root.Trams;var config=TramTrafficSettings.Load();if(!config)return null;bool enabled=config.productionEnabled;
#if UNITY_EDITOR
            enabled|=ReviewEnabled;
#endif
            if(!enabled)return null;
            var g=new GameObject("Live tram traffic · scene owned, outside static world");g.transform.SetParent(root.transform,false);var system=g.AddComponent<TramSystem>();system.Bind(root,config);return system;
        }
        void Bind(GameRoot root,TramTrafficSettings config)
        {
            game=root;settings=config;network=TramNetworkCatalog.Load();random=new System.Random(config.seed);due=config.firstDelay;master=PlayerPrefs.GetFloat(VolumeKey,.7f);reservations=new int[network.conflicts.Length];Array.Fill(reservations,-1);
            var prefab=Resources.Load<GameObject>("Trams/KT4Production");if(!prefab)throw new InvalidOperationException("Missing authored tram prefab");
            for(int i=0;i<2;i++){var model=Instantiate(prefab,transform).GetComponent<TramModel>();model.InitializeAudio();model.gameObject.SetActive(false);vehicles[i]=new Vehicle{model=model,phase=TramPhase.Inactive,direction=i};}
            foreach(var action in FindObjectsByType<WorldAction>(FindObjectsSortMode.None))if(action.kind==ActionKind.Levko||action.kind==ActionKind.Orysia||(action.prompt!=null&&action.prompt.StartsWith("Поговорити")))pedestrians.Add(action.transform);
            for(int r=0;r<network.routes.Length;r++)foreach(var stop in network.routes[r].stops)for(int i=0;i<3;i++)
            {
                var g=new GameObject("Original waiting passenger · "+stop.id+" · "+i);g.transform.SetParent(transform,false);var along=network.routes[r].Forward(stop.distance);var p=stop.Waiting+along*((i-1)*.8f);p.y=.08f;g.transform.position=p;
                var sprite=g.AddComponent<SpriteRenderer>();sprite.sprite=PixelArt.DistrictResident("tram.passenger."+r+"."+i);g.transform.localScale=Vector3.one*1.35f;g.AddComponent<ChapterBillboard>();pedestrians.Add(g.transform);passengers.Add(new Passenger{transform=g.transform,home=p,seed=i+r*3});
            }
        }
        public void SetVolume(float value){master=Mathf.Clamp01(value);PlayerPrefs.SetFloat(VolumeKey,master);PlayerPrefs.Save();foreach(var v in vehicles)v.model.SetVolume(master);}
        public float VehicleDistance(int direction)=>vehicles[direction].distance;
        public float VehicleSpeed(int direction)=>vehicles[direction].speed;
        public TramPhase Phase(int direction)=>vehicles[direction].phase;
        public float DoorBlend(int direction)=>vehicles[direction].model.DoorBlend;
        public Transform VehicleTransform(int direction)=>vehicles[direction].model.transform;
        public void Tick(float seconds)
        {
#if UNITY_EDITOR
            if(ReviewFreeze)return;
#endif
            bool pause=!focus||appPaused||!game.WorldTrafficRunning||game.ui.TrafficPaused;
            if(pause!=suspended){suspended=pause;foreach(var v in vehicles)v.model.SetSuspended(pause);}
            if(pause)return;float dt=Mathf.Clamp(seconds,0,.1f);clock+=dt;
            foreach(var p in passengers)if(p.transform)p.transform.position=p.home+new Vector3(Mathf.Sin(clock*.35f+p.seed)*.13f,0,Mathf.Sin(clock*.22f+p.seed)*.10f);
            for(int i=0;i<2;i++)if(vehicles[i].phase!=TramPhase.Inactive)Advance(i,dt);
            bool dispatch=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            dispatch=ReviewDispatchEnabled;
#endif
            if(dispatch&&clock>=due)
            {
                // Prefer alternating directions, but an entry visible to the
                // current camera or blocked by an actor must not starve the other.
                for(int candidate=0;candidate<2;candidate++)
                {
                    int chosen=(nextDirection+candidate)%2;
                    if(vehicles[chosen].phase!=TramPhase.Inactive||!TryDispatch(chosen))continue;
                    LastDispatchUsedFallback=candidate>0;nextDirection=1-chosen;due=clock+Mathf.Lerp(settings.minimumHeadway,settings.maximumHeadway,(float)random.NextDouble());break;
                }
            }
            Physics.SyncTransforms();
        }
        Bounds BoundsAt(TramRouteDefinition route,float d)
        {
            var a=route.Sample(d-8.8f);var b=route.Sample(d+8.8f);var value=new Bounds((a+b)*.5f+Vector3.up*2.5f,Vector3.zero);value.Encapsulate(a);value.Encapsulate(b+Vector3.up*5);value.Expand(new Vector3(3,0,3));return value;
        }
        bool OnCamera(Bounds bounds){GeometryUtility.CalculateFrustumPlanes(game.worldCamera,planes);return game.worldCamera.cullingMask!=0&&GeometryUtility.TestPlanesAABB(planes,bounds);}
        bool TryDispatch(int i)
        {
            var v=vehicles[i];var route=network.routes[i];float viewer=route.NearestDistance(game.player.transform.position);
            if((route.Sample(viewer)-game.player.transform.position).sqrMagnitude>180*180)return false;
            float desired=Mathf.Max(12,viewer-140),start=12;foreach(float gate in route.gates){if(gate>desired)break;start=gate;}
            if((route.Sample(start)-game.player.transform.position).sqrMagnitude<90*90)return false;
            if(OnCamera(BoundsAt(route,start))||ActorsBlock(route,start)||!CanReserve(i,start,25))return false;
            v.distance=start;v.entry=start;v.speed=0;v.stop=0;v.service=nextService[i];nextService[i]=1-nextService[i];while(v.stop<route.stops.Length&&route.stops[v.stop].distance-8.8f<start-.05f)v.stop++;
            v.model.gameObject.SetActive(true);v.model.ResetModel(route.serviceNumbers[v.service],route.destinations[v.service],master);v.model.SetPose(route,start,0);v.phase=TramPhase.Moving;LastDepartedDirection=i;Departures++;return true;
        }
        void Advance(int i,float dt)
        {
            var v=vehicles[i];var route=network.routes[i];bool doors=v.phase==TramPhase.Opening||v.phase==TramPhase.Dwelling;
            v.model.Doors(doors,dt);
            if(v.phase==TramPhase.Opening){if(v.model.DoorBlend>.999f){v.phase=TramPhase.Dwelling;v.dwell=route.stops[v.stop].dwell;}return;}
            if(v.phase==TramPhase.Dwelling){v.dwell-=dt;if(v.dwell<=0&&!DoorZoneBlocked(v)){v.phase=TramPhase.Closing;}return;}
            if(v.phase==TramPhase.Closing)
            {
                if(DoorZoneBlocked(v)){v.phase=TramPhase.Opening;return;}
                if(v.model.DoorBlend<.001f){v.stop++;v.model.Chime();Bells++;v.phase=TramPhase.Departing;}return;
            }
            if(v.phase==TramPhase.AwaitRetirement){if(!OnCamera(BoundsAt(route,v.distance)))Retire(i);return;}
            float remaining=v.stop<route.stops.Length?route.stops[v.stop].distance-8.8f-v.distance:float.PositiveInfinity;
            float target=settings.cruiseSpeed;if(remaining<20){target=Mathf.Min(target,Mathf.Sqrt(Mathf.Max(0,2*settings.braking*remaining)));v.phase=TramPhase.Braking;}
            float brakingDistance=BrakingLookahead(v);
            v.held=ActorsAhead(route,v.distance,brakingDistance)||!CanReserve(i,v.distance,brakingDistance+4);
            if(v.held)target=0;
            v.speed=Mathf.MoveTowards(v.speed,target,(target<v.speed?settings.braking:settings.acceleration)*dt);float travel=v.speed*dt;
            // An unexpected crossing takes priority over the acceleration curve.
            if(ActorsAhead(route,v.distance,travel+.08f)){v.speed=0;travel=0;}
            if(remaining<=travel+.025f&&!v.held){v.distance+=Mathf.Max(0,remaining);v.speed=0;v.phase=TramPhase.Opening;}
            else v.distance+=travel;
            if(v.distance>=route.length-12){v.distance=route.length-12;v.speed=0;v.phase=TramPhase.AwaitRetirement;}
            GreatestConnectorGap=Mathf.Max(GreatestConnectorGap,v.model.SetPose(route,v.distance,v.speed));ReleasePassed(i);
            float viewer=route.NearestDistance(game.player.transform.position);
            bool beyondViewer=v.distance>viewer+140||(v.model.transform.position-game.player.transform.position).sqrMagnitude>240*240;
            if(v.phase!=TramPhase.Opening&&v.phase!=TramPhase.Dwelling&&v.phase!=TramPhase.Closing&&v.distance>v.entry+40&&beyondViewer&&!OnCamera(BoundsAt(route,v.distance))){Retire(i);return;}
            if(v.phase==TramPhase.AwaitRetirement&&!OnCamera(BoundsAt(route,v.distance)))Retire(i);
        }
        bool CanReserve(int vehicle,float distance,float lookahead)
        {
            for(int c=0;c<reservations.Length;c++)
            {
                var conflict=network.conflicts[c];float min=vehicle==0?conflict.minA:conflict.minB,max=vehicle==0?conflict.maxA:conflict.maxB;
                if(distance>max||distance+lookahead<min)continue;if(reservations[c]>=0&&reservations[c]!=vehicle)return false;
            }
            for(int c=0;c<reservations.Length;c++){var conflict=network.conflicts[c];float min=vehicle==0?conflict.minA:conflict.minB,max=vehicle==0?conflict.maxA:conflict.maxB;if(distance<=max&&distance+lookahead>=min)reservations[c]=vehicle;}
            return true;
        }
        void ReleasePassed(int vehicle){for(int c=0;c<reservations.Length;c++)if(reservations[c]==vehicle&&vehicles[vehicle].distance>(vehicle==0?network.conflicts[c].maxA:network.conflicts[c].maxB)+1)reservations[c]=-1;}
        void Retire(int i){vehicles[i].model.Retire();vehicles[i].phase=TramPhase.Inactive;for(int c=0;c<reservations.Length;c++)if(reservations[c]==i)reservations[c]=-1;Retirements++;}
        static float BodyClearanceSquared(Vector3 actor,Vector3 p,Quaternion rotation,float halfLength=4.2f,float halfWidth=1.09f,bool signed=false)
        {
            if(Mathf.Abs(actor.y-p.y)>2.7f)return float.PositiveInfinity;
            var local=Quaternion.Inverse(rotation)*(actor-p);
            float x=Mathf.Abs(local.x)-halfWidth,z=Mathf.Abs(local.z)-halfLength;
            if(signed&&x<0&&z<0)
            {
                float depth=Mathf.Max(x,z);
                return -depth*depth;
            }
            x=Mathf.Max(0,x);z=Mathf.Max(0,z);
            return x*x+z*z;
        }
        static float CurrentBodyClearanceSquared(TramModel model,Vector3 actor)
        {
            var front=model.front;var rear=model.rear;var connector=model.connector;
            float frontClearance=BodyClearanceSquared(actor,front.position,front.rotation,signed:true);
            float rearClearance=BodyClearanceSquared(actor,rear.position,rear.rotation,signed:true);
            float connectorClearance=BodyClearanceSquared(actor,connector.position,connector.rotation,.4f*connector.localScale.z,.97f,signed:true);
            return Mathf.Min(Mathf.Min(frontClearance,rearClearance),connectorClearance);
        }
        float BodyClearanceSquared(TramRouteDefinition route,float d,Vector3 actor)
        {
            var middle=route.Sample(d);if((actor-middle).sqrMagnitude>25*25)return float.PositiveInfinity;
            float clearance=float.PositiveInfinity;foreach(float offset in bodyOffsets)clearance=Mathf.Min(clearance,BodyClearanceSquared(actor,route.Sample(d+offset),route.Rotation(d+offset)));
            var a=route.Sample(d+4.6f)-route.Forward(d+4.6f)*4.2f;var b=route.Sample(d-4.6f)+route.Forward(d-4.6f)*4.2f;var gap=a-b;
            return Mathf.Min(clearance,BodyClearanceSquared(actor,(a+b)*.5f,gap.sqrMagnitude>.001f?Quaternion.LookRotation(gap):route.Rotation(d),Mathf.Max(.075f,gap.magnitude*.5f),.97f));
        }
        bool BodyBlocks(TramRouteDefinition route,float d,Vector3 actor,float radius)=>BodyClearanceSquared(route,d,actor)<(radius+.03f)*(radius+.03f);
        static readonly float[] bodyOffsets={-4.6f,4.6f};
        bool ActorsBlock(TramRouteDefinition route,float d)
        {
            if(BodyBlocks(route,d,game.player.transform.position,game.player.radius))return true;
            foreach(var p in pedestrians)if(p&&BodyBlocks(route,d,p.position,.29f))return true;return false;
        }
        bool ActorsAhead(TramRouteDefinition route,float d,float length)
        {
            int steps=SweepIntervals(length);for(int j=0;j<=steps;j++)if(ActorsBlock(route,d+length*j/steps))return true;return false;
        }
        float BrakingLookahead(Vehicle vehicle)=>vehicle.speed*vehicle.speed/(2*settings.braking)+1f;
        static int SweepIntervals(float length)=>Mathf.Max(1,Mathf.CeilToInt(length/.35f));
        bool PlayerInBrakingPath(TramRouteDefinition route,Vehicle vehicle,Vector3 from)
        {
            float length=BrakingLookahead(vehicle);
            int poses=SweepIntervals(length);
            for(int i=0;i<=poses;i++)
                if(BodyBlocks(route,vehicle.distance+length*i/poses,from,game.player.radius))return true;
            return false;
        }
        bool DoorZoneBlocked(Vehicle v)
        {
            if(InDoorZone(v,game.player.transform.position,game.player.radius))return true;
            foreach(var p in pedestrians)if(p&&InDoorZone(v,p.position,.29f))return true;return false;
        }
        static bool InDoorZone(Vehicle v,Vector3 actor,float radius)
        {
            for(int i=0;i<2;i++){var body=i==0?v.model.front:v.model.rear;var p=body.InverseTransformPoint(actor);if(p.x>1.09f&&p.x<1.85f&&(Mathf.Abs(p.z+2.8f)<.46f+radius||Mathf.Abs(p.z-2.1f)<.46f+radius)&&Mathf.Abs(p.y)<2.7f)return true;}return false;
        }
        public bool BlocksPlayerStep(Vector3 from,Vector3 displacement)
        {
            displacement.y=0;if(displacement.sqrMagnitude<.000001f)return false;
            int steps=Mathf.Max(1,Mathf.CeilToInt(displacement.magnitude/.1f));
            var step=displacement/steps;
            float radius=game.player.radius+.13f,limit=radius*radius;
            foreach(var v in vehicles)if(v!=null&&v.phase!=TramPhase.Inactive)
            {
                var route=network.routes[v.direction];if((from-route.Sample(v.distance)).sqrMagnitude>32*32)continue;
                float before=CurrentBodyClearanceSquared(v.model,from),previous=before;
                bool maintainsClearance=true;
                for(int j=1;j<=steps;j++)
                {
                    float after=CurrentBodyClearanceSquared(v.model,from+step*j);
                    if(StepEntersBody(before,after,limit))return true;
                    maintainsClearance&=after>=previous-.000001f;
                    previous=after;
                }

                float along=route.NearestDistance(from)-v.distance;
                // Keep a diagonal crossing outside the departing car's turn.
                float sweep=along<9.8f?Mathf.Clamp(along+10,0,20):0;
                if(sweep<=0||!BlocksPredictedStep(route,v.distance,sweep,from,step,steps,limit))continue;

                // Let a pedestrian already holding this tram back out of its path.
                if(!maintainsClearance||!PlayerInBrakingPath(route,v,from))return true;
            }
            return false;
        }
        static bool StepEntersBody(float before,float after,float limit)=>after<limit&&(before>=limit||after<before-.000001f);
        bool BlocksPredictedStep(TramRouteDefinition route,float distance,float sweep,Vector3 from,Vector3 step,int steps,float limit)
        {
            int poses=SweepIntervals(sweep);
            for(int pose=1;pose<=poses;pose++)
            {
                float d=distance+sweep*pose/poses;
                float before=BodyClearanceSquared(route,d,from);
                for(int j=1;j<=steps;j++)
                    if(StepEntersBody(before,BodyClearanceSquared(route,d,from+step*j),limit))return true;
            }
            return false;
        }
        public void RequestVisibility()
        {
            if(!game.OcclusionManager)return;var actor=game.player.transform.position;
            foreach(var v in vehicles)if(v!=null&&v.phase!=TramPhase.Inactive&&(v.model.transform.position-actor).sqrMagnitude<35*35)
            {
                var p=game.worldCamera.WorldToViewportPoint(v.model.transform.position+Vector3.up*1.5f);if(p.z<0||p.x<-.1f||p.x>1.1f||p.y<-.1f||p.y>1.1f)continue;
                if(Physics.Linecast(actor+Vector3.up*1.2f,v.model.transform.position+Vector3.up*1.2f,~(CameraOcclusionManager.QueryMask|BodyMask),QueryTriggerInteraction.Ignore))continue;
                game.OcclusionManager.RequestMovingVisibility(game.worldCamera,v.model.front.position);game.OcclusionManager.RequestMovingVisibility(game.worldCamera,v.model.rear.position);game.OcclusionManager.RequestMovingVisibility(game.worldCamera,v.model.transform.position);
            }
        }
        void OnApplicationFocus(bool value){focus=value;}
        void OnApplicationPause(bool value){appPaused=value;}
        void OnDestroy(){foreach(var v in vehicles)if(v!=null&&v.model)v.model.Retire();}
    }
}
