using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Constants;
using Olomove.Data;
using Olomove.Models.Courses.Enums;
using Olomove.Models.Payments;
using Olomove.Models.Users;

namespace Olomove.Controllers.Profile;

[ApiController]
[Authorize(Roles = "User,Teacher")]
[Route("api/user/history")]
public class UserHistoryController(
    ApplicationDbContext context,
    UserManager<User> userManager) : ControllerBase
{
    public record HistoryEntryDto(
        string Id,
        string Kind,          // "TopUp" | "CoursePayment" | "Refund"
        string Status,        // "Credited" | "Pending" | "Cancelled" | "Completed"
        string Title,
        string? Detail,
        decimal CreditDelta,
        decimal? AmountCzk,
        DateTimeOffset OccurredAt
    );

    [HttpGet]
    public async Task<IActionResult> GetHistory()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Unauthorized();

        // 1. Dobití kreditů
        var payments = await context.CreditPayments
            .AsNoTracking()
            .Where(p => p.UserId == user.Id)
            .ToListAsync();

        var topUps = payments.Select(p =>
        {
            var isCredited = p.Status == PaymentStatus.Credited;
            var statusName = p.Status.ToString();
            var occurredAt = isCredited
                ? (p.CreditedAt ?? p.CreatedAt)
                : p.CreatedAt;

            var markedPaidInfo = p.Status == PaymentStatus.Pending && p.MarkedPaidAt.HasValue
                ? " · Označeno jako uhrazené"
                : "";

            var detail = p.Status switch
            {
                PaymentStatus.Pending => $"VS {p.VariableSymbol} · Částka {p.Amount:0.##} Kč{markedPaidInfo}",
                PaymentStatus.Cancelled => $"VS {p.VariableSymbol} · Zrušená platba ({p.Amount:0.##} Kč)",
                _ => $"VS {p.VariableSymbol}"
            };

            return new HistoryEntryDto(
                $"payment-{p.Id}",
                "TopUp",
                statusName,
                "Dobití kreditů",
                detail,
                isCredited ? p.Amount : 0m,
                p.Amount,
                occurredAt
            );
        });

        // 2. Platby za kurzy a vrácení kreditů ze zrušených přihlášek
        var enrollments = await context.CourseEnrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.UserId == user.Id && e.PaidCredits > 0)
            .ToListAsync();

        var coursePayments = enrollments.Select(e => new HistoryEntryDto(
            $"enrollment-pay-{e.Id}",
            "CoursePayment",
            "Completed",
            e.Course.Name,
            e.SavedPartnerId.HasValue ? "Společná přihláška" : "Samostatná přihláška",
            -Math.Abs(e.PaidCredits),
            null,
            e.CreatedAt
        ));

        var refunds = enrollments
            .Where(e => e.Status == CourseEnrollmentStatus.Cancelled)
            .Select(e => new HistoryEntryDto(
                $"enrollment-refund-{e.Id}",
                "Refund",
                "Cancelled",
                $"Vrácení kreditů – {e.Course.Name}",
                "Zrušená přihláška",
                Math.Abs(e.PaidCredits),
                null,
                e.CreatedAt
            ));

        // 3. Ruční úpravy kreditu
        var adjustments = await context.CreditAdjustments
            .AsNoTracking()
            .Where(a => a.UserId == user.Id)
            .ToListAsync();

        var manualAdjustments = adjustments.Select(a => new HistoryEntryDto(
            $"adjustment-{a.Id}",
            "ManualAdjustment",
            "Completed",
            a.Amount >= 0 ? "Ruční připsání kreditů" : "Ruční odečtení kreditů",
            string.IsNullOrWhiteSpace(a.Note) ? "Úprava administrátorem" : a.Note,
            a.Amount,
            null,
            a.CreatedAt
        ));

        var schoolPayments = await context.SchoolCoursePayments.AsNoTracking()
            .Where(p => p.UserId == user.Id).Include(p => p.Course).ToListAsync();
        var schoolHistory = schoolPayments.Select(p => new HistoryEntryDto(
            $"school-{p.Id}", "CoursePayment", "Completed", p.Course.Name,
            "Úhrada celého školního kurzu", -p.Amount, null, p.CreatedAt));
        var items = topUps
            .Concat(schoolHistory)
            .Concat(coursePayments)
            .Concat(refunds)
            .Concat(manualAdjustments)
            .OrderByDescending(x => x.OccurredAt)
            .ToList();

        return Ok(items);
    }
}