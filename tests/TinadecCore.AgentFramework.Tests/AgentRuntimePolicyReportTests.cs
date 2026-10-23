using TinadecCore.DmaEA;

namespace TinadecCore.AgentFramework.Tests;

/// <summary>
/// The policy surface has to distinguish "this is the shipped value" from "somebody changed it".
/// That distinction is the deviation list, so it is pinned here rather than only through HTTP.
/// </summary>
public sealed class AgentRuntimePolicyReportTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "tinadec-policy-report-" + Guid.NewGuid().ToString("N"));

    private const string Baseline = """
        schema_version = 1

        [spawn]
        max_depth = 2
        max_agents_per_run = 16
        max_parallel_workers = 4

        [scheduling]
        max_active_runs_per_session = 2
        worker_retry_limit = 2
        preserve_partial_results = true

        [supervision]
        required_before_final = true
        max_revision_rounds = 2

        [context]
        default_token_budget = 131072
        task_token_budget = 0
        run_token_budget = 0
        recent_message_limit = 128

        [memory]
        candidate_only = true
        retrieval_limit = 8

        [tools]
        provider = "tinadec-tools-process"
        mutation_requires_approval = true
        serialize_workspace_writes = true
        default_timeout_seconds = 600
        max_tool_rounds = 0
        max_tool_calls = 500
        """;

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void AnUntouchedDocumentMatchesTheBaselineExactly()
    {
        var (snapshot, path) = Load(Baseline);

        var comparison = AgentRuntimePolicyReport.Compare(snapshot, path);

        Assert.True(comparison.DefaultsAvailable);
        Assert.Empty(comparison.Deviations);
    }

    [Fact]
    public void OnlyTheKeysThatChangedAreReported()
    {
        var (snapshot, path) = Load(Baseline);
        var edited = snapshot with
        {
            Scheduling = snapshot.Scheduling with { MaxActiveRunsPerSession = 5 },
            Supervision = snapshot.Supervision with { MaxRevisionRounds = 4 },
        };

        var comparison = AgentRuntimePolicyReport.Compare(edited, path);

        Assert.True(comparison.DefaultsAvailable);
        Assert.Equal(
            ["scheduling.max_active_runs_per_session", "supervision.max_revision_rounds"],
            comparison.Deviations);
    }

    [Fact]
    public void ALegacyFrozenPolicyIsJudgedByItsEffectiveTaskFuse()
    {
        // The legacy frozen-config shape is a null TaskTokenBudget (an old checkpoint, not a TOML
        // document that merely omitted the key: the TOML loader treats omission as the shipped
        // "disabled" value 0). Null falls back to the context window, so the deviation must be
        // about what the run actually uses, not about the key being absent.
        var (snapshot, _) = Load(Baseline);
        var legacy = snapshot with { Context = snapshot.Context with { TaskTokenBudget = null } };

        var comparison = AgentRuntimePolicyReport.Compare(legacy, AgentRuntimePolicyReport.BundledPath);

        Assert.Contains("context.task_token_budget", comparison.Deviations);
    }

    [Fact]
    public void AMissingBaselineDropsTheComparisonInsteadOfFailing()
    {
        var (snapshot, _) = Load(Baseline);

        var comparison = AgentRuntimePolicyReport.Compare(snapshot, Path.Combine(_directory, "absent.toml"));

        Assert.False(comparison.DefaultsAvailable);
        Assert.Empty(comparison.Deviations);
    }

    [Fact]
    public void TheEmbeddedBaselineIsTheSameDocumentAsTheFileShippedNextToTheBinaries()
    {
        // A NuGet consumer of Runtime/AspNetCore has no content file (NuGet does not copy
        // contentFiles transitively), so the embedded copy is the only baseline it can read.
        // Both spellings must be one document: if they drifted, the policy report would call
        // shipped values "changed" depending on how the host was delivered.
        Assert.True(File.Exists(AgentRuntimeBaseline.ShippedPath));
        var fromFile = AgentRuntimeConfigurationStore.LoadSnapshot(AgentRuntimeBaseline.ShippedPath, 1);
        var fromEmbedded = AgentRuntimeConfigurationStore.LoadEmbeddedSnapshot("<embedded baseline>", 1);

        // The content hash covers the whole document; record fields are compared only where
        // equality is meaningful (string arrays and dictionaries inside the policy records
        // compare by reference, so those are spelled out).
        Assert.Equal(fromFile.ContentHash, fromEmbedded.ContentHash);
        Assert.Equal(fromFile.Spawn, fromEmbedded.Spawn);
        Assert.Equal(fromFile.Scheduling, fromEmbedded.Scheduling);
        Assert.Equal(fromFile.Supervision, fromEmbedded.Supervision);
        Assert.Equal(fromFile.Context, fromEmbedded.Context);
        Assert.Equal(fromFile.Memory.CandidateOnly, fromEmbedded.Memory.CandidateOnly);
        Assert.Equal(fromFile.Memory.RetrievalLimit, fromEmbedded.Memory.RetrievalLimit);
        Assert.Equal(fromFile.Memory.AllowedScopes, fromEmbedded.Memory.AllowedScopes);
        Assert.Equal(fromFile.Memory.AllowedKinds, fromEmbedded.Memory.AllowedKinds);
        Assert.Equal(fromFile.Triggers, fromEmbedded.Triggers);
        Assert.Equal(fromFile.Orchestration, fromEmbedded.Orchestration);
        Assert.Equal(fromFile.Tools.MaxToolCalls, fromEmbedded.Tools.MaxToolCalls);
        Assert.Equal(
            fromFile.Tools.TaskRoundOverrides?.OrderBy(pair => pair.Key, StringComparer.Ordinal),
            fromEmbedded.Tools.TaskRoundOverrides?.OrderBy(pair => pair.Key, StringComparer.Ordinal));
    }

    private (AgentRuntimeConfigurationSnapshot Snapshot, string Path) Load(string text)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "baseline-" + Guid.NewGuid().ToString("N") + ".toml");
        File.WriteAllText(path, text);
        return (AgentRuntimeConfigurationStore.LoadSnapshot(path, 1), path);
    }
}
