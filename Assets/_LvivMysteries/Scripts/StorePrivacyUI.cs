using UnityEngine;

namespace LvivMysteries
{
    [System.Serializable]
    public sealed class StorePrivacySettings
    {
        public string developerName, supportEmail, privacyPolicyUrl;
        public static StorePrivacySettings Load()
        {
            var asset = Resources.Load<TextAsset>("Store/privacy");
            return asset ? JsonUtility.FromJson<StorePrivacySettings>(asset.text) : new StorePrivacySettings();
        }
    }

    public partial class GameUI
    {
        void ShowPrivacy()
        {
            var settings = StorePrivacySettings.Load();
            var panel = Modal("КОНФІДЕНЦІЙНІСТЬ");
            trafficPause = TrafficPauseReason.Credits;
            Label(panel.gameObject,
                "«Львівські таємниці» працюють офлайн. Гра не збирає й не передає особисті дані, не містить реклами, аналітики чи облікових записів.\n\n" +
                "Прогрес, резервні копії збережень і налаштування зберігаються на пристрої. Видалити їх можна через налаштування Android: Програми → Львівські таємниці → Сховище → Очистити дані. Це видалить прогрес.\n\n" +
                settings.developerName + " · " + settings.supportEmail,
                25, ink, TextAnchor.MiddleLeft, new Vector2(.09f,.26f), new Vector2(.91f,.81f));
            if (System.Uri.TryCreate(settings.privacyPolicyUrl, System.UriKind.Absolute, out var uri) && uri.Scheme == "https")
                Button("ПОВНА ПОЛІТИКА", panel, new Vector2(.1f,.08f), new Vector2(.58f,.21f), gold,
                    () => Application.OpenURL(settings.privacyPolicyUrl), 21);
        }
    }
}
