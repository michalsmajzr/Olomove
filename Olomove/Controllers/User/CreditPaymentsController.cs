using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Olomove.Data;
using Olomove.Models.Payments;
using Olomove.Models.Users;

namespace Olomove.Controllers.Profile;

[ApiController]
[Authorize(Roles = "User,Teacher")]
[Route("api/user/payments")]
public class CreditPaymentsController(
    ApplicationDbContext context,
    UserManager<User> userManager,
    IConfiguration configuration) : ControllerBase
{
    private const string AccountIban = "CZ5855000000001265098001";
    private const string AccountNumber = "1265098001/5500";

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest request)
    {

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var variableSymbol = await CreateNextVariableSymbolAsync();

        var payment = new CreditPayment
        {
            UserId = user.Id,
            Amount = decimal.Round(request.Amount, 2),
            VariableSymbol = variableSymbol
        };

        context.CreditPayments.Add(payment);
        await context.SaveChangesAsync();

        var message = BuildPaymentMessage(user, payment.Amount);

        var qrPayload = FormattableString.Invariant(
            $"SPD*1.0*ACC:{AccountIban}*AM:{payment.Amount:0.00}*CC:CZK*X-VS:{payment.VariableSymbol}*MSG:{Uri.EscapeDataString(message)}");

        return Ok(new
        {
            payment.Id,
            payment.Amount,
            payment.VariableSymbol,
            payment.Status,
            payment.CreatedAt,
            payment.MarkedPaidAt,
            qrPayload,
            message,
            accountNumber = AccountNumber,
            accountName = configuration["Payment:AccountName"]?.Trim()
        });
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActivePayment()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var payment = await context.CreditPayments
            .Where(p => p.UserId == user.Id && p.Status == PaymentStatus.Pending)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

        if (payment is null)
        {
            return NotFound();
        }

        var message = BuildPaymentMessage(user, payment.Amount);

        var qrPayload = FormattableString.Invariant(
            $"SPD*1.0*ACC:{AccountIban}*AM:{payment.Amount:0.00}*CC:CZK*X-VS:{payment.VariableSymbol}*MSG:{Uri.EscapeDataString(message)}");

        return Ok(new
        {
            payment.Id,
            payment.Amount,
            payment.VariableSymbol,
            payment.Status,
            payment.CreatedAt,
            payment.MarkedPaidAt,
            qrPayload,
            message,
            accountNumber = AccountNumber,
            accountName = configuration["Payment:AccountName"]?.Trim()
        });
    }

    [HttpDelete("{id:guid}/cancel")]
    public async Task<IActionResult> CancelPayment(Guid id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var payment = await context.CreditPayments
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == user.Id);

        if (payment is null)
        {
            return NotFound("Platba nebyla nalezena.");
        }

        if (payment.Status == PaymentStatus.Credited)
        {
            return Conflict("Tuto platbu už nelze zrušit, byla připsána.");
        }

        payment.Status = PaymentStatus.Cancelled;
        await context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<string> CreateNextVariableSymbolAsync()
    {
        var year = DateTime.UtcNow.Year;

        var lastVs = await context.CreditPayments
            .IgnoreQueryFilters()
            .Where(p => p.VariableSymbol.StartsWith(year.ToString()))
            .MaxAsync(p => (string?)p.VariableSymbol);

        var nextVs = string.IsNullOrEmpty(lastVs)
            ? year * 10000 + 1
            : int.Parse(lastVs) + 1;

        return nextVs.ToString();
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPendingPayments()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var payments = await context.CreditPayments
            .AsNoTracking()
            .Where(p => p.UserId == user.Id && p.Status == PaymentStatus.Pending)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var accountName = configuration["Payment:AccountName"]?.Trim();

        var items = payments.Select(payment =>
        {
            var message = BuildPaymentMessage(user, payment.Amount);

            var qrPayload = FormattableString.Invariant(
                $"SPD*1.0*ACC:{AccountIban}*AM:{payment.Amount:0.00}*CC:CZK*X-VS:{payment.VariableSymbol}*MSG:{Uri.EscapeDataString(message)}");

            return new
            {
                payment.Id,
                payment.Amount,
                payment.VariableSymbol,
                payment.Status,
                payment.CreatedAt,
                payment.MarkedPaidAt,
                qrPayload,
                message,
                accountNumber = AccountNumber,
                accountName
            };
        });

        return Ok(items);
    }

    [HttpPost("{id:guid}/mark-paid")]
    public async Task<IActionResult> MarkAsPaid(Guid id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var payment = await context.CreditPayments
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == user.Id);

        if (payment is null)
        {
            return NotFound("Platba nebyla nalezena.");
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Conflict("Označit jako uhrazenou lze pouze čekající platbu.");
        }

        payment.MarkedPaidAt ??= DateTimeOffset.UtcNow;
        await context.SaveChangesAsync();

        return Ok(new
        {
            payment.Id,
            payment.MarkedPaidAt
        });
    }

    public class CreatePaymentRequest
    {
        [Range(typeof(decimal), "1", "100000", ErrorMessage = "Částka musí být mezi 1 a 100 000 Kč.")]
        public decimal Amount { get; set; }
    }

    private static string BuildPaymentMessage(User user, decimal amount)
    {
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        var formattedAmount = amount.ToString("0.##", new CultureInfo("cs-CZ"));
        return $"{fullName} / {formattedAmount} Kč / Olomove"
            .Replace('*', ' ')
            .Trim();
    }
}
