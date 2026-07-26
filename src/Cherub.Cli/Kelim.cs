using Cherub.Config;
using Cherub.Core.Abstractions;
using Cherub.Core.Tools;
using Cherub.Shomer;
using Cherub.Tools.Files;
using Cherub.Tools.Http;
using Cherub.Tools.Maaseh;
using Cherub.Vfs;

namespace Cherub.Cli;

/// <summary>
/// The instruments the agent is given (Hebrew <i>kelim</i>, vessels). One place decides which
/// tools exist, what filesystem they see, and which of them the watchman stands in front of — so
/// a capability can never be added to the belt without someone deciding, here, whether it needs
/// consent.
/// </summary>
public static class Kelim
{
    /// <summary>
    /// Builds the tool registry and the filesystem stack beneath it.
    ///
    /// The stack, top down: the working copy the agent writes into, the journal that records what
    /// actually lands, and the real project. Layering it this way means an accepted change is
    /// still journalled — <c>/undo</c> keeps working after <c>/accept</c> — and that a tool added
    /// later gets both behaviours without knowing about either.
    /// </summary>
    /// <returns>
    /// The tools, the journal behind <c>/undo</c>, and the working copy behind <c>/accept</c> —
    /// the last is null when staging is off and the agent writes straight through.
    /// </returns>
    public static (ToolRegistry Tools, ZikaronFileSystem Journal, DemutFileSystem? Draft) Assemble(
        SettingsResolver settings,
        IHttpFetcher fetcher,
        IShomer shomer,
        ShomerPolicy policy,
        VfsMountTable mounts)
    {
        var journal = new ZikaronFileSystem(new HostVirtualFileSystem(mounts));
        var draft = RuntimeConfiguration.Staged(settings) ? new DemutFileSystem(journal) : null;

        IVirtualFileSystem files = draft ?? (IVirtualFileSystem)journal;
        var scouts = new Meraglim(files);

        var tools = new ToolRegistry(
            new HttpFetchTool(fetcher),
            new FileListTool(files),
            new FileGlobTool(scouts),
            new FileGrepTool(scouts),
            new FileReadTool(files),
            // With a working copy in play a write changes nothing anyone owns, and the accept step
            // is the consent — at a better granularity than a prompt per call, because a change
            // set read as a diff says more than a stream of individual approvals.
            Guard(new FileEditTool(files), shomer, policy, draft),
            Guard(new FileWriteTool(files), shomer, policy, draft));

        if (RuntimeConfiguration.ShellEnabled(settings))
        {
            // Commands run against the real project, not the working copy, so a build cannot see
            // an unaccepted change. Nothing can fix that short of materialising the copy — so the
            // operator is told, at the moment they are deciding whether to let the command run.
            var runner = new MaasehRunner(mounts, RuntimeConfiguration.Shell(settings));
            tools.Add(new WardedTool(new ShellRunTool(runner, () => Caveat(draft)), shomer, policy));
        }

        return (tools, journal, draft);
    }

    private static ITool Guard(ITool tool, IShomer shomer, ShomerPolicy policy, DemutFileSystem? draft) =>
        draft is null ? new WardedTool(tool, shomer, policy) : tool;

    private static string? Caveat(DemutFileSystem? draft) =>
        draft is null || draft.Stage.IsEmpty
            ? null
            : $"NOTE: {draft.Stage.Count} change(s) are staged in the working copy and are not on "
              + "disk yet, so this command will not see them. /accept first if it should.";
}
