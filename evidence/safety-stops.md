# Safety stops

Each case ran in a throwaway clone of commit ff6ae35. Exit code 2 means no verdict, 1 means rejected.

## A STOP file exists

```
NOT_EARNED: STOP file found.
exit code: 2
```

## The task card changed after approval

```
NOT_EARNED: The task card changed after approval. A human must approve it again.
exit code: 2
```

## A hidden test was edited

```
NOT_EARNED: Protected files have uncommitted changes:
M tests/acceptance/cases.json
exit code: 2
```

## The product project file changed

```

SUB-01 | product 0f4f5aa57b56 | checker ea41dcd6db32
  [FAIL] scope: Not allowed: Subs.csproj
REJECTED | release: Waiting for a human
Report: runs/20261226-220328-badproj/report.json
exit code: 1
```
