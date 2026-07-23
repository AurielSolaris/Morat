namespace Cherub.Vfs.Tests;

public class VirtualPathTests
{
    [Fact]
    public void Splits_into_mount_and_segments()
    {
        var path = VirtualPath.Parse("/work/src/Foo.cs");

        Assert.Equal("work", path.MountName);
        Assert.Equal(["src", "Foo.cs"], path.Segments);
        Assert.Equal("/work/src/Foo.cs", path.Canonical);
    }

    [Theory]
    [InlineData("/work//src///Foo.cs", "/work/src/Foo.cs")]
    [InlineData("/work/./src/./Foo.cs", "/work/src/Foo.cs")]
    [InlineData("/work/src/../Foo.cs", "/work/Foo.cs")]
    [InlineData("/work/a/b/../../c", "/work/c")]
    public void Normalises_redundant_and_relative_segments(string input, string expected)
    {
        Assert.Equal(expected, VirtualPath.Parse(input).Canonical);
    }

    [Theory]
    [InlineData("/work/../secret")]  // climbs out of the mount
    [InlineData("/work/..")]         // climbs to the mount root's parent
    [InlineData("/..")]              // climbs above everything
    public void Refuses_to_escape_the_mount(string input)
    {
        Assert.Throws<VfsException>(() => VirtualPath.Parse(input));
    }

    [Theory]
    [InlineData("work/src")]              // not rooted
    [InlineData("/work\\src")]            // backslash smuggled in
    [InlineData("")]
    [InlineData("/")]                     // names no mount
    public void Rejects_malformed_paths(string input)
    {
        Assert.Throws<VfsException>(() => VirtualPath.Parse(input));
    }

    [Fact]
    public void Rejects_control_characters()
    {
        Assert.Throws<VfsException>(() => VirtualPath.Parse("/work/ab"));
    }

    [Fact]
    public void Keeps_ordinary_spaces_in_names()
    {
        Assert.Equal("/work/my file.txt", VirtualPath.Parse("/work/my file.txt").Canonical);
    }
}
