using System.Text.Json.Nodes;
using Cherub.Config.Jsonx;

namespace Cherub.Config.Tests.Jsonx;

public class JsonxMergeTests
{
    private static JsonObject Object(string json) => JsonNode.Parse(json)!.AsObject();

    [Fact]
    public void Later_scalars_win()
    {
        var target = Object("""{ "model": "old" }""");

        JsonxMerge.Into(target, Object("""{ "model": "new" }"""));

        Assert.Equal("new", target["model"]!.GetValue<string>());
    }

    [Fact]
    public void Absent_keys_are_left_alone()
    {
        var target = Object("""{ "provider": "openai", "model": "m" }""");

        JsonxMerge.Into(target, Object("""{ "model": "n" }"""));

        Assert.Equal("openai", target["provider"]!.GetValue<string>());
    }

    [Fact]
    public void Nested_objects_merge_key_by_key()
    {
        var target = Object("""{ "http": { "timeoutSeconds": 30, "allowedHosts": ["a.com"] } }""");

        JsonxMerge.Into(target, Object("""{ "http": { "timeoutSeconds": 10 } }"""));

        var http = target["http"]!.AsObject();
        Assert.Equal(10, http["timeoutSeconds"]!.GetValue<int>());
        Assert.Single(http["allowedHosts"]!.AsArray());
    }

    [Fact]
    public void Arrays_replace_so_entries_can_be_removed()
    {
        var target = Object("""{ "hosts": ["a.com", "b.com"] }""");

        JsonxMerge.Into(target, Object("""{ "hosts": ["a.com"] }"""));

        Assert.Single(target["hosts"]!.AsArray());
    }

    [Fact]
    public void An_explicit_null_clears_a_value()
    {
        var target = Object("""{ "model": "m" }""");

        JsonxMerge.Into(target, Object("""{ "model": null }"""));

        Assert.Null(target["model"]);
    }
}
