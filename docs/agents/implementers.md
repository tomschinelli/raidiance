# Implementers

For every agent that builds one ticket of a group, while others may build the next ones on the same PC. The orchestrator hands over this page with the ticket, the worktree, the integration branch and whatever holds only for this spec.

## Before the first edit

1. **Read the whole ticket**, then its parent the same way. `gh issue view <n> --comments` prints only the comments.

   ```sh
   gh issue view <n> --json title,body,comments --jq '.title, .body, .comments[].body'
   ```

2. **Start from the integration branch.** In your worktree, on its own branch: `git rebase <integration branch>`.

## While you work

- **Your worktree is your place.** Use absolute paths into it, and leave the other worktrees and the main clone as they are.
- **Stop only processes that you started**, by their id. The other `godot` and `python` processes belong to other agents or to a maker who plays.
- **Before you delete something that you did not make**, look at what is in it. If it holds anything unexpected, leave it and report it.
- **Code**: build it with the Skill `mattpocock-skills:tdd`. The test seams are agreed in `CLAUDE.md`.
- **Commits**: small and sensible steps. Tests, tools and documents are `test`, `chore`, `refactor` or `docs`, because a `feat` or `fix` calls for a new version of the game.
- **The orchestrator pushes**, opens the PR and changes the issues.

## Checks

Run the checks that `CLAUDE.md` names for your change, of the multiplayer check only the sessions that cover it. Skip none because it takes long. At most two multiplayer checks run at the same time on a PC, those of other agents too.

1. **Build once**: `dotnet build`.
2. **Then overlap** what does not depend on each other, in one tool call: `dotnet test`, `dotnet format raidiance.sln --verify-no-changes` and one game check, such as `python tests/multiplayer/check.py --only attack`. More games at once make their timing unreliable.
3. **Give a game check a long timeout, or run it in the background.** A visibility check may first wait for the one of another agent.

A script of your own that checks or measures something finishes in about a minute, unless a reliable answer needs longer.

## Report

Rebase onto the integration branch first (`git rebase <integration branch>`). If that brought in something that touches your files, run the affected checks again.

Keep the report short:

- **Commits.**
- **Each point under "Done when"**, with the command that showed it and its result, or "not done".
- **What the ticket wants in the PR**, such as messages or measurements, word for word.
- **Known flaws**, one line each.
- **Every open choice that you made**, and what a later ticket needs to know.
- **What you did not run.**
