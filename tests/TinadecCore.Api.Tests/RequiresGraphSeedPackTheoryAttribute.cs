namespace TinadecCore.Api.Tests;

/// <summary>
/// Theory counterpart of <see cref="RequiresGraphSeedPackFactAttribute"/>:
/// keeps every InlineData row intact when the App-owned pack is present, and
/// skips the whole theory in a Core-only checkout.
/// </summary>
public sealed class RequiresGraphSeedPackTheoryAttribute : TheoryAttribute
{
    public RequiresGraphSeedPackTheoryAttribute()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "apps", "desktop", "src"))) return;
        }

        Skip = "Requires TinadecOffice's App-owned GraphSeedPack, which is not part of a Core-only checkout.";
    }
}
