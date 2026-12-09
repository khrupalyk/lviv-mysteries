using System;
using System.Collections.Generic;
using System.Linq;
namespace LvivMysteries
{
    // Pure quest rules. A caller commits the complete mutation once with GameState.Save().
    public sealed class ChapterQuest
    {
        readonly SaveData s;
        public ChapterQuest(SaveData state){s=state;}
        public static readonly string[] FountainOrder={"Diana","Neptune","Adonis","Amphitrite"};
        public static readonly string[] PhotoOrder={"Facade","Rooftop","Chimney","Dragon"};
        public static readonly string[] ArchiveRequirements={"BRASS_KEY","YEAR_1775","P4_PROJECTION_SOLVED","P5_PHOTOS_SOLVED"};
        public static readonly string[] ActionIds={"LEVKO","ORYSIA","F_Diana","F_Neptune","F_Adonis","F_Amphitrite","BRIDGE_CASE","HALYNA","SIGN","REGISTER","MUSEUM_LABEL","SECRET_CABINET","LAMP_KEEPER","HISTORY_PANEL","LAMP","MIRROR","STENCIL","PROJECTION","DRAGON_KEEPER","FORMER_SITE","PHOTO_Facade","PHOTO_Rooftop","PHOTO_Chimney","PHOTO_Dragon","BOOK_ARCHIVE"};
        public bool Has(string flag)=>s.chapterFlags.Contains(flag);
        public bool All(params string[] flags)=>flags.All(Has);
        void Grant(params string[] flags){foreach(var f in flags)if(!Has(f))s.chapterFlags.Add(f);}
        public static void ReconcileCoffee(SaveData state)
        {
            var q=new ChapterQuest(state);
            if(state.keyFound)q.Grant("BRASS_KEY");if(state.pageFound)q.Grant("PAGE_02");
            if(state.caseComplete&&state.pageFound&&state.keyFound)q.Grant("COFFEE_CASE_COMPLETE");
        }
        public bool CanEnter(SceneKind kind)=>kind switch {
            SceneKind.CoffeeCafe=>Has("CLUE_COFFEE_WORD")||s.legacyCoffeeAccess,
            SceneKind.CoffeeMine=>s.roasterSolved&&(Has("CLUE_COFFEE_WORD")||s.legacyCoffeeAccess),
            SceneKind.Pharmacy=>Has("COFFEE_CASE_COMPLETE"),SceneKind.GasLamp=>Has("PAGE_03"),SceneKind.DragonArchive=>Has("DRAGON_LOCATION"),_=>true};
        public string Destination=>!Has("CLUE_COFFEE_WORD")&&!s.legacyCoffeeAccess?"Левко, фотографка та чотири фонтани":!Has("COFFEE_CASE_COMPLETE")?WorldDisplayNames.CoffeeShort+" · пл. Ринок, 10":!Has("PAGE_03")?WorldDisplayNames.PharmacyShort+" · вул. Друкарська, 2":!Has("PAGE_04")?WorldDisplayNames.GasLamp+" · вул. Вірменська, 20":!Has("BOOK_COMPLETE")?WorldDisplayNames.FormerHouse+" · вул. Староєврейська, 48":"Книгу загублених легенд відновлено";
        public string Inspect(string id)
        {
            switch(id)
            {
                case "LEVKO":Grant("M01_LEVKO");s.talkedLevko=true;return "Марта залишила шифр на чотирьох табличках біля фонтанів. Поговори з Орисею на східному боці Ратуші. Потім склади символи в нотатнику.";
                case "ORYSIA":Grant("M01_ORYSIA");return "Я зняла емблеми так: місячний лук, тризуб, пагін, хвиля. Порівняй світлини з табличками Марти.";
                case "HALYNA":if(!CanEnter(SceneKind.Pharmacy))return Locked;Grant("M03_HALYNA");return "Вивіска, початок торгівлі та відкриття музею — різні події. Оглянь три свідчення. Шафа відчиняється за роком початку торгівлі.";
                case "SIGN":if(!CanEnter(SceneKind.Pharmacy))return Locked;Grant("M03_SIGN");return "1735 — дата на історичній вивісці. Не плутай її з початком комерційної діяльності.";
                case "REGISTER":if(!CanEnter(SceneKind.Pharmacy))return Locked;Grant("M03_REGISTER");return "1775 — аптека почала торгівлю. Запис до справи допомагає відрізнити цей рік від дати на вивісці.";
                case "MUSEUM_LABEL":if(!CanEnter(SceneKind.Pharmacy))return Locked;Grant("M03_MUSEUM");return "1966 — відкриття музею. Рік музею не є роком початку торгівлі.";
                case "SECRET_CABINET":if(!CanEnter(SceneKind.Pharmacy)||!Has("YEAR_1775"))return "Спершу встанови рік торгівлі за трьома свідченнями.";Grant("PAGE_03");return "Сторінка 3 збережена. Її наступний слід веде до світла 1853 року на Вірменській, 20.";
                case "LAMP_KEEPER":if(!CanEnter(SceneKind.GasLamp))return Locked;Grant("M04_KEEPER");return "Поверни лампу, дзеркало й трафарет на чверті оберту. Позначки на рамах підказують: один, два, три повороти.";
                case "HISTORY_PANEL":if(!CanEnter(SceneKind.GasLamp))return Locked;Grant("M04_1853");return "1853: у Львові Ян Зег та Ігнатій Лукасевич працювали над гасовою лампою. Позначки на рамах допоможуть налаштувати проєкцію.";
                case "DRAGON_KEEPER":if(!Has("DRAGON_LOCATION"))return Locked;Grant("M05_KEEPER");return "Чотири ілюстрації з колишнього Дому легенд ведуть угору: від фасаду на дах, далі до сажотруса й дракона. Склади їх у цьому порядку.";
                case "FORMER_SITE":Grant("M05_FORMER_SITE");return "Вул. Староєврейська, 48 · Колишній Дім легенд. Архів цієї історії зберігає ілюстрації та сліди Марти.";
                case "BOOK_ARCHIVE":return OpenArchive()?"Книгу загублених легенд відновлено. Усі чотири докази стали на свої місця.":"Для архіву потрібні латунний ключ, рік торгівлі, проєкція та впорядковані ілюстрації.";
                case "BRIDGE_CASE":return "Тимчасова сцена для редактора. У розділі M02 використовуються справжні ігрові кафе та копальня.";
            }
            if(id.StartsWith("F_")&&FountainOrder.Contains(id.Substring(2)))
            {string n=id.Substring(2);Grant("M01_FOUND_"+n);s.Discover("fountain."+n.ToLowerInvariant());return "Табличка Марти · "+(n=="Diana"?"місячний лук":n=="Neptune"?"тризуб":n=="Adonis"?"пагін":"хвиля")+". Символ записано. Порядок можна скласти в нотатнику → Справи.";}
            if(id.StartsWith("PHOTO_")&&PhotoOrder.Contains(id.Substring(6)))
            {if(!Has("DRAGON_LOCATION"))return Locked;Grant("M05_PHOTO_"+id.Substring(6));return "Ілюстрація до справи. Картку збережено в нотатнику.";}
            return "Оглянь механізм та його позначки.";
        }
        public bool SubmitFountains()
        {
            if(Has("Q01_FOUNTAIN_SEQUENCE_SOLVED"))return true;
            if(!All("M01_LEVKO","M01_ORYSIA")||!FountainOrder.All(n=>Has("M01_FOUND_"+n)))return false;
            if(!s.fountainOrder.SequenceEqual(FountainOrder)){s.fountainOrder.Clear();return false;}
            Grant("Q01_FOUNTAIN_SEQUENCE_SOLVED","CLUE_COFFEE_WORD");return true;
        }
        public bool SubmitYear(int year)
        {
            if(!CanEnter(SceneKind.Pharmacy)||!All("M03_SIGN","M03_REGISTER","M03_MUSEUM"))return false;
            s.selectedYear=year;if(year!=1775)return false;Grant("YEAR_1775");return true;
        }
        public void Rotate(int part)
        {
            if(!CanEnter(SceneKind.GasLamp)||Has("P4_PROJECTION_SOLVED"))return;
            if(part==0)s.lampRotation=(s.lampRotation+1)%4;else if(part==1)s.mirrorRotation=(s.mirrorRotation+1)%4;else if(part==2)s.stencilRotation=(s.stencilRotation+1)%4;
        }
        public bool SubmitProjection()
        {
            if(Has("P4_PROJECTION_SOLVED"))return true;
            if(!CanEnter(SceneKind.GasLamp)||!Has("M04_1853")||s.lampRotation!=1||s.mirrorRotation!=2||s.stencilRotation!=3)return false;
            Grant("P4_PROJECTION_SOLVED","PAGE_04","DRAGON_LOCATION");return true;
        }
        public bool SubmitPhotos()
        {
            if(Has("P5_PHOTOS_SOLVED"))return true;
            if(!Has("DRAGON_LOCATION")||!Has("M05_KEEPER")||!PhotoOrder.All(n=>Has("M05_PHOTO_"+n)))return false;
            if(!s.photoOrder.SequenceEqual(PhotoOrder)){s.photoOrder.Clear();return false;}Grant("P5_PHOTOS_SOLVED");return true;
        }
        public bool OpenArchive(){if(!All(ArchiveRequirements))return false;Grant("BOOK_COMPLETE");return true;}
        public void Reset(int mission)
        {if(mission==1&&!Has("Q01_FOUNTAIN_SEQUENCE_SOLVED"))s.fountainOrder.Clear();if(mission==5&&!Has("P5_PHOTOS_SOLVED"))s.photoOrder.Clear();if(mission==4&&!Has("P4_PROJECTION_SOLVED"))s.lampRotation=s.mirrorRotation=s.stencilRotation=0;}
        const string Locked="Спершу заверш попередню справу. Активний слід є в нотатнику.";
    }
}
