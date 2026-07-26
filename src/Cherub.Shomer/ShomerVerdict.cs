namespace Cherub.Shomer;

/// <summary>The operator's answer to a <see cref="ShomerRequest"/>.</summary>
public enum ShomerVerdict
{
    /// <summary>Refused. The call does not run.</summary>
    Deny,

    /// <summary>Approved for this call only.</summary>
    Allow,

    /// <summary>Approved, and stop asking for this <see cref="ShomerRequest.Key"/> this session.</summary>
    AllowAlways,
}
