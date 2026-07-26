using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class SeterTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private Seter Cover() => new(new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path)));

    private string HostPath(params string[] parts) => Path.Combine([_dir.Path, .. parts]);

    [Fact]
    public void Rewrites_the_mount_root_as_its_virtual_name()
    {
        Assert.Equal("/work", Cover().Conceal(_dir.Path));
    }

    [Fact]
    public void Rewrites_a_path_below_the_root()
    {
        Assert.Equal("/work/src/Program.cs", Cover().Conceal(HostPath("src", "Program.cs")));
    }

    [Fact]
    public void Rewrites_a_path_embedded_in_a_diagnostic()
    {
        var message = $"error CS0103: see {HostPath("src", "A.cs")} for details";

        Assert.Equal("error CS0103: see /work/src/A.cs for details", Cover().Conceal(message));
    }

    [Fact]
    public void Recognises_the_root_written_with_forward_slashes()
    {
        var forward = _dir.Path.Replace('\\', '/') + "/src/A.cs";

        Assert.Equal("/work/src/A.cs", Cover().Conceal(forward));
    }

    [Fact]
    public void Rewrites_every_occurrence_in_one_pass()
    {
        var message = $"{HostPath("a.cs")} and {HostPath("b.cs")}";

        Assert.Equal("/work/a.cs and /work/b.cs", Cover().Conceal(message));
    }

    [Fact]
    public void Leaves_text_without_a_host_path_alone()
    {
        Assert.Equal("nothing to hide here", Cover().Conceal("nothing to hide here"));
    }

    [Fact]
    public void Handles_empty_output()
    {
        Assert.Equal(string.Empty, Cover().Conceal(string.Empty));
    }

    [Fact]
    public void The_inner_of_two_nested_mounts_wins()
    {
        // Rewriting with the outer root first would leave the rest of the host path exposed.
        var inner = Path.Combine(_dir.Path, "inner");
        Directory.CreateDirectory(inner);
        var seter = new Seter(new VfsMountTable(
            VfsMount.ForCurrentOs("work", _dir.Path),
            VfsMount.ForCurrentOs("inner", inner)));

        Assert.Equal("/inner/a.cs", seter.Conceal(Path.Combine(inner, "a.cs")));
    }

    [Fact]
    public void Covers_each_mount_it_was_given()
    {
        using var second = new TempDirectory();
        var seter = new Seter(new VfsMountTable(
            VfsMount.ForCurrentOs("work", _dir.Path),
            VfsMount.ForCurrentOs("docs", second.Path)));

        Assert.Equal("/docs/a.md", seter.Conceal(Path.Combine(second.Path, "a.md")));
    }
}
