using System.Collections.Generic;

namespace Chihou
{
    /// <summary>主人公。レベル・経験値・持ち物・お札の効果を持つ。</summary>
    public class Player : Unit
    {
        // ---- バランス調整用の数値（ここを変えると成長の速さが変わる）----
        public const int StartHp = 70;
        public const int StartAtk = 14;
        public const int StartDef = 5;
        public const int HpPerLevel = 14;
        public const int AtkPerLevel = 3;
        public const int DefPerLevel = 1;
        public const int LevelUpHeal = 20;

        public int Level { get; private set; }
        public int Exp { get; private set; }
        /// <summary>力のお札：残り何回の攻撃が強化されるか。</summary>
        public int AtkCharges { get; private set; }
        /// <summary>守りのお札：残り何回の被ダメージが半分になるか。</summary>
        public int DefCharges { get; private set; }

        readonly int[] items = new int[4];

        public Player(string name) : base(name, StartHp, StartAtk, StartDef)
        {
            Level = 1;
            Exp = 0;
            items[(int)Item.Yakusou] = 3;
            items[(int)Item.JouYakusou] = 0;
            items[(int)Item.Chikara] = 1;
            items[(int)Item.Mamori] = 1;
        }

        public int ExpToNext { get { return 8 + 8 * Level; } }

        public int Count(Item it) { return items[(int)it]; }
        public void AddItem(Item it, int n) { items[(int)it] += n; }
        public void Consume(Item it) { items[(int)it] -= 1; }

        public void SetAtkCharges(int n) { AtkCharges = n; }
        public void SetDefCharges(int n) { DefCharges = n; }
        public void UseAtkCharge() { if (AtkCharges > 0) AtkCharges--; }
        public void UseDefCharge() { if (DefCharges > 0) DefCharges--; }

        /// <summary>経験値を得る。レベルアップしたときのメッセージを返す。</summary>
        public List<string> GainExp(int e)
        {
            List<string> msgs = new List<string>();
            Exp += e;
            while (Exp >= ExpToNext)
            {
                Exp -= ExpToNext;
                Level++;
                MaxHp += HpPerLevel;
                Atk += AtkPerLevel;
                Def += DefPerLevel;
                Hp = System.Math.Min(MaxHp, Hp + HpPerLevel + LevelUpHeal);
                msgs.Add(Name + "はレベル" + Level + "に上がった！  HP+" + HpPerLevel
                         + " 攻撃+" + AtkPerLevel + " 防御+" + DefPerLevel);
            }
            return msgs;
        }

        /// <summary>宿屋で休む：HP全回復、お札の効果もリセット。</summary>
        public void FullRest()
        {
            Hp = MaxHp;
            AtkCharges = 0;
            DefCharges = 0;
        }

        /// <summary>負けて地方をやり直すとき、前回の挑戦で上がったレベル（成長）だけ引き継ぐ。</summary>
        public void AdoptGrowth(Player other)
        {
            Level = other.Level;
            Exp = other.Exp;
            MaxHp = other.MaxHp;
            Atk = other.Atk;
            Def = other.Def;
            Hp = MaxHp;
        }

        public Player Copy()
        {
            Player p = new Player(Name);
            p.Level = Level;
            p.Exp = Exp;
            p.MaxHp = MaxHp;
            p.Hp = Hp;
            p.Atk = Atk;
            p.Def = Def;
            p.AtkCharges = AtkCharges;
            p.DefCharges = DefCharges;
            for (int i = 0; i < items.Length; i++) p.items[i] = items[i];
            return p;
        }
    }
}
