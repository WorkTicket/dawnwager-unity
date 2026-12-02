# Engagement design notes

Goal: a game people want to come back to because it feels good, not because it nags them. These notes record the research behind that and what is built or still to do.

## What the research says

Sources: [Deconstructor of Fun on Marvel Snap](https://www.deconstructoroffun.com/blog/2022/11/24/marvel-snap-the-one-deconstruction-to-rule-them-all); [Self-Determination Theory and games research (arXiv 2405.12639)](https://arxiv.org/html/2405.12639v1). The SDT paper warns that many causal claims in this area are untested, so treat them as hypotheses to check with players.

1. **Short, fixed sessions** (Marvel Snap: about 4 minutes) create "one more match" loops and make it easy to fit a game into a day.
2. **Simple goals and few actions per turn** keep decisions quick and the game easy to read.
3. **Feedback at three timescales** supports the feeling of competence: immediate (hit effects), sustained (streaks), cumulative (levels, collection).
4. **Choice and expression** (decks, heroes, cosmetics) support autonomy.
5. **Return points on several cadences** (daily, weekly quests) give reasons to come back.
6. **Collection tied to progress** gives rewards a purpose.
7. **Early clarity**: a guided first session that teaches the goal before anything else.

## What Dawnwager already has

Daily quests, a ladder with win streaks, match rewards (Embers and XP with a streak bonus), levels, achievements, a campaign with unlocks, and deck building with hero choice.

## Built in this pass

- **Clarity (the two goals):** The match panel shows Seals (first to 6) and Bastion health for both sides, with "Win: 6 Seals, or break the Bastion" under them.
- **Open-lane cues:** A lane with no defenders says "OPEN LANE · Your units can strike the Bastion" (or "NO DEFENDERS · The foe can strike your Bastion") on the empty row.
- **Slower pacing:** Enemy turns and animations are slower and readable; there is no speed setting.
- **Next up:** The result screen ends with the nearest daily quest and the XP needed for the next level.

## Not built yet (needs design decisions or playtests)

- Weekly quests and a first-win-of-the-day bonus.
- A "close game" recap on losses that points at one decision to reconsider.
- Per-match card rewards tied to the deck played (collection loop).
- Cosmetic card backs and borders as long-term goals (tied to the open Founders edition decision).
- A match length target: check playtest data against a 6 to 10 minute goal.
