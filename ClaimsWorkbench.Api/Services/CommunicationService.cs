using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Claim communications with the claimant or a partner repairer.
///
/// Messages are LOGGED, not actually sent. A real system would put outbound messages on a queue
/// and send them in the background (see README "Known gaps"), so the user's request never waits on an email server.
///
/// Like documents, a communication does not change Claims.UpdatedAt or Claims.Version.
/// </summary>
public class CommunicationService(ClaimsDbContext db, CurrentUser currentUser)
{
    public async Task<ServiceResult<IReadOnlyList<CommunicationDto>>> ListAsync(int claimId, CancellationToken ct)
    {
        if (!await db.Claims.AnyAsync(c => c.Id == claimId, ct))
            return ServiceResult<IReadOnlyList<CommunicationDto>>.Fail(ServiceError.NotFound, $"Claim {claimId} was not found.");

        var items = await db.Communications.AsNoTracking()
            .Where(m => m.ClaimId == claimId)
            .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id)
            .Select(m => new CommunicationDto(m.Id, m.Direction, m.RecipientType, m.Recipient, m.Subject, m.Body, m.SentBy, m.SentAt))
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<CommunicationDto>>.Ok(items);
    }

    public async Task<ServiceResult<CommunicationDto>> CreateAsync(int claimId, CreateCommunicationRequest request, CancellationToken ct)
    {
        var claim = await db.Claims.AsNoTracking()
            .Where(c => c.Id == claimId)
            .Select(c => new { c.Id, c.ClaimNumber, c.Policy.Market, ClaimantName = c.Policy.Claimant.FullName })
            .SingleOrDefaultAsync(ct);
        if (claim is null)
            return ServiceResult<CommunicationDto>.Fail(ServiceError.NotFound, $"Claim {claimId} was not found.");

        // Work out who the message is for. The server decides the recipient, so the client can't name arbitrary people.
        string recipient;
        if (request.RecipientType == RecipientType.Repairer)
        {
            if (string.IsNullOrWhiteSpace(request.RepairerName))
                return ServiceResult<CommunicationDto>.Fail(ServiceError.Validation, "Choose a partner repairer.");

            var repairer = PartnerRepairers.Find(request.RepairerName, claim.Market);
            if (repairer is null)
                return ServiceResult<CommunicationDto>.Fail(ServiceError.Validation,
                    $"'{request.RepairerName}' is not a partner repairer for {claim.Market}.");

            recipient = repairer.Name;
        }
        else
        {
            recipient = claim.ClaimantName;
        }

        var subject = request.Subject.Trim();
        var body = request.Body.Trim();
        if (subject.Length == 0 || body.Length == 0)
            return ServiceResult<CommunicationDto>.Fail(ServiceError.Validation, "Subject and message are required.");

        var now = DateTime.UtcNow;
        var message = new Communication
        {
            ClaimId = claimId,
            Direction = request.Direction,
            RecipientType = request.RecipientType!.Value,
            Recipient = recipient,
            Subject = subject,
            Body = body,
            SentBy = currentUser.Name,
            SentAt = now
        };
        db.Communications.Add(message);

        // Message and timeline event are saved in one SaveChanges, so they're written together.
        var verb = request.Direction == CommunicationDirection.Outbound ? "to" : "from";
        db.ClaimEvents.Add(new ClaimEvent
        {
            ClaimId = claimId,
            EventType = ClaimEventType.CommunicationLogged,
            Comment = $"{request.Direction} message {verb} {recipient}: {subject}",
            PerformedBy = currentUser.Name,
            OccurredAt = now
        });

        await db.SaveChangesAsync(ct);

        return ServiceResult<CommunicationDto>.Ok(new CommunicationDto(
            message.Id, message.Direction, message.RecipientType, message.Recipient,
            message.Subject, message.Body, message.SentBy, message.SentAt));
    }
}
