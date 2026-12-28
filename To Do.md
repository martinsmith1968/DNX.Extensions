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
  - [x] Existing GitHub Releases from earlier builds have been deleted - verified 2026-12-28, the repo has no releases. The `v*` tags remain as the record of what shipped
  - Dropped `BRANCH_PREFIX_PUBLISH_CANDIDATE` (`beta/`) and `is_publish_candidate_branch` with it: `beta/**` was never in the workflow's `push` triggers, so that branch of the logic could never fire
  - Feature / task / spike branches and PRs still pack, and still upload the `.nupkg` as a build artifact, so a package can be inspected without publishing it
- [x] Branch detection uses `github.ref`, which on a `pull_request` event is `refs/pull/<n>/merge` rather than a `refs/heads/...` ref - so `is_release_candidate_branch` is always false on a PR build. **Decided 2026-12-28: leave it.** A PR does not need to publish - pushing to `rc/**` or `beta/**` is what produces the prerelease package, and the PR build still packs and uploads the `.nupkg` as an artifact. Publishing from both the branch push and the PR would only produce two packages for the same commit
  - Confirmed by PR #25's run, where the then-present `Create GitHub Release` job was skipped
  - It also made the old nested `if $is_pull_request_build` inside the `rc/**` branch unreachable (it set `release_is_prerelease` for an rc PR); that dead block has been removed
  - If PR builds ever do need to know their head branch, the fix is to test `github.head_ref` on `pull_request` events and `github.ref` otherwise
- [x] Unlist `DNX.Extensions.3.0.26361.2551-beta` on NuGet (and the earlier `-beta` packages published from PRs) - **decided 2026-12-28: leave them listed.** Each is superseded by a real release package that sorts above it, and NuGet resolves a prerelease only when a consumer asks for one, so they do no harm. For the record, all seven are still `listed=true`: `2.26320.2291-beta`, `2.26324.2351-beta`, `2.26325.2401-beta`, `2.26325.2421-beta`, `2.26326.2451-beta`, `2.26332.2491-beta`, plus `3.0.26361.2551-beta`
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

  That is ~100 microseconds and ~4 KB per guard clause
- [x] `tests/DNX.Extensions.Benchmarks/Program.cs` now forwards `args` to BenchmarkDotNet, so a
  single class can be run locally (`-- --filter *GuardBenchmarks*`). CI passes no args, so its
  run-everything behaviour is unchanged. Note `dotnet run` forwards any option it does not
  recognise (e.g. `--nologo`) to the app, which BenchmarkDotNet then rejects
- [x] **Decided 2026-12-28: the overlapping checks stay hand-rolled; they do not forward to the BCL
  on `net8.0+`.** Forwarding `IsNotNull` / `IsNotNullOrEmpty` / `IsNotNullOrWhitespace` / the four
  comparisons to the framework would make the same library throw different exception *messages*
  depending on which TFM the consumer resolved, and would break the existing message assertions.
  Keeping them hand-rolled buys one consistent wording across `netstandard2.0`, `net8.0` and
  `net10.0`. Callers are pointed at the BCL by the deprecation warning below, and by
  `docs/Validation.md`, rather than by a silent change of behaviour underneath them
- [x] The overlapping overloads are `[Obsolete]` in v3.0, in favour of the BCL. 189 methods in all:
  the 9 null / empty / whitespace overloads as **DNXE001**, and 180 comparison overloads
  (4 checks x 3 call shapes x 15 types) as **DNXE002**
  - Every attribute is applied under `#if NET8_0_OR_GREATER`, so a `netstandard2.0` consumer - which
    has no framework replacement for any of them - sees nothing. Verified against a scratch project
    multi-targeting `netstandard2.0;net8.0;net10.0`: warnings on the two modern TFMs, silence on
    `netstandard2.0`. **Nothing is being removed**, and the message says so
  - Each group carries its own `DiagnosticId` (in the style of the BCL's own `SYSLIB*`), plus a
    `UrlFormat` pointing at the matching section of `docs/Validation.md`, so a consumer can suppress
    one group with `<NoWarn>DNXE001</NoWarn>` without blanket-suppressing `CS0618`. Message text and
    ids live in `src/DNX.Extensions/Obsoletions.cs`
  - The repo's own three projects `NoWarn` both ids: the library has to keep calling its own checks
    (one source, and `netstandard2.0` is a target), the tests have to keep exercising them, and
    `GuardBenchmarks` measures them on purpose
  - The polarity trap is in the message text itself, not just the docs: "the BCL names the failure
    condition where Guard names the required state". `Guard.IsGreaterThan(x, min)` maps to
    `ThrowIfLessThanOrEqual(x, min)`, not `ThrowIfGreaterThan`
  - `Guid` is carved out of DNXE002 (`#if NET8_0_OR_GREATER && !GuardBuiltInExtensionsGuid` in the
    template) because the two orderings genuinely differ - see the open item below. `IsBetween`,
    `IsTrue` / `IsFalse`, `IsNotNullOrEmpty` over `IEnumerable<T>` and the enum checks are not
    deprecated at all, having no BCL equivalent
  - `tests/DNX.Extensions.Tests/Validation/GuardObsoletionTests.cs` pins all of the above by
    reflection, so a regeneration that drops the attributes fails the build rather than shipping
- [ ] The expression overloads still carry no per-method performance warning in their XML docs. The
  class-level `<remarks>` on `Guard` now says to prefer the value form and points at
  `docs/Validation.md`, which has the measured numbers; whether each of the ~30 expression overloads
  should repeat it is still open. Related: whether they should be `[Obsolete]` in their own right
  (superseded by the value form on *every* TFM, not just `net8.0+`) - a separate question from the
  BCL overlap, and a noisier one, since it would warn at every remaining expression-form call site
- [ ] **`Guid` ordering - proposal: switch `Guard` and `Maths` to `Guid.CompareTo`.** Awaiting a
  yes/no; nothing has been changed yet
  - Today `Guard` and `Maths` order Guids through `ToBigInteger()`, a little-endian *signed* read of
    `Guid.ToByteArray()`. `IComparable<Guid>` instead compares field by field, and treats the first
    field as unsigned. The two differ in two ways that matter:

    | Comparison | `ToBigInteger()` | `Guid.CompareTo` |
    | --- | --- | --- |
    | `00000005-...-000000000000` vs `00000000-...-000000000001` | second is larger (its set byte is the most significant) | first is larger (`_a` 5 > 0 decides it) |
    | `ffffffff-ffff-ffff-ffff-ffffffffffff` vs `Guid.Empty` | smaller - it reads as -1 | larger - fields are compared unsigned |

  - Why `Guid.CompareTo`: it is the ordering every other part of .NET already gives a Guid -
    `OrderBy`, `Array.Sort`, `SortedSet<Guid>`, and the BCL's own
    `ArgumentOutOfRangeException.ThrowIf*`. Matching it would also let `Guid` join DNXE002 instead of
    being carved out of it, so Guard would have no check left that disagrees with the framework it
    points callers at
  - Scope of the change: the `#if MathsExtensionsGuid` / `#if GuardBuiltInExtensionsGuid` branches
    only - `IsBetween` and `GetLowerBound` / `GetUpperBound` in `MathsExtensions.cs.template`, and the
    four comparisons in `GuardBuiltInTypes.cs.template`. `val.CompareTo(min) > 0` and friends replace
    `val.ToBigInteger() > min.ToBigInteger()`. `ToBigInteger()` / `ToGuid()` stay exactly as they are
    - they are conversions, and round-trip correctly; they just stop being used as a comparator
  - It is a breaking behavioural change, which is an argument for doing it in 3.0 rather than later
  - The existing tests almost certainly do not notice, which is itself the point: both Guid test data
    builders only use small positive values (`MathsGuidExtensionsTestsDataSource` maps 0-20 through
    `ToGuid()`, `GeneratedGuardTests` varies only `bytes[15]`), and the two orderings agree on
    exactly that range - verified. So the current ordering is not actually pinned by any test; it is
    the one that fell out of reusing `Maths`. Any switch should land with tests that pin the chosen
    ordering using the two divergent cases above
- What `Guard` keeps that the BCL has no answer for: `IsBetween` (112 of the 304 generated methods -
  7 overloads x 16 types), `IsTrue` / `IsFalse`, `IsNotNullOrEmpty` over `IEnumerable<T>`, and
  `IsValidEnum` / `IsEnumOneOf`. Counted by reflection: `Guard` exposes 329 public static methods,
  304 of them generated (112 `IsBetween` + 192 comparisons) and 25 hand-written

## Code generation

Full review in [docs/CodeGeneration.md](docs/CodeGeneration.md) (2026-12-28), including what the
current pipeline gets right and must not lose.

- [x] **Roslyn source generators: rejected.** The checked-in output is wanted, not tolerated - it is
  what makes a public API change reviewable as a diff, over a surface where 304 of the 329 methods
  on `Guard` are generated. Verified first that generator-emitted XML docs do reach the `.xml`
  documentation file, so that was not the reason
  - [ ] Abandon `feature/converters-source-generation` - delete the branch and its worktree
- [x] **T4: rejected.** `dotnet-t4` 3.0.0 would solve the old Visual-Studio-hosted problems, but
  once the items below are done it buys nothing the current engine does not, beyond editor support -
  which the last item delivers without a new dialect or dependency
- [ ] **Generate less.** One generic method constrained to `IComparable<T>` replaces the 192
  generated `Guard` comparison methods, and the same applies to the `Maths` `IsBetween` /
  `GetLowerBound` / `GetUpperBound` family. Verified to compile for all 16 types on all three target
  frameworks. Take this together with the `Guid` ordering decision above - it forces the same change
  - [x] Benchmarked against the generated operator-based versions
    (`tests/DNX.Extensions.Benchmarks/Validation/GuardComparisonBenchmarks.cs`): no measurable cost
    on the operator types - `int`, `DateTime` and `decimal` all sit at or below BenchmarkDotNet's
    resolution, and two runs of the same code disagreed on which form was faster - while `Guid` goes
    from 37.0 ns and 80 B per call to 2.3 ns and no allocation
  - [x] **`Guard`'s `Guid` comparisons currently reject valid arguments.**
    `Guard.IsGreaterThan(Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe"), Guid.Empty)` throws,
    because `ToBigInteger()` reads the bytes as a *signed* little-endian integer and makes that -2.
    `Guid.NewGuid()` fills the deciding byte at random, so roughly half of all random Guids are
    ordered below `Guid.Empty`. Found while writing the benchmark - the first run reported `NA`
    because the benchmark for the passing path threw on every iteration. This turns the `Guid`
    ordering item from a question of taste into a defect
- [ ] **Snippet values** for small per-type differences: move `val > min` /
  `val.ToBigInteger() > min.ToBigInteger()` out of an `#if` and into a `CompareAs` value in
  `BuildData.ps1`. Needs no change to `BuildAll.ps1` at all
- [ ] **Generation-time conditionals** for large per-type blocks (the test data sources): have
  `BuildAll.ps1` evaluate `#if` / `#elif` / `#else` itself and emit only the matching branch, so the
  dead branches never reach the generated file. Templates keep their current shape
  - Sequenced deliberately (2026-12-28): this is its own piece of work, to be picked up *after* the
    snippet change above. It is the only item here that changes `BuildAll.ps1` itself
- [ ] **Templates as valid C#** for syntax highlighting: `*.Template.cs` excluded with
  `<Compile Remove>`, and placeholders expressed as C# identifiers resolved by a `using` alias
  instead of `#Tag#` markers that break the parser

## NuGet signing

- [ ] https://timheuer.com/blog/use-nuget-with-github-actions-github-packages/
