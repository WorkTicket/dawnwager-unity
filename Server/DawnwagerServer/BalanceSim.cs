using System;
using System.Collections.Generic;
using System.Linq;
using Wolfsun;

namespace DawnwagerServer
{
    /// <summary>
    /// Offline balance probe: plays many seeded games between faction decks on the real rules engine, using a random-legal-move
    /// bot, and reports faction matchups and per-card win rates. The bot is weak, so read it as a smoke test for outliers,
    /// not as the final word on balance.
    /// </summary>
    public static class BalanceSim
    {
        private static readonly char[] Factions = { 'A', 'M', 'J', 'H', 'L' };

        public static int Run(int gamesPerPair)
        {
            var byFaction = Catalog.All.Where(c => c.Kind != Kind.Prophecy).GroupBy(c => c.Faction).ToDictionary(g => g.Key, g => g.ToList());
            var prophecies = Catalog.All.Where(c => c.Kind == Kind.Prophecy).Select(c => c.Id).ToArray();
            var wins = new Dictionary<string, int[]>();      // card -> [games with card, wins with card]
            var pair = new Dictionary<string, int[]>();      // "A>M" -> [games, wins of first]
            var seatWins = new int[3];
            int unfinished = 0, total = 0;
            var rng = new Random(12345);
            foreach (char a in Factions)
                foreach (char b in Factions)
                {
                    if (a == b) continue;
                    for (int g = 0; g < gamesPerPair; g++)
                    {
                        var deckA = BuildDeck(byFaction, a, rng);
                        var deckB = BuildDeck(byFaction, b, rng);
                        int winner = Play(deckA, deckB, prophecies, rng, rng.Next());
                        total++;
                        if (winner < 0) { unfinished++; continue; }
                        seatWins[winner]++;
                        var key = a + ">" + b;
                        if (!pair.TryGetValue(key, out var p)) pair[key] = p = new int[2];
                        p[0]++; if (winner == 0) p[1]++;
                        for (int side = 0; side < 2; side++)
                            foreach (var id in (side == 0 ? deckA : deckB).Distinct())
                            {
                                if (!wins.TryGetValue(id, out var w)) wins[id] = w = new int[2];
                                w[0]++; if (winner == side) w[1]++;
                            }
                    }
                }
            Console.WriteLine("games " + total + ", unfinished " + unfinished + ", seat0 wins " + seatWins[0] + ", seat1 wins " + seatWins[1] + ", draws " + seatWins[2]);
            Console.WriteLine("\nFaction win rate (as first-listed side, vs each opponent):");
            foreach (char a in Factions)
            {
                int g = 0, w = 0;
                foreach (char b in Factions) if (a != b && pair.TryGetValue(a + ">" + b, out var p)) { g += p[0]; w += p[1]; }
                foreach (char b in Factions) if (a != b && pair.TryGetValue(b + ">" + a, out var p)) { g += p[0]; w += p[0] - p[1] - 0; }
                Console.WriteLine("  " + a + ": " + (g == 0 ? "n/a" : (100.0 * w / g).ToString("F1") + "%") + " over " + g + " games");
            }
            var ranked = wins.Where(k => k.Value[0] >= 40).Select(k => (id: k.Key, rate: 100.0 * k.Value[1] / k.Value[0], n: k.Value[0])).OrderByDescending(x => x.rate).ToList();
            Console.WriteLine("\nStrongest decks-with-card (>=40 games):");
            foreach (var x in ranked.Take(12)) Console.WriteLine("  " + x.id + " " + Catalog.Get(x.id).Name + ": " + x.rate.ToString("F1") + "% (" + x.n + ")");
            Console.WriteLine("Weakest:");
            foreach (var x in ranked.AsEnumerable().Reverse().Take(12)) Console.WriteLine("  " + x.id + " " + Catalog.Get(x.id).Name + ": " + x.rate.ToString("F1") + "% (" + x.n + ")");
            return 0;
        }

        public static bool Smart;

        /// <summary>Greedy tempo bot: spend the most mana on cards, attack when it can, use powers, march rarely, pass last.</summary>
        private static double Score(Match m, int seat, Move x)
        {
            switch (x.Kind)
            {
                case ActionKind.Play:
                    var card = Catalog.Get(m.Players[seat].Hand[x.Slot]);
                    return 100 + m.Cost(seat, card) * 6 + (card.Guard ? 4 : 0);
                case ActionKind.Attack: return 85 + (x.Target != 0 ? 8 : 0);
                case ActionKind.Power: return 70;
                case ActionKind.March: return 8;
                default: return 0;
            }
        }

        private static string[] BuildDeck(Dictionary<char, List<Card>> by, char faction, Random rng)
        {
            var pool = new List<string>();
            foreach (var c in by[faction]) { pool.Add(c.Id); if (!c.Legendary) pool.Add(c.Id); }
            if (by.TryGetValue('N', out var neutral)) foreach (var c in neutral) { pool.Add(c.Id); if (!c.Legendary) pool.Add(c.Id); }
            // Faction cards first so the deck keeps its identity, then neutrals fill the rest.
            var own = pool.Where(id => id[0] == faction).OrderBy(_ => rng.Next()).Take(22);
            var rest = pool.Where(id => id[0] != faction).OrderBy(_ => rng.Next());
            return own.Concat(rest).Take(30).OrderBy(_ => rng.Next()).ToArray();
        }

        private static int Play(string[] deck0, string[] deck1, string[] prophecies, Random rng, int seed)
        {
            var m = new Match(deck0, deck1, Hero.All[0].Id, Hero.All[1].Id, prophecies[rng.Next(prophecies.Length)], prophecies[rng.Next(prophecies.Length)], seed, 24);
            m.ChooseOpeningHand(0, new int[0]);
            m.ChooseOpeningHand(1, new int[0]);
            for (int step = 0; step < 1500 && m.Winner < 0; step++)
            {
                int seat = m.Turn;
                var legal = m.Legal(seat);
                if (legal.Count == 0) return -1;
                Move pick;
                if (Smart) pick = legal.OrderByDescending(x => Score(m, seat, x) + rng.NextDouble() * 6).First();
                else
                {
                    var nonPass = legal.Where(x => x.Kind != ActionKind.Pass).ToList();
                    pick = nonPass.Count > 0 && rng.Next(10) < 8 ? nonPass[rng.Next(nonPass.Count)] : legal[rng.Next(legal.Count)];
                }
                if (!m.Apply(seat, pick)) return -1;
            }
            return m.Winner < 0 ? -1 : (m.Winner == 2 ? 2 : m.Winner);
        }
    }
}
