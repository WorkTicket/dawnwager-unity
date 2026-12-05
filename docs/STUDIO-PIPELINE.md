# How this game gets built, studio style

## What runs on every push (`.github/workflows/ci.yml`)
- The rules, campaign, AI, ladder and matchmaker suite (`QA/`), about 3 minutes.
- The server build and its self-test.
A red run blocks the merge. The workflow was written without being run on GitHub, so watch the first run and fix it if needed.

## What is still missing: the Unity build job
No machine has compiled this client yet. A real pipeline needs a Unity build on CI (GameCI `unity-builder`) with a Unity licence stored as a repository secret. Until it exists, a human opens the project before each merge. This is the first thing to add once there is a licence.

## Milestones
1. **Compiles and runs.** Zero Console errors, every screen opens, one full battle, one campaign fight, one online duel.
2. **Vertical slice.** Chapter 1 end to end (nine skirmishes, boss), tutorial, collection, deckbuilder. Reviewed on screen by a person.
3. **Content lock.** 161 cards with art reviewed row by row in `ArtBrief/Card-Art-Consistency-Checklist.csv`; chapters 2 to 7 playtested.
4. **Polish.** Animation, audio mix, effects and menus reviewed from recordings.
5. **Release candidate.** Clean-install test, save backup test, store page, legal text, hosted server. See `EARLY-ACCESS-LAUNCH.md`.

## Rules for changes
- One change per commit; commits say what and why.
- Rules and balance changes ship with a test or a simulation result (`BALANCE-SIMULATION.md`, `CAMPAIGN-BALANCE.md`).
- Anything the player sees is reviewed in Unity before merge. Screenshots or a recording go on the pull request.
- Bump `BuildStamp` on every build handed to testers so bug reports name the build.

## Screen tour (F9)
Press F9 in a running build. The game saves a PNG of home, play, collection, story, career, skills and a tutorial battle (opening, 5 s, 12 s) to `tour-<build>` inside Unity's persistent data folder (the path is printed in the Console), plus `report.txt` listing text that does not fit, leaves the screen or overlaps other text. Send the folder with each build so reviews work from pictures.
