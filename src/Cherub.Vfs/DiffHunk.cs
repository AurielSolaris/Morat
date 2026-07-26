namespace Cherub.Vfs;

/// <summary>
/// A run of changed lines with a little unchanged context either side — one region of a file the
/// reader has to look at, rather than the whole file.
/// </summary>
public sealed record DiffHunk(int BeforeStart, int AfterStart, IReadOnlyList<DiffLine> Lines)
{
    public int Added => Lines.Count(l => l.Mark == DiffMark.Added);

    public int Removed => Lines.Count(l => l.Mark == DiffMark.Removed);

    /// <summary>The <c>@@ -a,b +c,d @@</c> header, in the form every diff reader already knows.</summary>
    public string Header
    {
        get
        {
            var before = Lines.Count(l => l.Mark != DiffMark.Added);
            var after = Lines.Count(l => l.Mark != DiffMark.Removed);
            return $"@@ -{BeforeStart},{before} +{AfterStart},{after} @@";
        }
    }
}
