using UnityEngine;

namespace LvivMysteries
{
    // A modifier requested through the sole camera controller. Never writes pose,
    // yaw, player transforms, quest state or camera preference records.
    public sealed class NarrowStreetAssistance:MonoBehaviour
    {
        GameRoot game;ExplorationCameraController cameraController;
        NarrowStreetCameraZone[] zones;public NarrowStreetCameraZone[] Zones=>zones;
        public NarrowStreetCameraZone ActiveZone{get;private set;}
        public const double ManualOverrideSeconds=5;
        public void Bind(GameRoot owner,Transform world)
        {
            game=owner;cameraController=owner.CameraController;var catalog=StreetCameraZoneCatalog.Load();zones=new NarrowStreetCameraZone[catalog.zones.Length];
            var root=new GameObject("Authored street camera corridors · source OSM").transform;root.SetParent(world,false);var geo=ChapterTwoMap.Geography("OldTown");
            for(int i=0;i<zones.Length;i++){var z=new GameObject(catalog.zones[i].title).AddComponent<NarrowStreetCameraZone>();z.transform.SetParent(root,false);z.Initialize(catalog.zones[i],geo);zones[i]=z;}
        }
        public void Tick(float delta,double now)
        {
            if(!game||!cameraController)return;
            if(!cameraController.PublicControlsEnabled){ActiveZone=null;cameraController.SetStreetAssistance(60,1,0);return;}
            // View transactions retain their complete Explore modifier snapshot.
            if(game.overview||game.ui.ModalOpen||cameraController.Modes.HasView)return;
            var p=game.player.transform.position;
            if(ActiveZone&&!ActiveZone.Contains(p,true))ActiveZone=null;
            if(!ActiveZone)for(int i=0;i<zones.Length;i++)if(zones[i].Contains(p)){ActiveZone=zones[i];break;}
            bool apply=game.ExplorationInputAllowed&&!game.IsRiding&&cameraController.Preferences.streetAssist&&ActiveZone&&now-cameraController.LastManualInputTime>=ManualOverrideSeconds;
            var data=ActiveZone?ActiveZone.definition:null;float seconds=data!=null?data.blendSeconds:.45f;
            float weight=Mathf.MoveTowards(cameraController.AssistanceWeight,apply?1:0,Mathf.Max(0,delta)/seconds);
            cameraController.SetStreetAssistance(data!=null?data.pitch:60,data!=null?data.zoomMultiplier:.94f,weight);
        }
        void OnDisable(){if(cameraController)cameraController.SetStreetAssistance(60,1,0);ActiveZone=null;}
    }
}
