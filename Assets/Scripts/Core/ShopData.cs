using UnityEngine;

namespace NeonRush3D
{
    public struct CarSkinDef
    {
        public string nameEn;
        public string nameAr;
        public int price;
        public Color bodyColor;
        public Color rimColor;
        public Color topSpecColor;
        public Color taillightColor;
        public Color swatchColor;
    }

    public static class ShopData
    {
        public static readonly CarSkinDef[] Skins = new CarSkinDef[]
        {
            new CarSkinDef
            {
                nameEn = "DELOREAN SYNTH", nameAr = "ديلوريان سينث", price = 0,
                bodyColor = new Color(0.28f, 0.20f, 0.42f),
                rimColor = new Color(1.00f, 0.26f, 0.90f),
                topSpecColor = new Color(0.32f, 0.78f, 0.96f),
                taillightColor = new Color(1.00f, 0.62f, 0.08f),
                swatchColor = new Color(0.88f, 0.38f, 0.95f)
            },
            new CarSkinDef
            {
                nameEn = "CYBER CYAN", nameAr = "سايبر سماوي", price = 40,
                bodyColor = new Color(0.14f, 0.42f, 0.62f),
                rimColor = new Color(0.15f, 0.96f, 1.00f),
                topSpecColor = new Color(0.80f, 1.00f, 1.00f),
                taillightColor = new Color(0.15f, 0.92f, 1.00f),
                swatchColor = new Color(0.12f, 0.90f, 1.00f)
            },
            new CarSkinDef
            {
                nameEn = "OUTRUN GOLD", nameAr = "ذهبي كلاسيكي", price = 80,
                bodyColor = new Color(0.56f, 0.42f, 0.16f),
                rimColor = new Color(1.00f, 0.84f, 0.22f),
                topSpecColor = new Color(1.00f, 0.95f, 0.65f),
                taillightColor = new Color(1.00f, 0.42f, 0.08f),
                swatchColor = new Color(1.00f, 0.80f, 0.20f)
            },
            new CarSkinDef
            {
                nameEn = "CRIMSON DRIFT", nameAr = "انجراف قرمزي", price = 130,
                bodyColor = new Color(0.52f, 0.12f, 0.24f),
                rimColor = new Color(1.00f, 0.22f, 0.38f),
                topSpecColor = new Color(1.00f, 0.68f, 0.45f),
                taillightColor = new Color(1.00f, 0.20f, 0.15f),
                swatchColor = new Color(1.00f, 0.24f, 0.36f)
            },
            new CarSkinDef
            {
                nameEn = "PLASMA VIOLET", nameAr = "بلازما بنفسجي", price = 200,
                bodyColor = new Color(0.32f, 0.14f, 0.58f),
                rimColor = new Color(0.76f, 0.30f, 1.00f),
                topSpecColor = new Color(0.95f, 0.45f, 1.00f),
                taillightColor = new Color(1.00f, 0.22f, 0.88f),
                swatchColor = new Color(0.72f, 0.26f, 1.00f)
            },
            new CarSkinDef
            {
                nameEn = "CHROME GHOST", nameAr = "شبح الكروم", price = 300,
                bodyColor = new Color(0.68f, 0.74f, 0.84f),
                rimColor = new Color(0.45f, 0.96f, 1.00f),
                topSpecColor = new Color(1.00f, 1.00f, 1.00f),
                taillightColor = new Color(1.00f, 0.74f, 0.18f),
                swatchColor = new Color(0.84f, 0.90f, 0.98f)
            },
        };

        public static CarSkinDef Get(int index)
        {
            return Skins[Mathf.Clamp(index, 0, Skins.Length - 1)];
        }
    }
}
