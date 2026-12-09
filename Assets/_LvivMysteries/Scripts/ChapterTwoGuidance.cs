namespace LvivMysteries
{
    public sealed partial class ChapterTwoQuestService
    {
        string AdditionalCaseGuidance(string quest)
        {
            switch(quest)
            {
                case "SIDE_MYTNA_001":return !Recorded("MYTNA_START")?"Оглянь сухий фонтан і почни екранну вправу":"Підтвердь три смуги у сухій вправі · вода не потрібна";
                case "SIDE_CHOC_001":return !Recorded("CHOC_FIND_LABEL")?"Знайди обгортку у Львівській майстерні шоколаду":!Recorded("CHOC_MATCH_INGREDIENTS")?"Склади шоколадний рецепт на другому поверсі":"Знайди картку-нотатку в наявній шоколадній історії";
                case "SIDE_BOOKFORUM_001":return !Recorded("BOOKFORUM_FIND_COPIES")?"Оглянь три різні примірники на «Книжкових зустрічах»":!Recorded("BOOKFORUM_INTERVIEW_3")?"Поговори з трьома різними представниками":"Зістав авторські мотиви й знайди незмінений уривок";
                case "SCIENTISTS_WITNESS":return !Recorded("SCIENTISTS_TALK_3")?"Запитай трьох різних свідків у Будинку вчених":!Recorded("SCIENTISTS_INSPECT_MIRROR")?"Оглянь дзеркало на сходовому майданчику":"Сумісти віртуальний ракурс у нотатнику";
                case "POTOCKI_PROVENANCE":return !Recorded("POTOCKI_TALK_CURATOR")?"Поговори з Катериною, кураторкою у галереї":!Recorded("POTOCKI_INSPECT_PAINTING")?"Оглянь картину до справи біля її стенда":!Recorded("POTOCKI_INSPECT_CATALOGS")?"Прочитай три різні каталоги":"Зістав номер, автора й манеру письма в нотатнику";
                case "ARSENAL_WALLS":return !Recorded("ARSENAL_TALK_GUIDE")?"Поговори з Андрієм, екскурсоводом в Арсеналі":!Recorded("ARSENAL_INSPECT_MODEL")?"Оглянь настільний макет мурів":!Recorded("ARSENAL_COLLECT_5_PIECES")?"Знайди п’ять різних карток фрагментів":"Розмісти й поверни п’ять частин настільного макета";
                case "BOIM_SYMBOLS":return !Recorded("BOIM_READ_CONTEXT")?"Прочитай окремий контекст біля каплиці Боїмів":!Recorded("BOIM_INSPECT_3_FEATURES")?"Оглянь три різні наземні архітектурні мотиви":"Зістав деталі каплиці з малюнками в нотатнику";
                default:return null;
            }
        }
    }
}
