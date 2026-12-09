using System.Collections.Generic;

namespace Chihou
{
    /// <summary>地方（ステージ）。ザコ → ボス の順に戦う。</summary>
    public class Region
    {
        public int Index { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        /// <summary>空の上の色（0xRRGGBB）。</summary>
        public int SkyTop { get; private set; }
        /// <summary>空の下の色（0xRRGGBB）。</summary>
        public int SkyBottom { get; private set; }
        /// <summary>背景の飾り（0=山 1=街 2=海 3=火山）。</summary>
        public int Deco { get; private set; }
        /// <summary>画像ファイル名に使う英数字のキー（例: hokkaido）。</summary>
        public string Key { get; private set; }
        public Monster Boss { get; private set; }
        public List<Monster> Mobs { get; private set; }

        public Region(int index, string name, string description, int skyTop, int skyBottom, int deco, string key)
        {
            Index = index;
            Name = name;
            Description = description;
            SkyTop = skyTop;
            SkyBottom = skyBottom;
            Deco = deco;
            Key = key;
            Mobs = new List<Monster>();
        }

        public void AddMonster(Monster m)
        {
            if (m.IsBoss)
            {
                Boss = m;
            }
            else
            {
                Mobs.Add(m);
            }
            string slot = m.IsBoss ? "boss" : "mob_" + Mobs.Count;
            List<string> c = new List<string>();
            if (m.ImageName.Length > 0) c.Add(m.ImageName);
            c.Add(Key + "_" + slot);          // hokkaido_mob_1
            c.Add(Key + "/" + slot);          // hokkaido/mob_1（地方ごとのフォルダ）
            c.Add(Name + "_" + slot);         // 北海道_mob_1
            c.Add(Index + "_" + slot);        // 1_mob_1
            c.Add(m.Name);                    // 雪ウサギ
            m.SetImageCandidates(c.ToArray());
        }

        /// <summary>戦闘の回数（ザコ + ボス）。</summary>
        public int EncounterCount { get { return Mobs.Count + (Boss != null ? 1 : 0); } }

        /// <summary>i 番目の相手（最後がボス）。毎回HP満タンの新しい個体を返す。</summary>
        public Monster Encounter(int i)
        {
            if (i < Mobs.Count) return Mobs[i].Copy();
            return Boss.Copy();
        }
    }
}
