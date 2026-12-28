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
  - [x] Its first scheduled run (2026-12-28) failed, and would have failed every week the dependencies were clean. `grep` exits 1 when it selects no lines, which is what a clean section looks like once the boilerplate is filtered out; piping it straight into `body=$(...)` made that the step's exit code, and the step runs under `bash -e`, so the job died before reaching its own "Nothing to report" branch. `dotnet list` is now captured first and the `grep` is `|| true`, which keeps `-e` meaningful for an actual `dotnet list` failure. Verified by running the step's script locally under `bash -e`: exit 0, and the summary renders as intended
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

## Guard vs. the built-in `ThrowIf*` methods

Prompted by the question of how much of `Guard` the framework now covers. Checked against the
reference assemblies actually installed here: `Microsoft.NETCore.App.Ref/8.0.34` and `/10.0.16`
expose an **identical** set of 11 `ThrowIf*` methods plus the two `ThrowIfNull` overloads - the
overlap arrived in **.NET 8**, and .NET 9 and 10 added nothing. There is no "wait for .NET 10"
angle here, and nothing further coming that would change the calculus.

- [x] Every `Guard` check now has a value overload taking the argument directly, with the name
  captured by `[CallerArgumentExpression]` instead of by compiling an `Expression<Func<T>>`
  - The expression overloads are kept and delegate to the value ones, so each check's logic exists
    in exactly one place
  - Verified against the compiler before committing to the design: a lambda argument still binds to
    the `Expression<Func<T>>` overload rather than inferring `Func<T>` as a natural type, so the two
    families coexist with no ambiguity - including the risky `IsNotNull<T> where T : class` case
  - `netstandard2.0` is still a target and has no `CallerArgumentExpressionAttribute`, so
    `src/DNX.Extensions/Compatibility/CallerArgumentExpressionAttribute.cs` polyfills it.
    Verified it can stay `internal`: the compiler matches the attribute by name as it appears on the
    parameter in metadata, and an external `netstandard2.0` consumer still got the argument
    expression baked into its IL. No public API pollution
  - The value form of `IsEnumOneOf` has no `params` overload - a `params` array must be last, which
    leaves nowhere for the trailing optional `paramName`. Callers pass a collection expression. The
    expression form keeps its `params` overload
- [x] The library's own ~38 guard call sites moved to the value form
  - This removed the need for the `internal IsNotNull(exp, memberNameOverride)` overloads, which
    existed only because `GetMemberName` returns null for a cast expression - the two
    `DictionaryExtensions` sites now read `Guard.IsNotNull((object)key, nameof(key))`
- [x] `tests/DNX.Extensions.Benchmarks/Validation/GuardBenchmarks.cs` added to measure the two call
  shapes against each other rather than asserting the difference. The gap is far wider than
  "relatively expensive" implied - `exp.Compile()` compiles a fresh lambda on *every* call, and
  nothing caches it:

  | Guard call | Mean | Allocated |
  | --- | ---: | ---: |
  | `IsNotNull(() => x)` | 106,209 ns | 4,351 B |
  | `IsNotNull(x)` | 0.27 ns | 0 B |
  | `IsNotNullOrEmpty(() => s)` | 104,378 ns | 4,351 B |
  | `IsNotNullOrEmpty(s)` | 0.03 ns | 0 B |
  | `IsGreaterThan(() => n, 5)` | 107,545 ns | 4,351 B |
  | `IsGreaterThan(n, 5)` | 0.17 ns | 0 B |
  | `IsBetween(() => n, 5, 10)` | 103,683 ns | 4,351 B |
  | `IsBetween(n, 5, 10)` | 0.60 ns | 0 B |

  That is ~100 microseconds and ~4 KB per guard clause. Worth considering whether the expression
  overloads should carry an explicit performance warning in their XML docs, not just in the docs page
- [x] `tests/DNX.Extensions.Benchmarks/Program.cs` now forwards `args` to BenchmarkDotNet, so a
  single class can be run locally (`-- --filter *GuardBenchmarks*`). CI passes no args, so its
  run-everything behaviour is unchanged. Note `dotnet run` forwards any option it does not
  recognise (e.g. `--nologo`) to the app, which BenchmarkDotNet then rejects
- [ ] **Decision needed: do the overlapping checks stay hand-rolled, or forward to the BCL on
  `net8.0+`?** Deliberately *not* done here. Forwarding `IsNotNull` / `IsNotNullOrEmpty` /
  `IsNotNullOrWhitespace` / the four comparisons to the framework would make the same library throw
  different exception *messages* depending on which TFM the consumer resolved, and would break the
  existing message assertions. Keeping them hand-rolled buys one consistent wording across
  `netstandard2.0`, `net8.0` and `net10.0`. `docs/Validation.md` instead points callers at the BCL
  directly where it covers their case
- [ ] Consider whether the 104-odd overlapping overloads should be `[Obsolete]` in v3.0, given the
  BCL covers them for anyone not on `netstandard2.0`. Note the polarity trap if anyone migrates:
  `Guard` names the *required* state and the BCL names the *failure* condition, so
  `Guard.IsGreaterThan(x, min)` is `ThrowIfLessThanOrEqual(x, min)`, not `ThrowIfGreaterThan`
- [ ] `Guid` comparisons are the one place `Guard` and the BCL genuinely disagree - `Guard` orders
  through `ToBigInteger()` (a little-endian signed read of `Guid.ToByteArray()`, which can even go
  negative), `IComparable<Guid>` uses `Guid.CompareTo`'s field ordering. Worth deciding whether
  `Guard`'s ordering is actually the one anyone wants, or just the one that fell out of reusing
  `Maths`
- What `Guard` keeps that the BCL has no answer for: `IsBetween` (64 of the 192 generated methods),
  `IsTrue` / `IsFalse`, `IsNotNullOrEmpty` over `IEnumerable<T>`, and `IsValidEnum` / `IsEnumOneOf`

## NuGet signing

- [ ] https://timheuer.com/blog/use-nuget-with-github-actions-github-packages/
