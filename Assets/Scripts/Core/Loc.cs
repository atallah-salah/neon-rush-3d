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
                    if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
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
            { "race", ("RACE 4P", "سباق 4") },
            { "online", ("ONLINE", "أونلاين") },
            { "shop", ("GARAGE", "المرآب") },
            { "tutorial", ("HOW TO PLAY", "طريقة اللعب") },
            { "about", ("ABOUT", "حول") },
            { "best", ("BEST", "الأفضل") },
            { "coins", ("COINS", "العملات") },
            { "gems", ("GEMS", "الجواهر") },
            { "score", ("DISTANCE", "المسافة") },
            { "speed", ("KM/H", "كم/س") },
            { "lives", ("LIVES", "المحاولات") },
            { "controls_hint", ("A / D or ARROWS  •  HOLD LEFT / RIGHT TO STEER", "أسهم أو A/D  •  اضغط يسار أو يمين للتوجيه") },
            { "paused", ("PAUSED", "إيقاف مؤقت") },
            { "resume", ("RESUME", "متابعة") },
            { "retry", ("RETRY", "إعادة") },
            { "menu", ("MENU", "القائمة") },
            { "next_level", ("NEXT LEVEL", "المرحلة التالية") },
            { "game_over", ("WIPEOUT!", "خروج عن الطريق!") },
            { "level_complete", ("LEVEL COMPLETE!", "تم اجتياز المرحلة!") },
            { "race_complete", ("RACE FINISHED!", "انتهى السباق!") },
            { "new_record", ("NEW RECORD!", "رقم قياسي جديد!") },
            { "earned", ("COINS EARNED", "العملات المكتسبة") },
            { "close", ("CLOSE", "إغلاق") },
            { "equip", ("EQUIP", "اختيار") },
            { "equipped", ("EQUIPPED", "مُختار") },
            { "locked", ("LOCKED", "مغلق") },
            { "level", ("LEVEL", "مرحلة") },
            { "shield", ("SHIELD", "درع الحماية") },
            { "magnet", ("MAGNET", "مغناطيس العملات") },
            { "double", ("2X SCORE", "مضاعفة النقاط") },
            { "slowmo", ("SLOW-MO", "تبطيء الزمن") },
            { "sound_on", ("SFX ON", "الصوت يعمل") },
            { "sound_off", ("SFX OFF", "الصوت صامت") },
            { "lang_btn", ("عربي", "EN") },
            { "shield_saved", ("SHIELD SAVED!", "الدرع أنقذك!") },
            { "respawn", ("LIFE LOST! STAY ON ROAD!", "فقدت محاولة! ابقَ على الطريق!") },
            { "edge_combo", ("EDGE DRIFT", "انجراف الحافة") },
            { "tab_cars", ("CARS", "السيارات") },
            { "tab_trails", ("TRAILS", "المسارات") },
            { "tab_themes", ("THEMES", "الأجواء") },
            { "pat_slalom", ("SLALOM AHEAD", "تعرجات قادمة") },
            { "pat_narrow", ("NARROW ROAD", "طريق ضيق") },
            { "pat_quake", ("EARTHQUAKE!", "زلزال!") },
            { "pat_rain", ("NEON RAIN", "مطر النيون") },
            { "pat_wind", ("STORM WIND", "رياح عاصفة") },
            { "pat_glitch", ("SYSTEM GLITCH", "خلل رقمي") },
            { "ghost_active", ("GHOST ACTIVE", "شبح رقمك القياسي") },
            { "online_title", ("ONLINE MULTIPLAYER", "اللعب أونلاين") },
            { "quick_match", ("QUICK MATCH", "مباراة سريعة") },
            { "create_room", ("CREATE ROOM", "إنشاء غرفة") },
            { "join_room", ("JOIN CODE", "دخول بكود") },
            { "start_race", ("START RACE", "ابدأ السباق") },
            { "copy_code", ("COPY CODE", "نسخ الكود") },
            { "add_bot", ("+ FILL BOTS", "+ إضافة بوتات") },
            { "leave_room", ("LEAVE", "مغادرة") },
            { "pos_1", ("1ST", "الأول") },
            { "pos_2", ("2ND", "الثاني") },
            { "pos_3", ("3RD", "الثالث") },
            { "pos_4", ("4TH", "الرابع") },
            { "tut_body", ("• Hold LEFT / RIGHT (or A / D / Arrows) to steer on the curving highway.\n• You have 3 LIVES — stay inside the glowing cyan curbs!\n• Drift close to the edge for x2-x4 EDGE COMBO bonus points.\n• Collect Coins, Shields, Magnets, 2x Score & Slow-Mo pickups.", "• اضغط يسار أو يمين (أو الأسهم / A و D) للتوجيه على الطريق.\n• لديك 3 محاولات — ابقَ داخل الحواف السماوية المضيئة!\n• الاقتراب من الحافة يمنحك نقاط كومبو إضافية.\n• اجمع العملات والدرع والمغناطيس ومضاعف النقاط.") },
            { "about_body", ("NEON RUSH 3D v2.0\nSynthwave 3D Highway Edition by Atallah Games.\nModes: Endless + Holographic Ghost, 10 Levels (5 goal types),\n4-Car Bot Race, and Photon Realtime Online Lobby.\nGarage: 10 Skins, 6 3D Neon Trails, 6 Synthwave World Themes.", "نيون راش 3D الإصدار 2.0\nإصدار الطريق السريع ثلاثي الأبعاد من ألعاب عطاالله.\nالأوضاع: بلا نهاية مع شبح رقمك القياسي، 10 مراحل،\nسباق ضد 3 بوتات، واللعب أونلاين.\nالمرآب: 10 سيارات، 6 مسارات نيون، و6 أجواء سينثويف.") },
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

        public static string Raw(string en, string ar) => Format(IsArabic ? ar : en);
    }
}
