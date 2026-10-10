# Daily workflow consolidation

| Previous entry points | Consolidated experience |
| --- | --- |
| Long module sidebar | Home, Incoming, Run a batch, Outgoing, Accounts, Workers, More |
| Dashboard metric grid | Five primary actions, today's figures, current balances/stock, actionable alerts, recent activity |
| Supplier/customer setup + invoice | Searchable party selection and inline creation in the invoice form; one save includes payment |
| Sorting / production / inventory | Batch workbench with current material stage, origin summary, next action and prefilled inputs |
| Detailed traceability everywhere | Expandable source/history sections; full inventory records remain available |
| Separate finance entry points | Accounts overview with customers, suppliers, expenses, cheques and associations |
| Individual attendance forms | One dated roster for all active workers, saved atomically; recorded/locked days remain protected |
| Worker references | Today's status, weekly wage, remaining advance and worker account |
| Reference/admin pages | More, with materials, stages, categories, inventory and reports |

No entity or database schema changes. Existing posting services remain authoritative. Additional controllers/view models support navigation, read-only summaries and consolidated forms. Bulk attendance reuses the existing attendance validation inside one transaction.


## Association follow-up

The association page now presents the selected month's association count, scheduled total, paid amount, remaining amount, due-date rows and upcoming/overdue obligations. Independent cards show every round as paid, partial, overdue or upcoming, highlight the owner's payout turn, and support full/partial payment in place. Search and jump links help reach a specific association. Original reports and payment history remain available.
