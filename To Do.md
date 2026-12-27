# TO DO

## Variables with multiple values

- [ ] https://github.com/orgs/community/discussions/46785

## Multi Targeting

- [X] https://learn.microsoft.com/en-us/answers/questions/1398343/nuget-how-can-i-make-a-single-nuget-package-target
- [X] https://runs-on.com/github-actions/the-matrix-strategy/
- [X] https://github.com/NuGet/setup-nuget

## Better Test Reporting ?

- [X] https://github.com/marketplace/actions/dotnet-test-reporter

## CI and versioning

Brought across from [ConsoleApplications](https://github.com/martinsmith1968/ConsoleApplications),
where this shape was worked out first.

- [x] `Directory.Build.props` (`VersionMajor` / `VersionMinor`) is the single source of truth for the product version; `ci-build.yml` reads them from it in its setup job, rather than carrying `PRODUCT_VERSION` in the workflow `env`
  - Local builds and local `dotnet pack` now follow it (`3.0.0.0-dev` / `DNX.Extensions.3.0.0-dev.nupkg`); they used to fall back to the SDK default of `1.0.0`
  - Set to 3.0 rather than the 2.0 the workflow used to carry: published packages are already `2.<yyddd>.<run>`, so a 2.0 package version would look like a downgrade
  - `DNX.Extensions.Tests` no longer pins its own `Version` / `FileVersion` / `AssemblyVersion` (it was stuck at `2.1.0`)
- [x] Least-privilege token: workflow-level `contents: read`, with `contents: write` only on the tag and release jobs, `checks: write` + `pull-requests: write` on the build job (test reporter and coverage comment), and `pull-requests: read` on the release job
- [x] Checkouts use `persist-credentials: false`; nothing pushes with git
- [x] NuGet audit findings fail the CI build: `dotnet restore -warnaserror:NU1902,NU1903,NU1904`
  - Needed a fix first: `System.Text.Json` 10.0.14 came in transitively under `net8.0` (via the test SDK) with two high-severity advisories, so it is pinned to 10.0.16 in `DNX.Extensions.Tests`. `dotnet list package --vulnerable --include-transitive` is clean now
- [x] The release job checks out with `fetch-depth: 0`, so the changelog builder can see the tag history
- [x] Publish and release are skipped for Dependabot runs - they only get a read-only token and can't reach the NuGet OIDC secret, so both would only ever fail
- [x] Dependabot groups all action updates into one weekly PR
- [x] Three branch conventions publish to NuGet, and nothing else does: `main` (the release package), `rc/**` (`-rc` prerelease) and `beta/**` (`-beta` prerelease)
  - An ordinary PR used to publish too, so every pull request left a `-beta` package on NuGet. PR #25's own build published `DNX.Extensions.3.0.26361.2551-beta` before this was fixed (left on NuGet deliberately)
  - `beta/**` is now in the workflow's `push` triggers. It was a documented convention (`BRANCH_PREFIX_PUBLISH_CANDIDATE`) that had never been added to the triggers, so a `beta/**` push ran no build at all and the branch of the logic testing for it could never fire
  - The package suffix is now chosen from the branch rather than from `should_publish`, so `beta/**` gets `-beta` rather than inheriting `rc/**`'s `-rc`
  - `should_release` is gone. The published package is this repo's release, so `should_publish` is the single gate the rest of the pipeline hangs off - benchmarking, the package suffix and the publish job all key off it
- [x] The `Create GitHub Release` job is gone, along with `release_is_draft` / `release_is_prerelease` and the changelog builder that fed it. A package repo's release is the package; a GitHub Release alongside it was a second thing to keep in step for no gain
  - It predates this work rather than having been copied in - `5a6c6cf` was a fix to it - but it is still the wrong shape here
  - The `tag` job stays: a build of `main` still tags the commit `v<assembly version>`, and the `ProtectReleaseTags` ruleset still guards those tags
  - [ ] Existing GitHub Releases from earlier builds are still on the repo - delete them, or leave them as a record of what shipped
  - Dropped `BRANCH_PREFIX_PUBLISH_CANDIDATE` (`beta/`) and `is_publish_candidate_branch` with it: `beta/**` was never in the workflow's `push` triggers, so that branch of the logic could never fire
  - Feature / task / spike branches and PRs still pack, and still upload the `.nupkg` as a build artifact, so a package can be inspected without publishing it
- [ ] Branch detection uses `github.ref`, which on a `pull_request` event is `refs/pull/<n>/merge` rather than a `refs/heads/...` ref - so `is_release_candidate_branch` and `is_publish_candidate_branch` are always false on a PR build
  - Confirmed by PR #25's run, where the then-present `Create GitHub Release` job was skipped
  - Consequence: a PR from `rc/**` or `beta/**` into `main` does not publish. That is arguably what we want, but it was not a decision - it fell out of the ref check
  - It also made the old nested `if $is_pull_request_build` inside the `rc/**` branch unreachable (it set `release_is_prerelease` for an rc PR); that dead block has been removed
  - Fix, if PR builds should know their head branch: test `github.head_ref` on `pull_request` events and `github.ref` otherwise
- [ ] Unlist `DNX.Extensions.3.0.26361.2551-beta` on NuGet (and any earlier `-beta` published from a PR) - NuGet has no true delete, only unlisting
- [x] `dependency-report.yml`: weekly (Mondays, 07:00 UTC) `dotnet list package --deprecated` / `--vulnerable` / `--outdated` to the run summary
  - Covers what audit cannot: merely-outdated packages, and packages abandoned upstream
- [x] `.github/SECURITY.md` points at private vulnerability reporting and says what is worth reporting for a library of extension methods
- [x] `.github/CODEOWNERS` makes the admin the sole owner of every path, so a PR from anyone else auto-requests their review
- Dependabot is deliberately *not* configured for the `nuget` ecosystem - only `github-actions`. A NuGet bump nearly always needs analysis and code changes of its own, so the auto-generated PR gets abandoned. Audit (at restore) and the weekly report give the same signal without the PRs

### Repository settings

Brought into line with ConsoleApplications (2026-12-27). These are GitHub settings rather than
files in the repo.

- [x] Dependabot alerts and Dependabot security updates enabled (both were off)
- [x] Secret scanning and push protection enabled (both were off)
- [x] Private vulnerability reporting enabled - it was off, while `.github/SECURITY.md` sends reporters to it
- [x] CodeQL default setup configured (`actions` + `csharp`, weekly, `remote` threat model). It was `not-configured` while the `NoDirectPushAllowed` ruleset already required CodeQL, so that rule could never be satisfied
  - No `python` here, unlike ConsoleApplications
  - Enabled with `PATCH` (not `PUT`, which 404s) on `/repos/{owner}/{repo}/code-scanning/default-setup`
- [x] Default workflow token is `read`, and workflows can no longer approve pull requests (was `write` / allowed). Safe because `ci-build.yml` now declares the permissions each job needs
- [x] Fork PR workflows need approval from all outside contributors (was first-time only)
- [x] Squash merge only; merge commits and rebase merging off; auto-merge and "Update branch" on; branches deleted on merge
- [x] Topics set (`dotnet`, `csharp`, `extension-methods`, `library`, `nuget-package`, `dotnet-10`); the empty wiki switched off, as docs live in `README.md` and `docs/`
- [x] `ProtectReleaseTags` ruleset created: `v*` tags can't be updated, deleted or force-pushed (Admin bypass `always`, to tidy up old tags)
- [x] `ProtectReleaseCandidateBranches` ruleset created: `rc/**` can't be force-pushed or deleted (deletion + non-fast-forward only, so it doesn't demand PRs there)
- [x] `NoDirectPushAllowed` ruleset updated to match ConsoleApplications:
  - Admin bypass moved from `always` to `pull_request`, which is what actually blocks direct pushes to `main`
  - The unsatisfiable approval rules are off - count `0`, no code owner review, no last-push approval, no extra approval for unattributed changes. With one collaborator, who is also the sole code owner, GitHub forbids self-approval, so they only ever worked through the bypass
  - `required_linear_history` added
  - `required_status_checks` was on with an empty list, so nothing gated a merge; it now requires `Build .NET (ubuntu-latest)` and `Build .NET (windows-latest)`. ConsoleApplications requires only its single Windows check
- [x] Verified: 41 of 42 settings now match ConsoleApplications. The one difference is the two required checks above against its one
- [ ] Secret scanning's non-provider patterns and validity checks are still off - the API accepts the PATCH but leaves both `disabled`, so they appear to need GitHub Secret Protection rather than the free secret scanning. Same as ConsoleApplications

## NuGet signing

- [ ] https://timheuer.com/blog/use-nuget-with-github-actions-github-packages/
