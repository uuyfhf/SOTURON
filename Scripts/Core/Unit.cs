using System;

namespace Chihou
{
    /// <summary>戦うもの（主人公・モンスター）の共通部分。Unityには依存しない。</summary>
    public abstract class Unit
    {
        public string Name { get; protected set; }
        public int MaxHp { get; protected set; }
        public int Hp { get; protected set; }
        public int Atk { get; protected set; }
        public int Def { get; protected set; }
        public bool IsAlive { get { return Hp > 0; } }

        protected Unit(string name, int maxHp, int atk, int def)
        {
            Name = name;
            MaxHp = maxHp;
            Hp = maxHp;
            Atk = atk;
            Def = def;
        }

        public void TakeDamage(int d) { Hp = Math.Max(0, Hp - d); }

        public void Heal(int amount) { Hp = Math.Min(MaxHp, Hp + amount); }
    }
}
