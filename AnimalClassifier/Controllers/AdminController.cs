namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Admin;
    using AnimalClassifier.Core.Admin.Models;
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Identity;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.ComponentModel.DataAnnotations;

    [Route("api/admin")]
    [ApiController]
    [Authorize(Roles = RoleConstants.Admin)]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService adminService;
        private readonly IRecognitionHistoryService historyService;

        public AdminController(IAdminService adminService, IRecognitionHistoryService historyService)
        {
            this.adminService = adminService;
            this.historyService = historyService;
        }

        [HttpGet("users")]
        public async Task<ActionResult<PagedResult<AdminUserItem>>> GetUsers(
            [FromQuery] string? search,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await adminService.GetUsersAsync(search, page, cancellationToken));

        [HttpGet("users/{id}/history")]
        public async Task<ActionResult<PagedResult<RecognitionDetails>>> GetUserHistory(
            string id,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await historyService.GetHistoryForOthersAsync(id, page, cancellationToken));

        [HttpPost("users/{id}/lock")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public Task<IActionResult> LockUser(string id) =>
            ChangeUserAsync(adminService.LockUserAsync, id);

        [HttpPost("users/{id}/unlock")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public Task<IActionResult> UnlockUser(string id) =>
            ChangeUserAsync(adminService.UnlockUserAsync, id);

        [HttpPost("users/{id}/grant-admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public Task<IActionResult> GrantAdmin(string id) =>
            ChangeUserAsync(adminService.GrantAdminAsync, id);

        [HttpPost("users/{id}/revoke-admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public Task<IActionResult> RevokeAdmin(string id) =>
            ChangeUserAsync(adminService.RevokeAdminAsync, id);

        [HttpGet("audit")]
        public async Task<ActionResult<PagedResult<AdminAuditLogItem>>> GetAuditLog(
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await adminService.GetAuditLogAsync(page, cancellationToken));

        private async Task<IActionResult> ChangeUserAsync(Func<string, string, Task> change, string userId)
        {
            await change(User.RequiredId(), userId);

            return NoContent();
        }
    }
}
