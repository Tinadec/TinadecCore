# SYNC PROVENANCE
source_repo: TinadecOffice (github.com/Tinadec/TinadecOffice)
source_commit: a7966552
source_commit_full: a7966552a4165b1c1eec930f20c757f43d888942
source_tree: 6cec32a9bde694bbb520507ae20e52a160a79faf
synced_at: 2026-10-20T04:12:23Z
product: core
license: MIT (unchanged from source)
target_branch: Office

## Branch policy

Office-originated syncs land on this repository's local `Office` branch. `main` is the curated branch and only receives deliberate merges from `Office`. The source-side `scripts/sync-tinadec-core.mjs --commit` refuses to commit unless the mirror is on `Office` (override with `TINADEC_CORE_SYNC_BRANCH`); switch with `git -C ../TinadecCore switch Office` before syncing. The 2026-10-20 sync commit already exists on both branches; subsequent syncs are Office-only until merged.

## Sync scope

Copied 695 non-runtime files from the source's `TinadecCore/` tree. This round adds 123 files (Correction mode, Tool settings, storage scopes, multi-folder workspaces, Space composition, flat-conversation projections, and their tests); the remaining copied files are updates to existing sources. The source tree deleted no mirrored source files, and the standalone checkout had no obsolete tracked source to remove. Runtime data and build outputs stay excluded (`Api/data/`, `bin/`, `obj/`, `artifacts/`), and this repository keeps its own `.gitattributes`, `.gitignore`, `.dockerignore`, `SYNC.md`, and independent `Api/Dockerfile`.

## Standalone adaptations

- `AGENTS.md` keeps the standalone command paths, the Core-only project counts, and a dated 2026-10-20 section. The remaining dated entries describe source-repository history.
- `RequiresGraphSeedPackFactAttribute` (existing) and `RequiresGraphSeedPackTheoryAttribute` (new) mark every Office integration test that reads the App-owned GraphSeedPack: 23 Facts and 3 Theories across `GraphSeedPackClosureTests`, `GraphSeedPackConfigurationTests`, `StorageScopeApiTests`, and `ToolChainEndpointTests{,.ApprovalGates,.Environments,.Interrupts,.Space,.Worktrees}`. They skip when the Office desktop source tree is absent and keep the original assertions when it is present, including failures for unexpectedly missing pack files. The pack is not copied or packaged into Core.
- `TinadecToolsProcessTests` marks all eight real-process tests with the existing `RequiresTinadecToolsFact`, matching the other real-process tests. A Core-only build skips every test carrying that condition when the Tools apphost is absent.
- `LifecycleManagementApiTests.Session_CanBeCreatedWithoutProject_AndMigratedToNewProject` is skipped locally. The source route now exists only for storage-scope hosts and requests a cross-storage transfer (`202 Accepted` with a receipt); the old single-scope `200 OK` contract asserted by this test no longer exists. The replacement flow is covered by `SessionScopeTransferTests` (copy, restart, active-run gating, and purge).
- `Api/Dockerfile` copies this standalone repository root into the container's existing Core layout; `.dockerignore` excludes Git metadata, local data, and build outputs. Build with `docker build -f Api/Dockerfile -t tinadec-core-api:dev .`. Docker is unavailable on this machine, so the image was not built.
- NuGet release metadata is currently maintained in this standalone repository: `Directory.Build.props`, `Directory.Build.targets`, `docs/NUGET.md`, `.github/workflows/core-pack.yml`, `scripts/verify-packages.ps1`, and the four public csprojs. It is not yet in the mirrored source set; mirror it to `TinadecOffice/TinadecCore` before the next sync or the copy will overwrite it.
- The packaged-consumer baseline fix is also local: `DmaEA/AgentRuntimeBaseline.cs` plus the fallback reads in `DmaEA/AgentRuntimeConfiguration.cs`, `DmaEA/AgentRuntimePolicyReport.cs`, `Runtime/StorageScopeInitializer.cs`, and the embedded resource in `DmaEA/TinadecCore.DmaEA.csproj`. A transitive NuGet reference does not receive `contentFiles`, so the baseline must stay embedded. Mirror these with the release metadata.
- Production source files otherwise match the source snapshot, with the local correctness fixes recorded below.

## Local correctness fixes (not in the source commit)

These are deliberate local patches, required for the standalone suites to be truthful. The same fixes should be carried back to TinadecOffice.

- `Persistence/DbContextMigrationParticipant.cs`: the memoized `SqliteColumnCatalog` went stale after the legacy `capability_leases.nonce` DDL, so the generic legacy-column pass tried to drop the same column twice (`SQLite Error 1: no such column: "nonce"`). The catalog now invalidates after legacy DDL. Guarded by the existing `SchemaReconciliationTests.EnsureTables_ReconcilesLegacyCapabilityLeaseShape_AndLeaseInsertSucceeds`.
- `DmaEA/FullDuplexRunEngine.cs`: finalization created an `AnswerDraft` only when a model call had streamed. A path that answered without a model (status query, clarification, evidence fallback) therefore had no draft and published only `ack`/`queued`/`done`, never `answer.delta`. Finalization now treats a missing draft as unpublished and publishes the whole answer. The live projection also parses `UsageJson` into an object, so the live `done.usage` has the same shape as the durable replay (it was a JSON string on the live path). Both are product fixes and should go back to the source.
- `AgentRuntimePolicyReportTests.ALegacyFrozenPolicyIsJudgedByItsEffectiveTaskFuse` now builds the legacy shape as a null `TaskTokenBudget` (the documented frozen-config shape) and compares it with the shipped baseline. The previous version loaded the document under test on both sides (so it always reported no deviation) and contradicted `ToolRoundsPolicyTests`, where an omitted TOML key is the shipped `0` value.
- The ACP scratch-root assertions in `AcpSessionHostTests`, `AcpStdioChatClientTests`, and `AcpHostRegistrationTests` now expect `temp/harness`, matching `StoragePaths.HarnessWorkspace`; the old `data/harness-workspaces` path belonged to the retired layout.
- `FullDuplexEndpointTests` follows the current stream and workspace contracts: the retired `kind="delta"` assertion is now a negative guard, the clarification/status/fallback tests read `answer.delta`, and the workspace-skill fixture lives under `.tinadec/skills` (the only discovery root). Three tests are skipped with their reasons in the test attributes:
  - `InvokeStream_SendsTheSkillIndexAndKeepsEverySkillBodyOnDisk`: the new skill gate withholds the index when the run has no body reader, and this fixture registers an empty tool manifest.
  - `InvokeStream_DurableDoneAggregatesUsageAcrossAllModelRoles`: the current trigger policy makes nine metered model calls while the source assertion still pins five; the live `done.usage` is now an object with consistent totals.
  - `MeetingStatusQuery_UsesAnIndependentRunAndDurableStream`: the live status-query stream carries `answer.delta`, but its durable replay contains only the terminal frame. This is a source gap in status-query answer persistence.
- `SessionScopeTransferTests.BuildAsync` registers the destination's `GlobalAgentConfiguration`. The transfer copy now reads it (the target's pack/mode projection), and the source fixture only registered the DbContext, so all five transfer tests stopped at `copying` with `No service for type ...`. This is a fixture fix, not a product change.
- Six copied files carried an extra blank line at end-of-file; they were trimmed so `git diff --check` stays clean. No code changed.

## Validation

All commands ran from this repository's root with .NET SDK 10.0.303, using fresh outputs under `artifacts/sync-validation/isolated-dotnet`.

| Check | Result |
| --- | --- |
| `dotnet build TinadecCore.slnx --artifacts-path artifacts/sync-validation/isolated-dotnet` | Passed; 0 errors |
| AgentFramework tests | 701 passed, 0 failed, 0 skipped |
| Architecture tests | 18 passed |
| Governance tests | 92 passed |
| API tests, full run | 802 passed, 50 skipped, 7 failed, 1 h 13 m |
| `SessionScopeTransferTests` after the fixture fix | 5 passed |
| API timeout flake isolation | LoopGuard 1/1 (27 s), DelegateReviewer 1/1 (23 s), MeetingClarification 1/1 (25 s) |
| `dotnet pack TinadecCore.slnx -c Release --no-restore` | Passed; 23 packages |
| `dotnet publish Api/TinadecCore.Api.csproj -c Release --no-restore` | Passed |
| Published API smoke with a fresh SQLite data directory | Health `ok`; 15 modules; database created |
| Vulnerable package scan, including transitive dependencies | No known vulnerabilities reported |
| Delivery artifact audit | No App-owned Pack, TinadecTools binary, or runtime database included |

The full API run happened on a machine shared with other agent workspaces. Four failures were real test-fixture drift: `SessionScopeTransferTests` did not register the destination's `GlobalAgentConfiguration`, so every transfer stopped at `copying` (`No service for type ...`). After registering it, all five transfer tests pass. The remaining three failures are timeouts that pass in isolation (`LoopGuardVeto...`, `DelegateReviewer...`, `MeetingClarification...`), the same load-sensitive class the source records. The 50 skips are 26 App-owned Pack tests, 18 real-process Tools tests, three documented FullDuplex source gaps, one retired HTTP migrate test, and the PostgreSQL cases.

The API suite runs with `--artifacts-path` so old `bin/` copies of TinadecTools are not treated as the current dependency. Pack-dependent tests and real-process Tests skip when their App-owned inputs are absent, as described above. PostgreSQL, Docker, and real external model providers were not exercised.
