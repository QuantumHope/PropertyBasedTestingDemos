using static LeaseApplications.ApplicationStatus;

namespace LeaseApplications;

public enum ApplicationStatus { Submitted, Approved, Rejected, Withdrawn }

public sealed record Approve();
public sealed record Reject(string Reason);
public sealed record Withdraw();

/// <summary>A C# 15 union: the closed set of things that can happen to an application.</summary>
public union LeaseCommand(Approve, Reject, Withdraw)
{
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Someone's application to rent a property. Leaky on purpose: nothing in the types
/// stops Status and RejectionReason from disagreeing. That's what the tests police.
/// </summary>
public class LeaseApplication(decimal monthlyIncome, decimal monthlyRent)
{
    public decimal MonthlyIncome => monthlyIncome;
    public decimal MonthlyRent => monthlyRent;
    public ApplicationStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }

    /// <summary>Applies a command. Returns false, and changes nothing, if it isn't allowed.</summary>
    public bool Apply(LeaseCommand command) => command switch
    {
        Approve => TryMove(Approved, CanApprove),
        Reject r => TryMove(Rejected, CanReject(r.Reason), r.Reason),
        Withdraw => TryMove(Withdrawn, Status is Submitted or Approved),
    };

    bool CanApprove => Status == Submitted && monthlyIncome >= monthlyRent * 3;
    bool CanReject(string reason) => Status == Submitted && !string.IsNullOrWhiteSpace(reason);

    bool TryMove(ApplicationStatus to, bool allowed, string? reason = null)
    {
        if (allowed) (Status, RejectionReason) = (to, reason);
        return allowed;
    }
}
