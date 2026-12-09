using UnityEngine;
namespace LvivMysteries
{
    // An offline, explicitly fictional event preference, separate from quest progress.
    public static class BookForumEvent
    {
        public const string LocationId="LV_BOOKFORUM",Scene="BookForumFestival";
        public static bool CanEnter(SaveData s)=>s!=null&&s.fictionalBookForumEvent;
        public static void Normalize(SaveData s)
        {
            if(s.scene!=Scene||CanEnter(s))return;
            var place=ChapterTwoMap.Place(LocationId);
            s.scene="WesternCenter";s.spawnId=place.spawnId;s.x=place.x;s.z=place.z;s.y=.05f;s.positionHasHeight=true;
        }
    }
    public class BookForumVenue:MonoBehaviour {}
    public class BookForumCoverInspection:MonoBehaviour {public int publisher;}
    public partial class GameUI
    {
        public void ShowBookForumCovers(int publisher)
        {
            var p=Modal("ОБКЛАДИНКИ ВИДАНЬ");string[] names={"Липова полиця","Місячна друкарня","Тихий берег"};
            string[] titles={"Брама під липами","Місяць над містом","Міст через ріку","Ліхтар у гаю","Сон на карнизі","Човен на світанку"};
            Label(p.gameObject,names[publisher],27,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.72f),new Vector2(.92f,.81f));
            for(int i=0;i<2;i++){
                int index=publisher+i*3;float left=i==0?.09f:.57f;
                var art=UI("Original fictional cover "+index,p,new Vector2(left,.28f),new Vector2(left+.34f,.71f),Vector2.zero,Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();art.sprite=PixelArt.ForumCover(index);art.preserveAspect=true;art.raycastTarget=false;
                Label(p.gameObject,titles[index],24,ink,TextAnchor.MiddleCenter,new Vector2(left,.18f),new Vector2(left+.34f,.28f));
            }
            Label(p.gameObject,"Книжки, ілюстрації та видавництва створені для гри.",21,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.06f),new Vector2(.92f,.16f));
        }
        public void ShowBookForumEvent()
        {
            var s=GameState.Current;bool active=BookForumEvent.CanEnter(s),inside=s.scene==BookForumEvent.Scene;
            var p=Modal("КНИЖКОВІ ЗУСТРІЧІ");
            Label(p.gameObject,"Три видавництва привезли книжки до Палацу мистецтв. Відкрий «Книжкові зустрічі», щоб познайомитися з ними. Це подія цієї історії, не програма чи партнерський захід BookForum.",27,ink,TextAnchor.MiddleLeft,new Vector2(.08f,.45f),new Vector2(.92f,.78f));
            Label(p.gameObject,active?"Подію відкрито. Можна повернутися пізніше — вибір збережеться.":"Подію закрито. Видавничі столи чекатимуть на наступну зустріч.",24,ink,TextAnchor.MiddleLeft,new Vector2(.08f,.30f),new Vector2(.92f,.45f));
            if(!inside)Button(active?"УВІЙТИ НА ЗУСТРІЧІ":"ВІДКРИТИ ЗУСТРІЧІ",p,new Vector2(.08f,.08f),new Vector2(active?.57f:.92f,.25f),accent,()=>{ClearModal();game.EnterBookForum();},23);
            if(active)Button("ЗАКРИТИ ЗУСТРІЧІ",p,new Vector2(inside?.08f:.59f,.08f),new Vector2(.92f,.25f),dark,()=>{ClearModal();game.CloseBookForum();},inside?24:19);
        }
    }
}
