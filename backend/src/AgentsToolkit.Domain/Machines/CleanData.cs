namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     The data a clean removes besides the server part (docs/remote-agents/PLAN.md, decision 21): the clean dialog's
///     checkboxes, all ticked by default. With all three the service user and its home go too.
/// </summary>
/// <param name="SignIns">The agents' sign-ins and the server part's subscriptions.</param>
/// <param name="Transcripts">The agents' sessions and transcripts, the status records.</param>
/// <param name="Projects">The copies of local folders (<c>~/projects</c>).</param>
public sealed record CleanData(bool SignIns, bool Transcripts, bool Projects)
{
    /// <summary>Everything: the service user is removed too.</summary>
    public static readonly CleanData Everything = new(true, true, true);

    public bool IsEverything => SignIns && Transcripts && Projects;
}
