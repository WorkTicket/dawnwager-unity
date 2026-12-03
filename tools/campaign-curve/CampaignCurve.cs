using System;
using System.Collections.Generic;
using System.Linq;
using Wolfsun;
static class CampaignCurve
{
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "dbg") { Dbg.Run(); return; } int games = args.Length > 0 ? int.Parse(args[0]) : 40;
        var past = new HashSet<string>(Campaign.Starter);
        for (int i = 0; i < Campaign.Chapters.Length; i++)
        {
            var c = Campaign.Chapters[i];
            var ally = i >= 5 ? "J23" : i >= 3 ? "H23" : "A23";
            var deck = Campaign.Recommend(past, ally);
            var row = new List<string>();
            for (int b = 0; b <= Campaign.SkirmishesPerChapter; b++)
            {
                int wins = 0;
                for (int seed = 0; seed < games; seed++)
                {
                    var m = new Match(deck, Campaign.EnemyDeck(i, b), ally, c.Hero, c.First, c.Second, 233 + seed + b * 997, Campaign.FoeHealth(i, b));
                    m.Players[1].HeroPowerEnabled = b == Campaign.SkirmishesPerChapter;
                    m.Keep(m.Players[0].Hand.Select((id, slot) => (id, slot)).Where(x => Catalog.Get(x.id).Cost > 3).Select(x => x.slot));
                    int a = 0; var rr = new Random(seed * 31 + b);
                    while (m.Winner < 0 && a++ < 1600) { int p = m.Turn; var mv = p == 1 ? m.ChooseAI(p, Campaign.AiLevel(i, b, rr.NextDouble())) : m.ChooseAI(p); if (mv == null || !m.Apply(p, mv)) break; }
                    if (m.Winner == 0) wins++;
                }
                row.Add((100 * wins / games).ToString().PadLeft(3));
            }
            Console.WriteLine("Ch" + (i + 1) + " hp" + c.Health + "  " + string.Join(" ", row.Take(Campaign.SkirmishesPerChapter)) + "  | boss " + row[Campaign.SkirmishesPerChapter]);
            past.UnionWith(Campaign.Rewards(i));
        }
    }
}
