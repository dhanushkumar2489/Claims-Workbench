using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// The claim status workflow: the single source of truth for which status changes are allowed.
///
///   Submitted         -> UnderReview
///   UnderReview       -> AwaitingDocuments | Approved | Rejected
///   AwaitingDocuments -> UnderReview
///   Approved          -> AwaitingPayment | Closed
///   AwaitingPayment   -> Closed
///   Closed, Rejected  -> (terminal)
///
/// The API sends AllowedNextStatuses to the UI, so the dropdown only offers valid moves.
/// The server still validates every request against this map.
/// </summary>
public static class ClaimStatusRules
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> Transitions =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Submitted]         = [ClaimStatus.UnderReview],
            [ClaimStatus.UnderReview]       = [ClaimStatus.AwaitingDocuments, ClaimStatus.Approved, ClaimStatus.Rejected],
            [ClaimStatus.AwaitingDocuments] = [ClaimStatus.UnderReview],
            [ClaimStatus.Approved]          = [ClaimStatus.AwaitingPayment, ClaimStatus.Closed],
            [ClaimStatus.AwaitingPayment]   = [ClaimStatus.Closed],
            [ClaimStatus.Closed]            = [],
            [ClaimStatus.Rejected]          = [],
        };

    /// <summary>
    /// Statuses that require a comment:
    ///   Rejected          - why the claim was declined (audit and complaints)
    ///   AwaitingDocuments - which documents are needed from the claimant
    /// </summary>
    private static readonly HashSet<ClaimStatus> CommentRequired = [ClaimStatus.Rejected, ClaimStatus.AwaitingDocuments];

    public static IReadOnlyList<ClaimStatus> AllowedNext(ClaimStatus from) =>
        Transitions.TryGetValue(from, out var next) ? next : [];

    public static bool CanTransition(ClaimStatus from, ClaimStatus to) => AllowedNext(from).Contains(to);

    public static bool RequiresComment(ClaimStatus to) => CommentRequired.Contains(to);

    /// <summary>Closed and Rejected claims are finished, and no further status changes are possible.</summary>
    public static bool IsTerminal(ClaimStatus status) => AllowedNext(status).Count == 0;
}
