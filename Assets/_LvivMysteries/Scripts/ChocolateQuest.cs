using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    // Optional urban story: deliberately does not read/write BOOK_COMPLETE or the five main cases.
    public sealed class ChocolateQuest
    {
        public const string QuestId="CW_MISSING_CHOCOLATE_CARD";
        readonly SaveData s;public ChocolateQuest(SaveData state){s=state;}
        public static readonly string[] Sequence={"MELT","TEMPER","MOLD"};
        public static readonly string[] Flags={"HERITAGE_KEY","CHOCOLATIER_INTERVIEW","SHOP_SWEETS","STAIRCASE","WRAPPER","RECIPE_NOTE","RECIPE_COMPLETED","BARISTA_INTERVIEW","CAFE_PHOTO","TERRACE_VIEW","CHOCOLATE_WORKSHOP_DISCOVERED"};
        public static bool IsScene(string scene)=>scene=="ChocolateShop"||scene=="ChocolateWorkshop"||scene=="ChocolateCafe"||scene=="ChocolateTerrace";
        public static bool ReturnRoute(string scene,out string destination,out string spawn,out string label)
        {
            switch(scene){
                case "ChocolateTerrace":destination="ChocolateCafe";spawn="chocolate.cafe.up";label="ДО КАВ’ЯРНІ";return true;
                case "ChocolateCafe":destination="ChocolateWorkshop";spawn="chocolate.workshop.up";label="ДО МАЙСТЕРНІ";return true;
                case "ChocolateWorkshop":destination="ChocolateShop";spawn="chocolate.shop.stairs";label="ДО КРАМНИЦІ";return true;
                case "ChocolateShop":destination="OldTown";spawn="town.chocolate";label="ВИЙТИ НА ВУЛИЦЮ";return true;
                default:destination=spawn=label="";return false;
            }
        }
        public static string Entry(string scene)=>scene=="ChocolateShop"?"chocolate.shop.street":scene=="ChocolateWorkshop"?"chocolate.workshop.down":scene=="ChocolateCafe"?"chocolate.cafe.down":"chocolate.terrace.stairs";
        public static bool ValidSpawn(string scene,string id)=>id==Entry(scene)||(scene=="ChocolateShop"&&id=="chocolate.shop.stairs")||(scene=="ChocolateWorkshop"&&id=="chocolate.workshop.up")||(scene=="ChocolateCafe"&&id=="chocolate.cafe.up");
        public static Vector3 Spawn(string scene,string id)=>id.EndsWith("up")||id=="chocolate.shop.stairs"?new Vector3(5,.05f,2.0f):new Vector3(0,.05f,-4.5f);
        public static void Normalize(SaveData s){s.chocolateFlags??=new List<string>();s.chocolateSequence??=new List<string>();s.chocolateFlags=new List<string>(new HashSet<string>(s.chocolateFlags));s.chocolateFlags.RemoveAll(x=>!Array.Exists(Flags,f=>f==x));s.chocolateSequence.RemoveAll(x=>!Array.Exists(Sequence,q=>q==x));if(s.chocolateSequence.Count>3)s.chocolateSequence.Clear();s.chocolateHintTier=Mathf.Clamp(s.chocolateHintTier,0,3);s.chocolateDataVersion=1;if(s.chocolateFlags.Contains("RECIPE_COMPLETED"))s.chocolateSequence=new List<string>(Sequence);}
        public bool Has(string f)=>s.chocolateFlags.Contains(f);
        void Grant(string f){if(!Has(f))s.chocolateFlags.Add(f);s.Evidence("chocolate."+f.ToLowerInvariant());}
        public string Inspect(string id)
        {
            string flag=id switch{"CW_HERITAGE_KEY"=>"HERITAGE_KEY","CW_CHOCOLATIER"=>"CHOCOLATIER_INTERVIEW","CW_SHOP_DISPLAY"=>"SHOP_SWEETS","CW_STAIRCASE"=>"STAIRCASE","CW_WRAPPER"=>"WRAPPER","CW_RECIPE_NOTE"=>"RECIPE_NOTE","CW_BARISTA"=>"BARISTA_INTERVIEW","CW_CAFE_PHOTO"=>"CAFE_PHOTO",_=>null};
            if(flag!=null)Grant(flag);
            if(id=="CW_TERRACE_VIEW"){if(!Has("CAFE_PHOTO"))return "Місто видно й без загадки. Для порівняння знайди авторську листівку в кав’ярні.";Grant("TERRACE_VIEW");}
            if(id=="CW_SECRET_NOTE"){if(!(Has("RECIPE_COMPLETED")&&Has("BARISTA_INTERVIEW")&&Has("CAFE_PHOTO")&&Has("TERRACE_VIEW")))return "Картку сховано в ніші. Приготуй зразок за запискою, поговори з баристою та порівняй листівку з краєвидом.";Grant("CHOCOLATE_WORKSHOP_DISCOVERED");}
            return id switch{
                "CW_HERITAGE_KEY"=>"Сербська, 3. Залізний ключ нагадує про колишню слюсарну майстерню. Авторська модель знака; шоколадна історія тут почалася 2009 року.",
                "CW_CHOCOLATIER"=>"Майстриня: загубилася шоколадна картка. На наступному поверсі лишилися обгортка й записка. Вони підкажуть три кроки.",
                "CW_SHOP_DISPLAY"=>"Коробки й цукерки наповнюють теплі вітрини. Дерев’яні сходи ведуть до майстерні.",
                "CW_STAIRCASE"=>"Дерев’яні сходи ведуть вище. У світловому ліхтарі над ними видно денне небо.",
                "CW_WRAPPER"=>"На обгортці: полум’я → завиток → форма. Записку з назвами кроків шукай на іншому столі.",
                "CW_RECIPE_NOTE"=>"У записці: розтопити → темперувати → відлити у форму. Це спрощена послідовність для загадки, не виробнича інструкція.",
                "CW_BARISTA"=>"Бариста: картку залишили біля краєвиду. Візьми листівку й порівняй годинникову вежу на терасі.",
                "CW_CAFE_PHOTO"=>"На ілюстрованій листівці годинникова вежа стоїть ліворуч. Зістав її силует із краєвидом тераси.",
                "CW_TERRACE_VIEW"=>"Листівку зіставлено: годинникова вежа та ряд дахів. Це художня панорама, а не точний огляд реальних дахів. Перевір нішу біля квітів.",
                "CW_SECRET_NOTE"=>"Загублену шоколадну картку знайдено! Міську історію завершено. П’ять справ Книги легенд лишаються окремою подорожжю.",_=>"Оглянуто."};
        }
        public bool Select(string step)
        {
            if(Has("RECIPE_COMPLETED")||!Has("WRAPPER")||!Has("RECIPE_NOTE")||!Array.Exists(Sequence,x=>x==step)||s.chocolateSequence.Count>=3)return false;
            if(step!=Sequence[s.chocolateSequence.Count]){s.chocolateSequence.Clear();return false;}
            s.chocolateSequence.Add(step);return true;
        }
        public bool Submit(){if(Has("RECIPE_COMPLETED"))return true;bool ok=Has("WRAPPER")&&Has("RECIPE_NOTE")&&s.chocolateSequence.Count==3;for(int i=0;ok&&i<3;i++)ok=s.chocolateSequence[i]==Sequence[i];if(ok)Grant("RECIPE_COMPLETED");else s.chocolateSequence.Clear();return ok;}
        public void Reset(){if(!Has("RECIPE_COMPLETED"))s.chocolateSequence.Clear();}
        public string Hint(){s.chocolateHintTier=Mathf.Min(3,s.chocolateHintTier+1);return s.chocolateHintTier==1?"Знайди обгортку й записку: два різні докази в майстерні.":s.chocolateHintTier==2?"Полум’я, завиток та форма відповідають трьом крокам записки.":"Розтопити → Темперувати → Відлити у форму. Потім бариста, листівка, тераса й ніша.";}
        public string Destination=>Has("CHOCOLATE_WORKSHOP_DISCOVERED")?"Міська історія завершена · вільна прогулянка":!Has("RECIPE_COMPLETED")?"Знайди обгортку й записку в майстерні":!Has("CAFE_PHOTO")?"Поговори з баристою та знайди листівку":!Has("TERRACE_VIEW")?"Порівняй листівку з краєвидом тераси":"Знайди картку в ніші біля квітів";
    }
}
