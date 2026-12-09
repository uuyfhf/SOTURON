namespace Chihou
{
    /// <summary>道具の種類。</summary>
    public enum Item
    {
        Yakusou = 0,
        JouYakusou = 1,
        Chikara = 2,
        Mamori = 3
    }

    public enum ItemKind
    {
        Heal,
        AtkUp,
        DefUp
    }

    /// <summary>道具の名前・説明・効果。数値を変えたいときはここを直す。</summary>
    public static class ItemInfo
    {
        public static readonly Item[] All = { Item.Yakusou, Item.JouYakusou, Item.Chikara, Item.Mamori };

        public static string Label(Item it)
        {
            switch (it)
            {
                case Item.Yakusou: return "やくそう";
                case Item.JouYakusou: return "上やくそう";
                case Item.Chikara: return "力のお札";
                default: return "守りのお札";
            }
        }

        public static string Description(Item it)
        {
            switch (it)
            {
                case Item.Yakusou: return "HPを60回復する";
                case Item.JouYakusou: return "HPを150回復する";
                case Item.Chikara: return "次の3回の攻撃が強くなる（1.5倍）";
                default: return "次の3回、受けるダメージが半分";
            }
        }

        public static ItemKind Kind(Item it)
        {
            switch (it)
            {
                case Item.Yakusou: return ItemKind.Heal;
                case Item.JouYakusou: return ItemKind.Heal;
                case Item.Chikara: return ItemKind.AtkUp;
                default: return ItemKind.DefUp;
            }
        }

        /// <summary>回復量、または効果が続く回数。</summary>
        public static int Value(Item it)
        {
            switch (it)
            {
                case Item.Yakusou: return 60;
                case Item.JouYakusou: return 150;
                default: return 3;
            }
        }
    }
}
