# Subscription tracker, built by a software factory

Homework for the Fwdays course [Developing Software Factories](https://koldovsky.github.io/2026-crash-course-software-factories/).

**Status:** in progress. The task card is ready. The tests, factory and product are not built yet.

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

A local .NET controller will run this loop:

1. Copy the task and product code into a separate workspace.
2. Let Claude Code write the code there, with limited tools, time and attempts.
3. Build it and run the public tests.
4. Run acceptance tests that were not given to the agent.
5. Save an `ACCEPTED` or `REJECTED` report tied to the exact version. A human makes the final decision.

GitHub Actions will repeat the checks on a clean machine.

**Known limit:** a separate folder is not a full sandbox.

## Documents

- [Task card SUB-01](docs/task-card.md): requirements, limits and acceptance criteria

## Requirements

- .NET 10 SDK
- Claude Code, only for running the agent
