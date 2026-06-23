# Contributing

## Development Loop

```bash
dotnet restore ToPdfNet.slnx
dotnet build ToPdfNet.slnx
dotnet test ToPdfNet.slnx
```

Keep changes focused and include sample output updates when rendering behavior
changes in a visible way.

## Commit History

Use small, reviewable commits with conventional prefixes:

- `feat:` for new user-facing behavior.
- `fix:` for bug fixes.
- `docs:` for documentation-only changes.
- `test:` for test-only changes.
- `chore:` for build, release, and maintenance changes.

The default branch should stay linear. Prefer squash merges for pull requests
that contain noisy fix-up commits.

## Public API

Treat types in the `ToPdfNet` namespace as public API. Add tests and README or
docs updates when public behavior changes.
