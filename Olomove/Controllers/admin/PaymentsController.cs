using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models.Payments;
using Olomove.Models.Users;

namespace Olomove.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/payments")]
public class PaymentsController(ApplicationDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPayments()
    {
        var payments = await context.CreditPayments
            .AsNoTracking()
            .OrderByDescending(payment => payment.CreatedAt)
            .Select(payment => new
            {
                payment.Id,
                payment.Amount,
                payment.VariableSymbol,
                payment.Status,
                payment.CreatedAt,
                payment.CreditedAt,
                payment.MarkedPaidAt,
                User = new
                {
                    payment.User.Id,
                    Name = $"{payment.User.FirstName} {payment.User.LastName}".Trim(),
                    payment.User.Email
                }
            })
            .ToListAsync();

        return Ok(payments);
    }

    [HttpPost("{id:guid}/credit")]
    public async Task<IActionResult> Credit(Guid id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var payment = await context.CreditPayments.Include(item => item.User).SingleOrDefaultAsync(item => item.Id == id);

        if (payment is null)
        {
            return NotFound("Platba nebyla nalezena.");
        }
            
        if (payment.Status == PaymentStatus.Credited)
        {
            return Conflict("Platba už byla připsána.");
        }

        if (payment.Status == PaymentStatus.Cancelled)
        {
            return Conflict("Platba byla zrušena.");
        }

        payment.User.Credit += payment.Amount;
        payment.Status = PaymentStatus.Credited;
        payment.CreditedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            payment.Id,
            payment.Status,
            payment.CreditedAt,
            payment.UserId,
            payment.User.Credit
        });
    }

    [HttpDelete("{id:guid}/cancel")]
    public async Task<IActionResult> CancelPayment(Guid id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var payment = await context.CreditPayments
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (payment is null)
        {
            return NotFound("Platba nebyla nalezena.");
        }
        if (payment.Status == PaymentStatus.Cancelled)
        {
            return Conflict("Platba už byla zrušena.");
        }

        if (payment.Status == PaymentStatus.Credited)
        {
            payment.User.Credit -= payment.Amount;
            payment.CreditedAt = null;
        }

        payment.Status = PaymentStatus.Cancelled;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    [HttpPost("{id:guid}/revert")]
    public async Task<IActionResult> Revert(Guid id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var payment = await context.CreditPayments
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (payment is null)
        {
            return NotFound("Platba nebyla nalezena.");
        }

        if (payment.Status != PaymentStatus.Credited)
        {
            return Conflict("Vrátit lze pouze připsanou platbu.");
        }

        payment.User.Credit -= payment.Amount;
        payment.Status = PaymentStatus.Pending;
        payment.CreditedAt = null;
        payment.MarkedPaidAt = null;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            payment.Id,
            payment.Status,
            payment.CreditedAt,
            payment.MarkedPaidAt,
            payment.UserId,
            payment.User.Credit
        });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var payments = await context.CreditPayments
            .AsNoTracking()
            .Where(p => p.Status != PaymentStatus.Pending)
            .Select(p => new
            {
                Id = $"payment-{p.Id}",
                PaymentId = (Guid?)p.Id,
                Kind = "TopUp",
                Status = p.Status.ToString(),
                UserId = p.UserId,
                UserName = $"{p.User.FirstName} {p.User.LastName}".Trim(),
                UserEmail = p.User.Email,
                p.Amount,
                CreditDelta = p.Status == PaymentStatus.Credited ? p.Amount : 0m,
                VariableSymbol = (string?)p.VariableSymbol,
                Note = (string?)null,
                OccurredAt = p.Status == PaymentStatus.Credited ? (p.CreditedAt ?? p.CreatedAt) : p.CreatedAt
            })
            .ToListAsync();

        var adjustments = await context.CreditAdjustments
            .AsNoTracking()
            .Select(a => new
            {
                Id = $"adjustment-{a.Id}",
                PaymentId = (Guid?)null,
                Kind = "ManualAdjustment",
                Status = a.Amount >= 0 ? "Added" : "Deducted",
                UserId = a.UserId,
                UserName = $"{a.User.FirstName} {a.User.LastName}".Trim(),
                UserEmail = a.User.Email,
                Amount = Math.Abs(a.Amount),
                CreditDelta = a.Amount,
                VariableSymbol = (string?)null,
                Note = a.Note,
                OccurredAt = a.CreatedAt
            })
            .ToListAsync();

        var schoolPayments = await context.SchoolCoursePayments.AsNoTracking()
            .Select(p => new
            {
                Id = $"school-{p.Id}",
                PaymentId = (Guid?)null,
                Kind = "CoursePayment",
                Status = "Completed",
                UserId = p.UserId,
                UserName = $"{p.User.FirstName} {p.User.LastName}".Trim(),
                UserEmail = p.User.Email,
                p.Amount,
                CreditDelta = -p.Amount,
                VariableSymbol = (string?)null,
                Note = (string?)("Úhrada celého školního kurzu: " + p.Course.Name),
                OccurredAt = p.CreatedAt
            }).ToListAsync();
        var combined = payments
            .Concat(schoolPayments)
            .Concat(adjustments)
            .OrderByDescending(x => x.OccurredAt)
            .ToList();

        return Ok(combined);
    }
}
