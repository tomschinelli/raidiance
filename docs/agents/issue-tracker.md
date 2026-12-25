# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues in `tomschinelli/raidiance`. Use the `gh` CLI for all operations.

## Issue types

Every issue gets exactly one GitHub **issue type** (`--type`), and no type labels: the kind of an issue is its type. This repo has one type per kind. Never default everything to `Task`: pick the type from what the issue *is*.

| Type      | Use for                                                                 | Template                               |
| --------- | ----------------------------------------------------------------------- | -------------------------------------- |
| `Spec`    | PRD/spec: problem, solution, user stories, decisions. Gets sliced.      | `.github/ISSUE_TEMPLATE/1-spec.yml`    |
| `Epic`    | Large body of work tracked via sub-issues                               | `.github/ISSUE_TEMPLATE/2-epic.yml`    |
| `Feature` | One vertical slice of player- or dev-facing behaviour                   | `.github/ISSUE_TEMPLATE/3-feature.yml` |
| `Bug`     | Something is broken or behaves unexpectedly                             | `.github/ISSUE_TEMPLATE/4-bug.yml`     |
| `Task`    | Technical work with no user-facing change (refactor, tooling, CI, deps) | `.github/ISSUE_TEMPLATE/5-task.yml`    |
| `Idea`    | Rough proposal, not yet agreed or refined                               | `.github/ISSUE_TEMPLATE/6-idea.yml`    |
| `Spike`   | Time-boxed research or prototype to answer a question                   | `.github/ISSUE_TEMPLATE/7-spike.yml`   |
| `Design`  | Game design: mechanics, balancing, level layout                         | `.github/ISSUE_TEMPLATE/8-design.yml`  |
| `Art`     | Sprites, audio, models, UI art and other assets                         | `.github/ISSUE_TEMPLATE/9-art.yml`     |

The types are defined on the owner account (`tomschinelli`). A new kind becomes a new type there (GraphQL `createIssueType`), never a label.

### Which type each skill produces

- `/to-spec` → `Spec`.
- `/to-tickets` vertical slices → `Feature`. Expand / migrate / contract batches of a wide refactor, and pure tooling/CI/dependency tickets → `Task`. A ticket whose deliverable is an asset → `Art`; one that settles a game-design question (mechanics, balance, level layout) → `Design`.
- `/triage`: a confirmed defect → `Bug`; a vague request not yet worth a spec → `Idea`; otherwise keep or correct the type the reporter chose.
- `/wayfinder`: the map → `Epic`; `research` and `prototype` tickets → `Spike`; `grilling` tickets → `Design` when about game design, else `Spike`; `task` tickets → `Feature` or `Task` per the rules above.
- Anything else: pick from the table. When unsure between `Feature` and `Task`, ask: does a player or developer see new behaviour? Then `Feature`.

### Body format

Follow the sections of the matching template in `.github/ISSUE_TEMPLATE/` (use them as `### Heading` sections in the body). Titles carry no prefix such as `[Spike] `: the issue type already shows the kind.

## Ticket size

A ticket must fit one fresh agent session, including its checks. [Fire Shots](https://github.com/tomschinelli/raidiance/issues/24) did not: it held about eight behaviours, changed 47 files and filled the session. Check this when `/to-tickets` drafts a ticket and again before `/implement` starts one. Signs that a ticket is too big:

- more than about five acceptance criteria, or more than about five bullets under "What to build"
- work in more than two of the folders listed in `CLAUDE.md`
- it needs a new part in both the multiplayer check and the visibility check; one more pose or viewpoint in a part that exists does not count
- it adds several behaviours that could each be played or tested alone
- it needs a system or algorithm that is not in the code yet and also adds behaviours that use it, even if one short sentence asks for it. [A Stalker paths around Light](https://github.com/tomschinelli/raidiance/issues/67) had three criteria, but needed a new path search, a faster one and a new behaviour. Make the system with its simplest use the first ticket
- it changes something that an existing check depends on, which makes reworking that check a hidden job. Search `tests/` for it first, and name the affected checks in the ticket. [End a Raid for everyone](https://github.com/tomschinelli/raidiance/issues/83) looked small, but two checks relied on the Raid going on after a wipe

Split it into sub-issues of the ticket (`gh issue create --parent <n>`), each a vertical slice that can be played or tested alone, with blocking edges between them. List them indented under the ticket in the epic's **Suggested path**. The ticket stays in the epic as their group: it loses `ready-for-agent`, its own blockers gate its first sub-issues, and whoever closes its last sub-issue closes it too, so the tickets it blocks can start.

## Tickets for a maker

When slicing a spec, also split off what a maker builds by hand, as `docs/agents/human-work.md` describes. Those tickets get `ready-for-human` and stay outside the groups that `/implement-spec` builds.

## Model for a ticket

Opus implements every ticket, except those labelled `model:sonnet`. The makers' usage limits are tight, so clear work goes to Sonnet.

**Whenever a ticket gets `ready-for-agent`**, judge from its text whether Sonnet fits, as part of writing or triaging it and without a separate agent. Add `model:sonnet` if it does, and no model label if it does not or if you are unsure: a failed attempt that Opus has to redo costs more than it saves. Groups get no model label. When proposing tickets to the user, show the model of each with a short reason.

- **Sonnet fits** when the ticket gives clear rules or numbers, extends a pattern that is already in the code or comes with a ticket it is blocked by, and its result is easy to check.
- **Keep Opus** when the ticket leaves a hard design decision open, such as pathfinding, sets a structure that later tickets build on, has to handle players acting at the same moment or losing the connection, or connects several systems.

**When implementing:**

- `/implement-spec` starts the implementer of a `model:sonnet` ticket with `model: "sonnet"`, and the others with `model: "opus"`. Merging and reviewing stay on the session's model.
- **Review findings:** `/implement-spec` starts the subagent that fixes them with `model: "sonnet"` when every finding says clearly what to change. If any needs a design decision or touches the cases under **Keep Opus**, use `model: "opus"` for all of them, because a second agent would read the same code again. The fallback below applies here too.
- `/implement` runs on the session's model. If that is not the ticket's model, say so in one line, so that the user can switch with `/model`, and carry on.
- **Fallback:** if a check still fails after two attempts by Sonnet to fix it, the Sonnet implementer commits what it has and reports the failure and what it tried. An Opus implementer continues on the same branch. Remove `model:sonnet` from the ticket, so that the label keeps showing what Sonnet can do.

## Conventions

- **Create an issue**: `gh issue create --title "..." --type <Type> --body "..."`. Use a heredoc for multi-line bodies. Add triage labels with extra `--label` flags.
- **Change type**: `gh issue edit <number> --type <Type>`.
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`. To implement a ticket, also read its **Parent** and the rules it links to. The issues under **Blocked by** are already done, and those under **Used by** come later; the ticket says what it needs from either.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with appropriate `--state` filters. Filter by type with `--search "type:Bug"`.
- **Make an issue a sub-issue of a parent**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards. Without sub-issues, put `Part of #<parent>` at the top of the child body.
- **Comment on an issue**: `gh issue comment <number> --body "..."`
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Close**: `gh issue close <number> --comment "..."`

Infer the repo from `git remote -v`; `gh` does this automatically when run inside a clone.

## Project board

Open issues sit on the user project [raidiance](https://github.com/users/tomschinelli/projects/1) (number `1`, owner `tomschinelli`), whose **Status** is `Todo`, `In Progress` or `Done`. GitHub moves an issue to `Done` when it closes and adds sub-issues of issues already on the board; put any other new issue there yourself.

- **Set a Status**: `item-add` returns the issue's item, also when it is already on the board.

  ```sh
  item=$(gh project item-add 1 --owner tomschinelli --url https://github.com/tomschinelli/raidiance/issues/<n> --format json --jq .id)
  gh project item-edit --id "$item" --project-id PVT_kwHOAHFT0M4BwkOu --field-id PVTSSF_lAHOAHFT0M4BwkOuzhuf9rI --single-select-option-id <option>
  ```

  Options: `Todo` = `f75ad846`, `In Progress` = `47fc9ee4`, `Done` = `98236657`.
- **New issue**: set it to `Todo`.
- **`/implement` starts a ticket**: set it to `In Progress` right after reading it, before the first edit. `/implement-spec` does this for each ticket it hands to an implementer.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number> --comments` and `gh pr diff <number>` for the diff.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either: resolve with `gh pr view 42` and fall back to `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue, with the type chosen per **Issue types** above.

## When a skill says "fetch the relevant ticket"

Read it as in **Read an issue** above.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map` with type `Epic`, holding the Notes / Decisions-so-far / Fog body. `gh issue create --label wayfinder:map --type Epic`.
- **Child ticket**: an issue linked to the map as a GitHub sub-issue (see **Make an issue a sub-issue of a parent**). Where sub-issues aren't enabled, add the child to a task list in the map body and put `Part of #<map>` at the top of the child body. Labels: `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`) plus the type from **Which type each skill produces**. Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: GitHub's **native issue dependencies**, the canonical, UI-visible representation. Add an edge with `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`, where `<blocker-db-id>` is the blocker's numeric **database id** (`gh api repos/<owner>/<repo>/issues/<n> --jq .id`, _not_ the `#number` or `node_id`). GitHub reports `issue_dependencies_summary.blocked_by` (open blockers only, the live gate). Where dependencies aren't available, fall back to a `Blocked by: #<n>, #<n>` line at the top of the child body. A ticket is unblocked when every blocker is closed.
- **Frontier query**: list the map's open children (`gh issue list --state open`, scoped to the map's sub-issues / task list), drop any with an open blocker (`issue_dependencies_summary.blocked_by > 0`, or an open issue in the `Blocked by` line) or an assignee; first in map order wins.
- **Claim**: `gh issue edit <n> --add-assignee @me`, the session's first write.
- **Resolve**: `gh issue comment <n> --body "<answer>"`, then `gh issue close <n>`, then append a context pointer (gist + link) to the map's Decisions-so-far.

### Wayfinder labels

Every wayfinder ticket carries exactly one of these labels, so its kind of work shows on the ticket itself:

| Label                 | Meaning                                                                                    |
| --------------------- | ------------------------------------------------------------------------------------------ |
| `wayfinder:map`       | The map issue itself.                                                                      |
| `wayfinder:grilling`  | **Needs a grilling session with a human.** An agent must never resolve it alone: run the `grilling` and `domain-modeling` skills together with the user. |
| `wayfinder:research`  | An agent researches sources alone (AFK) with the `research` skill.                         |
| `wayfinder:prototype` | A human reacts to a rough prototype built with the `prototype` skill.                      |
| `wayfinder:task`      | Work that must be done before a decision can be made.                                      |

Body headings follow the matching template: `### Question to answer` for spikes, `### Design question / area` for design tickets.
