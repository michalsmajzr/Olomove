using Olomove.Models.Users;

namespace Olomove.Models.Payments;

public class CreditAdjustment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid? AdminUserId { get; set; }
    public User? AdminUser { get; set; }

    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
