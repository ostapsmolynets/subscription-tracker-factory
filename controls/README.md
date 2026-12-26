# Control version with a planted defect

`drift` is a copy of the accepted product with one bug added on purpose. It proves that the checker rejects bad code. It is not the product.

**The bug:** after a short month, the renewal day stays short. A subscription started on 31 January renews on 28 February and then on 28 March instead of 31 March.

See the exact change:

```
git diff --no-index src/Subs/Program.cs controls/drift/Program.cs
```
