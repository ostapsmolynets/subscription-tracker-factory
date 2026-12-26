# Task card: SUB-01 Upcoming renewals

- **Version:** 1 (approved by the repository owner on 2026-12-26)
- **Decision owner:** repository owner
- **Base commit:** filled in when the tests are committed, before the first agent run

## Result

For someone with several subscriptions: one command shows what renews in the next 30 days and what it will cost in total.

## Contract

Command:

```
subs upcoming --file <path.json> --today <yyyy-MM-dd>
```

Input file:

```json
[
  { "name": "Netflix", "price": 10.00, "period": "monthly", "start": "2026-01-31" }
]
```

`--today` is required, so every run can be repeated with the same result.

## Rules

- **R1. Monthly renewal.** Renews every month on the day number of the original `start` date. If a month has no such day, it renews on that month's last day. A short month never changes the day used in later months.
- **R2. Yearly renewal.** Renews every year on the same month and day. A 29 February start renews on 28 February in non-leap years and 29 February in leap years.
- **R3. Window.** Shows renewals from `today` to `today + 30 days`, both ends included. The `start` date is the first payment and counts if it falls in the window. Nothing is shown before `start`.
- **R4. Repeats.** A subscription that renews twice in the window is shown twice and counted twice.
- **R5. Output.** One line per renewal: `yyyy-MM-dd | name | price`. Sorted by date, then by name (ordinal). The last line is `Total: <sum>`. Prices use a dot and two decimals on every machine. No renewals prints only `Total: 0.00`. Exit code 0.
- **R6. Bad input.** A missing file, invalid JSON, empty name, negative price, price with more than two decimals, unknown period or invalid date prints an error to stderr, nothing to stdout, and exits with code 2.

## Public example

The input above with `--today 2026-02-01` gives exactly:

```
2026-02-28 | Netflix | 10.00
Total: 10.00
```

## Out of scope

Currencies, weekly or custom periods, cancellations, free trials, price changes, reminders, saving or editing subscriptions.

## Agent limits

- **Can change:** product source code only.
- **Cannot change or read:** hidden acceptance tests, controller, CI configuration, reports. It can read this card and the public tests, but not change them.
- **Data:** made-up subscriptions only. No secrets, no real payment data.
- **Attempts:** 2. On a retry it gets only the status and the number of passed hidden tests.
- **Time:** 10 minutes per attempt.
- **Manual stop:** a `STOP` file in the repository root prevents the next stage from starting.
- **When limits run out:** the factory stops and hands over to a human.

## Acceptance

| Criterion | Checked by | Evidence |
| --- | --- | --- |
| Code builds | controller | build log in the report |
| Public example and basic cases pass | public tests | test results in the report |
| R1 to R6 hold on unseen data | hidden acceptance tests | pass count in the report |
| Protected files are unchanged | controller | file hashes in the report |

Exact commands are added in step 4, together with the controller.

**Known defect for the control run:** the next date is calculated from the previous renewal instead of `start`, so a subscription started on the 31st stays on the 28th after February. Hidden tests must reject it because of the wrong date, not because of a crash.

## Decisions

- **One accepted change:** one unique product version (SHA) that passes every check above and is approved by a human.
- **Approves this card, accepts the result, allows release:** repository owner.
- **Rollback:** revert the accepted commit.
