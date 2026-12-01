using LeaseApplications;

Run(new LeaseApplication(monthlyIncome: 6_000, monthlyRent: 2_000), new Approve(), new Withdraw());
Run(new LeaseApplication(monthlyIncome: 5_000, monthlyRent: 2_000), new Approve(), new Reject("Income below 3x rent"), new Approve());

static void Run(LeaseApplication application, params LeaseCommand[] commands)
{
    foreach (var command in commands)
    {
        var accepted = application.Apply(command);
        Console.WriteLine($"{command,-45} {(accepted ? "accepted" : "REFUSED"),-9} -> {application.Status} {application.RejectionReason}");
    }
    Console.WriteLine();
}
