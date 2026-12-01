# CsCheck Demo: Property-Based Tests That Keep AI Agents Honest

A tiny .NET 11 / C# 15 model of a **lease application**. The same property-based tests are written twice, once with [CsCheck](https://github.com/AnthonyLloyd/CsCheck) and once with [FsCheck](https://fscheck.github.io/FsCheck/). Both catch invalid states, including plausible-looking mistakes an AI agent might make.

```powershell
dotnet run --project src/LeaseApplications   # walk-through
dotnet test
```

## State diagram

```mermaid
stateDiagram-v2
    [*] --> Submitted
    Submitted --> Approved : Approve [income ≥ 3× rent]
    Submitted --> Rejected : Reject [reason given]
    Submitted --> Withdrawn : Withdraw
    Approved --> Withdrawn : Withdraw
    Rejected --> [*]
    Withdrawn --> [*]
```

## The thing under test

Everything is in one file, [LeaseApplication.cs](src/LeaseApplications/LeaseApplication.cs):

- **`LeaseCommand`:** a C# 15 union of `Approve`, `Reject(Reason)` and `Withdraw`, so tests can generate random sequences of commands.
- **`Apply(command)`:** the one public method. It returns false and changes nothing when a command isn't allowed.
- **`CanApprove` / `CanReject`:** the two guards from the diagram, each one line.

It is leaky on purpose: `Status` and `RejectionReason` are independent fields, so the types allow an Approved application with a rejection reason, or a Rejected one with a blank reason. The tests police that.

## The tests

```
tests/LeaseApplications.Tests/
  CsCheckTests.cs    generators and two property tests, CsCheck style
  FsCheckTests.cs    the same, FsCheck style
```

Both files test exactly the same two properties:

- **Approval matches policy:** `Approve` succeeds *if and only if* income ≥ 3× rent.
- **Invariants always hold:** after every command, only a Rejected application has a (non-blank) reason, and only qualified applicants are Approved.

Each test restates the rule itself rather than calling production code, so a bug in the code can't agree with itself.

Both libraries use the same generators. Income is weighted toward the 3× rent boundary: often exactly 3×, sometimes $1 short, otherwise anything. Blank rejection reasons also come up often. Uniform random values would almost never land on these edge cases.

### CsCheck ([CsCheckTests.cs](tests/LeaseApplications.Tests/CsCheckTests.cs))

A property is a `Gen` plus `.Sample(...)` inside an ordinary `[Fact]`:

```csharp
[Fact]
public void Approval_matches_policy() =>
    Finances.Sample((income, rent) =>
        new LeaseApplication(income, rent).Apply(new Approve()) == income >= 3 * rent,
        iter: 10_000);
```

### FsCheck ([FsCheckTests.cs](tests/LeaseApplications.Tests/FsCheckTests.cs))

A property is a `[Property]` method whose parameters FsCheck generates. Custom `Arbitraries` supply the boundary-weighted values:

```csharp
[Property]
public bool Approval_matches_policy(Finances f) =>
    new LeaseApplication(f.Income, f.Rent).Apply(new Approve()) == f.Income >= 3 * f.Rent;
```

## Try it: break the code

Make the kind of mistake an agent might make. In `CanApprove`, change `>=` to `>` ("more than 3× rent" instead of "at least"), then run `dotnet test`. Both `Approval_matches_policy` tests fail. A sample run:

| | Counterexample |
|---|---|
| CsCheck | `(1500, 500)`, after 8 shrinks |
| FsCheck | `Finances { Income = 9519, Rent = 3173 }`, after 0 shrinks |

The difference is shrinking. CsCheck shrinks any composed generator automatically. FsCheck shrinks a custom `Gen` only if you also give it a shrinker. Both counterexamples sit exactly on 3× rent because both generators aim there. CsCheck's is just smaller and easier to read.

Try the same with `CanReject`: drop the blank-reason check and both `Invariants_always_hold` tests fail.

An example-based test with round numbers, such as $6,000 income for $1,500 rent, would pass against both mistakes.

## Using this with an agent

Tell the agent it is done only when `dotnet test` is green. An agent can make a handful of hand-picked examples pass and still be wrong. Property-based tests leave no examples to tune: they generate thousands of cases aimed at the boundaries and report a failing one with a seed to replay it.
