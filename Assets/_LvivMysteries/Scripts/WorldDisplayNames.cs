namespace LvivMysteries
{
    // Display copy only. Never use these names as quest, scene, spawn or save keys.
    public static class WorldDisplayNames
    {
        public const string Book = "Книга загублених легенд";
        public const string NewChapter = "Голоси міста";
        public const string Coffee = "Львівська копальня кави";
        public const string CoffeeShort = "Копальня кави";
        public const string Pharmacy = "Аптека-музей «Під чорним орлом»";
        public const string PharmacyShort = "Аптека-музей";
        public const string GasLamp = "Гасова лямпа";
        public const string FormerHouse = "Колишній Дім легенд";
        public const string Chocolate = "Львівська майстерня шоколаду";
        public const string BookMarket = "Книжковий ринок біля Федорова";
        public const string BookEvent = "Книжкові зустрічі";
        public const string PotockiCurator = "Катерина";
        public const string ParkGardener = "Богдан";

        public static string Location(string id, string fallback) => id switch
        {
            "LV_FEDOROV_MARKET" => BookMarket,
            "LV_ANDREOLLI" => "На бамбетлі",
            "LV_OPERA" => "Фонтан перед Львівською оперою",
            "LV_MYTNA" => "Площа Митна",
            "LV_ARSENAL" => "Міський арсенал",
            "LV_BOOKFORUM" => "Палац мистецтв",
            "LV_CIRCUS" => "Площа біля Львівського цирку",
            "LV_CHOCOLATE" => Chocolate,
            _ => fallback
        };

        public static string Legacy(string id) => id switch
        {
            "coffee.venue" => CoffeeShort,
            "pharmacy.venue" => PharmacyShort,
            "gaslamp.venue" => GasLamp,
            "archive.venue" => FormerHouse,
            "chocolate.venue" => Chocolate,
            "fountain.diana" => "Фонтан Діани",
            "fountain.neptune" => "Фонтан Нептуна",
            "fountain.adonis" => "Фонтан Адоніса",
            "fountain.amphitrite" => "Фонтан Амфітріти",
            _ => null
        };
    }
}
