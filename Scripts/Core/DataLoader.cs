using System;
using System.Collections.Generic;
using System.Globalization;

namespace Chihou
{
    /// <summary>
    /// regions.csv の文字列から地方とモンスターを作る。
    ///
    /// 行の形式（# で始まる行はコメント）:
    ///   R,番号,地方名,説明,空の上の色,空の下の色,背景の飾り(0山 1街 2海 3火山),画像キー
    ///   M,地方番号,名前,HP,攻撃,防御,経験値,ボス(0/1),色,見た目(0〜3),画像名(省略可),技名,演出,演出の色
    /// </summary>
    public static class DataLoader
    {
        public static List<Region> Parse(string text)
        {
            List<Region> regions = new List<Region>();
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int no = i + 1;
                string line = lines[i].Trim();
                if (i == 0 && line.Length > 0 && line[0] == '\uFEFF') line = line.Substring(1).Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] f = line.Split(',');
                for (int k = 0; k < f.Length; k++) f[k] = f[k].Trim();
                try
                {
                    if (f[0] == "R")
                    {
                        if (f.Length < 7) throw new FormatException("項目が足りません");
                        int idx = ParseInt(f[1]);
                        if (idx != regions.Count + 1) throw new FormatException("地方の番号は1から順に並べてください");
                        string key = (f.Length > 7 && f[7].Length > 0) ? f[7] : "region" + idx;
                        regions.Add(new Region(idx, f[2], f[3], Hex(f[4]), Hex(f[5]), ParseInt(f[6]), key));
                    }
                    else if (f[0] == "M")
                    {
                        if (f.Length < 10) throw new FormatException("項目が足りません");
                        int ri = ParseInt(f[1]);
                        if (ri < 1 || ri > regions.Count) throw new FormatException("先に R の行で地方を作ってください");
                        string image = f.Length > 10 ? f[10] : "";
                        Monster m = new Monster(f[2], ParseInt(f[3]), ParseInt(f[4]), ParseInt(f[5]),
                            ParseInt(f[6]), ParseInt(f[7]) == 1, Hex(f[8]), ParseInt(f[9]), image);
                        string atkName = f.Length > 11 ? f[11] : "";
                        string atkStyle = f.Length > 12 ? f[12] : "";
                        int atkColor = (f.Length > 13 && f[13].Length > 0) ? Hex(f[13]) : 0xFFFFFF;
                        m.SetAttack(atkName, atkStyle, atkColor);
                        regions[ri - 1].AddMonster(m);
                    }
                    else
                    {
                        throw new FormatException("行の先頭は R か M にしてください");
                    }
                }
                catch (Exception e)
                {
                    throw new FormatException("regions.csv の" + no + "行目が正しくありません: " + e.Message);
                }
            }
            if (regions.Count == 0) throw new FormatException("regions.csv に地方がありません");
            foreach (Region r in regions)
            {
                if (r.Boss == null)
                {
                    throw new FormatException("地方「" + r.Name + "」にボスがいません（ボス列を1にした行が必要です）");
                }
            }
            return regions;
        }

        static int ParseInt(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }

        static int Hex(string s) { return Convert.ToInt32(s, 16); }
    }
}
