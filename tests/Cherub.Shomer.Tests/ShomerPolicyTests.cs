namespace Cherub.Shomer.Tests;

public class ShomerPolicyTests
{
    private static ShomerRequest Write(string key = "fs_write") =>
        new("fs_write", ToolRisk.Mutating, "/work/a.txt", GrantKey: key);

    [Fact]
    public void Reads_never_need_consent()
    {
        var policy = new ShomerPolicy();

        Assert.False(policy.NeedsConsent(new ShomerRequest("fs_read", ToolRisk.ReadOnly, "/work/a.txt")));
    }

    [Fact]
    public void Mutating_calls_need_consent_by_default()
    {
        Assert.True(new ShomerPolicy().NeedsConsent(Write()));
    }

    [Fact]
    public void Executing_calls_need_consent_by_default()
    {
        var policy = new ShomerPolicy();

        Assert.True(policy.NeedsConsent(new ShomerRequest("shell_run", ToolRisk.Executing, "ls")));
    }

    [Fact]
    public void A_standing_grant_from_construction_silences_the_prompt()
    {
        var policy = new ShomerPolicy("fs_write");

        Assert.False(policy.NeedsConsent(Write()));
    }

    [Fact]
    public void Granting_silences_later_calls_with_the_same_key()
    {
        var policy = new ShomerPolicy();
        Assert.True(policy.NeedsConsent(Write()));

        policy.Grant("fs_write");

        Assert.False(policy.NeedsConsent(Write()));
    }

    [Fact]
    public void A_grant_does_not_carry_to_a_different_key()
    {
        var policy = new ShomerPolicy();
        policy.Grant("shell_run:git");

        Assert.True(policy.NeedsConsent(
            new ShomerRequest("shell_run", ToolRisk.Executing, "rm -rf /", GrantKey: "shell_run:rm")));
    }

    [Fact]
    public void Revoking_restores_the_prompt()
    {
        var policy = new ShomerPolicy("fs_write");

        Assert.True(policy.Revoke("fs_write"));
        Assert.True(policy.NeedsConsent(Write()));
    }

    [Fact]
    public void Revoking_something_never_granted_reports_false()
    {
        Assert.False(new ShomerPolicy().Revoke("fs_write"));
    }

    [Fact]
    public void Lists_grants_in_a_stable_order()
    {
        var policy = new ShomerPolicy("shell_run:git", "fs_write");
        policy.Grant("fs_edit");
        policy.Grant("fs_edit");

        Assert.Equal(["fs_edit", "fs_write", "shell_run:git"], policy.Grants);
    }

    [Fact]
    public void Grant_keys_are_case_sensitive()
    {
        var policy = new ShomerPolicy("fs_write");

        Assert.True(policy.NeedsConsent(Write("FS_WRITE")));
    }
}
