namespace HealthNexus.ApplicationLayer.Audit;

public interface IPatientDataAudit
{
    void Record(
        string action,
        string entityType,
        int? entityId,
        int? actorUserId,
        string? actorRole,
        bool succeeded);
}
