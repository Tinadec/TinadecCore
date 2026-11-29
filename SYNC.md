# SYNC PROVENANCE
source_repo: TinadecOffice (github.com/Tinadec/TinadecOffice)
source_commit: 1635b996
source_commit_full: 1635b99671363752344092938f80a8fee7bc97df
source_tree: cbf6172cd102d66dba61cbc97c55c57ba8007251
synced_at: 2026-11-29T12:27:17Z
product: core
license: MIT
target_branch: Office

## Source and branch policy

`source_tree` identifies `TinadecCore/` in the Office commit, not the entire Office tree. The corresponding standalone sync commit is `1ace1fd`. Syncs land on `Office`; `main` receives reviewed merges only.

The solution targets `net11.0`. Tinadec Harness is the independent agent runtime; all `Microsoft.Agents.AI*` dependencies have been removed. Projects, contracts, tests, NuGet metadata and `scripts/verify-packages.ps1` come from the Core subtree. The standalone build does not need an Office checkout.

## Standalone files

- **Explicitly protected by the Office sync script:** `.gitattributes`, `.gitignore`, `.dockerignore`, `SYNC.md`, `.github/workflows/core-pack.yml` and `Api/Dockerfile`. The script also excludes `.git/`, `bin/`, `obj/`, `data/`, `artifacts/`, `.vs/`, `TestResults/` and `.idea/`.
- **Maintained separately:** root `global.json` matches the Office **root** SDK policy (`11.0.100`, `latestFeature`, no prereleases). It is outside the mirrored source subtree, not on the script's explicit protection list. Check it when the Office SDK changes.
- Build the image from the standalone root with `docker build -f Api/Dockerfile -t tinadec-core-api:dev .`. The Dockerfile copies that context into `/src/TinadecCore/` and uses the .NET 11 SDK and ASP.NET runtime images.

## Validation

From this repository's root, restore and build `TinadecCore.slnx` with `bun scripts/dotnet.mjs`. The deterministic suites are `TinadecCore.Architecture.Tests`, `TinadecCore.Governance.Tests`, `TinadecCore.Context.Tests` and `TinadecCore.Harness.Tests`. The separate API smoke filter is `FullyQualifiedName~ApiEndpointTests|FullyQualifiedName~CoreOpenApiSnapshotTests|FullyQualifiedName~TinaChat`; on Windows set `Logging__EventLog__LogLevel__Default=None` for that run.

`bun scripts/dotnet.mjs pack TinadecCore.slnx -c Release --no-restore` writes packages and symbols to `artifacts/packages/`. CI uses native `dotnet` for restore, build, tests and pack, then runs `pwsh -NoProfile -File ./scripts/verify-packages.ps1 -PackageVersion <version> -SkipPack`. The verifier restores into an empty private cache, builds the consumer and checks its loopback health endpoint; a successful solution pack alone does not verify the consumer.

Local results for this sync (Windows, SDK `11.0.100`):

| Check | Result |
| --- | --- |
| Solution restore and Debug build | 33 projects restored; build succeeded with 0 errors and 63 warnings, including 32 `NU1900` warnings because NuGet audit data was unreachable. |
| Deterministic suites | Architecture 12/12, Governance 95/95, Context 5/5, Harness 724/724; none skipped. |
| Filtered API tests | 10/10; none skipped. The full API suite was not run. |
| Release pack | 27 `.nupkg` and 27 `.snupkg` for `0.1.0-preview.1`. All package IDs, manifest versions and `net11.0` DLL/PDB pairs matched the packable projects. |
| Clean consumer | Host verification (`pwsh -NoProfile -File ./scripts/verify-packages.ps1 -SkipPack`) passed: 27 packages (`0.1.0-preview.1`) restored into a clean cache, built on `net11.0`, and answered `/api/v1/health` with HTTP `200`. |
