# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues in `tomschinelli/raidiance`. Use the `gh` CLI for all operations.

## Issue types

Every issue gets GitHub's built-in **issue type** (`--type`). This repo has three: `Bug`, `Feature` and `Task`. **When a kind of issue matches a built-in type, use the type alone, with no label.** Only the finer kinds that have no built-in type of their own also carry a `type: *` label, on top of the built-in type they fall under. Never default everything to `Task`: pick the kind from what the issue *is*.

| Kind    | Built-in type | Label          | Use for                                                                 | Template                               |
| ------- | ------------- | -------------- | ----------------------------------------------------------------------- | -------------------------------------- |
| feature | `Feature`     | _none_         | One vertical slice of player- or dev-facing behaviour                   | `.github/ISSUE_TEMPLATE/3-feature.yml` |
| bug     | `Bug`         | _none_         | Something is broken or behaves unexpectedly                             | `.github/ISSUE_TEMPLATE/4-bug.yml`     |
| task    | `Task`        | _none_         | Technical work with no user-facing change (refactor, tooling, CI, deps) | `.github/ISSUE_TEMPLATE/5-task.yml`    |
| spec    | `Feature`     | `type: spec`   | PRD/spec: problem, solution, user stories, decisions. Gets sliced.      | `.github/ISSUE_TEMPLATE/1-spec.yml`    |
| epic    | `Task`        | `type: epic`   | Large body of work tracked via sub-issues                               | `.github/ISSUE_TEMPLATE/2-epic.yml`    |
| idea    | `Feature`     | `type: idea`   | Rough proposal, not yet agreed or refined                               | `.github/ISSUE_TEMPLATE/6-idea.yml`    |
| spike   | `Task`        | `type: spike`  | Time-boxed research or prototype to answer a question                   | `.github/ISSUE_TEMPLATE/7-spike.yml`   |
| design  | `Feature`     | `type: design` | Game design: mechanics, balancing, level layout                         | `.github/ISSUE_TEMPLATE/8-design.yml`  |
| art     | `Feature`     | `type: art`    | Sprites, audio, models, UI art and other assets                         | `.github/ISSUE_TEMPLATE/9-art.yml`     |

If GitHub later offers a built-in type for one of the labelled kinds, switch that kind to the type and drop its label.

### Which kind each skill produces

- `/to-spec` → spec.
- `/to-tickets` vertical slices → feature. Expand / migrate / contract batches of a wide refactor, and pure tooling/CI/dependency tickets → task. A ticket whose deliverable is an asset → art; one that settles a game-design question (mechanics, balance, level layout) → design.
- `/triage`: a confirmed defect → bug; a vague request not yet worth a spec → idea; otherwise keep or correct the kind the reporter chose.
- `/wayfinder`: the map → epic; `research` and `prototype` tickets → spike; `grilling` tickets → design when about game design, else spike; `task` tickets → feature or task per the rules above.
- Anything else: pick from the table. When unsure between feature and task, ask: does a player or developer see new behaviour? Then feature.

### Body format

Follow the sections of the matching template in `.github/ISSUE_TEMPLATE/` (use them as `### Heading` sections in the body). Title prefixes from the templates (`[Spec] `, `[Epic] `, `[Bug] `, `[Idea] `, `[Spike] `, `[Design] `, `[Art] `) apply; feature and task have no prefix.

## Conventions

- **Create an issue**: `gh issue create --title "..." --type <BuiltIn> --body "..."`, plus `--label "type: <kind>"` only for a labelled kind. Use a heredoc for multi-line bodies. Add triage labels with extra `--label` flags.
- **Change kind**: `gh issue edit <number> --type <BuiltIn>`, adding or removing the `type: *` label as the table says (`--add-label` / `--remove-label`).
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with appropriate `--state` filters. Filter by built-in type with `--search "type:Bug"`, by a labelled kind with `--label "type: spike"`.
- **Make an issue a sub-issue of a parent**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards. Without sub-issues, put `Part of #<parent>` at the top of the child body.
- **Comment on an issue**: `gh issue comment <number> --body "..."`
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Close**: `gh issue close <number> --comment "..."`

Infer the repo from `git remote -v`; `gh` does this automatically when run inside a clone.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number> --comments` and `gh pr diff <number>` for the diff.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either: resolve with `gh pr view 42` and fall back to `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue, with the built-in type (and `type: *` label, for a labelled kind) chosen per **Issue types** above.

## When a skill says "fetch the relevant ticket"

Read it as in **Read an issue** above.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map` and `type: epic` (built-in type `Task`), holding the Notes / Decisions-so-far / Fog body. `gh issue create --label wayfinder:map --label "type: epic" --type Task`.
- **Child ticket**: an issue linked to the map as a GitHub sub-issue (see **Make an issue a sub-issue of a parent**). Where sub-issues aren't enabled, add the child to a task list in the map body and put `Part of #<map>` at the top of the child body. Labels: `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`) plus the built-in type (and `type: *` label, for a labelled kind) from **Which kind each skill produces**. Once claimed, the ticket is assigned to the driving dev.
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
