namespace Chihou
{
    /// <summary>モンスター（ボスを含む）。データは Resources/regions.csv から読み込む。</summary>
    public class Monster : Unit
    {
        public int ExpReward { get; private set; }
        public bool IsBoss { get; private set; }
        /// <summary>仮の絵の色（0xRRGGBB）。</summary>
        public int ColorRgb { get; private set; }
        /// <summary>仮の絵の種類（0=スライム 1=おばけ 2=ゴーレム 3=けもの）。</summary>
        public int Shape { get; private set; }
        /// <summary>CSVで指定された画像名（なければ空）。</summary>
        public string ImageName { get; private set; }
        /// <summary>画像を探すときの名前の候補（先に書いたものが優先）。</summary>
        public string[] ImageCandidates { get; private set; }
        /// <summary>技の名前（メッセージに出る）。</summary>
        public string AttackName { get; private set; }
        /// <summary>攻撃の演出の種類（tackle claw stomp roar shoot swirl spirit fire ice water poison wind）。</summary>
        public string AttackStyle { get; private set; }
        /// <summary>攻撃の演出の色（0xRRGGBB）。</summary>
        public int AttackColor { get; private set; }

        public Monster(string name, int hp, int atk, int def, int expReward,
                       bool boss, int colorRgb, int shape, string imageName)
            : base(name, hp, atk, def)
        {
            ExpReward = expReward;
            IsBoss = boss;
            ColorRgb = colorRgb;
            Shape = shape;
            ImageName = imageName ?? "";
            ImageCandidates = new string[0];
            AttackName = "攻撃";
            AttackStyle = "tackle";
            AttackColor = 0xFFFFFF;
        }

        public void SetAttack(string name, string style, int colorRgb)
        {
            AttackName = string.IsNullOrEmpty(name) ? "攻撃" : name;
            AttackStyle = string.IsNullOrEmpty(style) ? "tackle" : style;
            AttackColor = colorRgb;
        }

        public void SetImageCandidates(string[] candidates) { ImageCandidates = candidates; }

        /// <summary>HP満タンの新しい個体を作る。</summary>
        public Monster Copy()
        {
            Monster m = new Monster(Name, MaxHp, Atk, Def, ExpReward, IsBoss, ColorRgb, Shape, ImageName);
            m.ImageCandidates = ImageCandidates;
            m.SetAttack(AttackName, AttackStyle, AttackColor);
            return m;
        }
    }
}
