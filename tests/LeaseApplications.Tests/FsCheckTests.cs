using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace LeaseApplications.Tests;

public sealed record Finances(decimal Income, decimal Rent);

/// <summary>
/// FsCheck uses these for any [Property] parameter of the matching type.
/// LeaseCommand[] needs nothing extra: FsCheck builds arrays from the element Arbitrary.
/// </summary>
public static class Arbitraries
{
    // Income weighted toward the 3x-rent boundary: uniform values would almost never hit it.
    public static Arbitrary<Finances> Finances() =>
        (from rent in Gen.Choose(500, 4_000)
         from income in Gen.Frequency((2, Gen.Constant(rent * 3)), (1, Gen.Constant(rent * 3 - 1)), (2, Gen.Choose(0, 20_000)))
         select new Finances(income, rent)).ToArbitrary();

    public static Arbitrary<LeaseCommand> Command() =>
        Gen.OneOf(
            Gen.Constant<LeaseCommand>(new Approve()),
            Gen.Elements("Too many pets", "", "  ").Select(reason => (LeaseCommand)new Reject(reason)),
            Gen.Constant<LeaseCommand>(new Withdraw())).ToArbitrary();
}

/// <summary>
/// FsCheck style: a [Property] method's parameters are generated, 10,000 times per test.
/// </summary>
[Properties(Arbitrary = [typeof(Arbitraries)], MaxTest = 10_000)]
public class FsCheckTests
{
    /// <summary>Approve succeeds if and only if income is at least 3x rent.</summary>
    [Property]
    public bool Approval_matches_policy(Finances f) =>
        new LeaseApplication(f.Income, f.Rent).Apply(new Approve()) == f.Income >= 3 * f.Rent;

    /// <summary>After every command: only a Rejected application has a (non-blank) reason, and only qualified applicants are Approved.</summary>
    [Property]
    public bool Invariants_always_hold(Finances f, LeaseCommand[] commands)
    {
        var application = new LeaseApplication(f.Income, f.Rent);
        return commands.All(command =>
        {
            application.Apply(command);
            var hasReason = !string.IsNullOrWhiteSpace(application.RejectionReason);
            return (application.Status == ApplicationStatus.Rejected) == hasReason
                && (application.Status != ApplicationStatus.Approved || f.Income >= 3 * f.Rent);
        });
    }
}
