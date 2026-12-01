using CsCheck;

namespace LeaseApplications.Tests;

/// <summary>
/// CsCheck style: build a Gen, then call .Sample(...) inside an ordinary [Fact].
/// Sample runs the check on 10,000 generated inputs, shrinks any failure to the
/// smallest input that still fails, and prints a seed to replay it.
/// </summary>
public class CsCheckTests
{
    // Income weighted toward the 3x-rent boundary: uniform values would almost never hit it.
    static readonly Gen<(decimal Income, decimal Rent)> Finances =
        from rent in Gen.Int[500, 4_000]
        from income in Gen.Frequency((2, Gen.Const(rent * 3)), (1, Gen.Const(rent * 3 - 1)), (2, Gen.Int[0, 20_000]))
        select ((decimal)income, (decimal)rent);

    static readonly Gen<LeaseCommand> Command = Gen.OneOf(
        Gen.Const<LeaseCommand>(new Approve()),
        Gen.OneOf("Too many pets", "", "  ").Select(reason => (LeaseCommand)new Reject(reason)),
        Gen.Const<LeaseCommand>(new Withdraw()));

    static readonly Gen<((decimal Income, decimal Rent) Finances, LeaseCommand[] Commands)> Scenario =
        Gen.Select(Finances, Command.Array[1, 6]);

    /// <summary>Approve succeeds if and only if income is at least 3x rent.</summary>
    [Fact]
    public void Approval_matches_policy() =>
        Finances.Sample((income, rent) =>
            new LeaseApplication(income, rent).Apply(new Approve()) == income >= 3 * rent,
            iter: 10_000);

    /// <summary>After every command: only a Rejected application has a (non-blank) reason, and only qualified applicants are Approved.</summary>
    [Fact]
    public void Invariants_always_hold() =>
        Scenario.Sample((f, commands) =>
        {
            var application = new LeaseApplication(f.Income, f.Rent);
            return commands.All(command =>
            {
                application.Apply(command);
                var hasReason = !string.IsNullOrWhiteSpace(application.RejectionReason);
                return (application.Status == ApplicationStatus.Rejected) == hasReason
                    && (application.Status != ApplicationStatus.Approved || f.Income >= 3 * f.Rent);
            });
        }, iter: 10_000);
}
