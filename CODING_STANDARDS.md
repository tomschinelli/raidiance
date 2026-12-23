# Coding standards

Read by the reviewer. Each rule is a judgement call; anything mechanical belongs in a check instead.

## What is worth a finding

Report what matters under **How careful to be** in `CLAUDE.md`. List smaller flaws in one line each under "Known flaws"; they do not need a fix. A test or guard for an unlikely case is itself a finding: suggest removing it.

## Domain language

A new domain idea, one a player or the game's rules would name, gets a `GLOSSARY.md` entry in the same PR. Its name in code matches the entry and does not clash with an existing term: a Raider's `UseRange` and a Light Source's `ReachInTiles` are two ideas, so they carry two words.

A change to a rule of the game updates every `GLOSSARY.md` entry that states the old rule, not only the entry of the new idea: once a Raider could be Downed, **Health** no longer always came back by itself.

## Class sections

The section above each type in `src/` follows the rule under **Documentation** in `CLAUDE.md`. The reviewer checks that no type lacks one, that a changed type's section is still true, that a reader who knows the game but little about game engines understands it, and that it is Simplified Technical English.

## Names

A method that changes state has a verb as its name, and a name that starts with `Is` or `Has` only answers a question: `RaidEnding.Tick`, not `RaidEnding.IsDecidedNow`. One word does not name both doing something and having it done: `TickReviving` for reviving another, `Revive` for being revived.

## Reuse

Code uses or extends the helper, constant, group or test fake that already exists. The change that adds a shared one also moves the older copies over to it.
