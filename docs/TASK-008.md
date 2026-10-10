# TASK-008 — Original rowversion for master data edits

Item, supplier, customer, and worker edit pages now return the entity's SQL Server
`Version` as a Base64 `OriginalRowVersion` hidden field. Existing-record saves require
a valid eight-byte token. New-record and inline party creation do not require one.

`RowVersionGuard.Apply` assigns the submitted bytes to EF Core's
`Property(x => x.Version).OriginalValue` before updating the entity. SQL therefore
checks the version from the original edit page, even though the save request has
loaded a newer entity. An unchanged form also touches the audit timestamp to ensure
the database executes the concurrency check. A successful update advances the token.

When two forms share an original token, only the first committed update can succeed.
The stale update raises `DbUpdateConcurrencyException`; the posting transaction rolls
back and clears its tracked changes. The controller displays an explicit conflict
message and preserves the submitted fields and original token. It does not silently
replace that token with the current version. Each edit page provides a link to open
the latest version for review before resubmitting changes.

Missing or malformed tokens and missing targets produce controlled validation errors.
Supplier/customer kind checks remain enforced. Rejected saves leave data, audit
fields, versions, and ledger entries unchanged. Opening balances remain creation-only.

No schema migration is required: the existing audited entities already have SQL
Server rowversion columns.

Validation: `./scripts/test.ps1` passed **347 checks** with a clean build against an
isolated SQL Server database. Added checks cover two concurrent save contexts for
each entity, preserved winning fields, GET token population, POST conflict messages
and retained form data, stale/no-op submissions, absent and malformed versions,
well-formed incorrect tokens, reviewed fresh saves, missing targets, party kind
isolation, ledger preservation, and inline creation compatibility.
