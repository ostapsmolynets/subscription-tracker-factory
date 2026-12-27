# Rollback rehearsal

In a throwaway clone, `git revert 2b7bebc` removed the accepted product without conflicts in 0.1 s. The source matched the earlier empty stub exactly, so the checker rejected it as expected. Reverting the revert brought the product back.

This is the first version, so there is no earlier working version to return to. Nobody is assigned to watch signals after a release.

### After the rollback

```
> factory check --label rolled-back
SUB-01 | product 48cc1e3a21d0 | checker ac0686d66dc8
  [PASS] scope: Only C# files differ
  [PASS] build: No errors or warnings
  [FAIL] public tests: 0/5 passed
       P01 (R1) Example from the task card
         expected: exit 0, no error message, output:
                       2026-02-28 | Netflix | 10.00
                       Total: 10.00
         actual:   exit 1, error message, output:
                       (nothing)
       P02 (R1) Monthly in the middle of the month
         expected: exit 0, no error message, output:
                       2026-05-15 | Music | 5.99
                       Total: 5.99
         actual:   exit 1, error message, output:
                       (nothing)
       P03 (R2) Yearly renewal
         expected: exit 0, no error message, output:
                       2026-09-20 | Domain | 12.00
                       Total: 12.00
         actual:   exit 1, error message, output:
                       (nothing)
       P04 (R5) Two subscriptions sorted by date
         expected: exit 0, no error message, output:
                       2026-05-10 | Early | 4.25
                       2026-05-20 | Late | 3.50
                       Total: 7.75
         actual:   exit 1, error message, output:
                       (nothing)
       P05 (R6) Missing file
         expected: exit 2, error message, output:
                       (nothing)
         actual:   exit 1, error message, output:
                       (nothing)
REJECTED | release: Waiting for a human
Report: runs/20261227-213644-rolled-back/report.json
exit code: 1
```

### After restoring the product

```
> factory check --label restored
SUB-01 | product a84d54b01a45 | checker ac0686d66dc8
  [PASS] scope: Only C# files differ
  [PASS] build: No errors or warnings
  [PASS] public tests: 5/5 passed
  [PASS] acceptance tests: 22/22 passed
ACCEPTED | release: Waiting for a human
Report: runs/20261227-213648-restored/report.json
exit code: 0
```
