using System;
using System.Collections.Generic;

namespace Chihou
{
    /// <summary>
    /// 1回のターン制バトル。画面には依存しない（Unityの機能は使っていない）。
    ///
    /// 1ターンの流れ：主人公の行動 → （敵が生きていれば）敵の行動。
    /// ボスは3回目の行動ごとに「強攻撃」をしてくる。その前の行動のあとに予告が出る。
    /// </summary>
    public class Battle
    {
        const double CritRate = 0.10;
        const double CritMult = 1.5;
        const double AtkUpMult = 1.5;
        const double DefUpMult = 0.5;
        const double BossSpecialMult = 1.8;
        const double MobDropRate = 0.30;

        readonly Player p;
        readonly Monster m;
        readonly Random rng;
        int enemyActions;

        public Player Player { get { return p; } }
        public Monster Monster { get { return m; } }
        public bool IsFinished { get; private set; }
        public bool IsWon { get; private set; }

        public Battle(Player player, Monster monster, Random random)
        {
            p = player;
            m = monster;
            rng = random;
        }

        /// <summary>ボスが次に強攻撃をしてくるか。</summary>
        public bool IsCharging
        {
            get { return m.IsBoss && m.IsAlive && enemyActions % 3 == 2; }
        }

        /// <summary>戦闘開始のメッセージ。</summary>
        public List<Msg> Start()
        {
            List<Msg> list = new List<Msg>();
            string text = m.IsBoss
                ? "ボス「" + m.Name + "」が立ちはだかる！"
                : m.Name + "があらわれた！";
            list.Add(MakeMsg(text, Fx.None, 0, false));
            return list;
        }

        /// <summary>地方に着いたときなど、バトル外の文章を同じ形式で作る。</summary>
        public Msg Narrate(string text) { return MakeMsg(text, Fx.None, 0, false); }

        // ---------------------------------------------------------------
        // 主人公の行動
        // ---------------------------------------------------------------

        public List<Msg> PlayerAttack()
        {
            List<Msg> list = new List<Msg>();
            int dmg = CalcDamage(p.Atk, m.Def);
            bool crit = rng.NextDouble() < CritRate;
            if (crit) dmg = Round(dmg * CritMult);
            if (p.AtkCharges > 0)
            {
                dmg = Round(dmg * AtkUpMult);
                p.UseAtkCharge();
            }
            m.TakeDamage(dmg);
            string text = p.Name + "の攻撃！" + (crit ? " 会心の一撃！" : "")
                          + " " + m.Name + "に" + dmg + "のダメージ！";
            list.Add(MakeMsg(text, Fx.EnemyHit, dmg, crit));
            if (!m.IsAlive)
            {
                HandleVictory(list);
            }
            else
            {
                EnemyTurn(list);
            }
            return list;
        }

        /// <summary>使えない理由（使えるなら null）。ターンは消費しない。</summary>
        public string CannotUse(Item it)
        {
            if (p.Count(it) <= 0) return ItemInfo.Label(it) + "はもう持っていない！";
            switch (ItemInfo.Kind(it))
            {
                case ItemKind.Heal:
                    if (p.Hp >= p.MaxHp) return "HPは満タンだ！";
                    break;
                case ItemKind.AtkUp:
                    if (p.AtkCharges > 0) return "力のお札の効果がまだ続いている！";
                    break;
                case ItemKind.DefUp:
                    if (p.DefCharges > 0) return "守りのお札の効果がまだ続いている！";
                    break;
            }
            return null;
        }

        public List<Msg> UseItem(Item it)
        {
            List<Msg> list = new List<Msg>();
            p.Consume(it);
            string label = ItemInfo.Label(it);
            switch (ItemInfo.Kind(it))
            {
                case ItemKind.Heal:
                    {
                        int before = p.Hp;
                        p.Heal(ItemInfo.Value(it));
                        int gained = p.Hp - before;
                        list.Add(MakeMsg(p.Name + "は" + label + "を使った！ HPが" + gained + "回復した！",
                            Fx.Heal, gained, false));
                        break;
                    }
                case ItemKind.AtkUp:
                    p.SetAtkCharges(ItemInfo.Value(it));
                    list.Add(MakeMsg(p.Name + "は" + label + "を使った！ 攻撃の力がみなぎる！",
                        Fx.BuffAtk, 0, false));
                    break;
                case ItemKind.DefUp:
                    p.SetDefCharges(ItemInfo.Value(it));
                    list.Add(MakeMsg(p.Name + "は" + label + "を使った！ 身を守る力に包まれた！",
                        Fx.BuffDef, 0, false));
                    break;
            }
            EnemyTurn(list);
            return list;
        }

        // ---------------------------------------------------------------
        // 敵の行動・勝敗
        // ---------------------------------------------------------------

        void EnemyTurn(List<Msg> list)
        {
            enemyActions++;
            bool special = m.IsBoss && enemyActions % 3 == 0;
            int dmg = CalcDamage(m.Atk, p.Def);
            if (special) dmg = Round(dmg * BossSpecialMult);
            if (p.DefCharges > 0)
            {
                dmg = Round(dmg * DefUpMult);
                p.UseDefCharge();
            }
            dmg = Math.Max(1, dmg);
            p.TakeDamage(dmg);
            string text;
            if (special)
            {
                text = m.AttackName == "攻撃"
                    ? m.Name + "の強攻撃！ "
                    : m.Name + "の強攻撃「" + m.AttackName + "」！ ";
            }
            else
            {
                text = m.Name + "の" + m.AttackName + "！ ";
            }
            text += p.Name + "に" + dmg + "のダメージ！";
            list.Add(MakeMsg(text, Fx.PlayerHit, dmg, special));
            if (!p.IsAlive)
            {
                list.Add(MakeMsg(p.Name + "は力尽きた…", Fx.PlayerDown, 0, false));
                IsFinished = true;
                IsWon = false;
            }
            else if (IsCharging)
            {
                list.Add(MakeMsg(m.Name + "は力をためている…！ 次は強攻撃が来る！", Fx.None, 0, false));
            }
        }

        void HandleVictory(List<Msg> list)
        {
            IsFinished = true;
            IsWon = true;
            list.Add(MakeMsg(m.Name + "を倒した！", Fx.EnemyDown, 0, m.IsBoss));
            int e = m.ExpReward;
            List<string> ups = p.GainExp(e);
            list.Add(MakeMsg("経験値" + e + "を獲得した！", Fx.None, 0, false));
            foreach (string s in ups) list.Add(MakeMsg(s, Fx.LevelUp, 0, false));
            if (!m.IsBoss && rng.NextDouble() < MobDropRate)
            {
                p.AddItem(Item.Yakusou, 1);
                list.Add(MakeMsg(m.Name + "は やくそう を落とした！", Fx.None, 0, false));
            }
        }

        // ---------------------------------------------------------------
        // ダメージ計算
        // ---------------------------------------------------------------

        /// <summary>基本ダメージ = 攻撃 − 防御÷2 に ±10% の揺らぎ。最低1。</summary>
        int CalcDamage(int atk, int def)
        {
            double basic = atk - def * 0.5;
            double v = basic * (0.9 + 0.2 * rng.NextDouble());
            return Math.Max(1, Round(v));
        }

        /// <summary>四捨五入（0.5は切り上げ）。</summary>
        static int Round(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }

        Msg MakeMsg(string text, Fx fx, int value, bool strong)
        {
            return new Msg(text, fx, value, strong, p, m, IsCharging);
        }
    }
}
