# TO DO

## Variables with multiple values

- [x] **Decided 2027-01-01: declined.** The discussion
  ([community #46785](https://github.com/orgs/community/discussions/46785)) turns out not to be a
  feature request at all - it is a solved question, answered with `fromJSON()`. Actions variables
  are strings, so a list is stored as JSON text and expanded where it is used:
  `os: ${{ fromJSON(vars.BUILD_OS) }}`. That works today, at org or repo level.
  - Two places here hardcode a list: `DOTNET_VERSION` (`ci-build.yml` line 10, a multi-line string
    of `8.0.x` / `10.0.x`) and the build matrix `os: [ubuntu-latest, windows-latest]`. The
    attraction would be defining them once for both this repo and
    [ConsoleApplications](https://github.com/martinsmith1968/ConsoleApplications), which this
    pipeline's shape was brought across from
  - **Not worth it for the matrix, because of what depends on it by name.** The
    `NoDirectPushAllowed` ruleset requires two checks called `Build .NET (ubuntu-latest)` and
    `Build .NET (windows-latest)`, and those names are generated from `matrix.os`. Moving the
    matrix into a variable moves it *out* of the repo while the rule that names it stays *in* the
    repo, with nothing connecting the two - editing the variable would silently rename the checks,
    and merges would then block on a check name that never reports
  - The second cost is that the workflow stops describing its own build: a clone could no longer
    tell you which frameworks or platforms it builds for, and neither could the file's history
  - `DOTNET_VERSION` is the one piece that would be safe, since nothing depends on its value by
    name - and it needs no JSON at all, because variables hold multi-line values and `setup-dotnet`
    wants newline-separated input. Left alone too: one variable extracted is not worth the
    indirection on its own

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
- [x] **Decided 2026-12-30: both. The expression overloads carry the performance warning per method,
  and are `[Obsolete]` as DNXE003 in their own right** - on every target framework, not just
  `net8.0+`, because the value form supersedes them everywhere. 89 methods: 25 hand-written, plus 4
  `IsBetween` overloads for each of the 16 built-in types
  - The cost differs by overload and the message says which one you hit: the single-argument forms
    call `exp.Compile()` per call (~104,000 ns, ~4,351 B); the `(exp, val)` forms do not compile the
    expression at all, but the caller still allocates the tree and the name is read by reflection
  - DNXE003 is **not stacked** on top of DNXE001 / DNXE002 - `[Obsolete]` is not `AllowMultiple`, so
    an expression overload of a BCL-covered check carries DNXE003 alone. That makes the migration a
    ladder, each rung warned once and suppressible on its own: `Guard.IsNotNull(() => x)` points at
    `Guard.IsNotNull(x)`, which on `net8.0+` points at `ArgumentNullException.ThrowIfNull`
  - `netstandard2.0` reports it as plain `CS0618`: its `ObsoleteAttribute` predates `DiagnosticId`
    and `UrlFormat`, which arrived in .NET 5. Same deprecation and same message, no id to suppress
    by - which is a real limitation of applying this one on every TFM, and is documented as such.
    The library's own `netstandard2.0` build needs `CS0618` in `NoWarn` for that target because the
    expression overloads delegate to one another; the `net8.0+` builds suppress DNXE003 by id
  - Verified against a scratch project multi-targeting `netstandard2.0;net8.0;net10.0`, the same
    check used for DNXE001 / DNXE002: an expression call warns DNXE003 on the two modern TFMs with
    its doc URL and `CS0618` on `netstandard2.0`, a BCL-covered value call still warns
    DNXE001 / DNXE002 on `net8.0+` only, and `Guard.IsBetween(val, 1, 10)` warns nowhere
  - Confirmed the new `<remarks>` reach the generated `.xml` documentation file, not just the source
  - `GuardObsoletionTests` gained four facts: every expression overload carries DNXE003, the count is
    89, an expression overload carries *only* DNXE003, and the message matches whether the overload
    compiles the lambda. The existing DNXE001 / DNXE002 facts now filter to the value form
- [x] **`Guid` ordering: switched `Guard` and `Maths` to `Guid.CompareTo`** (PR #31). What started as
  a question of taste turned out to be a defect
  - `Guard.IsGreaterThan(Guid.Parse("ffffffff-ffff-ffff-ffff-fffffffffffe"), Guid.Empty)` **threw**,
    although `OrderBy`, `Array.Sort`, `SortedSet<Guid>` and the BCL guard clauses all put that value
    above `Guid.Empty`. `ToBigInteger()` reads `Guid.ToByteArray()` as a *signed* little-endian
    integer, so a Guid whose final byte has its high bit set reads as negative. `Guid.NewGuid()`
    fills that byte at random, so roughly half of all random Guids were rejected by these guards
  - Found while benchmarking the generic comparison guard, not by reading the code: the benchmark
    for the *passing* path threw on every iteration and BenchmarkDotNet reported `NA`
  - Changed in the `#if MathsExtensionsGuid` / `#if GuardBuiltInExtensionsGuid` branches only.
    `ToBigInteger()` / `ToGuid()` are untouched - they are conversions, they still round-trip, and
    they are simply no longer used to order anything
  - `Guid` comparisons now agree with the BCL, so the DNXE002 carve-out that excluded them is gone
  - The generated per-type tests only exercised small positive values, where both orderings agree, so
    they never pinned this either way and needed no changes. `GuardGuidOrderingTests` covers the
    values that tell the two apart, including 500 `Guid.NewGuid()` values
- What `Guard` keeps that the BCL has no answer for: `IsBetween` (112 of the 304 generated methods -
  7 overloads x 16 types), `IsTrue` / `IsFalse`, `IsNotNullOrEmpty` over `IEnumerable<T>`, and
  `IsValidEnum` / `IsEnumOneOf`. Counted by reflection: `Guard` exposes 149 public static methods,
  112 of them generated (all `IsBetween`) and 37 hand-written. It was 329 / 304 / 25 before the
  comparison checks were collapsed to generics

## Code generation

Full review in [docs/CodeGeneration.md](docs/CodeGeneration.md) (2026-12-28), including what the
current pipeline gets right and must not lose.

- [x] **Roslyn source generators: rejected.** The checked-in output is wanted, not tolerated - it is
  what makes a public API change reviewable as a diff, over a surface where 112 of the 149 methods
  on `Guard` are generated. Verified first that generator-emitted XML docs do reach the `.xml`
  documentation file, so that was not the reason
  - [x] Abandoned `feature/converters-source-generation` - the branch is gone locally and on
    `origin`, and its worktree is deregistered. An empty `../DNX.Extensions.worktrees/feature/`
    directory is all that is left
- [x] **T4: rejected.** `dotnet-t4` 3.0.0 would solve the old Visual-Studio-hosted problems, but
  once the items below are done it buys nothing the current engine does not, beyond editor support -
  which the last item delivers without a new dialect or dependency
- [x] **1. Generate less.** The four `Guard` comparison checks are now one generic method each,
  constrained to `IComparable<T>`, replacing 192 generated methods with 12. `Guard` goes from 329
  public static methods to 149, and generated code under `src` from 10,103 lines to 6,231
  - `IsBetween` stays generated (112 methods): no BCL equivalent, and its message text needs
    `Maths{Type}Extensions.GetLowerBound` / `GetUpperBound` per type
  - The `Guid` ordering change it depended on landed separately in PR #31
  - The reflection-based tests needed reworking to close the generic methods over each type. Two of
    them had *silently* stopped covering the comparisons - they iterate whatever reflection finds,
    so they still passed while testing only `IsBetween`. Both now assert an expected method count so
    that cannot happen again
  - [x] Benchmarked against the generated versions
    (`tests/DNX.Extensions.Benchmarks/Validation/GuardComparisonBenchmarks.cs`): no measurable cost
    either way. `int`, `DateTime` and `decimal` all sit at or below BenchmarkDotNet's resolution, and
    two runs of the same code disagreed on which form was faster. `Guid` was the one clear win -
    37.0 ns and 80 B against 2.3 ns and none - but PR #31 has since given the generated code the same
    `CompareTo` comparison, so that gap has gone. **There is no performance argument either way now**
  - [x] The `Guid` defect this turned up is fixed and merged - see the `Guid` ordering item above
- [x] **2. Snippet values** for small per-type differences - **no longer applicable; item 1 consumed
  the only candidate.** The worked example was the `Guard` comparison branch, and those methods no
  longer exist. Neither remaining branch is a small expression difference:
  - `MathsExtensions.Template.cs`: `Guid` has no comparison *operators*, so the difference is the
    shape of eight comparisons plus two bound selections, not a substitutable fragment - it would
    take ten tags carrying hard-coded variable names. Better answered by dropping the branch and
    using `CompareTo` for all 16 types, which is item 1's principle; verified that this changes
    behaviour only where `NaN` is a *bound* (`5.0.IsBetween(double.NaN, 10)` false -> true,
    `GetLowerBound(double.NaN, 10, true)` 10 -> NaN), never where it is the value
  - `ConvertExtensions.Template.cs`: the `DateTime` branch is a different parse implementation
    altogether, nine lines against four - squarely item 3
  - The technique is kept on record in `docs/CodeGeneration.md` for the next small per-type
    difference that does fit it
- [x] **3. Generation-time conditionals** for large per-type blocks - `Resolve-TemplateConditionals`
  in `BuildAll.ps1` evaluates `#if` / `#elif` / `#else` / `#endif` against the type being generated
  and emits only the branch that applies. Templates keep their shape; the generated files no longer
  carry the other types' branches
  - Generation-time symbols are told apart from compile-time ones by the `#define <x>__Name__` on a
    template's first line: substituting it with every `Name` gives the full set. A condition naming
    one of those is resolved and removed; `NET8_0_OR_GREATER` and anything else passes through
    untouched, because the C# compiler evaluates it per target framework
  - Generated output: 18,494 lines down to 14,642, a 21% reduction, with no behaviour change - the
    same 12,630 tests pass and regeneration stays idempotent. The worst case, a 257 line template
    that produced 17 files each carrying all 17 data blocks, now produces 84 lines
  - The `Maths` `Guid` question is now **optional** rather than forced: the dead branch no longer
    ships, so unifying on `CompareTo` would only be about semantics. Left alone - it would change
    behaviour where `NaN` is a bound, for no remaining structural gain
- [x] **4. Templates as valid C#** for syntax highlighting (PR #33). The seven templates are renamed
  `X.cs.template` -> `X.Template.cs` and excluded with `<Compile Remove="**/*.Template.cs" />`;
  placeholders are now `__Type__` / `__Name__`, valid C# identifier fragments, so
  `Maths__Name__Extensions` parses where `Maths#Name#Extensions` did not; and a `// <template-only>`
  block of `using` aliases makes them resolve while editing, stripped at generation by
  `Remove-TemplateOnlyBlocks`
  - The retag needed no engine change - `BuildData.ps1` already chose the delimiters, and now sets
    them to `__`
  - [x] Fixed a latent bug in `BuildAll.ps1` on the way: the output-filename substitution was the one
    call not passing the configured delimiters, so it silently used the `#` defaults. With `__` that
    would have left the "remove previous generated files" wildcard unexpanded, quietly deleting
    nothing - harmless until the first time a type is removed from `BuildData.ps1`
  - [x] Verified by the check that makes this shape of change safe: generated output is
    byte-identical across all 115 files
  - [x] Every `.cs` file in the repo is now file-scoped too - 265 of them, the last three being
    `ItemComparison.cs`, `ItemComparisonList.cs` and `IsBetweenBoundsType.cs`
  - [x] The rename left every doc naming the old `*.cs.template` files, which no longer exist -
    `README.md`, `recommendations.md`, `docs/Conversion.md`, `docs/Maths.md`, `docs/Validation.md`
    and `docs/CodeGeneration.md` itself - all six corrected. Nothing in the build, the tests or
    `dotnet format` reads prose, so a rename needs a grep for the old name to be verified at all

## NuGet signing

- [x] **Decided 2027-01-01: not yet.** Author signing is affordable - Certum's open source code
  signing offer is around 25 EUR a year - but NuGet.org does not require it, so it buys nothing today
  beyond authenticity. Revisit if **NuGet.org starts enforcing it**, or if **being unsigned becomes a
  user adoption concern**. Those are the two triggers; nothing else changes the calculus
  - What the package already has without it: SourceLink, deterministic builds and
    `ContinuousIntegrationBuild`, plus the published `.snupkg`. Those give provenance and
    tamper-evidence; signing would add *authenticity* on top, not integrity from scratch
  - Three things that would have to be settled when it is revisited, from
    [Signing NuGet Packages](https://learn.microsoft.com/en-us/nuget/create-packages/sign-a-package)
    (read 2027-01-01):
    - NuGet.org **rejects self-issued certificates**, so it needs a CA-issued cert - no test-drive
      with a self-signed one
    - Registering a certificate on the account is **all or nothing**: from then on *every* package
      submission must be signed with one of the registered certs. That is a pipeline commitment
      rather than an experiment, and it would gate every CI publish
    - Code signing keys now generally have to live on hardware or an HSM, which is the awkward part
      for unattended signing in GitHub Actions. **Check what the chosen CA offers for automated
      signing first** - this is the likely deciding constraint, not the price
  - The link this item carried
    ([timheuer.com](https://timheuer.com/blog/use-nuget-with-github-actions-github-packages/)) is
    about publishing to GitHub Packages from Actions rather than about signing, so it was never the
    reference this item needed. Publishing is already solved here, via NuGet OIDC in `ci-build.yml`
  - `dotnet nuget sign` is the command if and when it happens:
    [reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-nuget-sign)
