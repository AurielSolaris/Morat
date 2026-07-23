namespace Cherub.Vfs.Tests;

public class VfsMountTests
{
    [Fact]
    public void Maps_a_virtual_path_onto_the_host_root()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ext4);

        var host = mount.ToHostPath(VirtualPath.Parse("/work/src/Foo.cs"));

        Assert.Equal(Path.Combine(dir.Path, "src", "Foo.cs"), host);
    }

    [Fact]
    public void Round_trips_a_host_path_back_to_virtual_without_leaking_the_root()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ext4);
        var host = Path.Combine(dir.Path, "src", "Foo.cs");

        var virtualPath = mount.ToVirtual(host);

        Assert.Equal("/work/src/Foo.cs", virtualPath.Canonical);
        Assert.DoesNotContain(dir.Path, virtualPath.Canonical);
    }

    [Fact]
    public void The_mount_root_itself_maps_to_slash_mount()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ext4);

        Assert.Equal("/work", mount.ToVirtual(dir.Path).Canonical);
    }

    [Fact]
    public void Refuses_a_host_path_outside_the_root()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ext4);

        Assert.Throws<VfsException>(() => mount.ToVirtual(Path.GetTempPath()));
    }

    [Fact]
    public void A_sibling_directory_sharing_a_name_prefix_is_not_inside_the_root()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount(Path.GetFileName(dir.Path), dir.Path, FileSystemKind.Ext4);

        // dir.Path + "-evil" starts with the root string but is a different directory.
        Assert.Throws<VfsException>(() => mount.ToVirtual(dir.Path + "-evil"));
    }

    [Fact]
    public void Ext4_mount_treats_names_case_sensitively()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ext4);

        // The mount name must match exactly on a case-sensitive mount.
        Assert.Throws<VfsException>(() => mount.ToHostPath(VirtualPath.Parse("/WORK/Foo.cs")));
    }

    [Fact]
    public void Ntfs_mount_folds_case_on_the_mount_name()
    {
        using var dir = new TempDirectory();
        var mount = new VfsMount("work", dir.Path, FileSystemKind.Ntfs);

        var host = mount.ToHostPath(VirtualPath.Parse("/WORK/Foo.cs"));

        Assert.Equal(Path.Combine(dir.Path, "Foo.cs"), host);
    }

    [Fact]
    public void Rejects_a_mount_name_that_is_not_a_single_segment()
    {
        using var dir = new TempDirectory();

        Assert.Throws<VfsException>(() => new VfsMount("a/b", dir.Path, FileSystemKind.Ext4));
    }
}
