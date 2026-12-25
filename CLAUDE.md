# raidiance

A Godot game written in C#.

## How careful to be

This is a hobby project that Tom and a friend make together, played with friends. Build for normal play and accept small flaws.

**The makers** are the two of them. Where a rule needs a maker, either one can decide or ask, and that is enough.

- **Fix and test** what players will notice in a normal Raid: crashes, a stuck game, a Raid that cannot go on, broken core rules, players who see different things.
- **Leave** what is rare, cosmetic or easy to play around, such as a name of very wide letters that runs over its box. Add no code, test or acceptance criterion for it.
- **Report** a flaw you leave in one line under "Known flaws" in the PR or your report. A maker decides whether it gets fixed. Open no issue for it.
- When unsure, take the simple version and report the flaw.

This goes above any skill or document that asks to fix every finding or cover every case.

## Where things live

Read the folders that your ticket needs:

- `src/Shared`: small helpers that several folders use. It uses no other folder and holds no rules of the game.
- `src/Sight`: the rules on who is exposed, who sees whom and how much Light hurts (`LevelOverseer`), and noise. `Picture` has how Line of Sight and Darkness look, with the shaders. F3's view of the rules is `src/LevelOverseerView.cs`.
- `src/Levels`: the Room: walls, floor, tiles and Light Sources.
- `src/Raiders`: a Raider's controls, movement, Health and spawning. `OwnPlayer` has what exists only for the player at this computer, such as the input, the camera and the displays, and `Using` has what E does.
- `src/Enemies`: what all Enemies share, such as the body and Health. `Stalking` has the Stalker and how it decides what to do, and `Pathfinding` has how an Enemy finds its way.
- `src/Weapons`: Weapons, their Shots and the brief Light they make.
- `src/Connecting`: hosting and joining, the names in the Party, launch options. `Internet` has opening the router and the Port Check.
- `src/Menus`: the main menu, the Lobby and the Raid's Esc menu.
- `src/Raid`: a Raid from its start to its Raid Result (`Game`). `src/Main.cs` switches between the menus and the Raid.
- **A fight** spans four of these: attacks in `src/Weapons`, how much Light hurts in `src/Sight`, how Enemies take it and Strike in `src/Enemies`, a Raider's Health in `src/Raiders`.
- **Subfolders** in `src/Sight`, `src/Enemies`, `src/Raiders` and `src/Connecting` only sort the files: their types keep the namespace of the folder above. So does `src/Raid`, whose types are in `Raidiance`.
- `scenes/`: the Godot scenes; `test_room.tscn` is the test Room.
- `tests/`: the rule tests; `tests/multiplayer`, `tests/visibility` and `tests/performance` hold the three checks that run the game.

## Running and testing

Godot 4.8 (.NET) must be on the `PATH` as `godot`. Options for the game come after `--`.

- **Tests**: `dotnet test`. They cover the rules that need no scene.
- **Format**: `dotnet format raidiance.sln`. Run it before committing C#, because CI fails on anything it would change.
- **Multiplayer check**: `python tests/multiplayer/check.py`. Plays scripted sessions with several real instances of the game, and fails on any logged error; the top of `check.py` lists them. `--keep-logs` keeps the logs of runs that pass. CI does not run it: its job in `checks.yml` is switched off. For a ticket, run only the sessions that cover the change, once each: `--only SESSION`. A change to the rules only, with no effect on networking, menus, spawning, movement or scenes, needs just `dotnet test`. `--repeat 10` and `--slow` are only for finding the cause of a random failure, never a routine step, also not in prompts for implementers.
- **Visibility check**: `python tests/visibility/check.py`. Checks on the drawn picture what two players see of each other, that the host's rules agree with it there and across the whole test Room, and that Line of Sight lines up with the walls in a stretched and zoomed window. Leave the keyboard alone while its windows are open, and run only one at a time on this PC, also when subagents work in parallel. Run it after changing Light, Line of Sight, their rules, shaders, window stretch, camera zoom or how characters and walls are drawn; it needs a graphics card, so CI does not run it. While trying things out, `--only PART` checks one part. Each part has its own pair of files, such as `sweep.py` and `sweep.gd`. To photograph one spot instead, add `--shoot X,Y`, also with a hurt Stalker or enlarged; `--help` lists the options. It prints where the PNG went.
- **Performance check**: `python tests/performance/check.py`. Measures for 2 minutes how long the host's ticks take with 6 Stalkers after a Raider, and fails if a tick or a garbage collection pause takes longer than a frame at 60 per second. Run it once per group, after the review fixes, if the group changed what runs in every tick, such as Enemies, the rules on Light and Line of Sight, or how they read the Level. For a single ticket, run it only if it adds a search or a loop over many things to every tick, such as pathfinding. Run it alone, because other work on the PC changes the timings; CI does not run it for the same reason. While trying things out, `--seconds 25` is quicker, but garbage collections are rare.
- **Network cases**: read `docs/agents/network-cases.md` before changing what the computers of a Party send each other, or when a Raid starts or ends. It lists the cases to think through.
- **Looking at pictures**, such as drawing art or checking screenshots: hand the draw, screenshot and look loop to a subagent that returns the file paths and its verdict, so the pictures stay out of the implementing session.
- **Reading a check**: read the text at the top of its `check.py` first, then only the part that you change. Read in full, they fill much of a session.
- **Agreed test seams**: the four checks above. Rules go in the tests, networking in the multiplayer check, anything drawn in the visibility check, tick times and garbage collection in the performance check. Ask only when a ticket needs a fifth.
- **Art**: `python art/export.py` exports every `.aseprite` template to what the game uses and imports it into Godot. It needs Aseprite, which it finds in Steam. `art/templates.json` lists what each template must keep. Only the makers draw in Aseprite.
- **Build**: `dotnet build`. Run it before starting the game from the command line, because `godot` does not rebuild C#.
- **Windows build for friends**: `python tools/export.py`. It writes `builds/raidiance`, a folder to zip and send, which stays out of git. The menu shows its version, and only players with the same version can join each other: a game started from the code has the version `dev`, so play with friends from the build too. Its `raidiance.exe` takes the same launch options, also after `--`.
- **Release**: `gh workflow run release.yml`, or **Run workflow** on GitHub, only on `main` and only when a maker asks for it. It finds the next version from the commits since the last tag, builds the game for Windows, and publishes the zip as a GitHub release with a tag such as `v1.0.3`. A `perf` or a revert counts as a patch too. If no commit calls for a new version, it fails and releases nothing.
- **Pre-release of a branch**: `gh workflow run release.yml --ref <branch>`, also only when a maker asks for it. It lets friends try a branch before it reaches `main`. The version is the next one with the name of the branch and a count, such as `v0.3.0-prototype-weapon-modes.0`, and GitHub marks it as a pre-release. The branch runs its own copy of `release.yml`, so rebase an old branch onto `main` first. To remove one: `gh release delete <tag> --cleanup-tag`.
- **Play from the menu**: `godot --path .`
- **Host** a Raid at once, which is also the quickest way to play alone: `godot --path . -- --host`
- **Join** such a Raid: `godot --path . -- --join 127.0.0.1`
- **Debug view**: F3 on the host shows who is exposed, who sees whom, the Hurt Radii, and each Enemy's state, Sighting and field of view, as the rules decide them. Debug builds only.
- **Win a Raid**: F4 on the host defeats the Boss, which does not exist yet. Debug builds only.
- **Several instances on one PC**: start one host, then one joining instance per extra Raider, each in its own terminal or in the background. `--resolution 960x540 --position 0,0` before the `--` places a window.

## Git

**Work on a new branch.** Before the first edit of any implementation, create one from an up-to-date `main` (`git switch -c <type>/<short-topic>`) and commit there, also when a skill says to commit to the current branch. `main` changes only through a PR.

**Push a branch that has a PR with `python tools/push.py`.** It waits for the checks of that commit and, if they fail, prints why and downloads CI's logs. Find the cause in those logs before fixing it.

**Commit messages follow [Conventional Commits](https://www.conventionalcommits.org)**, so that they map to semantic versions: `<type>[(scope)]: <summary>`, such as `feat(enemies): let a Stalker chase its Raider`. PR titles do too, because a squash merge turns them into the commit message.

- **Types**: `feat` (minor version), `fix` (patch), `perf`, `refactor`, `test`, `docs`, `build`, `ci`, `chore`, and `prototype` for throwaway work that never reaches `main`.
- **Breaking change** (major version): `!` before the colon, such as `feat!: ...`, or a `BREAKING CHANGE:` footer.

**Branch names start with the same types**, so that branches are grouped by category: `feat/stalker-hunts`, `fix/late-join`, `prototype/line-of-sight`. Use the type of the branch's main change. This also holds for the integration branch of `/implement-spec`.

Avoid merge commits. This applies to local branch integration and to merging PRs:

- **Rebase** by default (`git rebase`, `git pull --rebase`, `gh pr merge --rebase`).
- **Squash** when the branch's commits are messy (WIP, fixups, noise): `gh pr merge --squash`.
- **Merge commit** only when conflicts are expected and rebasing would mean resolving them commit by commit.

This holds when a skill says "merge" too: `/implement-spec`'s implementers rebase onto the integration branch, and its merger fast-forwards the integration branch to them. When the tickets form a chain, fast-forward it yourself instead of starting a merger.

## Human work

The makers do a part of the work by hand, to learn. Read `docs/agents/human-work.md` before adding a sound or a picture, and before slicing a spec into tickets.

- **Every sound or picture that an agent makes is named `gen_*`.** Files without the prefix are a maker's work.
- **Every `gen_` sound in the game gets a ticket to replace it by hand.**
- **Tickets labelled `ready-for-human` are for the makers to build.** When one asks for help with such a ticket, use `/coach`, which explains and reviews but never implements.

## Documentation

The code is the source of truth. Markdown holds only what the code cannot say: architecture overviews, the reasons behind decisions (`docs/adr/`), domain language (`GLOSSARY.md`) and conventions like this file. When code needs explaining, make the code clearer: better names, types and structure, or a short comment for a non-obvious *why*. A markdown file that walks through the code goes stale as soon as the code changes.

**Every type in `src/` has a section above it that explains its purpose**: classes, records, structs, interfaces and enums, nested ones too. Types in `tests/` need none. Write it for someone who knows the game but only a little about game engines. Update it in the same commit when the type's purpose or its connections change.

- **`<summary>`**: what the type is for, in terms of the game, in one to three sentences.
- **`<remarks>`**, where useful: which types it works with, as `<see cref="..."/>` links so that one can navigate from class to class, and any non-obvious *why*. Leave out how the code works step by step.
- **Language**: ASD-STE100 Simplified Technical English. Short sentences of at most 25 words, one idea each, active voice, simple present, simple words, no contractions, and always the same word for the same thing. Terms from `GLOSSARY.md` count as technical names: use them as they are written there. `src/Enemies/Stalking/StalkerMind.cs` is an example.

When reviewing, also read `CODING_STANDARDS.md`.

## Agent skills

### Issue tracker

Issues live in GitHub Issues (`tomschinelli/raidiance`) via the `gh` CLI; every issue gets exactly one GitHub issue type (Spec, Epic, Feature, Bug, Task, Idea, Spike, Design, Art) and no type labels. See `docs/agents/issue-tracker.md`.

**When `/implement` starts a ticket, move it to `In Progress` on the project board** before the first edit, with the commands under **Project board** in `docs/agents/issue-tracker.md`. New issues go on the board as `Todo`.

**Before implementing a ticket, check that it fits one session**, with the signs under **Ticket size** in `docs/agents/issue-tracker.md`. If it does not, stop and propose sub-issues instead of starting. A ticket that has sub-issues is a group: implement its sub-issues, not the group.

**To implement a whole group, run `/implement-spec #<group>`.** The group is the spec and its sub-issues are the tickets. It opens one PR whose body closes the group and every sub-issue. Start the next implementer only when the checks of the last push have finished, and give it any failure. Before the code review, settle every problem, limit and open choice that an implementer reported and that matters under **How careful to be**, and list the rest as known flaws. To settle one: the same implementer fixes it, a maker decides it, or the reviewers are told that it is accepted.

**Judge whether Sonnet fits whenever a ticket gets `ready-for-agent`**, and label it `model:sonnet` if so. Implementers of labelled tickets run on Sonnet, all others on Opus. The signs and the fallback are under **Model for a ticket** in `docs/agents/issue-tracker.md`.

**Every `/retro` of a session that implemented tickets also checks their size**, with the measurement and the report format in `docs/agents/retro-ticket-size.md`.

### Triage labels

Default vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Wayfinder labels

Wayfinder tickets carry one `wayfinder:*` label for their kind of work. `wayfinder:grilling` means the ticket needs a grilling session with the user: never resolve it alone. See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
