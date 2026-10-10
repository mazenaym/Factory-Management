# TASK-005 — Financial request idempotency

Expense creation, worker advances, and association installment payments now persist a
`FinancialRequest` with the submitted `RequestKey`, operation, SHA-256 payload hash,
and service result. The existing SQL Server posting transaction and transaction-owned
application lock cover both the lookup and financial write. A primary key enforces
uniqueness in the database. Failed transactions do not consume keys.

Repeating a successful request returns its stored result before business validation,
without adding financial records. Changing any submitted business field or operation
with the same key raises a business validation error. Decimal formatting differences
such as 17 and 17.00 are equivalent. Keys remain stored independently of association
soft deletion. There is no expiry or automatic deletion of request history.

Forms submit hidden keys and preserve them on validation errors. Expense and advance
POST binding requires the key; all three services reject an empty GUID. Association
payment service callers must supply a key explicitly. Each new operation needs a new
key; retries must retain the original key and payload.

Before running against an existing database, apply the included migration:

```powershell
dotnet ef database update
```

Validation: `./scripts/test.ps1` passed all 91 checks, including real SQL Server
concurrent requests from separate DI scopes for each of the three operations,
durable replay, changed payload rejection, cross-operation key rejection, empty key
rejection, and rollback followed by corrected retry. Migrations were applied to an
isolated disposable test database; the application database was not modified.
