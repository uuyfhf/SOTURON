namespace Chihou
{
    /// <summary>バトル中のメッセージに付ける演出の種類。</summary>
    public enum Fx
    {
        None,
        EnemyHit,
        PlayerHit,
        Heal,
        BuffAtk,
        BuffDef,
        EnemyDown,
        PlayerDown,
        LevelUp
    }

    /// <summary>
    /// バトル中の1つのメッセージ。
    /// 表示した瞬間の HP・お札の効果などを一緒に持っておき、
    /// 画面側がメッセージに合わせてHPバーを動かせるようにする。
    /// </summary>
    public sealed class Msg
    {
        public readonly string Text;
        public readonly Fx Effect;
        /// <summary>ダメージや回復の数字（演出用）。</summary>
        public readonly int Value;
        /// <summary>会心の一撃・ボスの強攻撃など、強めの演出にするか。</summary>
        public readonly bool Strong;
        public readonly int PHp, PMax, PLv, PAtkCharges, PDefCharges;
        public readonly int EHp, EMax;
        public readonly bool Charging;

        public Msg(string text, Fx effect, int value, bool strong, Player p, Monster m, bool charging)
        {
            Text = text;
            Effect = effect;
            Value = value;
            Strong = strong;
            PHp = p.Hp;
            PMax = p.MaxHp;
            PLv = p.Level;
            PAtkCharges = p.AtkCharges;
            PDefCharges = p.DefCharges;
            EHp = m.Hp;
            EMax = m.MaxHp;
            Charging = charging;
        }
    }
}
