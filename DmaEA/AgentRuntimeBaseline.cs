using System.Text;

namespace TinadecCore.DmaEA;

/// <summary>
/// The annotated runtime policy baseline this build ships.
///
/// <para>
/// The editable copy lives at <c>Configuration/default-agent-runtime.toml</c> next to the host's
/// binaries, and the same file is embedded in this assembly. NuGet does not copy
/// <c>contentFiles</c> from a <em>transitive</em> package, so a host that references only
/// <c>TinadecCore.Runtime</c> or <c>TinadecCore.AspNetCore</c> never receives the file; reading it
/// unconditionally made the first <c>AddTinadecCore()</c> throw
/// <see cref="FileNotFoundException"/>. Scope initialization has the same problem, because it
/// seeds a new scope's <c>runtime.toml</c> from this baseline. Both read through here: the file
/// wins when it exists (an operator may edit it), the embedded copy is the floor.
/// </para>
/// </summary>
public static class AgentRuntimeBaseline
{
    /// <summary>Manifest name of the embedded copy; kept in sync with the DmaEA project file.</summary>
    public const string EmbeddedResourceName = "TinadecCore.DmaEA.Configuration.default-agent-runtime.toml";

    /// <summary>Where the editable copy lands when the package's content file is copied to output.</summary>
    public static string ShippedPath => Path.Combine(AppContext.BaseDirectory, "Configuration", "default-agent-runtime.toml");

    /// <summary>
    /// Reads the shipped baseline: the editable file when it is present, the embedded copy
    /// otherwise. Both spellings are the same bytes, so the content hash — and therefore a
    /// running snapshot — does not change depending on which one was read.
    /// </summary>
    public static string Read() =>
        File.Exists(ShippedPath) ? File.ReadAllText(ShippedPath, Encoding.UTF8) : ReadEmbedded();

    /// <summary>Reads the embedded copy without consulting the file system.</summary>
    public static string ReadEmbedded()
    {
        using var stream = typeof(AgentRuntimeBaseline).Assembly.GetManifestResourceStream(EmbeddedResourceName)
            ?? throw new InvalidOperationException(
                $"The embedded runtime baseline '{EmbeddedResourceName}' is missing from {typeof(AgentRuntimeBaseline).Assembly.GetName().Name}.");
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
