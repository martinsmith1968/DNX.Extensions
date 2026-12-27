# Security Policy

## Supported versions

Only the [latest release](https://github.com/martinsmith1968/DNX.Extensions/releases/latest) and the
[latest package on NuGet](https://www.nuget.org/packages/DNX.Extensions) are supported. Fixes go onto
`main` and ship in the next release; older releases are not patched.

## Reporting a vulnerability

Report privately through GitHub, **not** as a public issue:

[**Report a vulnerability**](https://github.com/martinsmith1968/DNX.Extensions/security/advisories/new)

Please include what the problem is, which type or extension method it affects, and how to reproduce it.

This is a hobby project maintained by one person, so there is no response-time guarantee.
Expect an acknowledgement within a couple of weeks.

## Scope

This is a library of extension methods and helpers over core .NET types. It opens no network
connections and starts no processes of its own, but it is called with whatever input the consuming
application gives it. The things worth reporting are therefore:

- An input that makes a method do something other than what it documents - in particular the file,
  path and stream helpers reading or writing outside the path they were given
- An input that causes unbounded memory or CPU use where the method's contract implies otherwise
- A vulnerable dependency that `dotnet restore`'s audit has not already flagged
- Anything in the build or release workflow that could let someone else's code into a published package
