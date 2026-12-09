using System;
using System.Collections.Generic;

namespace Chihou
{
    /// <summary>ゲーム全体の進行（どの地方の何戦目か、主人公の状態、やり直し用の記録）。</summary>
    public class GameSession
    {
        readonly List<Region> regions;
        Player snapshot;

        public Random Rng { get; private set; }
        public Player Player { get; private set; }
        public List<Region> Regions { get { return regions; } }
        public int RegionIdx { get; private set; }
        public int EncounterIdx { get; private set; }

        public GameSession(List<Region> regionList, Random rng)
        {
            regions = regionList;
            Rng = rng;
            Player = new Player("主人公");
        }

        public Region CurrentRegion { get { return regions[RegionIdx]; } }
        public bool AllCleared { get { return RegionIdx >= regions.Count; } }

        /// <summary>地方に入る。宿屋で全回復し、やり直し用に状態を記録する。</summary>
        public void BeginRegion()
        {
            Player.FullRest();
            snapshot = Player.Copy();
            EncounterIdx = 0;
        }

        /// <summary>
        /// 負けたとき：道具とHPは地方に入った時点に戻して最初から。
        /// ただしレベル（成長）は引き継ぐので、挑戦するたびに少しずつ強くなる。
        /// </summary>
        public void RetryRegion()
        {
            Player failed = Player;
            Player = snapshot.Copy();
            Player.AdoptGrowth(failed);
            EncounterIdx = 0;
        }

        public Monster CurrentMonster() { return CurrentRegion.Encounter(EncounterIdx); }

        public bool HasNextEncounter { get { return EncounterIdx + 1 < CurrentRegion.EncounterCount; } }

        public void NextEncounter() { EncounterIdx++; }

        /// <summary>地方クリア。報酬を渡して次の地方へ進める。表示用の文章を返す。</summary>
        public List<string> CompleteRegion()
        {
            List<string> lines = new List<string>();
            Region r = CurrentRegion;
            lines.Add(r.Name + "を討伐した！");
            bool last = RegionIdx == regions.Count - 1;
            if (!last)
            {
                Player.AddItem(Item.Yakusou, 2);
                Player.AddItem(Item.Chikara, 1);
                Player.AddItem(Item.Mamori, 1);
                lines.Add("報酬： やくそう ×2 ／ 力のお札 ×1 ／ 守りのお札 ×1");
                if (RegionIdx >= 1)
                {
                    Player.AddItem(Item.JouYakusou, 1);
                    lines.Add("報酬： 上やくそう ×1");
                }
            }
            RegionIdx++;
            return lines;
        }
    }
}
