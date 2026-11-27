using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gossnab
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    public enum PackageSection
    {
        Oversized,
        Medium,
        Small,
        Premium
    }

    public enum CargoTrait
    {
        Normal,
        Heavy,
        Glass,
        Fragile,
        Radioactive,
        Contraband,
        Premium,
        Valuable
    }

    public class PackageInfo
    {
        public int Number;
        public string RackCode;
        public PackageSection Section;
        public CargoTrait Trait;
        public CargoTrait SecondaryTrait = CargoTrait.Normal;
        public float Weight;
        public string Content;
        public List<string> ExtraStickers = new List<string>();
        public bool Damaged;
        public bool IsPremiumTarget;
        public int ValuableReward;

        public bool HasSecondaryTrait { get { return SecondaryTrait != CargoTrait.Normal; } }

        public bool HasTrait(CargoTrait trait)
        {
            return Trait == trait || SecondaryTrait == trait;
        }

        public string SecondaryTraitName
        {
            get { return Loc.T(TraitNameOf(SecondaryTrait)); }
        }

        public Color SecondaryTraitColor
        {
            get { return TraitColorOf(SecondaryTrait); }
        }

        public string TraitNameFull
        {
            get
            {
                return HasSecondaryTrait ? TraitName + " + " + SecondaryTraitName : TraitName;
            }
        }

        private static string TraitNameOf(CargoTrait trait)
        {
            switch (trait)
            {
                case CargoTrait.Heavy: return "ТЯЖЁЛЫЙ";
                case CargoTrait.Glass: return "СТЕКЛО";
                case CargoTrait.Fragile: return "ХРУПКИЙ";
                case CargoTrait.Radioactive: return "РАДИАЦИЯ";
                case CargoTrait.Contraband: return "ОПАСНЫЙ";
                case CargoTrait.Premium: return "ПРЕМИУМ";
                case CargoTrait.Valuable: return "ЦЕННАЯ";
                default: return "ОБЫЧНЫЙ";
            }
        }

        private static Color TraitColorOf(CargoTrait trait)
        {
            switch (trait)
            {
                case CargoTrait.Heavy: return new Color(1f, 0.6f, 0.2f);
                case CargoTrait.Glass: return new Color(0.45f, 0.85f, 1f);
                case CargoTrait.Fragile: return new Color(1f, 0.75f, 0.35f);
                case CargoTrait.Radioactive: return new Color(0.55f, 1f, 0.3f);
                case CargoTrait.Contraband: return new Color(1f, 0.28f, 0.32f);
                case CargoTrait.Premium: return new Color(1f, 0.84f, 0.25f);
                case CargoTrait.Valuable: return new Color(0.35f, 0.95f, 0.78f);
                default: return new Color(0.75f, 0.8f, 0.85f);
            }
        }

        public string SectionName
        {
            get
            {
                switch (Section)
                {
                    case PackageSection.Oversized: return Loc.T("КРУПНОГАБАРИТ");
                    case PackageSection.Small: return Loc.T("МАЛЫЙ ГРУЗ");
                    case PackageSection.Premium: return Loc.T("ПРЕМИУМ");
                    default: return Loc.T("СРЕДНИЙ ГРУЗ");
                }
            }
        }

        public string SectionLetter
        {
            get
            {
                switch (Section)
                {
                    case PackageSection.Oversized: return "A";
                    case PackageSection.Small: return "C";
                    case PackageSection.Premium: return "P";
                    default: return "B";
                }
            }
        }

        public string TraitName
        {
            get
            {
                switch (Trait)
                {
                    case CargoTrait.Heavy: return Loc.T("ТЯЖЁЛЫЙ");
                    case CargoTrait.Glass: return Loc.T("СТЕКЛО");
                    case CargoTrait.Fragile: return Loc.T("ХРУПКИЙ");
                    case CargoTrait.Radioactive: return Loc.T("РАДИАЦИЯ");
                    case CargoTrait.Contraband: return Loc.T("ОПАСНЫЙ");
                    case CargoTrait.Premium: return Loc.T("ПРЕМИУМ");
                    case CargoTrait.Valuable: return Loc.T("ЦЕННАЯ");
                    default: return Loc.T("ОБЫЧНЫЙ");
                }
            }
        }

        public string TraitNameAccusative
        {
            get
            {
                switch (Trait)
                {
                    case CargoTrait.Heavy: return Loc.T("ТЯЖЁЛЫЙ");
                    case CargoTrait.Glass: return Loc.T("СТЕКЛО");
                    case CargoTrait.Fragile: return Loc.T("ХРУПКИЙ");
                    case CargoTrait.Radioactive: return Loc.T("РАДИОАКТИВНЫЙ");
                    case CargoTrait.Contraband: return Loc.T("ОПАСНЫЙ");
                    case CargoTrait.Premium: return Loc.T("ПРЕМИУМ");
                    case CargoTrait.Valuable: return Loc.T("ЦЕННУЮ");
                    default: return Loc.T("ОБЫЧНЫЙ");
                }
            }
        }

        public Color SectionColor
        {
            get
            {
                switch (Section)
                {
                    case PackageSection.Oversized: return new Color(0.95f, 0.62f, 0.18f);
                    case PackageSection.Small: return new Color(0.35f, 0.78f, 1f);
                    case PackageSection.Premium: return new Color(1f, 0.82f, 0.3f);
                    default: return new Color(0.45f, 0.9f, 0.55f);
                }
            }
        }

        public Color TraitColor
        {
            get
            {
                switch (Trait)
                {
                    case CargoTrait.Heavy: return new Color(1f, 0.6f, 0.2f);
                    case CargoTrait.Glass: return new Color(0.45f, 0.85f, 1f);
                    case CargoTrait.Fragile: return new Color(1f, 0.75f, 0.35f);
                    case CargoTrait.Radioactive: return new Color(0.55f, 1f, 0.3f);
                    case CargoTrait.Contraband: return new Color(1f, 0.28f, 0.32f);
                    case CargoTrait.Premium: return new Color(1f, 0.84f, 0.25f);
                    case CargoTrait.Valuable: return new Color(0.35f, 0.95f, 0.78f);
                    default: return new Color(0.75f, 0.8f, 0.85f);
                }
            }
        }

        public string TraitExplanation
        {
            get
            {
                switch (Trait)
                {
                    case CargoTrait.Heavy:
                        return Loc.T("Тяжёлая посылка сильно замедляет. Каждую секунду есть 5% шанс надорвать спину и потерять 40 здоровья. Рохля или помощь Коли спасают.");
                    case CargoTrait.Glass:
                        return Loc.T("Стекло бьётся от удара о стену или неаккуратного броска. Ущерб вычтут из зарплаты. Кепка уменьшает шанс.");
                    case CargoTrait.Fragile:
                        return Loc.T("Хрупкий груз может помяться при падении. Штрафа нет, но стоимость заказа снизится.");
                    case CargoTrait.Radioactive:
                        return Loc.T("Пока посылка в руках, радиация отнимает здоровье. Купите ХБЗ — с ним переноска безопасна.");
                    case CargoTrait.Contraband:
                        return Loc.T("Опасный груз. На ленте есть шанс, что контрабанду найдут и вас уволят. Если повезёт — оплата x4. Риск растёт после каждой удачи. Можно выбросить в мусор, но денег за это не дадут.");
                    case CargoTrait.Premium:
                        return Loc.T("Срочный премиум-заказ. Его нужно доставить до конца отдельного таймера. Телефон в магазине добавляет 30% времени.");
                    case CargoTrait.Valuable:
                        return Loc.T("Ценные вещи внутри. При утилизации вы забираете содержимое, но рискуете получить штраф за потерянный заказ.");
                    default:
                        return Loc.T("Обычная посылка без особых рисков. Следите за весом и таймером.");
                }
            }
        }
    }

    public class Order
    {
        public Package Target;
        public bool IsPremium;
        public float Duration;
        public float TimeLeft;
        public float StartedAt;
        public int RewardBase;

        public float Progress01
        {
            get { return Duration <= 0f ? 0f : Mathf.Clamp01(TimeLeft / Duration); }
        }
    }

    public class ShopItemDef
    {
        public string Id;
        public string Name;
        public string ShortName;
        public string Description;
        public int Price;
        public bool OneTime;
        public Color Accent;
        public ShopItemKind Kind;
    }

    public enum ShopItemKind
    {
        Equipment,
        Consumable,
        Special
    }

    public class WarehouseSlot
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public string RackCode;
        public PackageSection Section;
        public int Level;
        public bool Accessible;
        public bool Occupied;
    }

    public static class GossnabText
    {
        public static string Money(int amount)
        {
            return amount.ToString("N0").Replace(",", " ") + " ₽";
        }

        public static string Time(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int total = Mathf.CeilToInt(seconds);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        public static string TraitCode(CargoTrait trait)
        {
            switch (trait)
            {
                case CargoTrait.Heavy: return "ТЯЖ";
                case CargoTrait.Glass: return "СТЕКЛО";
                case CargoTrait.Fragile: return "ХРУПК";
                case CargoTrait.Radioactive: return "РАДИО";
                case CargoTrait.Contraband: return "РИСК";
                case CargoTrait.Premium: return "PREM";
                default: return "ОБЫЧ";
            }
        }
    }
}
