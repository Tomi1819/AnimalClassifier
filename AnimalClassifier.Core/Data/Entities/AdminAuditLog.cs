namespace AnimalClassifier.Core.Data.Entities
{
    /// <summary>
    /// One thing an administrator did to a user's account.
    /// </summary>
    public class AdminAuditLog
    {
        public AdminAuditLog(AdminAction action, DateTime datePerformed, string adminId, string userId)
        {
            Action = action;
            DatePerformed = datePerformed;
            AdminId = adminId;
            UserId = userId;
        }

        // For EF Core, which sets each property from the database itself.
        private AdminAuditLog()
        {
        }

        public int Id { get; private set; }
        public AdminAction Action { get; private set; }
        public DateTime DatePerformed { get; private set; }

        /// <summary>
        /// Null once the administrator has deleted their account. The entry
        /// stays, so the log still shows everything that was done.
        /// </summary>
        public string? AdminId { get; private set; }
        public ApplicationUser? Admin { get; private set; }

        /// <summary>
        /// Null once the user has deleted their account, for the same reason.
        /// </summary>
        public string? UserId { get; private set; }
        public ApplicationUser? User { get; private set; }
    }
}
