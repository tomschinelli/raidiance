# Releases

How friends get the game: a build that a maker sends, a release on GitHub, or a pre-release of a branch. An agent starts a release or a pre-release only when a maker asks for it.

## Windows build for friends

`python tools/export.py` writes `builds/raidiance`, a folder to zip and send, which stays out of git.

- **Version**: the menu shows it, and only players with the same version can join each other. A game started from the code has the version `dev`, so play with friends from the build too.
- **Launch options**: its `raidiance.exe` takes the same ones as the game from the code, also after `--`.

## Release

`gh workflow run release.yml`, or **Run workflow** on GitHub, only on `main`.

It finds the next version from the commits since the last tag, builds the game for Windows, and publishes the zip as a GitHub release with a tag such as `v1.0.3`. A `perf` or a revert counts as a patch too. If no commit calls for a new version, it fails and releases nothing.

## Pre-release of a branch

`gh workflow run release.yml --ref <branch>` lets friends try a branch before it reaches `main`.

- **Version**: the next one with the name of the branch and a count, such as `v0.3.0-prototype-weapon-modes.0`. GitHub marks it as a pre-release.
- **Old branch**: the branch runs its own copy of `release.yml`, so rebase it onto `main` first.
- **Remove one**: `gh release delete <tag> --cleanup-tag`.
