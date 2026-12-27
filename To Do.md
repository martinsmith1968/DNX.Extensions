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
- [ ] `ProtectReleaseCandidateBranches` ruleset: `rc/**` can't be force-pushed or deleted (deletion + non-fast-forward only, so it doesn't demand PRs there). Payload prepared but the call was blocked locally - see below
- [ ] `NoDirectPushAllowed` ruleset still needs updating to match ConsoleApplications - the call was blocked locally. It still has:
  - Admin bypass `always` rather than `pull_request`, so direct pushes to `main` are still allowed
  - `required_approving_review_count: 1` with `require_code_owner_review`, `require_last_push_approval` and `require_extra_approval_for_unattributed_changes` all on. With one collaborator, who is also the sole code owner, that is unsatisfiable (GitHub forbids self-approval) and only works because of the `always` bypass. `.github/CODEOWNERS` already describes them as off
  - `required_status_checks` on with an empty list, so no check gates a merge. Should require `Build .NET (ubuntu-latest)` and `Build .NET (windows-latest)` (integration_id 15368)
  - No `required_linear_history` rule
- [ ] Secret scanning's non-provider patterns and validity checks are still off - the API accepts the PATCH but leaves both `disabled`, so they appear to need GitHub Secret Protection rather than the free secret scanning. Same as ConsoleApplications

## NuGet signing

- [ ] https://timheuer.com/blog/use-nuget-with-github-actions-github-packages/
