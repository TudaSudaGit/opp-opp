using bugtracker.Data;
using bugtracker.Entities;
using bugtracker.Enums;
using bugtracker.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Controllers;

[ApiController]
[Route("api/registration-requests")]
[Authorize(Roles = RoleNames.RegistrationReviewers)]
public sealed class RegistrationRequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RegistrationRequestsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetPending(CancellationToken cancellationToken)
    {
        var requests = await ReviewableUsers()
            .AsNoTracking()
            .Where(user => user.ApprovalStatus == ApprovalStatus.Pending)
            .OrderBy(user => user.Id)
            .Select(user => new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Role
            })
            .ToListAsync(cancellationToken);

        return Ok(requests);
    }

    [HttpPost("{id:int}/approve")]
    public Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        return DecideAsync(id, ApprovalStatus.Approved, cancellationToken);
    }

    [HttpPost("{id:int}/reject")]
    public Task<IActionResult> Reject(int id, CancellationToken cancellationToken)
    {
        return DecideAsync(id, ApprovalStatus.Rejected, cancellationToken);
    }

    private IQueryable<User> ReviewableUsers()
    {
        var reviewerId = User.GetUserId();

        var query = _db.Users.Where(user =>
            user.EmailConfirmed && user.Id != reviewerId);

        if (User.IsInRole(RoleNames.SystemAdmin))
        {
            return query.Where(user => user.Role == Role.TeamLead);
        }

        return query.Where(user =>
            user.Role == Role.Tester || user.Role == Role.Developer);
    }

    private async Task<IActionResult> DecideAsync(
        int id,
        ApprovalStatus decision,
        CancellationToken cancellationToken)
    {
        var reviewerId = User.GetUserId();
        var now = DateTime.UtcNow;
        var query = ReviewableUsers().Where(user => user.Id == id);

        var updated = await query
            .Where(user => user.ApprovalStatus == ApprovalStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.ApprovalStatus, decision)
                .SetProperty(user => user.ReviewedById, (int?)reviewerId)
                .SetProperty(user => user.ReviewedAt, (DateTime?)now),
                cancellationToken);

        if (updated == 1)
        {
            return NoContent();
        }

        if (!await query.AnyAsync(cancellationToken))
        {
            return NotFound();
        }

        return Conflict("По этой заявке уже принято решение.");
    }
}