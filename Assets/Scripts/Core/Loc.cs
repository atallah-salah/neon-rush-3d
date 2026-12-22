using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public static class Loc
    {
        private static Font _uiFont;

        public static bool IsArabic => SaveData.IsArabic;

        public static Font UIFont
        {
            get
            {
                if (_uiFont == null)
                {
                    _uiFont = Resources.Load<Font>("Fonts/NotoSansArabic");
                    if (_uiFont == null)
                        _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_uiFont == null)
                        _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _uiFont;
            }
        }

        private static readonly Dictionary<string, (string en, string ar)> Strings = new Dictionary<string, (string, string)>
        {
            { "title", ("NEON RUSH 3D", "نيون راش 3D") },
            { "subtitle", ("SYNTHWAVE HIGHWAY", "طريق النيون السريع") },
            { "endless", ("ENDLESS", "بلا نهاية") },
            { "levels", ("LEVELS", "المراحل") },
            { "shop", ("GARAGE", "المرآب") },
            { "best", ("BEST", "الأفضل") },
            { "coins", ("COINS", "العملات") },
            { "score", ("DISTANCE", "المسافة") },
            { "speed", ("KM/H", "كم/س") },
            { "controls_hint", ("A / D or ARROWS  •  HOLD LEFT / RIGHT TO STEER", "أسهم أو A/D  •  اضغط يسار أو يمين للتوجيه") },
            { "paused", ("PAUSED", "إيقاف مؤقت") },
            { "resume", ("RESUME", "متابعة") },
            { "retry", ("RETRY", "إعادة") },
            { "menu", ("MENU", "القائمة") },
            { "next_level", ("NEXT LEVEL", "المرحلة التالية") },
            { "game_over", ("WIPEOUT!", "خروج عن الطريق!") },
            { "level_complete", ("LEVEL COMPLETE!", "تم اجتياز المرحلة!") },
            { "new_record", ("NEW RECORD!", "رقم قياسي جديد!") },
            { "earned", ("COINS EARNED", "العملات المكتسبة") },
            { "close", ("CLOSE", "إغلاق") },
            { "equip", ("EQUIP", "اختيار") },
            { "equipped", ("EQUIPPED", "مُختار") },
            { "buy", ("BUY", "شراء") },
            { "locked", ("LOCKED", "مغلق") },
            { "level", ("LEVEL", "مرحلة") },
            { "goal", ("GOAL", "الهدف") },
            { "shield", ("SHIELD", "درع الحماية") },
            { "magnet", ("MAGNET", "مغناطيس العملات") },
            { "slowmo", ("SLOW-MO", "تبطيء الزمن") },
            { "sound_on", ("SFX ON", "الصوت يعمل") },
            { "sound_off", ("SFX OFF", "الصوت صامت") },
            { "lang_btn", ("عربي", "EN") },
            { "edge_warn", ("STAY ON ROAD!", "ابقَ على الطريق!") },
            { "shield_saved", ("SHIELD SAVED!", "الدرع أنقذك!") },
            { "pause_btn", ("II", "II") },
        };

        public static string Get(string key)
        {
            if (Strings.TryGetValue(key, out var pair))
                return Format(IsArabic ? pair.ar : pair.en);
            return key;
        }

        public static string Format(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return ArabicShaper.ContainsArabic(raw) ? ArabicShaper.Shape(raw) : raw;
        }

        public static string Raw(string en, string ar)
        {
            return Format(IsArabic ? ar : en);
        }
    }
}
