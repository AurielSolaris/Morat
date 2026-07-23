using Cherub.Config;

namespace Cherub.Config.Tests;

public class EnvRepairTests
{
    [Fact]
    public void A_missing_env_file_is_reported_as_missing()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "ollama" }""");

        Assert.Equal(EnvHealth.Missing, EnvRepair.Check(workspace.Paths));
    }

    [Fact]
    public void Repair_generates_the_file_from_config()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "ollama", "model": "llama3.1" }""");

        var env = EnvRepair.Repair(workspace.Paths);

        Assert.Equal("ollama", env.Values["CHERUB_PROVIDER"]);
        Assert.Contains("CHERUB_MODEL=llama3.1", workspace.ReadEnv());
        Assert.Equal(EnvHealth.Healthy, EnvRepair.Check(workspace.Paths));
    }

    [Fact]
    public void Repair_rebuilds_a_corrupt_file()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "mistral" }""");
        workspace.WriteEnv("this file got mangled\n\0\0garbage");

        Assert.Equal(EnvHealth.Corrupt, EnvRepair.Check(workspace.Paths));

        EnvRepair.Repair(workspace.Paths);

        Assert.Equal(EnvHealth.Healthy, EnvRepair.Check(workspace.Paths));
        Assert.Contains("CHERUB_PROVIDER=mistral", workspace.ReadEnv());
    }

    [Fact]
    public void An_env_file_generated_from_older_config_is_stale()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "model": "first" }""");
        EnvRepair.Repair(workspace.Paths);

        workspace.WriteConfig("""{ "model": "second" }""");

        Assert.Equal(EnvHealth.Stale, EnvRepair.Check(workspace.Paths));
    }

    [Fact]
    public void LoadOrRepair_returns_the_existing_file_when_healthy()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "model": "kept" }""");
        EnvRepair.Repair(workspace.Paths);

        var env = EnvRepair.LoadOrRepair(workspace.Paths, out var health);

        Assert.Equal(EnvHealth.Healthy, health);
        Assert.Equal("kept", env.Values["CHERUB_MODEL"]);
    }

    [Fact]
    public void LoadOrRepair_regenerates_when_stale_and_reports_why()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "model": "first" }""");
        EnvRepair.Repair(workspace.Paths);
        workspace.WriteConfig("""{ "model": "second" }""");

        var env = EnvRepair.LoadOrRepair(workspace.Paths, out var health);

        Assert.Equal(EnvHealth.Stale, health);
        Assert.Equal("second", env.Values["CHERUB_MODEL"]);
    }

    [Fact]
    public void Repair_works_with_no_config_file_at_all()
    {
        using var workspace = new TempWorkspace();

        var env = EnvRepair.Repair(workspace.Paths);

        Assert.Empty(env.Values);
        Assert.Equal(EnvHealth.Healthy, EnvRepair.Check(workspace.Paths));
    }

    [Fact]
    public void Repair_leaves_no_temporary_file_behind()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "openai" }""");

        EnvRepair.Repair(workspace.Paths);

        Assert.Empty(Directory.GetFiles(workspace.Paths.StateDirectory, "*.tmp"));
    }

    [Fact]
    public void A_broken_config_file_fails_repair_rather_than_writing_junk()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("{ this is not json");

        Assert.ThrowsAny<Exception>(() => EnvRepair.Repair(workspace.Paths));
        Assert.False(File.Exists(workspace.Paths.EnvConfig));
    }
}
