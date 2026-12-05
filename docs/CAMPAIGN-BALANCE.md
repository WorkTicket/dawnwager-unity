# Campaign difficulty

Each chapter has ten battles: nine skirmishes that grow steadily stronger, then the boss. Foes now get steadily harder from the first fight to the boss through three dials, all in `Assets/Scripts/Core/Campaign.cs`:

1. **How well the foe plays** (`Campaign.AiLevel`). Early fights mix in many Easy (random) moves, mid fights play Normal, late fights often play Hard, and the boss always plays Hard. The mix changes a little every fight.
2. **Deck strength** (`SkirmishDeckLow` and `SkirmishDeckHigh`, per chapter). Each skirmish deck is built from the foe faction's cards ranked by quality, sliding from weaker cards toward stronger ones.
3. **Bastion health** (`FoeHealth`). Rises through the chapter and stays below the boss.

The boss deck is the chapter's themed deck for Chapter 1 and a quality-ranked deck for the rest (`BossStrength`).

The foe's difficulty in campaign no longer follows the Opponent Skill setting. That setting still applies to practice and quick duels.

## Measured curve

A bot (Normal difficulty, the best deck the chapter rewards allow) plays 100 games per fight. Win rate in percent:

| Chapter | Skirmishes 1 to 9 | Boss |
|---|---|---|
| 1 | 100 100 100 100 100 100 87 85 67 | 57 |
| 2 | 97 80 90 95 92 82 82 70 65 | 45 |
| 3 | 97 100 97 100 100 95 92 87 97 | 42 |
| 4 | 100 97 100 100 97 95 82 77 67 | 15 |
| 5 | 100 97 100 92 95 80 55 47 22 | 27 |
| 6 | 100 100 100 100 100 92 95 92 65 | 52 |

Six chapters (the Naglfar chapter was cut). Known rough spots: chapter 3's last skirmish is easier than its boss by a wide gap, chapter 4's boss (Fenrir) is very hard at 15%, and chapter 5's ninth skirmish dips to 22%. These need tuning with real play data.

Skirmishes rise in difficulty overall; the bot numbers are noisy at 100 games per fight.

## Art mapping

The campaign atlases still hold ten skirmish portraits plus the boss. The fifth skirmish was cut, so `Campaign.ArtCell(battle)` skips atlas cell 5 (0-based 4) and sends the boss to cell 11 (0-based 10). Cell 5 is unused.

## Limits

- The bot is not a human. A human will usually beat Normal AI more easily than a bot does, so the real boss win rates are probably higher.
- Win rates are very sensitive to deck strength near the top: a small step can move a boss by 30 points. Re-run the tool after any card change.

## Re-running

    cd tools/campaign-curve
    # build with the server project's Core sources and UnityStub.cs, then run: dotnet <dll> 100

The full headless suite is in `QA/Program.cs`.
