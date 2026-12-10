namespace AnimalClassifier.Core.Admin.Models
{
    public class AdminAuditLogItem
    {
        public required string Action { get; init; }
        public required DateTime DatePerformed { get; init; }
        public required string AdminEmail { get; init; }
        public required string UserEmail { get; init; }
    }
}
