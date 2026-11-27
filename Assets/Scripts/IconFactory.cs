using System.Collections.Generic;
using UnityEngine;

namespace Gossnab
{
    public static class IconFactory
    {
        public const int Size = 96;
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        private static readonly Color32 Ink = new Color32(22, 28, 34, 255);
        private static readonly Color32 Orange = new Color32(255, 165, 48, 255);
        private static readonly Color32 Amber = new Color32(255, 196, 75, 255);
        private static readonly Color32 Cyan = new Color32(85, 205, 255, 255);
        private static readonly Color32 Blue = new Color32(66, 150, 255, 255);
        private static readonly Color32 Green = new Color32(92, 230, 140, 255);
        private static readonly Color32 Red = new Color32(255, 82, 92, 255);
        private static readonly Color32 Gold = new Color32(255, 214, 80, 255);
        private static readonly Color32 Purple = new Color32(195, 140, 255, 255);
        private static readonly Color32 White = new Color32(245, 248, 252, 255);
        private static readonly Color32 Teal = new Color32(80, 220, 205, 255);
        private static readonly Color32 Gray = new Color32(188, 200, 212, 255);

        public static string SectionKey(PackageSection section)
        {
            switch (section)
            {
                case PackageSection.Oversized: return "section_oversized";
                case PackageSection.Small: return "section_small";
                case PackageSection.Premium: return "section_premium";
                default: return "section_medium";
            }
        }

        public static string TraitKey(CargoTrait trait)
        {
            switch (trait)
            {
                case CargoTrait.Heavy: return "trait_heavy";
                case CargoTrait.Glass: return "trait_glass";
                case CargoTrait.Fragile: return "trait_fragile";
                case CargoTrait.Radioactive: return "trait_radioactive";
                case CargoTrait.Contraband: return "trait_contraband";
                case CargoTrait.Premium: return "trait_premium";
                case CargoTrait.Valuable: return "trait_valuable";
                default: return "trait_normal";
            }
        }

        public static string ExtraKey(string text)
        {
            switch (text)
            {
                case "ВЕРХ": return "extra_top";
                case "ХОЛОД": return "extra_cold";
                case "ЦЕННОЕ": return "extra_valuable";
                default: return "extra_fragile";
            }
        }

        public static string ShopKey(string id)
        {
            switch (id)
            {
                case "rohlja": return "shop_rohlja";
                case "forklift": return "shop_forklift";
                case "forklift_upgrade": return "shop_forklift_upgrade";
                case "scanner": return "shop_scanner";
                case "autoscanner": return "shop_autoscanner";
                case "treatment": return "shop_treatment";
                case "koly_upgrade": return "shop_koly_upgrade";
                case "journal": return "shop_journal";
                case "pvz_camera": return "shop_pvz_camera";
                case "pvz_fitting": return "shop_pvz_fitting";
                case "energy": return "shop_energy";
                case "hazmat": return "shop_hazmat";
                case "cart": return "shop_cart";
                case "sneakers": return "shop_sneakers";
                case "pills": return "shop_pills";
                case "ladder": return "shop_ladder";
                case "vest": return "shop_vest";
                case "cap": return "shop_cap";
                case "detector": return "shop_detector";
                case "phone": return "shop_phone";
                case "tablet": return "shop_tablet";
                default: return "shop_colleague";
            }
        }

        public static Texture2D GetTexture(string key)
        {
            Texture2D tex;
            if (Textures.TryGetValue(key, out tex) && tex != null) return tex;
            tex = Generate(key);
            Textures[key] = tex;
            return tex;
        }

        public static Sprite GetSprite(string key)
        {
            Sprite sprite;
            if (Sprites.TryGetValue(key, out sprite) && sprite != null) return sprite;
            var tex = GetTexture(key);
            sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "ICON_" + key;
            Sprites[key] = sprite;
            return sprite;
        }

        private static Texture2D Generate(string key)
        {
            var p = new Painter();
            switch (key)
            {
                case "section_oversized": DrawSection(p, Orange, true); break;
                case "section_medium": DrawSection(p, Green, false); break;
                case "section_small": DrawSection(p, Blue, false); break;
                case "section_premium": DrawStar(p, 48, 48, 36, Gold); break;
                case "trait_normal": DrawCheck(p); break;
                case "trait_heavy": DrawHeavy(p); break;
                case "trait_glass": DrawGlass(p); break;
                case "trait_fragile": DrawFragile(p); break;
                case "trait_radioactive": DrawRadioactive(p); break;
                case "trait_contraband": DrawContraband(p); break;
                case "trait_premium": DrawStar(p, 48, 48, 36, Gold); break;
                case "trait_valuable": DrawDiamond(p); break;
                case "extra_top": DrawTop(p); break;
                case "extra_cold": DrawSnowflake(p); break;
                case "extra_valuable": DrawDiamond(p); break;
                case "extra_fragile": DrawFragile(p); break;
                case "shop_rohlja": DrawPalletTruck(p); break;
                case "shop_forklift": DrawForklift(p); break;
                case "shop_forklift_upgrade": DrawForkliftUpgrade(p); break;
                case "shop_scanner": DrawScanner(p); break;
                case "shop_autoscanner": DrawAutoScanner(p); break;
                case "shop_treatment": DrawTreatment(p); break;
                case "shop_koly_upgrade": DrawKolyUpgrade(p); break;
                case "shop_journal": DrawJournal(p); break;
                case "shop_pvz_camera": DrawSecurityCamera(p); break;
                case "shop_pvz_fitting": DrawFitting(p); break;
                case "shop_energy": DrawEnergy(p); break;
                case "security_camera": DrawSecurityCamera(p); break;
                case "shop_hazmat": DrawHazmat(p); break;
                case "shop_cart": DrawCart(p); break;
                case "shop_sneakers": DrawSneaker(p); break;
                case "shop_pills": DrawPills(p); break;
                case "shop_ladder": DrawLadder(p); break;
                case "shop_vest": DrawVest(p); break;
                case "shop_cap": DrawCap(p); break;
                case "shop_detector": DrawDetector(p); break;
                case "shop_phone": DrawPhone(p); break;
                case "shop_tablet": DrawTablet(p); break;
                case "flag_ru": DrawFlagRu(p); break;
                case "flag_uk": DrawFlagUk(p); break;
                case "shop_colleague": DrawSleeper(p); break;
                default: DrawCheck(p); break;
            }
            return p.ToTexture(key);
        }

        private static void DrawSection(Painter p, Color32 color, bool large)
        {
            int size = large ? 54 : 38;
            int x = (Size - size) / 2;
            int y = (Size - size) / 2 - 2;
            p.FillRect(x - 3, y - 3, size + 6, size + 6, Ink);
            p.FillRect(x, y, size, size, color);
            p.FillRect(x + size / 4, y + size / 2, size / 2, size / 3, new Color32(255, 255, 255, 60));
            p.Line(x, y, x + size, y + size, 3, Ink);
            p.Line(x, y + size, x + size, y, 3, Ink);
            if (large)
            {
                p.Line(x + size + 3, 26, x + size + 20, 10, 5, Orange);
                p.Line(x + size + 20, 10, x + size + 20, 24, 5, Orange);
                p.Line(x - 3, 70, x - 20, 86, 5, Orange);
                p.Line(x - 20, 86, x - 20, 72, 5, Orange);
            }
        }

        private static void DrawCheck(Painter p)
        {
            p.Circle(48, 48, 36, Ink);
            p.Circle(48, 48, 31, Green);
            p.Line(27, 48, 42, 32, 8, White);
            p.Line(42, 32, 70, 64, 8, White);
        }

        private static void DrawHeavy(Painter p)
        {
            p.Line(24, 48, 72, 48, 12, Ink);
            p.Line(25, 48, 71, 48, 6, Orange);
            p.FillRect(13, 25, 13, 46, Ink);
            p.FillRect(16, 28, 7, 40, Orange);
            p.FillRect(70, 25, 13, 46, Ink);
            p.FillRect(73, 28, 7, 40, Orange);
            p.FillRect(35, 62, 26, 8, Amber);
        }

        private static void DrawGlass(Painter p)
        {
            p.Triangle(25, 78, 71, 78, 48, 42, Ink);
            p.Triangle(29, 75, 67, 75, 48, 46, Cyan);
            p.FillRect(44, 21, 8, 23, Ink);
            p.FillRect(33, 16, 30, 7, Ink);
            p.FillRect(35, 18, 26, 4, Cyan);
            p.Line(31, 72, 48, 56, 3, White);
        }

        private static void DrawFragile(Painter p)
        {
            p.FillRect(20, 25, 56, 49, Ink);
            p.FillRect(24, 29, 48, 41, Amber);
            p.Line(48, 20, 40, 38, 5, Red);
            p.Line(40, 38, 55, 47, 5, Red);
            p.Line(55, 47, 43, 61, 5, Red);
            p.Line(43, 61, 50, 78, 5, Red);
            p.FillRect(20, 65, 56, 7, Ink);
        }

        private static void DrawRadioactive(Painter p)
        {
            p.Circle(48, 48, 38, Ink);
            p.Circle(48, 48, 33, new Color32(38, 48, 34, 255));
            Vector2[] dirs = { new Vector2(0, 1), new Vector2(-0.866f, -0.5f), new Vector2(0.866f, -0.5f) };
            for (int i = 0; i < 3; i++)
            {
                p.Circle(48 + Mathf.RoundToInt(dirs[i].x * 20f), 48 + Mathf.RoundToInt(dirs[i].y * 20f), 13, Green);
            }
            p.Circle(48, 48, 8, new Color32(38, 48, 34, 255));
            p.Disc(48, 48, 3, Green);
        }

        private static void DrawContraband(Painter p)
        {
            p.Circle(48, 56, 30, Ink);
            p.FillRect(30, 22, 36, 19, Ink);
            p.Circle(48, 58, 25, Red);
            p.FillRect(34, 26, 28, 15, Red);
            p.Circle(37, 62, 7, Ink);
            p.Circle(59, 62, 7, Ink);
            p.Triangle(48, 54, 43, 44, 53, 44, Ink);
            p.FillRect(42, 27, 12, 4, Ink);
        }

        private static void DrawStar(Painter p, int cx, int cy, int radius, Color32 color)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = -Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? radius : radius * 0.45f;
                points[i] = new Vector2(cx + Mathf.Cos(angle) * r, cy + Mathf.Sin(angle) * r);
            }
            Vector2 center = new Vector2(cx, cy);
            for (int i = 0; i < 10; i++)
            {
                p.Triangle(center, points[i], points[(i + 1) % 10], Ink);
            }
            for (int i = 0; i < 10; i++)
            {
                p.Triangle(center, Vector2.Lerp(center, points[i], 0.88f),
                    Vector2.Lerp(center, points[(i + 1) % 10], 0.88f), color);
            }
            p.Circle(cx, cy, 7, Ink);
            p.Circle(cx, cy, 4, new Color32(255, 246, 180, 255));
        }

        private static void DrawTop(Painter p)
        {
            p.FillRect(16, 44, 64, 26, Ink);
            p.FillRect(20, 48, 56, 18, Blue);
            p.FillRect(38, 16, 20, 32, Ink);
            p.FillRect(42, 19, 12, 30, Cyan);
            p.Triangle(28, 46, 68, 46, 48, 70, Ink);
            p.Triangle(33, 44, 63, 44, 48, 62, Cyan);
        }

        private static void DrawSnowflake(Painter p)
        {
            p.Circle(48, 48, 33, new Color32(20, 45, 62, 255));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                int dx = Mathf.RoundToInt(Mathf.Cos(a) * 30);
                int dy = Mathf.RoundToInt(Mathf.Sin(a) * 30);
                p.Line(48 - dx, 48 - dy, 48 + dx, 48 + dy, 5, Cyan);
                p.Line(48 + dx, 48 + dy, 48 + dx - Mathf.RoundToInt(Mathf.Cos(a + 0.7f) * 11),
                    48 + dy - Mathf.RoundToInt(Mathf.Sin(a + 0.7f) * 11), 4, Cyan);
                p.Line(48 + dx, 48 + dy, 48 + dx - Mathf.RoundToInt(Mathf.Cos(a - 0.7f) * 11),
                    48 + dy - Mathf.RoundToInt(Mathf.Sin(a - 0.7f) * 11), 4, Cyan);
            }
            p.Circle(48, 48, 7, White);
        }

        private static void DrawDiamond(Painter p)
        {
            p.Triangle(48, 12, 12, 40, 84, 40, Ink);
            p.Triangle(48, 16, 18, 38, 78, 38, Purple);
            p.Triangle(18, 42, 78, 42, 48, 84, Ink);
            p.Triangle(23, 44, 73, 44, 48, 77, new Color32(150, 85, 230, 255));
            p.Line(18, 40, 48, 84, 3, White);
            p.Line(78, 40, 48, 84, 3, White);
        }

        private static void DrawPalletTruck(Painter p)
        {
            p.Line(28, 74, 28, 28, 8, Ink);
            p.Line(28, 28, 53, 28, 8, Ink);
            p.Line(50, 32, 50, 17, 7, Gold);
            p.FillRect(49, 48, 42, 9, Ink);
            p.FillRect(52, 50, 36, 5, Gold);
            p.Circle(26, 77, 11, Ink);
            p.Circle(26, 77, 6, Gold);
            p.Circle(82, 77, 9, Ink);
            p.Circle(82, 77, 5, Gold);
            p.FillRect(42, 60, 6, 18, Ink);
        }

        private static void DrawHazmat(Painter p)
        {
            p.Circle(48, 53, 34, Ink);
            p.Circle(48, 53, 29, Green);
            p.Circle(48, 58, 17, new Color32(26, 39, 30, 255));
            p.Circle(48, 58, 12, new Color32(95, 195, 220, 255));
            p.Circle(27, 38, 11, Ink);
            p.Circle(27, 38, 7, new Color32(120, 210, 120, 255));
            p.Circle(69, 38, 11, Ink);
            p.Circle(69, 38, 7, new Color32(120, 210, 120, 255));
            p.Line(31, 26, 65, 26, 4, Green);
        }

        private static void DrawSneaker(Painter p)
        {
            p.FillRect(14, 28, 68, 18, Ink);
            p.FillRect(17, 30, 62, 8, White);
            p.FillRect(18, 43, 33, 20, Ink);
            p.FillRect(21, 46, 27, 14, Blue);
            p.FillRect(47, 50, 25, 11, Ink);
            p.FillRect(49, 52, 21, 7, Cyan);
            p.Line(24, 68, 43, 46, 7, Ink);
            p.Line(27, 66, 45, 47, 3, White);
            p.Line(47, 47, 66, 47, 5, Ink);
            p.Line(18, 73, 82, 73, 5, Ink);
        }

        private static void DrawCart(Painter p)
        {            p.Line(21, 72, 31, 72, 6, Ink);
            p.Line(31, 72, 38, 32, 6, Ink);
            p.Line(70, 28, 70, 58, 7, Ink);
            p.Line(33, 34, 78, 34, 6, Ink);
            p.FillRect(37, 38, 35, 22, Ink);
            p.FillRect(40, 41, 29, 16, Blue);
            p.Circle(43, 72, 9, Ink);
            p.Circle(43, 72, 5, Gray);
            p.Circle(72, 72, 9, Ink);
            p.Circle(72, 72, 5, Gray);
            p.Line(48, 45, 48, 54, 3, White);
        }

        private static void DrawJournal(Painter p)
        {
            p.FillRect(20, 16, 56, 68, Ink);
            p.FillRect(24, 20, 48, 60, new Color32(235, 228, 204, 255));
            p.FillRect(30, 28, 34, 5, new Color32(70, 82, 95, 255));
            p.FillRect(30, 40, 28, 4, new Color32(110, 120, 130, 255));
            p.FillRect(30, 49, 32, 4, new Color32(110, 120, 130, 255));
            p.FillRect(30, 58, 22, 4, new Color32(110, 120, 130, 255));
            p.FillRect(14, 20, 8, 60, new Color32(170, 60, 65, 255));
        }

        private static void DrawKolyUpgrade(Painter p)
        {
            DrawSleeper(p);
            p.FillRect(56, 10, 26, 20, Green);
            p.FillRect(65, 5, 8, 12, Green);
            p.Circle(69, 20, 5, White);
        }

        private static void DrawFitting(Painter p)
        {
            p.FillRect(18, 20, 60, 62, Ink);
            p.FillRect(23, 25, 22, 52, Purple);
            p.FillRect(50, 25, 22, 52, Purple);
            p.FillRect(46, 20, 4, 62, new Color32(55, 35, 70, 255));
            p.Line(28, 30, 40, 30, 3, White);
            p.Line(55, 30, 67, 30, 3, White);
            p.FillRect(18, 82, 60, 5, Cyan);
        }

        private static void DrawForkliftUpgrade(Painter p)        {
            DrawForklift(p);
            p.Line(62, 14, 76, 28, 6, Green);
            p.Line(76, 28, 64, 28, 5, Green);
            p.Line(64, 28, 64, 16, 5, Green);
        }

        private static void DrawScanner(Painter p)
        {
            p.CircleOutline(48, 58, 24, 7, Ink);
            p.CircleOutline(48, 58, 22, 4, Cyan);
            p.Circle(48, 58, 8, Ink);
            p.Circle(48, 58, 5, White);
            p.Line(48, 30, 48, 18, 4, Cyan);
            p.Line(48, 18, 34, 18, 4, Cyan);
            p.Line(48, 18, 62, 18, 4, Cyan);
            p.FillRect(34, 82, 28, 5, Cyan);
        }

        private static void DrawAutoScanner(Painter p)
        {
            DrawScanner(p);
            p.FillRect(60, 14, 14, 20, Gold);
            p.Triangle(60, 34, 80, 34, 70, 48, Gold);
            p.FillRect(66, 12, 3, 10, White);
        }

        private static void DrawTreatment(Painter p)
        {
            p.FillRect(18, 36, 60, 28, Ink);
            p.FillRect(22, 40, 52, 20, Green);
            p.FillRect(42, 22, 12, 56, White);
            p.FillRect(26, 44, 44, 12, White);
            p.Line(16, 24, 80, 80, 4, new Color32(80, 230, 140, 180));
        }

        private static void DrawForklift(Painter p)
        {
            p.FillRect(16, 30, 40, 24, Ink);
            p.FillRect(20, 34, 32, 16, Orange);
            p.FillRect(66, 16, 7, 50, Ink);
            p.FillRect(68, 20, 3, 42, Gray);
            p.FillRect(52, 62, 24, 8, Ink);
            p.FillRect(55, 64, 19, 4, Gray);
            p.FillRect(20, 68, 18, 7, Ink);
            p.Circle(26, 76, 9, Ink);
            p.Circle(26, 76, 5, Gray);
            p.Circle(66, 76, 9, Ink);
            p.Circle(66, 76, 5, Gray);
            p.FillRect(28, 20, 16, 12, new Color32(255, 196, 75, 255));
        }

        private static void DrawEnergy(Painter p)
        {
            p.FillRect(28, 18, 40, 62, Ink);
            p.FillRect(33, 23, 30, 52, Orange);
            p.FillRect(39, 11, 18, 9, Ink);
            p.FillRect(42, 13, 12, 4, Gray);
            p.FillRect(44, 30, 8, 18, White);
            p.Triangle(44, 48, 60, 34, 50, 52, White);
            p.FillRect(50, 50, 7, 12, White);
            p.FillRect(44, 72, 8, 3, new Color32(90, 40, 10, 255));
        }

        private static void DrawSecurityCamera(Painter p)
        {
            p.FillRect(18, 14, 24, 8, Ink);
            p.FillRect(27, 21, 7, 15, Ink);
            p.FillRect(30, 32, 36, 26, Ink);
            p.FillRect(34, 36, 28, 18, new Color32(90, 108, 122, 255));
            p.Circle(62, 45, 8, Ink);
            p.Circle(63, 45, 5, Cyan);
            p.Circle(63, 45, 2, White);
            p.FillRect(36, 61, 22, 5, Ink);
            p.Circle(24, 19, 4, Red);
            p.Line(38, 67, 34, 82, 4, Ink);
            p.Line(22, 82, 38, 82, 4, Ink);
        }

        private static void DrawPills(Painter p)
        {            p.Line(22, 22, 74, 74, 34, Ink);
            p.Line(22, 22, 74, 74, 27, White);
            p.Line(22, 22, 48, 48, 27, Red);
            p.Circle(48, 48, 6, new Color32(225, 228, 235, 255));
            p.Line(29, 27, 40, 38, 4, new Color32(255, 255, 255, 130));
        }

        private static void DrawLadder(Painter p)
        {
            p.Line(29, 76, 29, 20, 7, Ink);
            p.Line(67, 76, 67, 20, 7, Ink);
            p.Line(30, 76, 30, 20, 3, Gold);
            p.Line(66, 76, 66, 20, 3, Gold);
            for (int y = 27; y <= 69; y += 14)
            {
                p.Line(27, y, 69, y, 8, Ink);
                p.Line(30, y, 66, y, 4, Gold);
            }
        }

        private static void DrawVest(Painter p)
        {
            p.Triangle(22, 82, 34, 82, 40, 54, Ink);
            p.Triangle(74, 82, 62, 82, 56, 54, Ink);
            p.FillRect(32, 26, 32, 56, Ink);
            p.FillRect(36, 30, 24, 50, Blue);
            p.Triangle(41, 82, 55, 82, 48, 61, new Color32(25, 45, 68, 255));
            p.Line(41, 36, 38, 72, 4, White);
            p.Line(55, 36, 58, 72, 4, White);
        }

        private static void DrawCap(Painter p)
        {
            p.Circle(45, 54, 29, Ink);
            p.FillRect(25, 26, 68, 16, Ink);
            p.Circle(45, 56, 24, Gold);
            p.FillRect(26, 42, 48, 8, new Color32(225, 180, 50, 255));
            p.FillRect(68, 50, 24, 7, new Color32(225, 180, 50, 255));
            p.FillRect(44, 28, 5, 26, new Color32(250, 225, 120, 255));
        }

        private static void DrawDetector(Painter p)
        {
            p.Circle(48, 62, 30, Ink);
            p.Circle(48, 62, 25, new Color32(37, 52, 62, 255));
            p.CircleOutline(48, 62, 19, 3, Cyan);
            p.CircleOutline(48, 62, 12, 3, Cyan);
            p.Circle(48, 62, 4, Cyan);
            p.Line(22, 22, 76, 82, 8, Ink);
            p.Line(22, 22, 76, 82, 4, Red);
            p.FillRect(34, 13, 28, 8, Ink);
            p.FillRect(37, 15, 22, 4, Red);
        }

        private static void DrawPhone(Painter p)
        {            p.FillRect(28, 12, 40, 72, Ink);
            p.FillRect(32, 17, 32, 62, Teal);
            p.FillRect(36, 24, 24, 44, new Color32(18, 48, 55, 255));
            p.Circle(48, 77, 4, new Color32(20, 30, 35, 255));
            p.FillRect(42, 72, 12, 3, new Color32(190, 255, 245, 255));
            p.Line(42, 32, 53, 44, 3, Teal);
        }

        private static void DrawTablet(Painter p)
        {
            p.FillRect(16, 16, 64, 64, Ink);
            p.FillRect(21, 21, 54, 54, new Color32(215, 232, 255, 255));
            p.FillRect(27, 27, 42, 6, new Color32(60, 105, 190, 255));
            p.FillRect(27, 40, 18, 11, Blue);
            p.FillRect(50, 40, 18, 11, Blue);
            p.FillRect(27, 56, 18, 10, Teal);
            p.FillRect(50, 56, 18, 10, Teal);
            p.Line(27, 38, 69, 38, 2, new Color32(120, 145, 180, 255));
            p.FillRect(45, 83, 18, 4, Ink);
        }

        private static void DrawFlagRu(Painter p)
        {
            p.FillRect(12, 18, 72, 60, Ink);
            p.FillRect(14, 20, 68, 18, White);
            p.FillRect(14, 39, 68, 18, new Color32(30, 80, 190, 255));
            p.FillRect(14, 58, 68, 18, new Color32(210, 35, 45, 255));
        }

        private static void DrawFlagUk(Painter p)
        {
            p.FillRect(12, 18, 72, 60, new Color32(18, 48, 125, 255));
            p.Line(14, 20, 82, 76, 10, White);
            p.Line(82, 20, 14, 76, 10, White);
            p.Line(14, 20, 82, 76, 4, new Color32(210, 35, 45, 255));
            p.Line(82, 20, 14, 76, 4, new Color32(210, 35, 45, 255));
            p.FillRect(44, 20, 8, 56, White);
            p.FillRect(14, 44, 68, 8, White);
            p.FillRect(46, 20, 4, 56, new Color32(210, 35, 45, 255));
            p.FillRect(14, 46, 68, 4, new Color32(210, 35, 45, 255));
        }

        private static void DrawSleeper(Painter p)
        {
            p.Circle(39, 48, 25, Ink);
            p.Circle(39, 48, 21, Purple);
            p.FillRect(16, 33, 46, 12, Purple);
            p.Line(31, 49, 39, 49, 3, Ink);
            p.Line(46, 49, 54, 49, 3, Ink);
            p.Line(38, 40, 46, 40, 3, Ink);
            p.Circle(70, 62, 10, new Color32(235, 240, 255, 120));
            p.Circle(78, 74, 7, new Color32(235, 240, 255, 100));
            p.Circle(84, 84, 4, new Color32(235, 240, 255, 80));
            p.FillRect(20, 30, 30, 4, new Color32(60, 35, 85, 255));
        }

        private class Painter
        {
            private readonly Color32[] _pixels = new Color32[Size * Size];

            public Painter()
            {
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = new Color32(0, 0, 0, 0);
            }

            private void Set(int x, int y, Color32 c)
            {
                if (x < 0 || y < 0 || x >= Size || y >= Size) return;
                int index = y * Size + x;
                if (c.a >= 250)
                {
                    _pixels[index] = c;
                }
                else if (c.a > 0)
                {
                    var old = _pixels[index];
                    float a = c.a / 255f;
                    byte r = (byte)Mathf.Lerp(old.r, c.r, a);
                    byte g = (byte)Mathf.Lerp(old.g, c.g, a);
                    byte b = (byte)Mathf.Lerp(old.b, c.b, a);
                    _pixels[index] = new Color32(r, g, b, (byte)Mathf.Max(old.a, c.a));
                }
            }

            public void FillRect(int x, int y, int w, int h, Color32 c)
            {
                for (int yy = y; yy < y + h; yy++)
                {
                    for (int xx = x; xx < x + w; xx++) Set(xx, yy, c);
                }
            }

            public void Disc(int cx, int cy, int r, Color32 c)
            {
                for (int yy = -r; yy <= r; yy++)
                {
                    for (int xx = -r; xx <= r; xx++)
                    {
                        if (xx * xx + yy * yy <= r * r) Set(cx + xx, cy + yy, c);
                    }
                }
            }

            public void Circle(int cx, int cy, int radius, Color32 color)
            {
                Disc(cx, cy, radius, color);
            }

            public void CircleOutline(int cx, int cy, int radius, int thickness, Color32 color)
            {
                Disc(cx, cy, radius, color);
                if (radius - thickness > 0) Disc(cx, cy, radius - thickness, new Color32(0, 0, 0, 0));
                for (int yy = -radius; yy <= radius; yy++)
                {
                    for (int xx = -radius; xx <= radius; xx++)
                    {
                        int d2 = xx * xx + yy * yy;
                        if (d2 <= radius * radius && d2 > (radius - thickness) * (radius - thickness))
                        {
                            Set(cx + xx, cy + yy, color);
                        }
                    }
                }
            }

            public void Line(int x0, int y0, int x1, int y1, int thickness, Color32 color)
            {
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                if (steps == 0) { Disc(x0, y0, thickness / 2, color); return; }
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                    Disc(x, y, Mathf.Max(1, thickness / 2), color);
                }
            }

            public void Triangle(float ax, float ay, float bx, float by, float cx, float cy, Color32 color)
            {
                Triangle(new Vector2(ax, ay), new Vector2(bx, by), new Vector2(cx, cy), color);
            }

            public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color32 color)
            {                int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
                int maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
                int maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        Vector2 pt = new Vector2(x, y);
                        if (PointInTriangle(pt, a, b, c)) Set(x, y, color);
                    }
                }
            }

            private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
            {
                float d1 = Sign(p, a, b);
                float d2 = Sign(p, b, c);
                float d3 = Sign(p, c, a);
                bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
                bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
                return !(hasNeg && hasPos);
            }

            private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
            {
                return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
            }

            public Texture2D ToTexture(string key)
            {
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                tex.name = "ICON_" + key;
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(_pixels);
                tex.Apply(false, false);
                return tex;
            }
        }
    }
}
