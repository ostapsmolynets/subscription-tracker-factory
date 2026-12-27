# Subscription tracker, built by a software factory

Homework for the Fwdays course [Developing Software Factories](https://koldovsky.github.io/2026-crash-course-software-factories/).

**Status:** the agent wrote the product on its first attempt and the checker accepted it. The known defect is rejected by the same checker. A human accepted this exact version, see [acceptance.json](acceptance.json).

## The product

A small .NET console app. You list your subscriptions in a JSON file, and it shows what renews in the next 30 days and the total cost.

Try it:

```
dotnet run --project src/Subs -- upcoming --file examples/subs.json --today 2026-03-01
```

```
2026-03-05 | Domain | 12.00
2026-03-12 | Music | 5.99
2026-03-31 | Netflix | 10.00
Total: 27.99
```

## The factory

A local .NET controller runs this loop:

1. Copy the task and product code into a separate workspace.
2. Let Claude Code write the code there, with limited tools, time and attempts.
3. Build it and run the public tests.
4. Run acceptance tests that were not given to the agent.
5. Save an `ACCEPTED` or `REJECTED` report tied to the exact version. A human makes the final decision.

GitHub Actions repeats the checks on a clean machine.

**Known limit:** a separate folder with restricted tools is not a full sandbox.

## Documents

- [Task card SUB-01](docs/task-card.md): requirements, limits and acceptance criteria
- [Proof pack](docs/proof-pack.md): both verdicts, evidence and open gaps (in Ukrainian)
- [Limits](docs/limits.md): every limit, how it is enforced and whether it was tested (in Ukrainian)
- [Self-assessment](factory-assessment.md): 35 course principles (in Ukrainian)

## Requirements

- .NET 10 SDK
- Claude Code, only for running the agent

## Commands

Run the agent, up to 2 attempts:

```
dotnet run --project factory -- run
```

Check the current product:

```
dotnet run --project factory -- check
```

Check the known defect, which must be rejected:

```
dotnet run --project factory -- check --source controls/drift --label defect
```

Accept one exact version as a human, using its report and product ID:

```
dotnet run --project factory -- accept --report runs/<run>/report.json --product <id> --by "<name>"
```

Check that the acceptance still matches the current product:

```
dotnet run --project factory -- verify
```

Trigger the limits with a fake agent, for free. Start from an unfinished product, as in a real run:

```
dotnet run --project factory -- run --rehearse false-done
dotnet run --project factory -- run --rehearse slow --attempt-seconds 5
```

Exit codes: 0 is `ACCEPTED`, 1 is `REJECTED`, 2 is `NOT_EARNED` (stopped, refused, or the environment failed).
