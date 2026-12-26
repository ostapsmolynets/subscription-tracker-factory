# Subscription tracker, built by a software factory

Homework for the Fwdays course [Developing Software Factories](https://koldovsky.github.io/2026-crash-course-software-factories/).

**Status:** in progress. The tests, factory and known-defect control are ready. The agent has not written the product yet, so the CI check on it fails for now.

## The product

A small .NET console app. You list your subscriptions in a JSON file, and it shows what renews in the next 30 days and the total cost.

Planned usage:

```
subs upcoming --file subs.json --today 2026-02-01
```

```
2026-02-28 | Netflix | 10.00
Total: 10.00
```

## The factory

A local .NET controller runs this loop:

1. Copy the task and product code into a separate workspace.
2. Let Claude Code write the code there, with limited tools, time and attempts.
3. Build it and run the public tests.
4. Run acceptance tests that were not given to the agent.
5. Save an `ACCEPTED` or `REJECTED` report tied to the exact version. A human makes the final decision.

GitHub Actions repeats the checks on a clean machine.

**Known limit:** a separate folder is not a full sandbox.

## Documents

- [Task card SUB-01](docs/task-card.md): requirements, limits and acceptance criteria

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

Exit codes: 0 is `ACCEPTED`, 1 is `REJECTED`, 2 is `NOT_EARNED` (stopped, or the environment failed).
