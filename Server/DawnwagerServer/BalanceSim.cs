using System;
using System.Collections.Generic;
using System.Linq;
using Wolfsun;

namespace DawnwagerServer
{
    /// <summary>
    /// Offline balance probe on the real rules engine. What it controls for:
    ///  - decks are legal (30 cards, two copies max, one of a Mythic, one faction plus Neutral) and built the same way for every faction;
    ///  - each faction plays its own hero (hero powers differ, so a shared hero would bias results);
    ///  - every pairing is played from both seats, so going first cancels out of the faction numbers;
    ///  - results carry 95% confidence intervals so noise is not mistaken for imbalance;
    ///  - the bot is validated first: it must beat a random-move bot or the card numbers mean little.
    /// What it cannot control for: the bot is a greedy heuristic, so cards that reward planning (tricks, timing) read low.
    /// </summary>
    public static class BalanceSim
    {
        private static readonly char[] Factions = { 'A', 'M', 'J', 'H', 'L' };
        public static bool CurveDecks, Tuned;

        public static int Run(int gamesPerOrderedPair)
        {
            var prophecies = Catalog.All.Where(c => c.Kind == Kind.Prophecy).Select(c => c.Id).ToArray();
            var rng = new Random(2024);
            var decks = Factions.ToDictionary(f => f, f => BuildMonoDeck(f));
            if (Tuned) decks = Tune(decks, prophecies);
            foreach (var d in decks) if (!Campaign.LegalDeck(d.Value, d.Value.Distinct())) { Console.WriteLine("Deck for " + d.Key + " is not legal; aborting."); return 1; }

            // 1. Bot sanity: smart vs random on identical decks and heroes. Anything near 50% means the bot adds nothing.
            int smartWins = 0, validation = Math.Max(200, gamesPerOrderedPair * 2);
            for (int g = 0; g < validation; g++)
            {
                char f = Factions[g % 5];
                bool smartFirst = g % 2 == 0;
                int w = Play(decks[f], decks[f], HeroOf(f), HeroOf(f), prophecies, rng, rng.Next(), smartFirst ? Brain.Smart : Brain.Random, smartFirst ? Brain.Random : Brain.Smart);
                if (w == (smartFirst ? 0 : 1)) smartWins++;
            }
            Console.WriteLine("Bot check: smart beats random in " + Pct(smartWins, validation) + " of " + validation + " games (should be well above 50%).");

            // 2. Seat bias on mirror matches.
            int seat0 = 0, mirrors = 0;
            foreach (char f in Factions)
                for (int g = 0; g < gamesPerOrderedPair; g++)
                {
                    int w = Play(decks[f], decks[f], HeroOf(f), HeroOf(f), prophecies, rng, rng.Next(), Brain.Smart, Brain.Smart);
                    if (w < 0) continue; mirrors++; if (w == 0) seat0++;
                }
            Console.WriteLine("Mirror matches: first seat wins " + Pct(seat0, mirrors) + " of " + mirrors + " (50% = no seat advantage).");

            // 3. Faction matrix, every ordered pair so each side plays both seats.
            var matrix = new Dictionary<(char, char), (int games, int wins)>();
            int unfinished = 0;
            foreach (char a in Factions)
                foreach (char b in Factions)
                {
                    if (a == b) continue;
                    int games = 0, wins = 0;
                    for (int g = 0; g < gamesPerOrderedPair; g++)
                    {
                        int w = Play(decks[a], decks[b], HeroOf(a), HeroOf(b), prophecies, rng, rng.Next(), Brain.Smart, Brain.Smart);
                        if (w < 0) { unfinished++; continue; }
                        games++; if (w == 0) wins++;
                    }
                    matrix[(a, b)] = (games, wins);
                }
            Console.WriteLine("\nUnfinished games: " + unfinished);
            Console.WriteLine("\nWin rate of row faction vs column faction (both seats pooled):");
            Console.WriteLine("      " + string.Join("     ", Factions.Select(f => f.ToString())));
            foreach (char a in Factions)
            {
                var cells = new List<string>();
                foreach (char b in Factions)
                {
                    if (a == b) { cells.Add("  -  "); continue; }
                    var (g1, w1) = matrix[(a, b)]; var (g2, w2) = matrix[(b, a)];
                    int g = g1 + g2, w = w1 + (g2 - w2);
                    cells.Add((100.0 * w / Math.Max(1, g)).ToString("F0").PadLeft(3) + "% ");
                }
                Console.WriteLine("  " + a + "  " + string.Join("  ", cells));
            }
            Console.WriteLine("\nOverall (with 95% interval):");
            foreach (char a in Factions)
            {
                int g = 0, w = 0;
                foreach (char b in Factions)
                {
                    if (a == b) continue;
                    var (g1, w1) = matrix[(a, b)]; var (g2, w2) = matrix[(b, a)];
                    g += g1 + g2; w += w1 + (g2 - w2);
                }
                double p = (double)w / Math.Max(1, g), ci = 1.96 * Math.Sqrt(p * (1 - p) / Math.Max(1, g));
                string flag = Math.Abs(p - .5) > Math.Max(.05, ci) ? (p > .5 ? "  <-- strong" : "  <-- weak") : "";
                Console.WriteLine("  " + Faction.NameOf(a).PadRight(10) + (100 * p).ToString("F1") + "% ± " + (100 * ci).ToString("F1") + " over " + g + flag);
            }
            return 0;
        }

        /// <summary>
        /// Hill-climbs each faction's deck against a gauntlet of the other factions' hand-built decks (quality and curve variants),
        /// so a faction is judged by a good deck instead of by whichever deck-building rule happened to suit it.
        /// </summary>
        private static Dictionary<char, string[]> Tune(Dictionary<char, string[]> start, string[] prophecies)
        {
            CurveDecks = false; var quality = Factions.ToDictionary(f => f, f => BuildMonoDeck(f));
            CurveDecks = true; var curve = Factions.ToDictionary(f => f, f => BuildMonoDeck(f));
            CurveDecks = false;
            var result = new Dictionary<char, string[]>();
            foreach (char f in Factions)
            {
                var rng = new Random(500 + f);
                var gauntlet = Factions.Where(o => o != f).SelectMany(o => new[] { quality[o], curve[o] }).Zip(Factions.Where(o => o != f).SelectMany(o => new[] { o, o }), (d, o) => (deck: d, hero: HeroOf(o))).ToList();
                var pool = Catalog.All.Where(c => (c.Faction == f || c.Faction == 'N') && c.Kind != Kind.Prophecy && c.Id != HeroOf(f)).ToList();
                double Eval(string[] deck)
                {
                    int wins = 0, games = 0;
                    for (int i = 0; i < gauntlet.Count; i++)
                        for (int g = 0; g < 16; g++)
                        {
                            bool first = g % 2 == 0;
                            var r = new Random(i * 1000 + g); // same dice for every candidate deck, so differences come from the deck
                            int w = first ? Play(deck, gauntlet[i].deck, HeroOf(f), gauntlet[i].hero, prophecies, r, r.Next(), Brain.Smart, Brain.Smart)
                                          : Play(gauntlet[i].deck, deck, gauntlet[i].hero, HeroOf(f), prophecies, r, r.Next(), Brain.Smart, Brain.Smart);
                            if (w < 0) continue; games++; if (w == (first ? 0 : 1)) wins++;
                        }
                    return games == 0 ? 0 : (double)wins / games;
                }
                var best = start[f].ToArray(); double bestRate = Eval(best);
                for (int it = 0; it < 250; it++)
                {
                    var cand = best.ToArray();
                    int slot = 1 + rng.Next(cand.Length - 1); // slot 0 is the hero card
                    var pick = pool[rng.Next(pool.Count)];
                    if (cand.Count(x => x == pick.Id) >= (pick.Legendary ? 1 : 2)) continue;
                    cand[slot] = pick.Id;
                    double rate = Eval(cand);
                    if (rate >= bestRate) { best = cand; bestRate = rate; }
                }
                Console.WriteLine("Tuned " + Faction.NameOf(f) + ": gauntlet win rate " + (100 * bestRate).ToString("F1") + "% (from " + (100 * Eval(start[f])).ToString("F1") + "%)");
                result[f] = best;
            }
            return result;
        }

        private static string Pct(int n, int d) => d == 0 ? "n/a" : (100.0 * n / d).ToString("F1") + "%";
        private static string HeroOf(char f) => Hero.All.First(h => h.Faction == f).Id;

        /// <summary>The best legal single-faction deck: 30 cards by a fixed quality score from the faction plus Neutral.</summary>
        private static string[] BuildMonoDeck(char faction)
        {
            double Quality(Card c)
            {
                if (c.Kind != Kind.Unit) return c.Rules.Contains("Deal ") ? 5 : 2.5;
                return c.Attack * 1.2 + c.Health * .68 - c.Cost * 1.1 + (c.Rush ? 1.5 : 0) + (c.Guard ? 1 : 0) + (c.Unchain > 0 ? 1.5 : 0) + (c.Legendary ? 1.8 : 0) + (c.Faction == faction ? .6 : 0);
            }
            var pool = Catalog.All.Where(c => (c.Faction == faction || c.Faction == 'N') && c.Faction != 'P' && c.Faction != 'X' && c.Kind != Kind.Prophecy && c.Id != Hero.All.First(h => h.Faction == faction).Id)
                .OrderByDescending(Quality).ToList();
            var deck = new List<string> { Hero.All.First(h => h.Faction == faction).Id };
            int heavy = 0;
            foreach (var c in pool)
                for (int copy = 0; copy < (c.Legendary ? 1 : 2) && deck.Count < 30; copy++)
                {
                    // Curve variant: at most six cards costing 5+, so no faction wins or loses just on top-heavy picks.
                    if (CurveDecks && c.Cost >= 5) { if (heavy >= 6) break; heavy++; }
                    deck.Add(c.Id);
                }
            return deck.ToArray();
        }

        private enum Brain { Smart, Random }

        private static int Play(string[] deck0, string[] deck1, string hero0, string hero1, string[] prophecies, Random rng, int seed, Brain b0, Brain b1)
        {
            var m = new Match(deck0, deck1, hero0, hero1, prophecies[rng.Next(prophecies.Length)], prophecies[rng.Next(prophecies.Length)], seed, 24);
            m.ChooseOpeningHand(0, new int[0]);
            m.ChooseOpeningHand(1, new int[0]);
            for (int step = 0; step < 2000 && m.Winner < 0; step++)
            {
                int seat = m.Turn;
                var legal = m.Legal(seat);
                if (legal.Count == 0) return -1;
                Move pick;
                if ((seat == 0 ? b0 : b1) == Brain.Smart) pick = legal.OrderByDescending(x => Score(m, seat, x) + rng.NextDouble() * 4).First();
                else
                {
                    var nonPass = legal.Where(x => x.Kind != ActionKind.Pass).ToList();
                    pick = nonPass.Count > 0 && rng.Next(10) < 8 ? nonPass[rng.Next(nonPass.Count)] : legal[rng.Next(legal.Count)];
                }
                if (!m.Apply(seat, pick)) return -1;
            }
            return m.Winner < 0 ? -1 : (m.Winner == 2 ? -1 : m.Winner);
        }

        /// <summary>Greedy tempo bot: spend mana, take winning or free trades, hit the Bastion when the lane is open, pass last.</summary>
        private static double Score(Match m, int seat, Move x)
        {
            switch (x.Kind)
            {
                case ActionKind.Play:
                    var card = Catalog.Get(m.Players[seat].Hand[x.Slot]);
                    return 100 + m.Cost(seat, card) * 6 + (card.Guard ? 4 : 0);
                case ActionKind.Attack:
                    if (x.Target == 0) return 96;
                    var me = m.Find(x.Slot); var foe = m.Find(x.Target);
                    if (me == null || foe == null) return 40;
                    bool kills = me.Attack >= foe.Hp, survives = foe.Attack < me.Hp;
                    return kills && survives ? 95 : kills ? 78 + foe.Card.Cost : survives ? 60 : 30;
                case ActionKind.Power: return 70;
                case ActionKind.March: return 8;
                default: return 0;
            }
        }
    }
}
