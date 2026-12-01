# AgentTells
A small .NET security lab: can a web app notice automated visitors and AI agents by their behaviour?

## CI

GitHub Actions (`.github/workflows/ci.yml`) runs on every push and pull request to `main`:

- **build-and-test**: `dotnet restore`, `dotnet build` and `dotnet test` for the whole solution (Release).
- **vulnerable-packages**: `scripts/check-vulnerable-packages.sh` runs
  `dotnet list package --vulnerable --include-transitive`. That command returns exit code 0 even when it finds
  vulnerable packages, so the script reads the output and fails the build on a hit. It also fails if it cannot
  confirm a clean result.

Hardening:

- Every action is pinned to a full commit SHA (a tag can be moved; a SHA cannot).
- `permissions: contents: read` for the whole workflow, and `persist-credentials: false` on checkout.
- No secrets and no environment variables are needed.
- The SDK version comes from `global.json`, so CI and local builds use the same SDK.

CodeQL is not enabled while the repository is private. When it goes public, CodeQL will be added as its own job,
and only that job gets `security-events: write` (needed to upload the results).

## Experiment

The sensor against real visitors (humans, a slow script and a blind LLM agent): [docs/experiment-phase5.md](docs/experiment-phase5.md).
