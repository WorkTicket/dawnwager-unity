using System;
using System.Collections.Generic;
using System.Linq;

namespace Wolfsun
{
    public sealed class Hero
    {
        public readonly string Id, Name, Title, Power, Description, PowerId;
        private Hero(string id,string name,string title,string power,string desc, string powerId=null){Id=id;Name=name;Title=title;Power=power;Description=desc;PowerId=powerId??id;}
        private static readonly Hero Ferrier = new Hero("M23","Runa","The Ice Ferrier","Call the Ferry","Summon a 1/2 Ferryhand in either lane.");
        private static readonly Hero BeaconKeeper = new Hero("M24","Eydis","Beacon Keeper","Light the Ferry","Summon a 1/2 Ferryhand in either lane.","M23");
        public static readonly Hero[] All={
            new Hero("A23","Thor","Last Light","Shield of Asgard","Give an allied unit Shield."),
            new Hero("H23","Hel","Keeper of the Names","Keep the Names","Heal an allied unit for 3 or your Bastion for 2."),
            new Hero("J23","Fenrir","Chainbreaker","Snap the Chain","Deal 2 damage to an enemy unit."),
            new Hero("L23","Loki","Oathbreaker","Silver Tongue","Give an enemy unit −2 Attack this round."),
            new Hero("A24","Týr","The Open Hand","Oathguard's Vow","Give an allied unit Shield.","A23"),
            new Hero("H24","Garmr","Door of the Dead","Barrow Vigil","Heal an allied unit for 3 or your Bastion for 2.","H23"),
            new Hero("J24","Surtr","The Coming Fire","Emberbrand","Deal 2 damage to an enemy unit.","J23"),
            new Hero("L24","Angrboða","Who Warned Us","Ironwood Warning","Give an enemy unit −2 Attack this round.","L23"),
            new Hero("A25","Heimdall","Watcher of Bifröst","Watch the Span","Give an allied unit Shield.","A23"),
            new Hero("A26","Freyja","Lady of Fólkvangr","Falcon Mantle","Give an allied unit Shield.","A23"),
            new Hero("M25","Sigurd","The Völsung","River Crossing","Summon a 1/2 Ferryhand in either lane.","M23"),
            new Hero("M26","Guðrún","Daughter of Gjúki","Rally the Shore","Summon a 1/2 Ferryhand in either lane.","M23"),
            new Hero("M27","Helgi","Hundingsbane","Call the Oars","Summon a 1/2 Ferryhand in either lane.","M23"),
            new Hero("M28","Gunnar","King of the Burgundians","Gather the Crew","Summon a 1/2 Ferryhand in either lane.","M23"),
            new Hero("H25","Baldr","The Beloved","Light Beyond Death","Heal an allied unit for 3 or your Bastion for 2.","H23"),
            new Hero("H26","Höðr","The Blind God","Barrow Reprieve","Heal an allied unit for 3 or your Bastion for 2.","H23"),
            new Hero("J25","Skaði","Huntress of the Peaks","Winter's Aim","Deal 2 damage to an enemy unit.","J23"),
            new Hero("J26","Hrímnir","The Frost Giant","Hoarfrost Blow","Deal 2 damage to an enemy unit.","J23"),
            new Hero("L25","Sigyn","The Steadfast","Hold the Bowl","Give an enemy unit −2 Attack this round.","L23"),
            new Hero("L26","Jörmungandr","The World Serpent","Coil of Midgard","Give an enemy unit −2 Attack this round.","L23")
        };
        public char Faction=>Id[0];
        public string FactionName=>Wolfsun.Faction.NameOf(Faction);
        public static Hero Info(string id) => Find(id) ?? throw new InvalidOperationException("Unknown hero: " + id);
        public static string PowerFor(string id) => Find(id)?.PowerId;
        public static string PlayableId(string id) => id == "M23" ? "M25" : id == "M24" ? "M26" : id;

        private static Hero Find(string id) => id == Ferrier.Id ? Ferrier :
            id == BeaconKeeper.Id ? BeaconKeeper : All.FirstOrDefault(hero => hero.Id == id);
    }
    public sealed class Chapter
    {
        public readonly string Name,Boss,Hero,Portrait,DeckName,First,Second,Before,After,Unlock;
        public readonly int Health;
        public Chapter(string name,string boss,string hero,string portrait,string deck,string first,string second,int health,string before,string after,string unlock="")
        {Name=name;Boss=boss;Hero=hero;Portrait=portrait;DeckName=deck;First=first;Second=second;Health=health;Before=before;After=after;Unlock=unlock;}
    }
    public static class Campaign
    {
        public static readonly Chapter[] Chapters={
            new Chapter("Fimbulwinter","Runa, Ice Ferrier","M23","M23","No One Left Behind","P01","P02",15,
                "Three winters come without a summer between them. As Midgard freezes, Runa guards the last ferry. Win her trust and bring the stranded families across.",
                "The ferry reaches shore. Above Midgard, the wolves close in on the sun and moon.","M23"),
            new Chapter("Heimdall’s Horn","The Oathguard","A24","A24","The Lantern Guard","P04","P05",19,
                "The bonds of Fenrir tear loose and the sea surges inland. Heimdall sounds Gjallarhorn to warn the gods. The Oathguard hold the road to Bifröst. Earn passage before the bridge breaks.",
                "The road opens. Across the worlds, the last note of the horn is still ringing."),
            new Chapter("The Road to Hel","Hel, Keeper of the Names","H23","H23","The Long Wake","P04","P02",21,
                "Hermóðr once rode this road to plead for Baldr. Hel agreed to release him if all things wept, but one voice refused. Seek a hearing with Hel before you ride to the final battle.",
                "Hel lets the living leave. Baldr will return after the old world falls.","H23"),
            new Chapter("Naglfar Sets Sail","The Mountain Host","J23","J21","Winter on Credit","P01","P03",22,
                "Jörmungandr churns the sea and the ship Naglfar breaks loose. A host of giants comes ashore. Hold the landing long enough to reach Vígríðr.",
                "The landing is won. Beyond the surf, the serpent rises and the giants march inland."),
            new Chapter("Fenrir at Vígríðr","Fenrir, Chainbreaker","J23","J23","Ferry of Giants","P05","P03",23,
                "On Vígríðr, Fenrir swallows Odin. Víðarr steps forward to avenge his father. Hold the wolf’s attention while Víðarr closes in.",
                "Víðarr avenges Odin. The wolf falls, and the plain grows quiet for a breath.","J23"),
            new Chapter("Loki at the Broken Bridge","Loki, Oathbreaker","L23","L23","False Colors","P02","P06",24,
                "Loki has broken free and fights against the gods. Heimdall meets him on the field. Hold the road so the people behind you can escape the fighting.",
                "Heimdall and Loki fall by each other’s hand. The survivors head for Hoddmímir’s wood.","L23"),
            new Chapter("Surtr’s Fire","Surtr, the Coming Fire","J24","J24","The Burial Avalanche","P06","P01",24,
                "Surtr comes from Múspell with a burning sword. Freyr falls and fire takes the world. Hold the last crossing long enough for Líf and Lífþrasir to reach the sheltering wood.",
                "A green earth rises from the sea. Baldr returns, and Líf and Lífþrasir step out into the new daylight.")
        };
        public static int ChapterAtProgress(int progress) => Math.Max(0, Math.Min(progress, Chapters.Length - 1));
        public static bool CanPlayChapter(int chapter, int progress) => chapter >= 0 && chapter < Chapters.Length && chapter <= progress;

        /// <summary>Nine skirmishes that grow steadily stronger, then the boss: ten battles in every chapter.</summary>
        public const int SkirmishesPerChapter = 9;
        /// <summary>The campaign atlases still hold ten skirmish portraits plus the boss; this one is no longer used (a fifth-fight foe that was cut).</summary>
        public const int CutArtCell = 4;
        /// <summary>Atlas cell (0-based) holding a battle's portrait: skirmishes skip the cut cell, the boss is always cell 10.</summary>
        public static int ArtCell(int battle) => battle >= SkirmishesPerChapter ? 10 : battle < CutArtCell ? battle : battle + 1;

        private static readonly string[][] ChapterOpponents =
        {
            new[] { "Lantern Runner", "Frostbank Trapper", "Ford Watcher", "Ice Oarsman", "Snowfield Scout", "Ferry Militia", "Breakwater Guard", "Hearth Warden", "Longboat Captain" },
            new[] { "Bridge Squire", "Ring Smith", "Gate Lookout", "Hall Spear", "Banner Warden", "Raven Marshal", "Valkyrie Escort", "White-Hall Veteran", "Horn Captain" },
            new[] { "Grave Candle Bearer", "Barrow Drifter", "Lamp Tender", "Threshold Warden", "Bone Listener", "Mound Crossing Guide", "Winter Witness", "Barrow Bailiff", "Guest of the Barrow" },
            new[] { "Crag Rat", "Frost-Born Porter", "Basalt Whelp", "Outcrop Hunter", "Ice-Maw Bruiser", "Gorge Keeper", "Granite Mother", "Old Road Raider", "Naglfar Helmsman" },
            new[] { "Wolf Pup", "Crag Tracker", "Ironwood Whelp", "Chain Tinker", "Rime Brute", "Mountain-Back Bear", "Ironwood Brood Warden", "Wolf Keeper", "Chain Warder" },
            new[] { "Ice-Road Pickpocket", "White Hare", "Wandering Double", "Mouth of Rumor", "Borrowed Raven", "Promise Thief", "Ash-Mask Performer", "Treaty Keeper", "Winter Envoy" },
            new[] { "Cinder Scout", "Ash Spear", "Smoke Runner", "Charcoal Smith", "Blackglass Guard", "Furnace Keeper", "Ash Captain", "Fire Jötunn", "Last Gate Warden" }
        };

        public static int BattleAtProgress(int chapter, int completedChapters, int completedBattles) =>
            chapter < completedChapters ? SkirmishesPerChapter :
            chapter == completedChapters ? Math.Max(0, Math.Min(SkirmishesPerChapter, completedBattles)) : 0;

        public static string FoeName(int chapter, int battle) =>
            battle == SkirmishesPerChapter ? Chapters[chapter].Boss : ChapterOpponents[chapter][battle];

        /// <summary>
        /// The nine skirmishes climb in strength from the first fight to the last, and the boss sits above all of them.
        /// Two dials rise together: the foe's Bastion health and how strong its deck is (see <see cref="EnemyDeck(int,int)"/>).
        /// </summary>
        public static int FoeHealth(int chapter, int battle)
        {
            int bossHealth = Chapters[chapter].Health;
            return battle == SkirmishesPerChapter ? bossHealth : Math.Min(bossHealth - 1, Math.Max(12, bossHealth - 9 + SkirmishHealthBonus[chapter] + (int)(battle * SkirmishHealthRamp)));
        }
        public const float SkirmishHealthRamp = 1.1f;
        /// <summary>How weak the first skirmish deck is, as a share of the card pool skipped from the top (0 = full strength from the start).</summary>
        /// <summary>First and last skirmish deck strength per chapter (0 weakest, 1 the faction's best). Tuned so each chapter climbs evenly against the cards the player has by then.</summary>
        private static readonly float[] SkirmishDeckLow = { .10f, .50f, .55f, .50f, .50f, .70f, .55f };
        private static readonly float[] SkirmishDeckHigh = { .60f, .82f, .88f, .80f, .80f, 1.0f, .84f };

        private static float CardQuality(Card card)
        {
            if (card.Kind != Kind.Unit) return card.Rules.Contains("Deal ") ? 2.5f : 1f;
            return card.Attack * 1.2f + card.Health * .68f - card.Cost * 1.1f + (card.Rush ? 1.5f : 0) + (card.Guard ? 1.0f : 0) + (card.Unchain > 0 ? 1.5f : 0);
        }

        /// <summary>
        /// How well the foe plays on one move: 0 Easy, 1 Normal, 2 Hard. Early skirmishes mostly blunder, mid ones play normally,
        /// late ones often play at Hard, and the boss always does. `roll` is a fresh random number in [0,1) per move, so the
        /// change from fight to fight is gradual instead of a switch.
        /// </summary>
        public static int AiLevel(int chapter, int battle, double roll)
        {
            if (battle >= SkirmishesPerChapter) return 2;
            double easy = Math.Max(0, AiEasyStart - AiEasyDrop * battle);
            double hard = battle < 4 ? 0 : Math.Min(1, (battle - 3) * AiHardStep);
            if (roll < easy) return 0;
            return roll > 1 - hard ? 2 : 1;
        }
        /// <summary>Plain-word difficulty of a fight, shown on the campaign map so the climb is visible.</summary>
        public static string ThreatName(int battle) =>
            battle >= SkirmishesPerChapter ? "Boss" : battle <= 2 ? "Gentle" : battle <= 5 ? "Fair" : "Fierce";
        public const double AiEasyStart = .6, AiEasyDrop = .07, AiHardStep = .14;

        /// <summary>Per-chapter nudge to skirmish Bastion health, because factions differ in how hard their cards hit.</summary>
        private static readonly int[] SkirmishHealthBonus = { 0, 0, 3, -2, -2, 4, 0 };
        /// <summary>Boss deck strength, 0 to 1 of the best deck the faction can build. Negative keeps the themed deck.</summary>
        private static readonly float[] BossStrength = { -1f, .70f, .85f, .65f, .68f, 1f, .74f };

        private static string[] QualityDeck(char faction, float strength, bool legends)
        {
            var ranked = Catalog.All.Where(card => (card.Faction == faction || card.Faction == 'N') && (legends || !card.Legendary) && card.Kind != Kind.Prophecy)
                .OrderByDescending(card => CardQuality(card) + (card.Legendary ? 1.8f : 0)).ThenBy(card => card.Id).ToArray();
            const int distinct = 15;
            int range = Math.Max(0, ranked.Length - distinct);
            int start = (int)Math.Round(range * (1f - Math.Max(0f, Math.Min(1f, strength))));
            var window = ranked.Skip(start).Take(distinct).ToList();
            // Keep every deck playable: always at least five cheap units to start with.
            foreach (var cheap in ranked.Where(card => card.Kind == Kind.Unit && card.Cost <= 2))
            {
                if (window.Count(card => card.Kind == Kind.Unit && card.Cost <= 2) >= 5) break;
                if (window.Contains(cheap)) continue;
                int swap = window.FindLastIndex(card => card.Kind != Kind.Unit || card.Cost > 3);
                if (swap < 0) break;
                window[swap] = cheap;
            }
            var deck = new List<string>();
            foreach (var card in window) { deck.Add(card.Id); if (!card.Legendary) deck.Add(card.Id); }
            // Mythics appear once, so top up with second copies of the strongest non-Mythic cards to reach 30.
            foreach (var card in window.Where(card => !card.Legendary).Concat(window.Where(card => !card.Legendary)))
            {
                if (deck.Count >= 30) break;
                if (deck.Count(id => id == card.Id) < 2) deck.Add(card.Id);
            }
            // Still short (a window full of Mythics): fill from the next-best cards.
            foreach (var card in ranked.Where(card => !card.Legendary))
                while (deck.Count < 30 && deck.Count(id => id == card.Id) < 2) deck.Add(card.Id);
            return deck.Take(30).ToArray();
        }

        public static string[] EnemyDeck(int chapter, int battle)
        {
            if (battle == SkirmishesPerChapter) return EnemyDeck(chapter);
            // Opening fights draw from the weaker end of the faction's cards; each later fight slides the window toward its best.
            float climb = Math.Min(1f, battle / (float)(SkirmishesPerChapter - 1));
            // Convex climb: the best cards hit disproportionately hard, so approach them slowly and the difficulty rises evenly.
            return QualityDeck(Chapters[chapter].Hero[0], SkirmishDeckLow[chapter] + (SkirmishDeckHigh[chapter] - SkirmishDeckLow[chapter]) * climb, false);
        }

        public static bool HeroUnlocked(string id, int completedChapters)
        {
            if (id == "A23" || (id != "M23" && Chapters.Take(completedChapters).Any(chapter => chapter.Unlock == id))) return true;
            switch (id)
            {
                case "M25": case "M26": case "M27": case "M28": return completedChapters >= 1;
                case "A24": case "A25": case "A26": return completedChapters >= 2;
                case "H24": case "H25": case "H26": return completedChapters >= 3;
                case "J25": case "J26": return completedChapters >= 5;
                case "L24": case "L25": case "L26": return completedChapters >= 6;
                case "J24": return completedChapters >= 7;
                default: return false;
            }
        }

        /// <summary>Practice skirmish modifiers for EA depth without new story art.</summary>
        public static readonly (string Name, int Health, string First, string Second, string Deck)[] Skirmishes =
        {
            ("Ferry Clash", 18, "P01", "P04", "No One Left Behind"),
            ("Horn Echo", 20, "P04", "P05", "The Lantern Guard"),
            ("Ash Tide", 22, "P06", "P03", "Winter on Credit"),
            ("Broken Oath", 24, "P02", "P06", "False Colors"),
            ("Last Ember", 21, "P05", "P01", "The Burial Avalanche"),
            ("Honor Guard", 22, "P04", "P05", "The Last Honor Guard"),
            ("Wrong Side of the River", 19, "P01", "P02", "Wrong Side of the River"),
            ("Oathbreaker’s Debt", 23, "P02", "P03", "The Broken Oath")
        };
        private static readonly string[] Pools={"MN","AN","HN","JN","JMN","LN","AHJMLN"};
        public static string[] Starter => Catalog.Deck("A01 A01 A02 A02 A03 A03 A05 A05 A06 A06 A09 A09 A10 A10 A11 A11 A12 A12 A14 A14 A19 A19 N01 N01 N03 N03 N06 N06 N11 N11");
        public static IEnumerable<string> Rewards(int chapter)
        {
            if(chapter==Chapters.Length-1)return Catalog.All.Where(c=>c.Faction!='X'&&c.Faction!='P').Select(c=>c.Id);
            var pool=Pools[chapter];int ceiling=chapter<2?4:chapter<4?5:chapter<6?8:10;
            var award=Catalog.All.Where(c=>pool.Contains(c.Faction)&&c.Cost<=ceiling).Select(c=>c.Id).ToList();
            if(Chapters[chapter].Unlock.Length>0)award.Add(Chapters[chapter].Unlock);
            return award;
        }
        public static string[] EnemyDeck(int chapter)=>BossStrength[chapter]<0?Catalog.Deck(Catalog.ThemedDecks[Chapters[chapter].DeckName]):QualityDeck(Chapters[chapter].Hero[0],BossStrength[chapter],true);
        public static string[] Recommend(IEnumerable<string> unlocked,string hero)
        {
            var owned=new HashSet<string>(unlocked);
            char home=hero[0];
            var cards=Catalog.All.Where(c=>owned.Contains(c.Id)).ToArray();
            if(cards.Length<=15)return Starter;
            char secondary=cards.Where(c=>c.Faction!=home&&c.Faction!='N')
                .GroupBy(c=>c.Faction).OrderByDescending(g=>g.Sum(c=>c.Attack+c.Health)).Select(g=>g.Key).FirstOrDefault();
            var result=new List<string>();
            float Quality(Card card)
            {
                float identity=card.Faction==home?.6f:0;
                if(card.Kind!=Kind.Unit)return card.Rules.Contains("Deal ")?2.5f:1f;
                return card.Attack*1.2f+card.Health*.68f-card.Cost*1.1f+identity
                    +(card.Rush?1.5f:0)+(card.Guard?1.0f:0)+(card.Unchain>0?1.5f:0)+(card.Legendary?1.8f:0);
            }
            var pool=cards.Where(c=>c.Faction==home||c.Faction==secondary||c.Faction=='N').ToArray();
            void Take(Func<Card,bool> filter,int count)
            {
                foreach(var card in pool.Where(filter).OrderByDescending(Quality).ThenBy(c=>c.Id))
                    while(count>0&&result.Count<30&&result.Count(x=>x==card.Id)<(card.Legendary?1:2))
                    {result.Add(card.Id);count--;}
            }
            Take(c=>c.Kind==Kind.Unit&&c.Cost<=2,12);
            Take(c=>c.Kind==Kind.Unit&&c.Cost>=3&&c.Cost<=4,8);
            Take(c=>c.Kind==Kind.Unit&&c.Cost>=5,6);
            Take(c=>c.Kind==Kind.Order&&c.Rules.Contains("Deal "),4);
            Take(c=>c.Kind==Kind.Unit,30);
            Take(c=>true,30);
            return LegalDeck(result,owned)?result.ToArray():Starter;
        }

        public static bool LegalDeck(IEnumerable<string> sequence,IEnumerable<string> unlocked)
        {
            if(sequence==null||unlocked==null)return false;
            var deck=sequence.ToArray();var owned=new HashSet<string>(unlocked);
            if(deck.Length!=30||deck.Any(id=>!owned.Contains(id)||!Catalog.All.Any(c=>c.Id==id&&c.Faction!='P'&&c.Faction!='X')))return false;
            return deck.Select(id=>Catalog.Get(id).Faction).Where(f=>f!='N').Distinct().Count()<=2
                &&deck.GroupBy(x=>x).All(g=>g.Count()<=(Catalog.Get(g.Key).Legendary?1:2));
        }
    }
}
