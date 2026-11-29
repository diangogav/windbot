---
name: "Goat generic executor"
description: "One WindBot executor that pilots any Goat Format deck without per-deck code, measured in the evolution-bot-lab arena, so the 24 Advent bosses are decks as data."
created_at: "2026-11-29T19:32:22Z"

created_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "medium"
---

# Goat generic executor

## 🎯 Goal

Add one WindBot executor, `GoatExecutor`, that plays any Goat Format (TCG April 2005) deck reasonably well without code for each deck. The 24 Advent calendar bosses then become decks plus a few parameters, all run by the same executor.

## 👀 Context

- [`AGENTS.md`](../../../AGENTS.md): architecture, executor rules (`AddExecutor` order is priority, preselection limits, no hidden information), C# 6 syntax for Mono, and the build command (`msbuild WindBot.sln /t:Build /p:Configuration=Release`). The repository has no test project: verification is a build plus real duels.
- [`Game/AI/Executor.cs`](../../../Game/AI/Executor.cs): the virtual hooks (`OnSelectCard(cards, min, max, hint, cancelable)`, `OnSelectTribute`, `OnSelectFusionMaterial`, `OnSelectChain`, `OnBattle`).
- [`Game/AI/DefaultExecutor.cs`](../../../Game/AI/DefaultExecutor.cs): the base class that every deck executor extends.
- [`Game/GameBehavior.cs`](../../../Game/GameBehavior.cs): stores `HINT_SELECTMSG` in `_select_hint` and passes it to the select callbacks as `hint`.
- [`Game/AI/DecksManager.cs`](../../../Game/AI/DecksManager.cs) and [`Game/AI/DeckAttribute.cs`](../../../Game/AI/DeckAttribute.cs): executors are found by `[Deck(name, file, level)]`. The attribute is single-use today.
- [`WindBotInfo.cs`](../../../WindBotInfo.cs) and [`Program.cs`](../../../Program.cs): `DeckFile` and `DeckCode` override the deck list of an executor.
- [`Game/AI/Decks/LuckyExecutor.cs`](../../../Game/AI/Decks/LuckyExecutor.cs): baseline opponent ("activate everything") for the measurements. `OldSchoolExecutor` has no deck file in `Decks/`, so it is not used.
- [`Game/AI/Enums/`](../../../Game/AI/Enums/): shared card tables (`DangerousMonster`, `Floodgate`, `ShouldNotBeTarget`...). The Goat table follows the same style.
- `evolution-bot-lab` (sibling repo): leagues in `leagues/*.json` (`banlist`, `ruleToken`, `gamesPerSide`, `bots[].deck`, `bots[].deckcode`), run with `npm run arena -- run leagues/<file>.json`. Its card database `resources/windbot-cards.cdb` already holds the 188 Goat pre-errata codes.
- `evolution-assets`: `decks/[2005.4 GOAT] Goat Control.ydk` (reference deck), `lflist/goat.lflist.conf` (whitelist `2005.4 GOAT`), `cdb/pre-errata-goat.json` (official code to pre-errata code).
- Meta lists from PWCQ 89 (2026-09), already converted to Goat codes and checked against the whitelist: Chaos Warrior Turbo (Picatron, 1st) and Warrior Gumo Sumo (Ez2Slayu, top 8).
- Ideas only, no code copied: tsoj/yugioh_AI `crates/bot/src/heuristic.rs` (no license) for hint-driven selection and generic priorities; Snarkie/YGOProAIScript (MIT) `AI/decks/Generic.lua` for era card tables and backrow rules.

## 🪜 Phases

### Phase 1: Playable generic executor

Description: a `GoatExecutor` that chooses targets from the core selection hint and follows generic turn priorities, with three Goat decks and a Goat league in the arena that compares it with `Lucky` piloting the same lists.

Public contracts:

- `GoatExecutor : DefaultExecutor` in `Game/AI/Decks/GoatExecutor.cs`, registered as `[Deck("Goat", "AI_GoatControl")]`.
  - `override IList<ClientCard> OnSelectCard(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)`
  - `override IList<ClientCard> OnSelectTribute(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)`
  - `override IList<ClientCard> OnSelectFusionMaterial(IList<ClientCard> cards, int min, int max)`
  - Constructor `AddExecutor` order: activate, Special Summon, Normal Summon (empty field or beats the best opposing ATK), set a monster when behind, change position, go to Battle Phase when an attack wins, set Spells/Traps in Main Phase 2 (3 per turn at most).
- `CardValue` static helper in `Game/AI/CardValue.cs`.
  - `static int Value(ClientCard card)`: max(ATK, DEF) for monsters, a fixed value for Spells/Traps, 1500 for face-down cards, minus a penalty per tribute when the card is in hand.
  - `static IList<ClientCard> ByHint(IList<ClientCard> cards, int hint, int min, int max, int botPlayer)`: own cards with a gain hint (to hand, summon, special summon, face-up, equip, to field) highest value first; own cards as cost (release, discard, material) lowest first; opposing cards highest first, except equip, which goes to the lowest.
- Deck files in `Decks/`: `AI_GoatControl.ydk`, `AI_GoatChaosWarrior.ydk`, `AI_GoatWarriorGumo.ydk`.
- Arena league `evolution-bot-lab/leagues/goat.json`: banlist `2005.4 GOAT`, rule token for Goat, `Goat` against `Lucky` with each list as `deckcode`.

To-do:

- [ ] Add `CardValue` with `Value` and `ByHint`, using the `HINTMSG_*` codes of the core.
- [ ] Add `GoatExecutor` with the three select overrides and the generic `AddExecutor` priorities.
- [ ] Register the class in `WindBot.csproj` (old-style project: files are listed by hand).
- [ ] Add the three Goat deck files.
- [ ] Add `leagues/goat.json` in evolution-bot-lab and run it: report win rate of `Goat` against `Lucky` per list, and decision logs of one duel.
- [ ] Verify the changes in terms of typechecking, linting and tests using the project's verification command (build of `WindBot.sln` in Release through the arena Docker image, then the league run; the repository has no automated tests). Fix issues if any.
- [ ] STOP. Present the changes to the user for review and suggest commit messages (or pull request titles, when the phases are implemented through pull requests). Do NOT proceed to the next phase until the user explicitly asks.

### Phase 2: Goat card table and chain responses

Description: a curated table of Goat cards by role, used to answer chains and to avoid bad targets and attacks, measured again in the same league.

Public contracts:

- `GoatCards` in `Game/AI/Enums/GoatCards.cs`: card id sets `Removal`, `Negation`, `Protection`, `DoNotAttack`, `DoNotDestroy`, `ChainBlockers`, with official and pre-errata codes for each card (about 200 cards).
- `GoatExecutor`:
  - `override void OnSelectChain(IList<ClientCard> cards)` hook use and activation conditions for chain responses: respond when the opponent chains a card from `Removal` that targets or hits our field, keep `Negation` traps for summons and removal of high value, never chain to our own chain unless the card is in `Protection`.
  - Attack and target filters that skip cards in `DoNotAttack` and `DoNotDestroy`.

To-do:

- [ ] Build `GoatCards` from the Goat whitelist, the `category` field of the card database and the era tables of Snarkie's `Generic.lua`.
- [ ] Add the chain response rules and the attack and target filters to `GoatExecutor`.
- [ ] Run `leagues/goat.json` again and compare with the Phase 1 results.
- [ ] Verify the changes in terms of typechecking, linting and tests using the project's verification command (build of `WindBot.sln` in Release through the arena Docker image, then the league run; the repository has no automated tests). Fix issues if any.
- [ ] STOP. Present the changes to the user for review and suggest commit messages (or pull request titles, when the phases are implemented through pull requests). Do NOT proceed to the next phase until the user explicitly asks.

### Phase 3: Many bosses on one executor

Description: several named bots share `GoatExecutor`, each with its own deck and a few behaviour parameters, so a new boss is a deck file plus one data entry.

Public contracts:

- `DeckAttribute` with `[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]`, so one class carries several `[Deck(...)]` entries. Alternative if the change is rejected: select the list with `DeckFile` from the server.
- `Decks/goat-bosses.json`: one entry per boss with `name`, `deckFile`, `aggression` (0-1), `holdTraps` (bool), `chainLifeFloor` (LP).
- `GoatBossProfile` in `Game/AI/GoatBossProfile.cs`: `static GoatBossProfile For(string deckName)`, with defaults when a deck has no entry.
- Two themed sample decks (one by monster type, one by attribute) with their entries.

To-do:

- [ ] Allow multiple `[Deck]` attributes and check that `DecksManager.Init` registers all of them.
- [ ] Add `goat-bosses.json`, `GoatBossProfile`, and read the parameters in `GoatExecutor`.
- [ ] Add the two themed sample decks and their league entries; run the league and check that the parameters change the play (for example fewer attacks with low `aggression`).
- [ ] Verify the changes in terms of typechecking, linting and tests using the project's verification command (build of `WindBot.sln` in Release through the arena Docker image, then the league run; the repository has no automated tests). Fix issues if any.
- [ ] STOP. Present the changes to the user for review and suggest commit messages (or pull request titles, when the phases are implemented through pull requests). Do NOT proceed to the next phase until the user explicitly asks.

## ⏭️ Next step

Implement Phase 1: the playable `GoatExecutor` with hint-driven targets, generic priorities, three Goat decks and the Goat league in the arena.

Bosses on parade, piloted by 🐢 💨 (Turbotuga™, [Codely](https://codely.com)'s mascot).
