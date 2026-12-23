using UnityEngine;

namespace NeonRush3D
{
    public enum ShopCurrency { Coins = 0, Gems = 1 }

    public struct CarSkinDef
    {
        public string nameEn;
        public string nameAr;
        public int price;
        public ShopCurrency currency;
        public Color bodyColor;
        public Color rimColor;
        public Color topSpecColor;
        public Color taillightColor;
        public Color swatchColor;
    }

    public struct TrailDef
    {
        public string nameEn;
        public string nameAr;
        public int price;
        public ShopCurrency currency;
        public Color headColor;
        public Color tailColor;
        public bool autoCarColor;
        public bool rainbow;
    }

    public struct WorldThemeDef
    {
        public string nameEn;
        public string nameAr;
        public int price;
        public Color skyZenith;
        public Color skyHorizon;
        public Color sunTop;
        public Color sunBottom;
        public Color mountainWire;
        public Color palmWire;
        public Color curbCyan;
        public Color roadWet;
        public Color fogColor;
        public Color swatch;
    }

    public static class ShopData
    {
        public static readonly CarSkinDef[] Skins = new CarSkinDef[]
        {
            new CarSkinDef { nameEn = "DELOREAN SYNTH", nameAr = "ديلوريان سينث", price = 0,   currency = ShopCurrency.Coins, bodyColor = new Color(0.28f,0.20f,0.42f), rimColor = new Color(1.00f,0.26f,0.90f), topSpecColor = new Color(0.32f,0.78f,0.96f), taillightColor = new Color(1.00f,0.62f,0.08f), swatchColor = new Color(0.88f,0.38f,0.95f) },
            new CarSkinDef { nameEn = "CYBER CYAN",     nameAr = "سايبر سماوي",   price = 40,  currency = ShopCurrency.Coins, bodyColor = new Color(0.12f,0.36f,0.56f), rimColor = new Color(0.15f,0.96f,1.00f), topSpecColor = new Color(0.75f,1.00f,1.00f), taillightColor = new Color(0.15f,0.92f,1.00f), swatchColor = new Color(0.12f,0.90f,1.00f) },
            new CarSkinDef { nameEn = "OUTRUN GOLD",    nameAr = "ذهبي كلاسيكي",  price = 80,  currency = ShopCurrency.Coins, bodyColor = new Color(0.48f,0.36f,0.12f), rimColor = new Color(1.00f,0.84f,0.22f), topSpecColor = new Color(1.00f,0.94f,0.60f), taillightColor = new Color(1.00f,0.42f,0.08f), swatchColor = new Color(1.00f,0.80f,0.20f) },
            new CarSkinDef { nameEn = "RETRO CRIMSON",  nameAr = "انجراف قرمزي",  price = 130, currency = ShopCurrency.Coins, bodyColor = new Color(0.48f,0.10f,0.20f), rimColor = new Color(1.00f,0.22f,0.38f), topSpecColor = new Color(1.00f,0.65f,0.45f), taillightColor = new Color(1.00f,0.20f,0.15f), swatchColor = new Color(1.00f,0.24f,0.36f) },
            new CarSkinDef { nameEn = "PLASMA VIOLET",  nameAr = "بلازما بنفسجي", price = 200, currency = ShopCurrency.Coins, bodyColor = new Color(0.28f,0.12f,0.52f), rimColor = new Color(0.76f,0.30f,1.00f), topSpecColor = new Color(0.95f,0.45f,1.00f), taillightColor = new Color(1.00f,0.22f,0.88f), swatchColor = new Color(0.72f,0.26f,1.00f) },
            new CarSkinDef { nameEn = "RAZOR LIME",     nameAr = "ليزر أخضر",     price = 280, currency = ShopCurrency.Coins, bodyColor = new Color(0.10f,0.38f,0.22f), rimColor = new Color(0.25f,1.00f,0.52f), topSpecColor = new Color(0.75f,1.00f,0.45f), taillightColor = new Color(0.35f,1.00f,0.45f), swatchColor = new Color(0.22f,0.96f,0.48f) },
            new CarSkinDef { nameEn = "CHROME GHOST",   nameAr = "شبح الكروم",    price = 380, currency = ShopCurrency.Coins, bodyColor = new Color(0.54f,0.60f,0.72f), rimColor = new Color(0.45f,0.96f,1.00f), topSpecColor = new Color(1.00f,1.00f,1.00f), taillightColor = new Color(1.00f,0.74f,0.18f), swatchColor = new Color(0.84f,0.90f,0.98f) },
            new CarSkinDef { nameEn = "BRUISER",        nameAr = "المحطم",        price = 15,  currency = ShopCurrency.Gems,  bodyColor = new Color(0.24f,0.14f,0.18f), rimColor = new Color(1.00f,0.46f,0.12f), topSpecColor = new Color(1.00f,0.75f,0.35f), taillightColor = new Color(1.00f,0.38f,0.06f), swatchColor = new Color(1.00f,0.48f,0.15f) },
            new CarSkinDef { nameEn = "VIPER",          nameAr = "فايبر",         price = 25,  currency = ShopCurrency.Gems,  bodyColor = new Color(0.08f,0.18f,0.40f), rimColor = new Color(0.00f,1.00f,0.86f), topSpecColor = new Color(0.40f,0.96f,1.00f), taillightColor = new Color(0.05f,0.96f,0.82f), swatchColor = new Color(0.06f,0.96f,0.84f) },
            new CarSkinDef { nameEn = "FORMULA X",      nameAr = "فورمولا إكس",   price = 40,  currency = ShopCurrency.Gems,  bodyColor = new Color(0.52f,0.08f,0.34f), rimColor = new Color(1.00f,0.88f,0.22f), topSpecColor = new Color(1.00f,0.40f,0.88f), taillightColor = new Color(1.00f,0.90f,0.24f), swatchColor = new Color(1.00f,0.28f,0.72f) },
        };

        public static readonly TrailDef[] Trails = new TrailDef[]
        {
            new TrailDef { nameEn = "CAR GLOW", nameAr = "لون السيارة", price = 0,   currency = ShopCurrency.Coins, headColor = new Color(1f,0.62f,0.08f), tailColor = new Color(1f,0.22f,0.04f), autoCarColor = true },
            new TrailDef { nameEn = "ICE",      nameAr = "جليدي",       price = 60,  currency = ShopCurrency.Coins, headColor = new Color(0.85f,0.97f,1f), tailColor = new Color(0.20f,0.60f,1f) },
            new TrailDef { nameEn = "LIME",     nameAr = "ليموني",      price = 100, currency = ShopCurrency.Coins, headColor = new Color(0.80f,1f,0.30f), tailColor = new Color(0.15f,1f,0.42f) },
            new TrailDef { nameEn = "GOLD",     nameAr = "ذهبي",        price = 150, currency = ShopCurrency.Coins, headColor = new Color(1f,0.95f,0.55f), tailColor = new Color(1f,0.56f,0.08f) },
            new TrailDef { nameEn = "CRIMSON",  nameAr = "قرمزي",       price = 220, currency = ShopCurrency.Coins, headColor = new Color(1f,0.42f,0.48f), tailColor = new Color(0.90f,0.05f,0.20f) },
            new TrailDef { nameEn = "RAINBOW",  nameAr = "قوس قزح",     price = 20,  currency = ShopCurrency.Gems,  headColor = Color.white,             tailColor = Color.white, rainbow = true },
        };

        public static readonly WorldThemeDef[] Themes = new WorldThemeDef[]
        {
            new WorldThemeDef { nameEn = "SYNTHWAVE", nameAr = "سينثويف", price = 0,   skyZenith = new Color(0.01f,0.03f,0.16f), skyHorizon = new Color(0.06f,0.22f,0.56f), sunTop = new Color(0.28f,0.98f,1.00f), sunBottom = new Color(0.04f,0.46f,1.00f), mountainWire = new Color(0.08f,0.78f,1.00f), palmWire = new Color(1.00f,0.12f,0.88f), curbCyan = new Color(0.05f,0.86f,1.00f), roadWet = new Color(0.08f,0.22f,0.56f), fogColor = new Color(0.03f,0.11f,0.36f), swatch = new Color(0.12f,0.86f,1.00f) },
            new WorldThemeDef { nameEn = "TOXIC",     nameAr = "سام",     price = 120, skyZenith = new Color(0.01f,0.07f,0.04f), skyHorizon = new Color(0.04f,0.24f,0.14f), sunTop = new Color(0.45f,1.00f,0.52f), sunBottom = new Color(0.08f,0.64f,0.30f), mountainWire = new Color(0.20f,1.00f,0.52f), palmWire = new Color(0.78f,0.35f,1.00f), curbCyan = new Color(0.22f,1.00f,0.54f), roadWet = new Color(0.06f,0.28f,0.16f), fogColor = new Color(0.02f,0.14f,0.09f), swatch = new Color(0.22f,1.00f,0.52f) },
            new WorldThemeDef { nameEn = "SUNSET",    nameAr = "غروب",    price = 160, skyZenith = new Color(0.08f,0.02f,0.10f), skyHorizon = new Color(0.36f,0.10f,0.22f), sunTop = new Color(1.00f,0.86f,0.24f), sunBottom = new Color(1.00f,0.24f,0.48f), mountainWire = new Color(1.00f,0.48f,0.18f), palmWire = new Color(1.00f,0.22f,0.58f), curbCyan = new Color(1.00f,0.52f,0.18f), roadWet = new Color(0.30f,0.10f,0.20f), fogColor = new Color(0.20f,0.06f,0.15f), swatch = new Color(1.00f,0.48f,0.18f) },
            new WorldThemeDef { nameEn = "GLACIER",   nameAr = "جليد",    price = 200, skyZenith = new Color(0.01f,0.05f,0.14f), skyHorizon = new Color(0.10f,0.32f,0.58f), sunTop = new Color(0.90f,0.98f,1.00f), sunBottom = new Color(0.25f,0.72f,1.00f), mountainWire = new Color(0.65f,0.92f,1.00f), palmWire = new Color(0.30f,0.76f,1.00f), curbCyan = new Color(0.75f,0.95f,1.00f), roadWet = new Color(0.12f,0.34f,0.58f), fogColor = new Color(0.06f,0.20f,0.40f), swatch = new Color(0.68f,0.94f,1.00f) },
            new WorldThemeDef { nameEn = "VAPOR",     nameAr = "فيبور",   price = 260, skyZenith = new Color(0.06f,0.02f,0.14f), skyHorizon = new Color(0.24f,0.09f,0.42f), sunTop = new Color(1.00f,0.96f,0.58f), sunBottom = new Color(1.00f,0.44f,0.82f), mountainWire = new Color(0.25f,1.00f,0.88f), palmWire = new Color(1.00f,0.44f,0.82f), curbCyan = new Color(0.25f,1.00f,0.88f), roadWet = new Color(0.22f,0.12f,0.40f), fogColor = new Color(0.14f,0.06f,0.28f), swatch = new Color(1.00f,0.46f,0.82f) },
            new WorldThemeDef { nameEn = "INFERNO",   nameAr = "جحيم",    price = 340, skyZenith = new Color(0.09f,0.01f,0.01f), skyHorizon = new Color(0.36f,0.08f,0.03f), sunTop = new Color(1.00f,0.90f,0.26f), sunBottom = new Color(1.00f,0.22f,0.08f), mountainWire = new Color(1.00f,0.26f,0.12f), palmWire = new Color(1.00f,0.72f,0.16f), curbCyan = new Color(1.00f,0.34f,0.12f), roadWet = new Color(0.32f,0.08f,0.04f), fogColor = new Color(0.20f,0.05f,0.03f), swatch = new Color(1.00f,0.26f,0.12f) },
        };

        public static CarSkinDef Get(int index) => Skins[Mathf.Clamp(index, 0, Skins.Length - 1)];
        public static TrailDef GetTrail(int index) => Trails[Mathf.Clamp(index, 0, Trails.Length - 1)];
        public static WorldThemeDef GetTheme(int index) => Themes[Mathf.Clamp(index, 0, Themes.Length - 1)];
    }
}
