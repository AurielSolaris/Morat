namespace Cherub.Vfs.Tests;

public class VfsMountTableTests
{
    private static VfsMount Mount(string name) =>
        new(name, Path.GetTempPath(), FileSystemKind.Ext4);

    [Fact]
    public void Finds_a_mount_by_name_ignoring_case()
    {
        var table = new VfsMountTable(Mount("work"));

        Assert.Equal("work", table.Find("WORK").Name);
    }

    [Fact]
    public void Reports_the_available_mounts_when_the_name_is_unknown()
    {
        var table = new VfsMountTable(Mount("work"), Mount("docs"));

        var ex = Assert.Throws<VfsException>(() => table.Find("nope"));
        Assert.Contains("work", ex.Message);
        Assert.Contains("docs", ex.Message);
    }

    [Fact]
    public void Rejects_a_duplicate_mount_name()
    {
        Assert.Throws<VfsException>(() => new VfsMountTable(Mount("work"), Mount("work")));
    }

    [Fact]
    public void Requires_at_least_one_mount()
    {
        Assert.Throws<VfsException>(() => new VfsMountTable());
    }
}
