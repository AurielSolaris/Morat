namespace Cherub.Vfs.Tests;

public class HostVirtualFileSystemTests
{
    private static HostVirtualFileSystem Under(TempDirectory dir, VfsOptions? options = null) =>
        new(new VfsMountTable(new VfsMount("work", dir.Path, FileSystemKind.Ext4)), options);

    [Fact]
    public async Task Reads_a_file_through_its_virtual_path()
    {
        using var dir = new TempDirectory();
        dir.Write("notes.txt", "hello");
        var fs = Under(dir);

        Assert.Equal("hello", await fs.ReadTextAsync("/work/notes.txt"));
    }

    [Fact]
    public async Task Writes_a_file_and_creates_missing_parents()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir);

        await fs.WriteTextAsync("/work/a/b/out.txt", "written");

        Assert.Equal("written", File.ReadAllText(Path.Combine(dir.Path, "a", "b", "out.txt")));
    }

    [Fact]
    public async Task Deletes_a_file_through_its_virtual_path()
    {
        using var dir = new TempDirectory();
        dir.Write("gone.txt", "x");
        var fs = Under(dir);

        await fs.DeleteAsync("/work/gone.txt");

        Assert.False(File.Exists(Path.Combine(dir.Path, "gone.txt")));
    }

    [Fact]
    public async Task Deleting_something_already_gone_is_not_an_error()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir);

        await fs.DeleteAsync("/work/never-existed.txt");
    }

    [Fact]
    public async Task Refuses_to_delete_a_directory()
    {
        using var dir = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(dir.Path, "src"));
        var fs = Under(dir);

        var ex = await Assert.ThrowsAsync<VfsException>(() => fs.DeleteAsync("/work/src"));

        Assert.Contains("only files", ex.Message);
        Assert.True(Directory.Exists(Path.Combine(dir.Path, "src")));
    }

    [Fact]
    public async Task Lists_a_directory_in_virtual_terms_only()
    {
        using var dir = new TempDirectory();
        dir.Write("readme.md", "x");
        Directory.CreateDirectory(Path.Combine(dir.Path, "src"));
        var fs = Under(dir);

        var entries = await fs.ListAsync("/work");

        Assert.Contains(entries, e => e.Path.Canonical == "/work/readme.md" && !e.IsDirectory);
        Assert.Contains(entries, e => e.Path.Canonical == "/work/src" && e.IsDirectory);
        Assert.DoesNotContain(entries, e => e.Path.Canonical.Contains(dir.Path));
    }

    [Fact]
    public async Task Listing_root_reveals_the_mounts_but_not_their_host_roots()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir);

        var entries = await fs.ListAsync("/");

        var only = Assert.Single(entries);
        Assert.Equal("/work", only.Path.Canonical);
        Assert.True(only.IsDirectory);
    }

    [Fact]
    public async Task A_missing_file_is_reported_without_the_host_path()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir);

        var ex = await Assert.ThrowsAsync<VfsException>(() => fs.ReadTextAsync("/work/nope.txt"));

        Assert.Contains("/work/nope.txt", ex.Message);
        Assert.DoesNotContain(dir.Path, ex.Message);
    }

    [Fact]
    public async Task A_read_over_the_cap_is_refused()
    {
        using var dir = new TempDirectory();
        dir.Write("big.txt", new string('x', 100));
        var fs = Under(dir, new VfsOptions { MaxReadBytes = 10 });

        await Assert.ThrowsAsync<VfsException>(() => fs.ReadTextAsync("/work/big.txt"));
    }

    [Fact]
    public async Task A_write_over_the_cap_is_refused_before_touching_disk()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir, new VfsOptions { MaxWriteBytes = 10 });

        await Assert.ThrowsAsync<VfsException>(() => fs.WriteTextAsync("/work/big.txt", new string('x', 100)));
        Assert.False(File.Exists(Path.Combine(dir.Path, "big.txt")));
    }

    [Fact]
    public async Task A_traversal_attempt_cannot_read_outside_the_mount()
    {
        using var dir = new TempDirectory();
        var fs = Under(dir);

        // Parsing rejects the escape before any host path is built.
        await Assert.ThrowsAsync<VfsException>(() => fs.ReadTextAsync("/work/../../etc/passwd"));
    }

    [Fact]
    public async Task A_locked_file_reports_that_it_is_in_use_without_the_host_path()
    {
        // FileShare.None reliably produces a sharing violation on Windows. On platforms where an
        // exclusive open does not block a subsequent read, there is nothing to assert.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var dir = new TempDirectory();
        var host = dir.Write("locked.txt", "data");
        var fs = Under(dir);

        using var _ = new FileStream(host, FileMode.Open, FileAccess.Read, FileShare.None);

        var ex = await Assert.ThrowsAsync<VfsException>(() => fs.ReadTextAsync("/work/locked.txt"));
        Assert.Contains("in use", ex.Message);
        Assert.DoesNotContain(dir.Path, ex.Message);
    }

    [Fact]
    public async Task Exists_reports_files_and_directories()
    {
        using var dir = new TempDirectory();
        dir.Write("there.txt", "x");
        var fs = Under(dir);

        Assert.True(await fs.ExistsAsync("/work/there.txt"));
        Assert.False(await fs.ExistsAsync("/work/absent.txt"));
    }
}
