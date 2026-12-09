namespace ClaimsWorkbench.Api.Data;

// Each enum is stored in the database as its name (string), not its number.
// The names must match the CHECK constraints in database/02_create_tables.sql exactly.

public enum ClaimStatus
{
    Submitted,
    UnderReview,
    AwaitingDocuments,
    Approved,
    AwaitingPayment,
    Closed,
    Rejected
}

/// <summary>Line of business. Used for both Claims.ClaimType and Policies.ProductType.</summary>
public enum ClaimType
{
    Motor,
    Property,
    Travel
}

public enum LiabilityDecision
{
    Pending,
    Accepted,
    Partial,
    Denied
}

public enum ClaimEventType
{
    Created,
    StatusChanged,
    DocumentUploaded,
    CommunicationLogged
}

public enum CommunicationDirection
{
    Outbound,
    Inbound
}

public enum RecipientType
{
    Claimant,
    Repairer
}
