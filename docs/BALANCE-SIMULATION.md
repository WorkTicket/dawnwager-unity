# Balance simulation

Run on any machine with .NET 8, from `Server/DawnwagerServer` after `dotnet build -c Release`:

    dotnet bin/Release/net8.0/DawnwagerServer.dll --balance 150          # decks built by a fixed quality score
    dotnet bin/Release/net8.0/DawnwagerServer.dll --balance 150 curve    # same, at most six cards costing 5+
    dotnet bin/Release/net8.0/DawnwagerServer.dll --balance 150 tuned    # each faction's deck hill-climbed against the others (about 90 s)

It plays seeded games on the real rules engine. Controls: legal decks (30 cards, two copies, one Mythic, one faction plus Neutral), each faction leads with its own hero, every pairing is played from both seats, results show 95% intervals, and the bot is checked against a random-move bot first (it wins about 80-88%).

## What the first version got wrong

The first run (`ea-45`) gave both factions the same two heroes and used random decks, so its "Jötunheim strongest, Loki weakest" result mostly measured hero powers and deck luck. Ignore that result.

## What the current runs say (2,000+ games each, bots only)

| Faction | quality decks | curve decks | tuned decks |
|---|---|---|---|
| Asgard | 70% | 56% | 64% |
| Midgard | 61% | 67% | 42% |
| Jötunheim | 24% | 78% | 69% |
| Helheim | 54% | 25% | 47% |
| Útgarð | 41% | 24% | 28% |

- **Robust:** Útgarð (the trick faction) is weak in all three runs. A greedy bot cannot use illusion and timing cards well, so some of this is the bot, but no run shows it near 50%.
- **Not robust:** Jötunheim, Helheim and Midgard swap places depending on how the decks are built, so the numbers say little about the cards themselves. Jötunheim goes from 24% to 78% on deck choice alone, which suggests its power depends heavily on picking the right cards.
- **Going first:** Mirror matches show first seat winning 50-53%, within noise of no advantage.

## Is Útgarð underpowered, or is the bot weak with it?

Checked 2026-12-03 by comparing raw unit stats per mana cost across realms (Core catalog, unit cards only): Asgard 1.92, Midgard 1.90, Jötunheim 2.00, Helheim 1.89, Útgarð 1.92. Útgarð's bodies are on par. It also has the most Orders (11) and the longest card text (82 characters on average against 27 to 79 elsewhere), so its strength sits in effects that a greedy bot plays badly. **No card was changed:** buffing Útgarð to satisfy the bot would likely make it too strong for people. Revisit after human playtests, or after the bot learns to hold and time tricks.

**Experiment (2026-12-03):** a bot that holds Orders until they target an enemy unit or nothing else is playable (instead of spending mana greedily) made things worse for Útgarð, 41% to 28%, and moved Jötunheim from 24% to 44% (100 games per pairing, quality decks). So "the bot wastes Útgarð's Orders" is not the explanation, and a crude timing rule is not the fix. The change was reverted so the table above stays comparable. A real answer needs a bot that understands each effect (for example by searching moves ahead), or human playtests.

## Limits

Bots only. These numbers cannot say how strong a card is in human hands. Use them to find cards and factions worth a closer look, then confirm with playtests.
