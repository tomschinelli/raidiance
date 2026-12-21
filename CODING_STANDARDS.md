# Coding standards

Read by the reviewer. Each rule is a judgement call; anything mechanical belongs in a check instead.

## Domain language

A new domain idea, one a player or the game's rules would name, gets a `GLOSSARY.md` entry in the same PR. Its name in code matches the entry and does not clash with an existing term: a Raider's `UseRange` and a Light Source's `ReachInTiles` are two ideas, so they carry two words.

## Class sections

The section above each type in `src/` follows the rule under **Documentation** in `CLAUDE.md`. The reviewer checks that no type lacks one, that a changed type's section is still true, that a reader who knows the game but little about game engines understands it, and that it is Simplified Technical English.
