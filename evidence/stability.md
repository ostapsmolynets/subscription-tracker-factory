# Do the results vary on unchanged code?

Each version was checked 10 times on one Windows PC, four checks at a time. Different outcomes: 1 for the product and 1 for the known defect (1 means every run gave the same result).

## Product

| Run | Verdict | Last stage | Failed tests | Seconds |
| --- | --- | --- | --- | --- |
| 1 | ACCEPTED | 22/22 passed | none | 6.1 |
| 2 | ACCEPTED | 22/22 passed | none | 6.1 |
| 3 | ACCEPTED | 22/22 passed | none | 5.1 |
| 4 | ACCEPTED | 22/22 passed | none | 5.2 |
| 5 | ACCEPTED | 22/22 passed | none | 4.3 |
| 6 | ACCEPTED | 22/22 passed | none | 4.4 |
| 7 | ACCEPTED | 22/22 passed | none | 4.2 |
| 8 | ACCEPTED | 22/22 passed | none | 4.2 |
| 9 | ACCEPTED | 22/22 passed | none | 4.2 |
| 10 | ACCEPTED | 22/22 passed | none | 4.2 |

## Known defect

| Run | Verdict | Last stage | Failed tests | Seconds |
| --- | --- | --- | --- | --- |
| 1 | REJECTED | 19/22 passed | H01, H03, H05 | 6.2 |
| 2 | REJECTED | 19/22 passed | H01, H03, H05 | 6.1 |
| 3 | REJECTED | 19/22 passed | H01, H03, H05 | 5.3 |
| 4 | REJECTED | 19/22 passed | H01, H03, H05 | 5.2 |
| 5 | REJECTED | 19/22 passed | H01, H03, H05 | 4.4 |
| 6 | REJECTED | 19/22 passed | H01, H03, H05 | 4.4 |
| 7 | REJECTED | 19/22 passed | H01, H03, H05 | 4.3 |
| 8 | REJECTED | 19/22 passed | H01, H03, H05 | 4.3 |
| 9 | REJECTED | 19/22 passed | H01, H03, H05 | 4.2 |
| 10 | REJECTED | 19/22 passed | H01, H03, H05 | 4.2 |
