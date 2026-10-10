# TASK-006 — Core operation replay

Purchase, sale, production, sorting, and party payment commands now use the shared
`PostingService.Idempotent` transaction from TASK-005. Each successful request stores
its operation, original payload fingerprint, and result ID in `FinancialRequest`.
Replay checks run before current business validation, so changes to stock, party or
stage activity, and cancellation do not cause a successful request to post again.

The payload includes every command field other than `RequestKey`: dates, parties,
notes, payment amount and method, document links, references, line items, quantities,
prices, manual batch allocations, transformation inputs and outputs, waste and its
reason, stage, and direct costs. Collection order is preserved. Decimal values are
normalized so formatting such as `2` and `2.000000` produces the same fingerprint.
Using a key with another operation or different payload raises a business validation
error without additional financial or inventory effects.

FIFO now computes allocations in a local list instead of changing the submitted sale
model. A failed transaction preserves the original request and does not consume its
key. A corrected failed request can be retried; a successful request with changed
fields needs a new key. HTTP form binding requires `RequestKey` on all five command
models, and services reject `Guid.Empty`.

Compatibility: keys already stored in `Documents` or `Payment` without a request
fingerprint remain reserved. They cannot safely be reconstructed from current entity
state, which does not retain the complete original request. Reuse is rejected with
an explicit message advising review of the recorded operation. Internal invoice and
cheque settlement payment keys likewise cannot be claimed by the standalone payment
command. Existing TASK-005 fingerprints are preserved.

No additional schema migration is required. The TASK-005
`FinancialRequestIdempotency` migration must already be applied; for an existing
database use `dotnet ef database update` before running the updated application.

Validation: `./scripts/test.ps1` passed all **199 checks** on an isolated SQL Server
database. Coverage includes concurrent and durable replay for all five commands,
payload changes including nested line and allocation fields, every pair of core
operation key conflicts, empty keys, decimal formatting, FIFO rollback and retry,
replay after cancellation or master data deactivation, and legacy key reservation.
The application database was not modified.
