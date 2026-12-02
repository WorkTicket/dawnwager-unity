using System.Linq;

namespace Wolfsun
{
    /// <summary>
    /// A faction is a realm of the Norse cosmos and owns a card pool; a hero is a character who leads a faction (the Hearthstone
    /// class/hero split). Card ids keep their faction letter, and every hero belongs to the faction of the same letter.
    /// More heroes can be added to a faction by listing them in <see cref="Hero.All"/> with that letter, with no other change.
    /// </summary>
    public sealed class Faction
    {
        public readonly char Letter;
        public readonly string Name, Realm, Theme;
        private Faction(char letter, string name, string realm, string theme) { Letter = letter; Name = name; Realm = realm; Theme = theme; }

        public static readonly Faction[] All =
        {
            new Faction('A', "Asgard", "The Æsir", "Oaths, shields and the last light"),
            new Faction('M', "Midgard", "The Mortal Road", "Ferrymen, families and borrowed time"),
            new Faction('J', "Jötunheim", "The Giants", "Ice, stone and ruin that arrives early"),
            new Faction('H', "Helheim", "The Quiet Dead", "Names, wakes and what comes back"),
            new Faction('L', "Útgarð", "The Outer Court", "Illusion, borrowed faces and broken pacts"),
        };

        public static Faction Of(char letter) => All.FirstOrDefault(f => f.Letter == letter);

        /// <summary>Display name for any card faction letter, including Neutral, Token and Prophecy.</summary>
        public static string NameOf(char letter)
        {
            var f = Of(letter);
            if (f != null) return f.Name;
            return letter == 'N' ? "Neutral" : letter == 'X' ? "Token" : "Prophecy";
        }

        public Hero[] Heroes => Hero.All.Where(h => h.Faction == Letter).ToArray();
    }
}
