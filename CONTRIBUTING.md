# Contributing

1. Fork and create a branch from `main`.
2. `dotnet build` and `dotnet test` must pass with zero warnings (`TreatWarningsAsErrors` is on).
3. Public API needs XML docs and a test.
4. Keep commits small, use conventional prefixes: `feat:`, `fix:`, `docs:`, `test:`, `chore:`.
5. Open a PR describing what and why. CI runs build + tests on every PR.

Icon geometry comes from [microsoft/fluentui-system-icons](https://github.com/microsoft/fluentui-system-icons);
do not hand-edit generated icon data - fix the generator instead.
