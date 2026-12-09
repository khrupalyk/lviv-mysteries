using UnityEngine;
namespace LvivMysteries
{
    // Shared by runtime and Editor preparation. No player, HUD, camera or save owner.
    public static class EnvironmentConstruction
    {
        public static void Build(Transform world,SceneKind scene,bool completeSurfaces)
        {
            if(ChapterTwoMap.IsScene(scene.ToString()))WorldBuilder.ChapterTwoEnvironment(world,scene);
            else if(scene==SceneKind.CoffeeMine)WorldBuilder.Mine(world);
            else if(scene==SceneKind.CoffeeCafe)WorldBuilder.Cafe(world);
            else if(scene==SceneKind.OldTown)WorldBuilder.Exterior(world);
            else if(ChocolateQuest.IsScene(scene.ToString()))WorldBuilder.ChocolateInterior(world,scene);
            else WorldBuilder.ChapterInterior(world,scene);
            if(completeSurfaces)WorldBuilder.CompleteOrbitInterior(world,scene);
            if(scene==SceneKind.OldTown)Trams.TramStaticWorld.Build(world);
        }
    }
}
