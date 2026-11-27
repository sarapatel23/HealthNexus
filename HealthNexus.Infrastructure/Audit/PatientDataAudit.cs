using HealthNexus.ApplicationLayer.Audit;
using Microsoft.Extensions.Logging;

namespace HealthNexus.Infrastructure.Audit;

public sealed class PatientDataAudit : IPatientDataAudit
{
    private readonly ILogger<PatientDataAudit> _logger;

    public PatientDataAudit(ILogger<PatientDataAudit> logger)
    {
        _logger = logger;
    }

    public void Record(
        string action,
        string entityType,
        int? entityId,
        int? actorUserId,
        string? actorRole,
        bool succeeded)
    {
        _logger.LogInformation(
            new EventId(7801, "PatientDataAudit"),
            "Patient data audit: Action={Action} EntityType={EntityType} EntityId={EntityId} ActorUserId={ActorUserId} ActorRole={ActorRole} Succeeded={Succeeded}",
            action,
            entityType,
            entityId,
            actorUserId,
            actorRole,
            succeeded);
    }
}
