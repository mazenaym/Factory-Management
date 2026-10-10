# Page-by-page UX specification
Planning only. This is the normative presentation blueprint; existing [literal controls and action register](../ui-ux-audit/screens-and-actions.md) and source constraints are normative contracts. All64 reachable pages,20 report variants and3 active modals are covered below. Links/buttons mentioned by the audit remain present even if grouped below “secondary”; their exact attributes are not replaceable by prose.

## Shared page rules (apply to every entry)
Purpose/role/entry/layout/fields/confirmation below are per screen. Global shell applies except Login, current Denied Content and Error's existing handling. Parent destinations follow the IA. Preserve GET parameter names, hidden tokens and exact POST action/form ownership. “Primary” chooses prominence among current actions; no new action is created.

Validation: keep every server Arabic message, ModelState and native/unobtrusive validation; labels connect to IDs and inline errors. Summary at top links to exact invalid input, opens its disclosure and takes focus after invalid submission. Source validation constraints are retained, including stricter service constraints. Conflict retains posted version; offer explicit refresh/review rather than silently rebasing or reposting.

Loading: server-rendered GET has no invented remote loading state. On valid submission show busy only after precise values and tokens serialize; restore on failure/pageshow. Success uses existing TempData/redirect/result (inline JSON for party modals), with object context already provided. Error shows existing ModelState/TempData behavior; no generic retry for financial posting and no new retention where current redirect loses data.

Empty: distinguish first-time no records from no filtered match; reset filters and existing authorized create link. Read-only details distinguish absent/notfound, zero, unknown evidence, consumed/locked/corrected. Never fabricate a detail record from empty data. Tables use source columns in order of task importance, caption and scoped headers; all columns remain available in the responsive record detail.

Keyboard: native tab order follows groups; no visual-only reorder. Enter retains existing submit behavior; add/remove are type=button; reason disclosure and errors reachable. Focus returns after dialog, opens selected hash disclosure, and follows row renumber; nav drawer inert/Escape/Tab preserved. RTL layout isolates dates/IDs/numbers LTR without reversing signs.

Responsive: use the family recipes in [responsive specification](responsive-specification.md), large1440+, laptop1366, tablet600–1023, mobile360. All fields/actions/evidence are available at each size. Print only already rendered data with explicit current-page scope; no new export route.

The invariant column below is a verbatim audit behavior baseline, not a suggestion to simplify business rules. Additional exact controls, conditions and destinations are linked per screen. B-{coverageID} denotes its independently gated backlog slice.

## S01 — Account/Login

| Specification | Required design |
| --- | --- |
| Purpose | Existing Identity login: required Email/Password, reveal toggle and autocomplete |
| Role | Anonymous allowed. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Account navigation; all source deep links/action destinations; direct existing route. Reveal password |
| Hierarchy / layout | Anonymous login shell,brand then credential form then combined error |
| Main action | Sign in |
| Secondary / workflow navigation | Reveal password |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Account/Login; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Email; Password |
| Exact source field expressions | Email, Password |
| Validation | No loading until submit; invalid/locked combined error; no password reset invented; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No loading until submit; invalid/locked combined error; no password reset invented; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new confirmation |
| Responsive representation | Login recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Sign in; disclosures and all secondary actions reachable without hover. |
| Preservation | Existing Identity login: required Email/Password, reveal toggle and autocomplete; combined invalid/locked error, success Home then non-Finance Inventory. ReturnUrl not consumed. Anonymous; token preserved. |
| Coverage / source / backlog | S01; shared X01/X11 as applicable; B-S01; Controllers/AccountController.cs, Views/Account/Login.cshtml, Views/Shared/_ValidationScriptsPartial.cshtml; [exact register](../ui-ux-audit/screens-and-actions.md#s01-accountlogin). |

## S02 — Account/Denied

| Specification | Required design |
| --- | --- |
| Purpose | Plain Arabic permission-denial Content, authenticated fallback, no layout/recovery link. |
| Role | Authenticated. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Account navigation; all source deep links/action destinations; direct existing route. Use existing login route if unauthenticated |
| Hierarchy / layout | Plain current denial; proposed B recovery renderer with same message and authorized link |
| Main action | Return to authorized Inventory |
| Secondary / workflow navigation | Use existing login route if unauthenticated |
| Table/list/disclosures | Source output remains complete.  |
| Search / filters / route | /Account/Denied; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | No fields |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | No data or denial detail exposed; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No data or denial detail exposed; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No confirmation |
| Responsive representation | Recovery recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Return to authorized Inventory; disclosures and all secondary actions reachable without hover. |
| Preservation | Plain Arabic permission-denial Content, authenticated fallback, no layout/recovery link. |
| Coverage / source / backlog | S02; shared X01/X11 as applicable; B-S02; Controllers/AccountController.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s02-accountdenied). |

## S03 — Accounts/Index

| Specification | Required design |
| --- | --- |
| Purpose | tab customers/default or suppliers |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Accounts navigation; all source deep links/action destinations; direct existing route. Create customer/supplier; party details; expenses/cheques/associations |
| Hierarchy / layout | Customer/supplier tabs; positive-debt metrics; party rows and signed credit badges |
| Main action | Record payment |
| Secondary / workflow navigation | Create customer/supplier; party details; expenses/cheques/associations |
| Table/list/disclosures | الاسم; @(suppliers?"المتبقي له":"المتبقي عليه"); الإجراء None in page/partials. |
| Search / filters / route | /Accounts/Index; arguments: string tab = "customers", string? q = null, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | tab; q; page |
| Exact source field expressions | q, tab |
| Validation | No parties versus no search match; preserve gross totals; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No parties versus no search match; preserve gross totals; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Payment opens S37 |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record payment; disclosures and all secondary actions reachable without hover. |
| Preservation | tab customers/default or suppliers; q/50-page. Positive receivables/payables before credits, near/overdue cheque count, signed current-month expenses. Party details/create/payment; negative balance credit label. Unlike dashboard net balance. |
| Coverage / source / backlog | S03; shared X01/X11 as applicable; B-S03; Controllers/AccountsController.cs, Views/Accounts/Index.cshtml, Views/Shared/_AccountsNav.cshtml, Views/Shared/_Pagination.cshtml, Services/WorkbenchReadService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s03-accountsindex). |

## S04 — Associations/Index

| Specification | Required design |
| --- | --- |
| Purpose | month current default |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Round payment/edit/delete; parent edit/delete; trash; report; reverse payment evidence |
| Hierarchy / layout | All-association due-month summary;12 cards; complete schedule/history disclosures |
| Main action | Create association |
| Secondary / workflow navigation | Round payment/edit/delete; parent edit/delete; trash; report; reverse payment evidence |
| Table/list/disclosures | الدور; موعد القسط; المدفوع; المتبقي; الدفعات المسجلة تفاصيل المدفوعات |
| Search / filters / route | /Associations/Index; arguments: string? month, int page = 1, int? focusId = null, string? q = null. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | month; q; page; focusId |
| Exact source field expressions | @i.SavingAssociation.Name, @next.SavingAssociation.Name, amount, date, id, month, page, q, requestKey |
| Validation | No associations/no matches/no due; focus card may exceed page count; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No associations/no matches/no due; focus card may exceed page count; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Payment modal X08; soft delete preview; reversal S26 |
| Responsive representation | Association recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create association; disclosures and all secondary actions reachable without hover. |
| Preservation | month current default; q/12 cards-page; focusId can add outside filter/page. All-association due-month totals/schedule, uncorrected payments, overdue overlap, next future due; each card payout turn/month/current calendar/paid-progress, installment full/partial modal, edit/delete/trash/report/payment-reversal history. Payout is informational not receipt. Search doesn't scope month totals. |
| Coverage / source / backlog | S04; shared X01/X11 as applicable; B-S04; Controllers/AssociationsController.cs, Views/Associations/Index.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s04-associationsindex). |

## S05 — Associations/Create

| Specification | Required design |
| --- | --- |
| Purpose | Date,Name,Amount positive two decimals,Months1..120,PayoutTurn1..Months,PaymentDay1..31 |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Back to associations |
| Hierarchy / layout | Identity/start; monthly amount; duration/turn/day; review |
| Main action | Create association |
| Secondary / workflow navigation | Back to associations |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Associations/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Date; Name; Amount; Months; PayoutTurn; PaymentDay |
| Exact source field expressions | Amount, Date, Months, Name, PaymentDay, PayoutTurn |
| Validation | Preserve ranges/clamped dues; no payout receipt; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Preserve ranges/clamped dues; no payout receipt; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Posting schedule explanation, no new mandatory dialog |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create association; disclosures and all secondary actions reachable without hover. |
| Preservation | Date,Name,Amount positive two decimals,Months1..120,PayoutTurn1..Months,PaymentDay1..31; monthly dues clamp last day; no payout collection. RequestKey exists VM but not form/service replay. |
| Coverage / source / backlog | S05; shared X01/X11 as applicable; B-S05; Controllers/AssociationsController.cs, Views/Associations/Create.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s05-associationscreate). |

## S06 — Associations/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Id/Version,Name<=160,MonthlyAmount,PaymentDay,Start,Months,PayoutTurn,ApplyToUnpaid. Only rounds with Payments.Count=0 can receive defaults/shrink-to-trash (even reversed payment history protects). Added duration creates missing new periods |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Back to focused association |
| Hierarchy / layout | Identity; schedule defaults; protected-payment-history explanation; change review |
| Main action | Save association changes |
| Secondary / workflow navigation | Back to focused association |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. لو هتغير عدد الأدوار |
| Search / filters / route | /Associations/Edit; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; Version; Name; MonthlyAmount; PaymentDay; Start; Months; PayoutTurn; ApplyToUnpaid |
| Exact source field expressions | ApplyToUnpaid, Id, MonthlyAmount, Months, Name, PaymentDay, PayoutTurn, Start, Version |
| Validation | Conflict and payment-protected periods; deleted rounds not silently restored; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Conflict and payment-protected periods; deleted rounds not silently restored; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Explain unpaid means no payment history, including reversed |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save association changes; disclosures and all secondary actions reachable without hover. |
| Preservation | Id/Version,Name<=160,MonthlyAmount,PaymentDay,Start,Months,PayoutTurn,ApplyToUnpaid. Only rounds with Payments.Count=0 can receive defaults/shrink-to-trash (even reversed payment history protects). Added duration creates missing new periods; deleted periods not silently recreated; save focusId. |
| Coverage / source / backlog | S06; shared X01/X11 as applicable; B-S06; Controllers/AssociationsController.cs, Views/Associations/Edit.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s06-associationsedit). |

## S07 — Associations/EditInstallment

| Specification | Required design |
| --- | --- |
| Purpose | Id/Version,positive Amount>=uncorrected paid,DueDate |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Back to focused association |
| Hierarchy / layout | Fixed parent/round; effective paid; amount/date; review |
| Main action | Save this round |
| Secondary / workflow navigation | Back to focused association |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Associations/EditInstallment; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; Version; Amount; DueDate |
| Exact source field expressions | Amount, DueDate, Id, Version |
| Validation | Amount below paid/stale conflict; retain values; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Amount below paid/stale conflict; retain values; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | State only this round changes |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save this round; disclosures and all secondary actions reachable without hover. |
| Preservation | Id/Version,positive Amount>=uncorrected paid,DueDate; fixed association/period shown. Changes only this round; save focusId; original payments retained. |
| Coverage / source / backlog | S07; shared X01/X11 as applicable; B-S07; Controllers/AssociationsController.cs, Views/Associations/EditInstallment.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s07-associationseditinstallment). |

## S08 — Associations/Delete

| Specification | Required design |
| --- | --- |
| Purpose | Whole-association Delete preview amount/paid, Id/IsInstallment=false/Version/Confirmed |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Cancel/back; refresh preview |
| Hierarchy / layout | Parent identity; original amount/paid; soft-delete consequence; confirmation |
| Main action | Move association to trash |
| Secondary / workflow navigation | Cancel/back; refresh preview |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Associations/Delete; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; IsInstallment=false; Version; Confirmed |
| Exact source field expressions | Confirmed, Id, IsInstallment, Version |
| Validation | Stale version stays stale; no silent approval of changed preview; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Stale version stays stale; no silent approval of changed preview; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Existing browser/server confirmation; no refund |
| Responsive representation | Correction recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Move association to trash; disclosures and all secondary actions reachable without hover. |
| Preservation | Whole-association Delete preview amount/paid, Id/IsInstallment=false/Version/Confirmed; POST ConfirmDelete; browser+server confirmation, refresh/cancel. Soft delete hides active summaries/alerts/payments; not refund. |
| Coverage / source / backlog | S08; shared X01/X11 as applicable; B-S08; Controllers/AssociationsController.cs, Views/Associations/Delete.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s08-associationsdelete). |

## S09 — Associations/DeleteInstallment

| Specification | Required design |
| --- | --- |
| Purpose | Shared Delete template with IsInstallment=true, amount/paid/Version/Confirmed. POST ConfirmDelete, recoverable only this round |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Cancel/back; refresh preview |
| Hierarchy / layout | Round identity; amount/paid; scoped soft deletion |
| Main action | Move this round to trash |
| Secondary / workflow navigation | Cancel/back; refresh preview |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Associations/DeleteInstallment; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; IsInstallment=true; Version; Confirmed |
| Exact source field expressions | Confirmed, Id, IsInstallment, Version |
| Validation | Same stale protection; shared Delete renderer; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Same stale protection; shared Delete renderer; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Same confirmation, only this round |
| Responsive representation | Correction recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Move this round to trash; disclosures and all secondary actions reachable without hover. |
| Preservation | Shared Delete template with IsInstallment=true, amount/paid/Version/Confirmed. POST ConfirmDelete, recoverable only this round; other periods unchanged. |
| Coverage / source / backlog | S09; shared X01/X11 as applicable; B-S09; Controllers/AssociationsController.cs, Views/Associations/Delete.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s09-associationsdeleteinstallment). |

## S10 — Associations/Trash

| Specification | Required design |
| --- | --- |
| Purpose | Unpaginated deleted associations and individually deleted rounds under active associations |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Associations navigation; all source deep links/action destinations; direct existing route. Back to associations |
| Hierarchy / layout | Separate deleted parents and deleted rounds of active parents; full prior payment evidence |
| Main action | Restore selected record |
| Secondary / workflow navigation | Back to associations |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Associations/Trash; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | id; installmentOnly |
| Exact source field expressions | id, installmentOnly |
| Validation | Nothing deleted; ineligible parent/period reason; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Nothing deleted; ineligible parent/period reason; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Restore existing prior payments; parent restore does not restore separately deleted rounds |
| Responsive representation | Recovery recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Restore selected record; disclosures and all secondary actions reachable without hover. |
| Preservation | Unpaginated deleted associations and individually deleted rounds under active associations; empty states, Restore id/optional installmentOnly. Whole restore doesn't restore separately deleted rounds; round restore needs active parent and period within Months. |
| Coverage / source / backlog | S10; shared X01/X11 as applicable; B-S10; Controllers/AssociationsController.cs, Views/Associations/Trash.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s10-associationstrash). |

## S11 — Attendance/Index

| Specification | Required design |
| --- | --- |
| Purpose | 50/page report wrapper with Create single/full report and row Edit correction/history. from/to date supported via query, no inline filters. |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Attendance navigation; all source deep links/action destinations; direct existing route. Single record; full report; row correction |
| Hierarchy / layout | Attendance history table with worker/date/status/fraction/overtime and Edit |
| Main action | Open daily attendance |
| Secondary / workflow navigation | Single record; full report; row correction |
| Table/list/disclosures | @c; الإجراءات None in page/partials. |
| Search / filters / route | /Attendance/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Existing date query; page |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | No attendance versus period empty;50/page; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No attendance versus period empty;50/page; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Correction opens S13 |
| Responsive representation | Report recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Open daily attendance; disclosures and all secondary actions reachable without hover. |
| Preservation | 50/page report wrapper with Create single/full report and row Edit correction/history. from/to date supported via query, no inline filters. |
| Coverage / source / backlog | S11; shared X01/X11 as applicable; B-S11; Controllers/AttendanceController.cs, Views/Attendance/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/AttendanceService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s11-attendanceindex). |

## S12 — Attendance/Create

| Specification | Required design |
| --- | --- |
| Purpose | Legacy single-record route still active: Date, active WorkerId after start date, AttendanceStatus, fraction, overtime, notes. Duplicate date/payroll locks enforced. Present=1 absent=0 partial strictly 0..1, three decimals |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Attendance navigation; all source deep links/action destinations; direct existing route. Daily roster; history |
| Hierarchy / layout | Worker/date; status radio; conditional fraction; overtime/notes |
| Main action | Record single attendance |
| Secondary / workflow navigation | Daily roster; history |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Attendance/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Date; WorkerId; AttendanceStatus; DayFraction; OvertimeHours; Notes |
| Exact source field expressions | AttendanceStatus, Date, DayFraction, Notes, OvertimeHours, WorkerId |
| Validation | Active/start-date/duplicate/lock rules; status fractions exact; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Active/start-date/duplicate/lock rules; status fractions exact; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Single-entry remains available |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record single attendance; disclosures and all secondary actions reachable without hover. |
| Preservation | Legacy single-record route still active: Date, active WorkerId after start date, AttendanceStatus, fraction, overtime, notes. Duplicate date/payroll locks enforced. Present=1 absent=0 partial strictly 0..1, three decimals; overtime 0..24 three decimals. RequestKey VM unused by Atomic service. |
| Coverage / source / backlog | S12; shared X01/X11 as applicable; B-S12; Controllers/AttendanceController.cs, Views/Attendance/Create.cshtml, Services/AttendanceService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s12-attendancecreate). |

## S13 — Attendance/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Worker/date immutable. Status, fraction/overtime/notes/reason, OriginalRowVersion, RequestKey. Locked payroll read-only |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Attendance navigation; all source deep links/action destinations; direct existing route. Worker/draft payroll/history links |
| Hierarchy / layout | Immutable worker/date; original/current values; correction fields; latest50 audit |
| Main action | Save attendance correction |
| Secondary / workflow navigation | Worker/draft payroll/history links |
| Table/list/disclosures | البيانات; قبل; بعد @correction.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") UTC · @correction.CreatedBy · @correction.Reason |
| Search / filters / route | /Attendance/Edit; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; RequestKey; OriginalRowVersion; Status; DayFraction; OvertimeHours; Notes; Reason |
| Exact source field expressions | DayFraction, Id, Notes, OriginalRowVersion, OvertimeHours, Reason, RequestKey, Status |
| Validation | Locked read-only; no-op/stale/negative net rejected; draft recalculation evidence; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Locked read-only; no-op/stale/negative net rejected; draft recalculation evidence; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Required reason, explain draft recalculation and snapshot rates |
| Responsive representation | Correction recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save attendance correction; disclosures and all secondary actions reachable without hover. |
| Preservation | Worker/date immutable. Status, fraction/overtime/notes/reason, OriginalRowVersion, RequestKey. Locked payroll read-only; draft rates and recalculation links; latest 50 before/after corrections with user/UTC/payroll changes. Snapshot rates retained, stale/no-op/negative-net correction rejected. |
| Coverage / source / backlog | S13; shared X01/X11 as applicable; B-S13; Controllers/AttendanceController.cs, Views/Attendance/Edit.cshtml, Services/AttendanceService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s13-attendanceedit). |

## S14 — Attendance/Day

| Specification | Required design |
| --- | --- |
| Purpose | date GET |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Attendance navigation; all source deep links/action destinations; direct existing route. All present; change date; history; single entry |
| Hierarchy / layout | Date/eligibility; editable worker rows; separately recorded/locked; completeness review |
| Main action | Save entire daily roster |
| Secondary / workflow navigation | All present; change date; history; single entry |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. جزء يوم / ملاحظة |
| Search / filters / route | /Attendance/Day; arguments: DateOnly? date. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Date; Rows[i].WorkerId; Rows[i].Status; Rows[i].DayFraction; Rows[i].OvertimeHours; Rows[i].Notes |
| Exact source field expressions | date, Date, Rows[i].DayFraction, Rows[i].Notes, Rows[i].OvertimeHours, Rows[i].Status, Rows[i].WorkerId |
| Validation | Exact eligible set; no workers/fully recorded/locked; required nullable status; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Exact eligible set; no workers/fully recorded/locked; required nullable status; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | One atomic save; all-present never auto-submits |
| Responsive representation | Attendance recipe; Full row editor becomes labelled stacked sections, review below at tablet/mobile. |
| Keyboard accessibility | Shared keyboard rule; visible named Save entire daily roster; disclosures and all secondary actions reachable without hover. |
| Preservation | date GET; atomic indexed Rows WorkerId/nullable required Status/OvertimeHours/DayFraction/Notes, all-present button. Exact eligible unrecorded worker set required; recorded and finalized/paid locked workers shown separately; no partial save. Errors retain rows and reload context. |
| Coverage / source / backlog | S14; shared X01/X11 as applicable; B-S14; Controllers/AttendanceController.cs, Views/Attendance/Day.cshtml, Services/AttendanceService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s14-attendanceday). |

## S15 — Cheques/Index

| Specification | Required design |
| --- | --- |
| Purpose | 50 management rows by descending ID ignore from/to |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Cheques navigation; all source deep links/action destinations; direct existing route. Pending transitions; full due-date report; focus/hash disclosures |
| Hierarchy / layout | Management basis; pending status/actions;50 rows; expandable evidence |
| Main action | Create cheque |
| Secondary / workflow navigation | Pending transitions; full due-date report; focus/hash disclosures |
| Table/list/disclosures | @c; الإجراءات @c.Number — @c.Party.Name — @c.Amount.ToDisplayNumber() ج.م · @Labels.Name(c.Status) @(c.Status==ChequeStatus.Pending?(c.DueDate<today?"متأخر":c.DueDate==today?"مستحق اليوم":"قادم"):"") |
| Search / filters / route | /Cheques/Index; arguments: DateOnly? from, DateOnly? to, int page = 1, int? focusId = null. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | page; focusId; ChangeStatus id/status |
| Exact source field expressions | id, status |
| Validation | No cheques/no pending; focused extra row; terminal states read-only; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No cheques/no pending; focused extra row; terminal states read-only; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Cashed/Returned/Cancelled exact transition confirmation where existing |
| Responsive representation | Cheque recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create cheque; disclosures and all secondary actions reachable without hover. |
| Preservation | 50 management rows by descending ID ignore from/to; focusId can insert extra record; hash opens details. Pending-only ChangeStatus Cashed/Returned/Cancelled. Separate report uses due-date filtering/order. Cashed creates once-only settlement today, pending does not change debt. |
| Coverage / source / backlog | S15; shared X01/X11 as applicable; B-S15; Controllers/ChequesController.cs, Views/Cheques/Index.cshtml, Views/Cheques/_ChequeManagement.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ChequeService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s15-chequesindex). |

## S16 — Cheques/Create

| Specification | Required design |
| --- | --- |
| Purpose | Date, Amount positive two decimals, active PartyId determines direction, Reference cheque number, Bank, DueDate>=Date, Notes. RequestKey exists in VM but not posted or used for replay |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Cheques navigation; all source deep links/action destinations; direct existing route. Party accounts; management |
| Hierarchy / layout | Party/amount; issue/due; bank/reference; review |
| Main action | Record cheque |
| Secondary / workflow navigation | Party accounts; management |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Cheques/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Date; Amount; PartyId; Reference; Bank; DueDate; Notes |
| Exact source field expressions | Amount, Bank, Date, DueDate, Notes, PartyId, Reference |
| Validation | Due>=issue; positive amount; no settlement until cash; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Due>=issue; positive amount; no settlement until cash; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Pending debt explanation |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record cheque; disclosures and all secondary actions reachable without hover. |
| Preservation | Date, Amount positive two decimals, active PartyId determines direction, Reference cheque number, Bank, DueDate>=Date, Notes. RequestKey exists in VM but not posted or used for replay; no invoice-link field. |
| Coverage / source / backlog | S16; shared X01/X11 as applicable; B-S16; Controllers/ChequesController.cs, Views/Cheques/Create.cshtml, Services/ChequeService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s16-chequescreate). |

## S17 — Customers/Index

| Specification | Required design |
| --- | --- |
| Purpose | Name q/50-page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Customers navigation; all source deep links/action destinations; direct existing route. Edit/detail; accounts tab |
| Hierarchy / layout | Customer list name/contact/balance with textual credit |
| Main action | Create customer |
| Secondary / workflow navigation | Edit/detail; accounts tab |
| Table/list/disclosures | الاسم; الحالة;  None in page/partials. |
| Search / filters / route | /Customers/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No customers/no search matches; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No customers/no search matches; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new delete |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create customer; disclosures and all secondary actions reachable without hover. |
| Preservation | Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented. |
| Coverage / source / backlog | S17; shared X01/X11 as applicable; B-S17; Controllers/CustomersController.cs, Views/Customers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/CustomerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s17-customersindex). |

## S18 — Customers/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Customers navigation; all source deep links/action destinations; direct existing route. Back/list/account |
| Hierarchy / layout | Identity/contact; create-only opening debt/date; notes; edit active state |
| Main action | Save customer/create customer |
| Secondary / workflow navigation | Back/list/account |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Customers/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; OriginalRowVersion; Name; Phone; Address; OpeningBalance; StartDate; Notes; IsActive |
| Exact source field expressions | Address, Id, IsActive, Name, Notes, OpeningBalance, OriginalRowVersion, Phone, StartDate |
| Validation | Stale conflict; opening debt immutable on edit; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Stale conflict; opening debt immutable on edit; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Existing active-state behavior only |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save customer/create customer; disclosures and all secondary actions reachable without hover. |
| Preservation | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh. |
| Coverage / source / backlog | S18; shared X01/X11 as applicable; B-S18; Controllers/CustomersController.cs, Views/Customers/Edit.cshtml, Services/CustomerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s18-customersedit). |

## S19 — Customers/Details

| Specification | Required design |
| --- | --- |
| Purpose | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Customers navigation; all source deep links/action destinations; direct existing route. Edit; invoice/detail links; full ledger; cancel eligible payment |
| Hierarchy / layout | Signed account summary;8 recent events; full running ledger/invoice/payment disclosures |
| Main action | Record customer payment |
| Secondary / workflow navigation | Edit; invoice/detail links; full ledger; cancel eligible payment |
| Table/list/disclosures | التاريخ; البيان; @(supplier?"مشتريات / رصيد":"مبيعات / رصيد"); @(supplier?"مدفوع / تسوية":"محصل / تسوية"); الرصيد كشف الحساب الكامل والفواتير والسداد; @p.Date · @p.Amount.ToDisplayNumber() · @Labels.Name(p.Method) · @(p.Cancelled?"ملغى":"مسجل") |
| Search / filters / route | /Customers/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | partyId/document context; cancel id/partyId/reason |
| Exact source field expressions | id, partyId, reason |
| Validation | No events; full ledger remains unpaginated; cheque settlement protected; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No events; full ledger remains unpaginated; cheque settlement protected; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Cancel payment keeps original, adds positive reversal today |
| Responsive representation | Party recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record customer payment; disclosures and all secondary actions reachable without hover. |
| Preservation | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected. |
| Coverage / source / backlog | S19; shared X01/X11 as applicable; B-S19; Controllers/CustomersController.cs, Views/Customers/Details.cshtml, Views/Shared/_PartyAccount.cshtml, Services/CustomerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s19-customersdetails). |

## S20 — ExpenseCategories/Index

| Specification | Required design |
| --- | --- |
| Purpose | Name q/50-page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent ExpenseCategories navigation; all source deep links/action destinations; direct existing route. Edit; back to catalogs |
| Hierarchy / layout | Name rows; current state column labelled not applicable |
| Main action | Create category |
| Secondary / workflow navigation | Edit; back to catalogs |
| Table/list/disclosures | الاسم; الحالة;  None in page/partials. |
| Search / filters / route | /ExpenseCategories/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No category/no matches; no active/archive state invented; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No category/no matches; no active/archive state invented; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No delete |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create category; disclosures and all secondary actions reachable without hover. |
| Preservation | Name q/50-page; new Edit id=0 and row edit. State column shows dash because entity has no active/archive state; no archive action. |
| Coverage / source / backlog | S20; shared X01/X11 as applicable; B-S20; Controllers/ExpenseCategoriesController.cs, Views/ExpenseCategories/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ExpenseCategoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s20-expensecategoriesindex). |

## S21 — ExpenseCategories/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Create/edit Name,Id only |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent ExpenseCategories navigation; all source deep links/action destinations; direct existing route. Back to categories |
| Hierarchy / layout | Create/edit identity only, compact name form |
| Main action | Save category |
| Secondary / workflow navigation | Back to categories |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /ExpenseCategories/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; Name |
| Exact source field expressions | Id, Name |
| Validation | Required VM limit160; unused active/notes not introduced; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Required VM limit160; unused active/notes not introduced; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new confirmation |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save category; disclosures and all secondary actions reachable without hover. |
| Preservation | Create/edit Name,Id only; unused VM IsActive/Notes are not exposed/saved; Name required and VM limit160, entity has no explicit MaxLength. Save Index. |
| Coverage / source / backlog | S21; shared X01/X11 as applicable; B-S21; Controllers/ExpenseCategoriesController.cs, Views/ExpenseCategories/Edit.cshtml, Services/ExpenseCategoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s21-expensecategoriesedit). |

## S22 — Expenses/Index

| Specification | Required design |
| --- | --- |
| Purpose | 50/page signed original/reversal-event report, treatment/evidence columns, create/full report link, row Details/review/reverse. Dates apply to each event date. |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Expenses navigation; all source deep links/action destinations; direct existing route. Full report; Details; review/reverse through evidence |
| Hierarchy / layout | Signed original/correction event table; treatment/allocation evidence |
| Main action | Record expense |
| Secondary / workflow navigation | Full report; Details; review/reverse through evidence |
| Table/list/disclosures | @c; الإجراءات None in page/partials. |
| Search / filters / route | /Expenses/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Existing date query; page |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | No events in period; corrections preserve event dates; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No events in period; corrections preserve event dates; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Details before corrective action |
| Responsive representation | Report recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record expense; disclosures and all secondary actions reachable without hover. |
| Preservation | 50/page signed original/reversal-event report, treatment/evidence columns, create/full report link, row Details/review/reverse. Dates apply to each event date. |
| Coverage / source / backlog | S22; shared X01/X11 as applicable; B-S22; Controllers/ExpensesController.cs, Views/Expenses/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s22-expensesindex). |

## S23 — Expenses/Create

| Specification | Required design |
| --- | --- |
| Purpose | Category, Amount, Date, Name<=500, Notes<=2000, Method noncheque, Reference, RequestKey, explicit AccountingTreatment. Direct-only operation/batch/confirmation toggled and filtered by inline script. Direct cost already included in operation |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Expenses navigation; all source deep links/action destinations; direct existing route. Category catalog; back to expenses |
| Hierarchy / layout | Identity/amount/date; treatment; direct-only existing operation/batch evidence; review |
| Main action | Record expense |
| Secondary / workflow navigation | Category catalog; back to expenses |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. تفاصيل الدفع |
| Search / filters / route | /Expenses/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; CategoryId; Amount; Date; Name; Notes; Method; AccountingTreatment; DocumentId; InventoryBatchId; ConfirmIncludedInOperationCost; Reference |
| Exact source field expressions | AccountingTreatment, Amount, CategoryId, ConfirmIncludedInOperationCost, Date, DocumentId, InventoryBatchId, Method, Name, Notes, Reference, RequestKey |
| Validation | Server treatment/reference/cost ceiling; selector clearing preserved; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Server treatment/reference/cost ceiling; selector clearing preserved; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Direct confirmation means already included, never double capitalize |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record expense; disclosures and all secondary actions reachable without hover. |
| Preservation | Category, Amount, Date, Name<=500, Notes<=2000, Method noncheque, Reference, RequestKey, explicit AccountingTreatment. Direct-only operation/batch/confirmation toggled and filtered by inline script. Direct cost already included in operation; unique normalized reference <=100, optional related batch, amount within undocumented DirectCost. Shared overhead stays unallocated; period does not change stock. |
| Coverage / source / backlog | S23; shared X01/X11 as applicable; B-S23; Controllers/ExpensesController.cs, Views/Expenses/Create.cshtml, Views/Expenses/_TreatmentFields.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s23-expensescreate). |

## S24 — Expenses/Details

| Specification | Required design |
| --- | --- |
| Purpose | Original/category/date/amount/reference/notes/treatment/allocation status, operation/batch links, user/UTC and reviewed/corrected evidence. Unknown active gets Review |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Expenses navigation; all source deep links/action destinations; direct existing route. Financial reverse; operation/batch; back to expenses |
| Hierarchy / layout | Expense identity/value; treatment/allocation; source links; user/UTC; correction history |
| Main action | Review unknown expense if eligible |
| Secondary / workflow navigation | Financial reverse; operation/batch; back to expenses |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Expenses/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Read-only original and review/correction evidence |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | Unknown eligible; reviewed/corrected variants; no original edit; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Unknown eligible; reviewed/corrected variants; no original edit; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Separate Review and Reverse destinations |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Review unknown expense if eligible; disclosures and all secondary actions reachable without hover. |
| Preservation | Original/category/date/amount/reference/notes/treatment/allocation status, operation/batch links, user/UTC and reviewed/corrected evidence. Unknown active gets Review; uncorrected gets financial reversal. No original amount/date edit. |
| Coverage / source / backlog | S24; shared X01/X11 as applicable; B-S24; Controllers/ExpensesController.cs, Views/Expenses/Details.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s24-expensesdetails). |

## S25 — Expenses/Review

| Specification | Required design |
| --- | --- |
| Purpose | Unknown active unreversed only |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Expenses navigation; all source deep links/action destinations; direct existing route. Back to expense details |
| Hierarchy / layout | Immutable expense; treatment/evidence; reason; audit review |
| Main action | Save expense treatment review |
| Secondary / workflow navigation | Back to expense details |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Expenses/Review; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; Version; RequestKey; AccountingTreatment; DocumentId; InventoryBatchId; ConfirmIncludedInOperationCost; Reference; Reason |
| Exact source field expressions | AccountingTreatment, ConfirmIncludedInOperationCost, DocumentId, Id, InventoryBatchId, Reason, Reference, RequestKey, Version |
| Validation | Unknown active unreversed only; ineligible redirect; stale/error; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Unknown active unreversed only; ineligible redirect; stale/error; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No original amount/date or stock value change |
| Responsive representation | Correction recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save expense treatment review; disclosures and all secondary actions reachable without hover. |
| Preservation | Unknown active unreversed only; GET redirects ineligible to Details. Id/Version/RequestKey/treatment fields/Reason<=1000; separate audited review preserves original and does not increase inventory. |
| Coverage / source / backlog | S25; shared X01/X11 as applicable; B-S25; Controllers/ExpensesController.cs, Views/Expenses/Review.cshtml, Views/Expenses/_TreatmentFields.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s25-expensesreview). |

## S26 — FinancialCorrections/Reverse

| Specification | Required design |
| --- | --- |
| Purpose | kind Expense/WorkerAdvance/AssociationPayment, id. Completed evidence or blocking reason or full-reversal form Date/Reason<=1000/Version/RequestKey. Date original..today |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent FinancialCorrections navigation; all source deep links/action destinations; direct existing route. Original expense/advance/association; cancel/back |
| Hierarchy / layout | Original identity/full amount; eligibility/completed/block panel; effective date/reason |
| Main action | Post full financial reversal |
| Secondary / workflow navigation | Original expense/advance/association; cancel/back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /FinancialCorrections/Reverse; arguments: FinancialCorrectionKind kind, int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Kind; Id; Version; RequestKey; Date; Reason |
| Exact source field expressions | Date, Id, Kind, Reason, RequestKey, Version |
| Validation | Three kinds; already corrected evidence; advance/draft/deletion blocks; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Three kinds; already corrected evidence; advance/draft/deletion blocks; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Full negative correction; original..today; no stock/COGS revaluation |
| Responsive representation | Correction recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Post full financial reversal; disclosures and all secondary actions reachable without hover. |
| Preservation | kind Expense/WorkerAdvance/AssociationPayment, id. Completed evidence or blocking reason or full-reversal form Date/Reason<=1000/Version/RequestKey. Date original..today; negative full correction retains original. Advance deduction/draft ties block reversal. Expense reversal does not revalue operation/COGS. |
| Coverage / source / backlog | S26; shared X01/X11 as applicable; B-S26; Controllers/FinancialCorrectionsController.cs, Views/FinancialCorrections/Reverse.cshtml, Services/FinancialCorrectionService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s26-financialcorrectionsreverse). |

## S27 — Home/Index

| Specification | Required design |
| --- | --- |
| Purpose | Today/7 days/current month/custom from/to. Five quick actions: purchase, operations, sale, expense, payment. Top five current stock/top three positive debts |
| Role | Authenticated; non-Finance redirect. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Home navigation; all source deep links/action destinations; direct existing route. Period controls; stock/debt/activity/due links; payroll/operations |
| Hierarchy / layout | Compact current-vs-period labels; five actions; stock/debt; due evidence; activity |
| Main action | Existing five daily quick actions |
| Secondary / workflow navigation | Period controls; stock/debt/activity/due links; payroll/operations |
| Table/list/disclosures | العملية; الطرف / المرجع; القيمة ج.م; التاريخ; التفاصيل فترة أخرى; تفاصيل التشغيل والأجور للفترة |
| Search / filters / route | /Home/Index; arguments: DateOnly? from, DateOnly? to. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | from; to; existing period presets |
| Exact source field expressions | from, to |
| Validation | Empty domain panels; nonFinance redirect unchanged; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Empty domain panels; nonFinance redirect unchanged; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new metric calculation |
| Responsive representation | Dashboard recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Existing five daily quick actions; disclosures and all secondary actions reachable without hover. |
| Preservation | Today/7 days/current month/custom from/to. Five quick actions: purchase, operations, sale, expense, payment. Top five current stock/top three positive debts; eight recent activity; near/overdue cheque and installment focusId/hash links; expandable operations/payroll. Date filters do not time-travel current balances. Non-Finance redirects Inventory. |
| Coverage / source / backlog | S27; shared X01/X11 as applicable; B-S27; Controllers/HomeController.cs, Views/Home/Index.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s27-homeindex). |

## S28 — Home/Error

| Specification | Required design |
| --- | --- |
| Purpose | Anonymous error/request ID and Home recovery. Preserve advice to verify outcome before repost |
| Role | Anonymous allowed. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Home navigation; all source deep links/action destinations; direct existing route. Request ID support evidence |
| Hierarchy / layout | Arabic recovery text; request ID isolated LTR |
| Main action | Return to authorized home |
| Secondary / workflow navigation | Request ID support evidence |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Home/Error; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestId read-only |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | Anonymous allowed; avoid exposing stack/error internals; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Anonymous allowed; avoid exposing stack/error internals; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No mutation/retry automation |
| Responsive representation | Recovery recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Return to authorized home; disclosures and all secondary actions reachable without hover. |
| Preservation | Anonymous error/request ID and Home recovery. Preserve advice to verify outcome before repost; no custom not-found page found. |
| Coverage / source / backlog | S28; shared X01/X11 as applicable; B-S28; Controllers/HomeController.cs, Views/Shared/Error.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s28-homeerror). |

## S29 — Inventory/Opening

| Specification | Required design |
| --- | --- |
| Purpose | Finance: active material search, separate matching Stage, Date, Quantity, HistoricalCost, Notes, RequestKey. Live derived unit cost. Positive three-decimal KG, two-decimal nonnegative historical total <=999999999, Notes<=2000 |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Inventory navigation; all source deep links/action destinations; direct existing route. Back to inventory |
| Hierarchy / layout | Material/stage/date; historical quantity/total cost; unit cost preview; review |
| Main action | Post opening stock |
| Secondary / workflow navigation | Back to inventory |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Inventory/Opening; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; ItemId; Stage; Date; Quantity; HistoricalCost; Notes |
| Exact source field expressions | Date, HistoricalCost, ItemId, Notes, Quantity, RequestKey, Stage |
| Validation | Positive KG, stage match; error retain raw decimals; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Positive KG, stage match; error retain raw decimals; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No supplier/debt/expense/payment |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Post opening stock; disclosures and all secondary actions reachable without hover. |
| Preservation | Finance: active material search, separate matching Stage, Date, Quantity, HistoricalCost, Notes, RequestKey. Live derived unit cost. Positive three-decimal KG, two-decimal nonnegative historical total <=999999999, Notes<=2000; total authoritative; no supplier/debt/payment. |
| Coverage / source / backlog | S29; shared X01/X11 as applicable; B-S29; Controllers/InventoryController.cs, Views/Inventory/Opening.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s29-inventoryopening). |

## S30 — Inventory/OpeningDetails

| Specification | Required design |
| --- | --- |
| Purpose | Original/cancelled audit user/UTC, batch and continue links |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Inventory navigation; all source deep links/action destinations; direct existing route. Batch trace; inventory |
| Hierarchy / layout | Original opening totals/batch; status/movements; reversal disclosure |
| Main action | Reverse opening if eligible |
| Secondary / workflow navigation | Batch trace; inventory |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. عكس الرصيد الافتتاحي للتصحيح |
| Search / filters / route | /Inventory/OpeningDetails; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | reverse id; reason |
| Exact source field expressions | id, reason |
| Validation | Any later movement blocks even if reversed; original retained; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Any later movement blocks even if reversed; original retained; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Required reason; exact stock/cost reversal |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Reverse opening if eligible; disclosures and all secondary actions reachable without hover. |
| Preservation | Original/cancelled audit user/UTC, batch and continue links; finalized-only ReverseOpening reason/browser checkbox. Any subsequent movement blocks reversal even if reversed later; retain original receipt/cost. |
| Coverage / source / backlog | S30; shared X01/X11 as applicable; B-S30; Controllers/InventoryController.cs, Views/Inventory/OpeningDetails.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s30-inventoryopeningdetails). |

## S31 — Inventory/Index

| Specification | Required design |
| --- | --- |
| Purpose | Authenticated all batches including consumed. q batch/material |
| Role | Authenticated. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Inventory navigation; all source deep links/action destinations; direct existing route. Finance opening stock; search/reset/page; operations links where authorized |
| Hierarchy / layout | Current KG/lot/stage; consumed included; Finance-only costs/actions |
| Main action | Open batch details |
| Secondary / workflow navigation | Finance opening stock; search/reset/page; operations links where authorized |
| Table/list/disclosures | الدفعة; المادة; المرحلة; الأصل; التاريخ; أصلي كجم; متاح كجم; التكلفة المتبقية None in page/partials. |
| Search / filters / route | /Inventory/Index; arguments: int? itemId, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | itemId; q; page |
| Exact source field expressions | q |
| Validation | No stock/no match/consumed; Employee conditional data unchanged; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No stock/no match/consumed; Employee conditional data unchanged; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No stock edit/negative-stock capability |
| Responsive representation | Inventory recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Open batch details; disclosures and all secondary actions reachable without hover. |
| Preservation | Authenticated all batches including consumed. q batch/material; controller/deep-link itemId has no picker and search form drops it. 50/page. Finance-only remaining cost/opening. No explicit empty row. |
| Coverage / source / backlog | S31; shared X01/X11 as applicable; B-S31; Controllers/InventoryController.cs, Views/Inventory/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s31-inventoryindex). |

## S32 — Inventory/Details

| Specification | Required design |
| --- | --- |
| Purpose | Authenticated original/current KG, sources/current proportional shares, parents/children/descendants/downstream sales and signed reversal movements in disclosure. Finance-only cost/source-document/sale-detail/operation links. Saved ancestry is estimated, not measured |
| Role | Authenticated. Use access rule above and existing conditional redirects/cost/action hiding; no privilege inferred from navigation. |
| Entry points | Existing parent Inventory navigation; all source deep links/action destinations; direct existing route. Inventory; authorized operation/opening links |
| Hierarchy / layout | Identity/current KG; value Finance only; origin proportions; receipts/consumption/children |
| Main action | Follow existing source/child/document link |
| Secondary / workflow navigation | Inventory; authorized operation/opening links |
| Table/list/disclosures | دفعة المصدر; الأصل / المورد; من أصل الناتج كجم; من المتبقي الحالي كجم; المستند; النوع; كجم + / −; عكس حركة عرض مصدر الدفعة والحركة |
| Search / filters / route | /Inventory/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Read-only batch identity and all trace records |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | Unknown/missing evidence distinct from0; estimated lineage label; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Unknown/missing evidence distinct from0; estimated lineage label; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No revaluation; Employee links/cost hidden |
| Responsive representation | Trace recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Follow existing source/child/document link; disclosures and all secondary actions reachable without hover. |
| Preservation | Authenticated original/current KG, sources/current proportional shares, parents/children/descendants/downstream sales and signed reversal movements in disclosure. Finance-only cost/source-document/sale-detail/operation links. Saved ancestry is estimated, not measured; preserve disclaimers. |
| Coverage / source / backlog | S32; shared X01/X11 as applicable; B-S32; Controllers/InventoryController.cs, Views/Inventory/Details.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s32-inventorydetails). |

## S33 — Items/Index

| Specification | Required design |
| --- | --- |
| Purpose | Name q/50-page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Items navigation; all source deep links/action destinations; direct existing route. Edit; catalogs |
| Hierarchy / layout | Name/code/category/stage/status rows |
| Main action | Create material |
| Secondary / workflow navigation | Edit; catalogs |
| Table/list/disclosures | الاسم; الحالة;  None in page/partials. |
| Search / filters / route | /Items/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No materials/no search matches; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No materials/no search matches; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No delete |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create material; disclosures and all secondary actions reachable without hover. |
| Preservation | Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented. |
| Coverage / source / backlog | S33; shared X01/X11 as applicable; B-S33; Controllers/ItemsController.cs, Views/Items/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ItemService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s33-itemsindex). |

## S34 — Items/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Create/edit Name required<=160,Code required<=40 unique,Category,Stage,Notes,IsActive,Id/OriginalRowVersion. Stage cannot change after any document line |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Items navigation; all source deep links/action destinations; direct existing route. Back to materials |
| Hierarchy / layout | Identity/code; category/stage; notes/active; create/edit title |
| Main action | Save material |
| Secondary / workflow navigation | Back to materials |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Items/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; OriginalRowVersion; Name; Code; Category; Stage; Notes; IsActive |
| Exact source field expressions | Category, Code, Id, IsActive, Name, Notes, OriginalRowVersion, Stage |
| Validation | Version conflict; server validation/ranges unchanged; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Version conflict; server validation/ranges unchanged; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new category enum or stage rule |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save material; disclosures and all secondary actions reachable without hover. |
| Preservation | Create/edit Name required<=160,Code required<=40 unique,Category,Stage,Notes,IsActive,Id/OriginalRowVersion. Stage cannot change after any document line; save Index/refresh. |
| Coverage / source / backlog | S34; shared X01/X11 as applicable; B-S34; Controllers/ItemsController.cs, Views/Items/Edit.cshtml, Services/ItemService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s34-itemsedit). |

## S35 — More/Index

| Specification | Required design |
| --- | --- |
| Purpose | Cards to Items, ProductionStages, ExpenseCategories, Reports, Inventory |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent More navigation; all source deep links/action destinations; direct existing route. Existing inventory/report links |
| Hierarchy / layout | Compact named settings groups; all More destinations retained |
| Main action | Open catalog destination |
| Secondary / workflow navigation | Existing inventory/report links |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /More/Index; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | No form |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | No invented settings/user management; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No invented settings/user management; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Navigation only |
| Responsive representation | Directory recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Open catalog destination; disclosures and all secondary actions reachable without hover. |
| Preservation | Cards to Items, ProductionStages, ExpenseCategories, Reports, Inventory; Finance only. |
| Coverage / source / backlog | S35; shared X01/X11 as applicable; B-S35; Controllers/MoreController.cs, Views/More/Index.cshtml; [exact register](../ui-ux-audit/screens-and-actions.md#s35-moreindex). |

## S36 — Operations/Index

| Specification | Required design |
| --- | --- |
| Purpose | q batch/item/origin supplier |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Operations navigation; all source deep links/action destinations; direct existing route. Stage alternatives; children; sorting/production/sale/history |
| Hierarchy / layout | Grouped stage columns on desktop; selected batch identity/actions;30 groups; child evidence |
| Main action | Open selected batch task |
| Secondary / workflow navigation | Stage alternatives; children; sorting/production/sale/history |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. السجلات والمخزون; تشغيل آخر / دمج دفعات; عرض مصدر الدفعة |
| Search / filters / route | /Operations/Index; arguments: int? batchId, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; batchId; page |
| Exact source field expressions | q |
| Validation | Consumed state retained; suggested stage labels are guidance; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Consumed state retained; suggested stage labels are guidance; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Sale prefill item only, not batch reservation |
| Responsive representation | Workbench recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Open selected batch task; disclosures and all secondary actions reachable without hover. |
| Preservation | q batch/item/origin supplier; 30/page grouped by MaterialStage with page-local counts. batchId selected even consumed; origins/children and alternate sorting/manufacturing/merge links. Mixed suggests sorting, SortedRaw/Crushed suggests configurable stage by Arabic name, others sale. Sale passes itemId not batch allocation/reservation. Suggestions are not enforced process rules. |
| Coverage / source / backlog | S36; shared X01/X11 as applicable; B-S36; Controllers/OperationsController.cs, Views/Operations/Index.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s36-operationsindex). |

## S37 — Payments/Pay

| Specification | Required design |
| --- | --- |
| Purpose | partyId/documentId context: linked invoice hides party select, otherwise active-party searchable select. Amount>0 two decimals, Date, noncheque Method, optional Reference/Notes, RequestKey. Linked party/date/finalized document validated |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Payments navigation; all source deep links/action destinations; direct existing route. Party details; linked invoice details; cancel/back |
| Hierarchy / layout | Party and optional invoice; separate ledger/remainder; amount/method/date; review |
| Main action | Record payment |
| Secondary / workflow navigation | Party details; linked invoice details; cancel/back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. مرجع وملاحظات |
| Search / filters / route | /Payments/Pay; arguments: int partyId = 0, int? documentId = null. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; DocumentId; PartyId; Amount; Date; Method; Reference; Notes |
| Exact source field expressions | Amount, Date, DocumentId, Method, Notes, PartyId, Reference, RequestKey |
| Validation | Standalone overpay credit allowed; linked remainder separate; noncheque methods; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Standalone overpay credit allowed; linked remainder separate; noncheque methods; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Debt reduces; no automatic invoice allocation |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record payment; disclosures and all secondary actions reachable without hover. |
| Preservation | partyId/documentId context: linked invoice hides party select, otherwise active-party searchable select. Amount>0 two decimals, Date, noncheque Method, optional Reference/Notes, RequestKey. Linked party/date/finalized document validated; standalone payment can create credit. Success party account. |
| Coverage / source / backlog | S37; shared X01/X11 as applicable; B-S37; Controllers/PaymentsController.cs, Views/Payments/Pay.cshtml, Services/LedgerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s37-paymentspay). |

## S38 — Payroll/Index

| Specification | Required design |
| --- | --- |
| Purpose | 50/page number/start/end/state/net list, create/details |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Payroll navigation; all source deep links/action destinations; direct existing route. Details; attendance; workers |
| Hierarchy / layout | 50 payroll rows status/period/net/action |
| Main action | Create payroll period |
| Secondary / workflow navigation | Details; attendance; workers |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Payroll/Index; arguments: int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | page |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | No payroll; draft/finalized/paid state labels; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No payroll; draft/finalized/paid state labels; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Create opens S39 |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create payroll period; disclosures and all secondary actions reachable without hover. |
| Preservation | 50/page number/start/end/state/net list, create/details; no date filter or explicit empty content; old weekly and new period records coexist. |
| Coverage / source / backlog | S38; shared X01/X11 as applicable; B-S38; Controllers/PayrollController.cs, Views/Payroll/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/PayrollService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s38-payrollindex). |

## S39 — Payroll/Create

| Specification | Required design |
| --- | --- |
| Purpose | Inclusive Date/EndDate with hidden WorkingDays=6 |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Payroll navigation; all source deep links/action destinations; direct existing route. Attendance/history; payroll list |
| Hierarchy / layout | Inclusive period; recorded-days prerequisite; fixed divisor explanation; review |
| Main action | Create payroll draft |
| Secondary / workflow navigation | Attendance/history; payroll list |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Payroll/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Date; EndDate; WorkingDays hidden6 |
| Exact source field expressions | Date, EndDate, WorkingDays |
| Validation | Missing attendance including rest absence/prehire rules/overlap; no alternate divisor; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Missing attendance including rest absence/prehire rules/overlap; no alternate divisor; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Draft only; not payment |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create payroll draft; disclosures and all secondary actions reachable without hover. |
| Preservation | Inclusive Date/EndDate with hidden WorkingDays=6; nonoverlap and workers required. Calls GeneratePeriod, not legacy Generate. Daily weekly wage/6. Every unrecorded date including rest counts absent; preemployment excluded; draft first. |
| Coverage / source / backlog | S39; shared X01/X11 as applicable; B-S39; Controllers/PayrollController.cs, Views/Payroll/Create.cshtml, Services/PayrollService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s39-payrollcreate). |

## S40 — Payroll/Details

| Specification | Required design |
| --- | --- |
| Purpose | Common basic/absence/overtime/advance/adjustment/net columns |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Payroll navigation; all source deep links/action destinations; direct existing route. Adjust draft with reason; worker/attendance links; list |
| Hierarchy / layout | Period/state; per-worker snapshot calculation/advances/net; draft adjustment; finalize/pay panels |
| Main action | Finalize draft or mark finalized paid |
| Secondary / workflow navigation | Adjust draft with reason; worker/attendance links; list |
| Table/list/disclosures | العامل; حضور; غياب; يوم جزئي; أيام مستحقة; أجر اليوم; الأساسي; خصم غياب; إضافي; خصم سلفة; تعديل; الصافي تعديل أجر @l.Worker.Name |
| Search / filters / route | /Payroll/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | id; payrollId; amount; reason |
| Exact source field expressions | amount, id, payrollId, reason |
| Validation | Negative net rejected; legacy UsesAttendancePeriod false evidence; no reopen/cancel; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Negative net rejected; legacy UsesAttendancePeriod false evidence; no reopen/cancel; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Finalize reserves FIFO advances and locks; MarkPaid distinct; signed adjustment reason |
| Responsive representation | Payroll recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Finalize draft or mark finalized paid; disclosures and all secondary actions reachable without hover. |
| Preservation | Common basic/absence/overtime/advance/adjustment/net columns; period-only attendance counts/unrecorded absence/day fraction/daily wage. Draft signed amount/reason adjustments, then FinalizePayroll; Finalized MarkPaid; Paid read-only. Distinct expected-state actions, advance deductions finalize atomically; final records do not recalculate. |
| Coverage / source / backlog | S40; shared X01/X11 as applicable; B-S40; Controllers/PayrollController.cs, Views/Payroll/Details.cshtml, Services/PayrollService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s40-payrolldetails). |

## S41 — Production/Index

| Specification | Required design |
| --- | --- |
| Purpose | Finance document history: q number/party (DocumentReadService), from/to,50/page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Production navigation; all source deep links/action destinations; direct existing route. Details; operations |
| Hierarchy / layout | Finalized production rows date/stage/KG/directcost/details |
| Main action | Create production |
| Secondary / workflow navigation | Details; operations |
| Table/list/disclosures | الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة None in page/partials. |
| Search / filters / route | /Production/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; from; to; page |
| Exact source field expressions | from, q, to |
| Validation | No docs/no filtered results; cancelled visible as source permits; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No docs/no filtered results; cancelled visible as source permits; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No invoice editing |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create production; disclosures and all secondary actions reachable without hover. |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination. |
| Coverage / source / backlog | S41; shared X01/X11 as applicable; B-S41; Controllers/ProductionController.cs, Views/Production/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s41-productionindex). |

## S42 — Production/Create

| Specification | Required design |
| --- | --- |
| Purpose | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. ProductionStageId active required |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Production navigation; all source deep links/action destinations; direct existing route. Add/remove input/output/waste; batch/operation back |
| Hierarchy / layout | Active stage/date; batch inputs; outputs/sellable waste; discarded loss; direct cost; reconciliation |
| Main action | Post production |
| Secondary / workflow navigation | Add/remove input/output/waste; batch/operation back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. دمج كمية من دفعة أخرى; تكلفة إضافية وملاحظات |
| Search / filters / route | /Production/Create; arguments: int? batchId, int? stageId. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; Date; ProductionStageId; Inputs[i].BatchId; Inputs[i].Quantity; Lines[i].ItemId; Lines[i].Quantity; WasteKg; WasteReason; CostPerKg; OtherDirectCost; Notes |
| Exact source field expressions | Lines[0].ItemId, Lines[0].Quantity, CostPerKg, Date, Inputs[i].BatchId, Inputs[i].Quantity, Lines[i].ItemId, Lines[i].Quantity, Notes, OtherDirectCost, ProductionStageId, RequestKey, WasteKg, WasteReason |
| Validation | Exact mass balance, distinct batches,1..100outputs, reason discarded>0; raw precision; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Exact mass balance, distinct batches,1..100outputs, reason discarded>0; raw precision; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Carry historical costs+new direct; no all-discarded or fixed recipe introduced |
| Responsive representation | Transform recipe; Full row editor becomes labelled stacked sections, review below at tablet/mobile. |
| Keyboard accessibility | Shared keyboard rule; visible named Post production; disclosures and all secondary actions reachable without hover. |
| Preservation | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. ProductionStageId active required; stageId prefill. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage. |
| Coverage / source / backlog | S42; shared X01/X11 as applicable; B-S42; Controllers/ProductionController.cs, Views/Production/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s42-productioncreate). |

## S43 — Production/Details

| Specification | Required design |
| --- | --- |
| Purpose | Output batch continue |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Production navigation; all source deep links/action destinations; direct existing route. Input/output/source links; payment evidence if present; list |
| Hierarchy / layout | Historical input/output/cost reconciliation; child links; status; cancel disclosure |
| Main action | Existing eligible production cancellation |
| Secondary / workflow navigation | Input/output/source links; payment evidence if present; list |
| Table/list/disclosures | الدفعة الداخلة; المستهلك كجم; تكلفة الكيلو المستهلك ج.م; التكلفة المستهلكة ج.م; الدفعة الناتجة; المادة / المرحلة; كجم أصلي; التكلفة الأصلية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع تفاصيل الكميات والتكلفة; إلغاء المستند |
| Search / filters / route | /Production/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | cancel id; reason |
| Exact source field expressions | id, reason |
| Validation | Later output movement blocks; history and payments retained; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Later output movement blocks; history and payments retained; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Add reversals, no deletion/revalue |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Existing eligible production cancellation; disclosures and all secondary actions reachable without hover. |
| Preservation | Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained. |
| Coverage / source / backlog | S43; shared X01/X11 as applicable; B-S43; Controllers/ProductionController.cs, Views/Production/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s43-productiondetails). |

## S44 — ProductionStages/Index

| Specification | Required design |
| --- | --- |
| Purpose | Name q/50-page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent ProductionStages navigation; all source deep links/action destinations; direct existing route. Edit; catalogs |
| Hierarchy / layout | Name/status rows; note persistence caveat in edit |
| Main action | Create stage |
| Secondary / workflow navigation | Edit; catalogs |
| Table/list/disclosures | الاسم; الحالة;  None in page/partials. |
| Search / filters / route | /ProductionStages/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No stage/no match; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No stage/no match; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No forced production chain |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create stage; disclosures and all secondary actions reachable without hover. |
| Preservation | Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented. |
| Coverage / source / backlog | S44; shared X01/X11 as applicable; B-S44; Controllers/ProductionStagesController.cs, Views/ProductionStages/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ProductionStageService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s44-productionstagesindex). |

## S45 — ProductionStages/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Create/edit Name,IsActive,Notes,Id. Notes binds but entity has no Notes and service ignores it. Name VM<=160 versus model<=100. No posted version token. Save Index. |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent ProductionStages navigation; all source deep links/action destinations; direct existing route. Back to stages |
| Hierarchy / layout | Name/active; existing notes with nonpersistence warning |
| Main action | Save stage |
| Secondary / workflow navigation | Back to stages |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /ProductionStages/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; Name; Notes; IsActive |
| Exact source field expressions | Id, IsActive, Name, Notes |
| Validation | Name100model/160VM mismatch remains C; no posted client version; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Name100model/160VM mismatch remains C; no posted client version; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No silent persistence or new rowversion |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save stage; disclosures and all secondary actions reachable without hover. |
| Preservation | Create/edit Name,IsActive,Notes,Id. Notes binds but entity has no Notes and service ignores it. Name VM<=160 versus model<=100. No posted version token. Save Index. |
| Coverage / source / backlog | S45; shared X01/X11 as applicable; B-S45; Controllers/ProductionStagesController.cs, Views/ProductionStages/Edit.cshtml, Services/ProductionStageService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s45-productionstagesedit). |

## S46 — Purchases/Index

| Specification | Required design |
| --- | --- |
| Purpose | Finance document history: q number/party (DocumentReadService), from/to,50/page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Purchases navigation; all source deep links/action destinations; direct existing route. Details; opening stock link |
| Hierarchy / layout | Supplier/date/number/amount/status rows |
| Main action | Create purchase |
| Secondary / workflow navigation | Details; opening stock link |
| Table/list/disclosures | الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة None in page/partials. |
| Search / filters / route | /Purchases/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; from; to; page |
| Exact source field expressions | from, q, to |
| Validation | No docs/no filtered result; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No docs/no filtered result; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No edit/delete posted invoices |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create purchase; disclosures and all secondary actions reachable without hover. |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination. |
| Coverage / source / backlog | S46; shared X01/X11 as applicable; B-S46; Controllers/PurchasesController.cs, Views/Purchases/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s46-purchasesindex). |

## S47 — Purchases/Create

| Specification | Required design |
| --- | --- |
| Purpose | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Purchases navigation; all source deep links/action destinations; direct existing route. Inline supplier; add/remove lines; cancel/back |
| Hierarchy / layout | Supplier/date; item lines; total/initial paid/method; final review |
| Main action | Post purchase |
| Secondary / workflow navigation | Inline supplier; add/remove lines; cancel/back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. طريقة الدفع وملاحظات |
| Search / filters / route | /Purchases/Create; arguments: none. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; Date; SupplierId; Lines[i].ItemId; Lines[i].Quantity; Lines[i].UnitPrice; Paid; PaymentMethod; Notes |
| Exact source field expressions | Name, Phone, Date, Lines[i].ItemId, Lines[i].Quantity, Lines[i].UnitPrice, Notes, Paid, PaymentMethod, RequestKey, SupplierId |
| Validation | 1..100activeitems; paid<=total; money rounding server; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | 1..100activeitems; paid<=total; money rounding server; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Finalized purchase; each line lot/self origin/debt/optional settlement |
| Responsive representation | Invoice recipe; Full row editor becomes labelled stacked sections, review below at tablet/mobile. |
| Keyboard accessibility | Shared keyboard rule; visible named Post purchase; disclosures and all secondary actions reachable without hover. |
| Preservation | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. Each line creates source lot/origin and supplier debt. |
| Coverage / source / backlog | S47; shared X01/X11 as applicable; B-S47; Controllers/PurchasesController.cs, Views/Purchases/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s47-purchasescreate). |

## S48 — Purchases/Details

| Specification | Required design |
| --- | --- |
| Purpose | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Purchases navigation; all source deep links/action destinations; direct existing route. Supplier ledger; batches; cancel; list |
| Hierarchy / layout | Invoice/status; line KG/prices; total/settlements/remainder; sources; cancel |
| Main action | Pay linked purchase if existing eligible link |
| Secondary / workflow navigation | Supplier ledger; batches; cancel; list |
| Table/list/disclosures | المادة; كجم; السعر; القيمة ج.م; دفعات البيع إلغاء المستند |
| Search / filters / route | /Purchases/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | cancel id; reason; linked payment context |
| Exact source field expressions | id, reason |
| Validation | Saved historical cost; payments retained when canceled; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Saved historical cost; payments retained when canceled; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Downstream block; stock and nonpayment ledger reversal today |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Pay linked purchase if existing eligible link; disclosures and all secondary actions reachable without hover. |
| Preservation | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Source/output batch trace/continue links. |
| Coverage / source / backlog | S48; shared X01/X11 as applicable; B-S48; Controllers/PurchasesController.cs, Views/Purchases/Details.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s48-purchasesdetails). |

## S49 — Reports/Profitability

| Specification | Required design |
| --- | --- |
| Purpose | Six sections with validated section/dates/IDs/stage/page and evidence. Dates default month/today except valuation unbounded. Filter variants, totals all matching rows, 50/page with RowCount, current-page print, Source batch links, unavailable results explicit. Section switches retain dates only |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Reports navigation; all source deep links/action destinations; direct existing route. Section modes; print current page; evidence links |
| Hierarchy / layout | Section title/date basis; applicable filter groups; full-result totals/completeness; table |
| Main action | Apply profitability filters |
| Secondary / workflow navigation | Section modes; print current page; evidence links |
| Table/list/disclosures | @column None in page/partials. |
| Search / filters / route | /Reports/Profitability; arguments: ProfitabilityFilter filter. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | section; from; to; itemId; stage; supplierId; customerId; batchId; page |
| Exact source field expressions | batchId, customerId, from, itemId, section, stage, supplierId, to |
| Validation | Validated filters/IDs/ranges; business evidence errors; null not0; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Validated filters/IDs/ranges; business evidence errors; null not0; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No claimed net profit/closing; section switch retains dates only |
| Responsive representation | Report recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Apply profitability filters; disclosures and all secondary actions reachable without hover. |
| Preservation | Six sections with validated section/dates/IDs/stage/page and evidence. Dates default month/today except valuation unbounded. Filter variants, totals all matching rows, 50/page with RowCount, current-page print, Source batch links, unavailable results explicit. Section switches retain dates only; no final historical/net-profit close. |
| Coverage / source / backlog | S49; shared X01/X11 as applicable; B-S49; Controllers/ReportsController.cs, Views/Reports/Profitability.cshtml, Services/BusinessException.cs, Services/ProfitabilityReportService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s49-reportsprofitability). |

## S50 — Reports/Index

| Specification | Required design |
| --- | --- |
| Purpose | Fourteen type modes |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Reports navigation; all source deep links/action destinations; direct existing route. Fourteen type modes; print current page; existing row actions |
| Hierarchy / layout | Mode title; effective/ignored scope note; totals where existing; rows |
| Main action | Apply general report filters |
| Secondary / workflow navigation | Fourteen type modes; print current page; existing row actions |
| Table/list/disclosures | @c; الإجراءات None in page/partials. |
| Search / filters / route | /Reports/Index; arguments: string type = "Inventory", DateOnly? from = null, DateOnly? to = null, int page = 1, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | type; from; to; itemId; partyId; workerId; categoryId; status; q; page |
| Exact source field expressions | categoryId, from, itemId, partyId, q, status, to, type, workerId |
| Validation | Existing invalid-query behavior unchanged C-D06; no fake total count; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Existing invalid-query behavior unchanged C-D06; no fake total count; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No all-row export; filters unchanged |
| Responsive representation | Report recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Apply general report filters; disclosures and all secondary actions reachable without hover. |
| Preservation | Fourteen type modes; all filters always visible: from/to, itemId, partyId, workerId, categoryId,status,q,page. Mode-specific effective filters documented separately. 50/page, print current DOM, inventory trace link, sale totals all matching lines, selective row actions. Invalid general filters lack controller ModelState handling. |
| Coverage / source / backlog | S50; shared X01/X11 as applicable; B-S50; Controllers/ReportsController.cs, Views/Reports/Index.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/BusinessException.cs, Services/ProfitabilityReportService.cs, Services/ReportService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s50-reportsindex). |

## S51 — Sales/Index

| Specification | Required design |
| --- | --- |
| Purpose | Finance document history: q number/party (DocumentReadService), from/to,50/page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sales navigation; all source deep links/action destinations; direct existing route. Details; operations |
| Hierarchy / layout | Customer/date/number/revenue/status rows |
| Main action | Create sale |
| Secondary / workflow navigation | Details; operations |
| Table/list/disclosures | الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة None in page/partials. |
| Search / filters / route | /Sales/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; from; to; page |
| Exact source field expressions | from, q, to |
| Validation | No sales/no match; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No sales/no match; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No draft/edit/delete |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create sale; disclosures and all secondary actions reachable without hover. |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination. |
| Coverage / source / backlog | S51; shared X01/X11 as applicable; B-S51; Controllers/SalesController.cs, Views/Sales/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s51-salesindex). |

## S52 — Sales/Create

| Specification | Required design |
| --- | --- |
| Purpose | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sales navigation; all source deep links/action destinations; direct existing route. Inline customer; add/remove lines/allocations; back |
| Hierarchy / layout | Customer/date; item rows with manual allocation disclosure; total/initial paid; review |
| Main action | Post sale |
| Secondary / workflow navigation | Inline customer; add/remove lines/allocations; back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. اختيار الدفعات يدويًا (اختياري); طريقة الدفع وملاحظات |
| Search / filters / route | /Sales/Create; arguments: int? itemId. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; Date; CustomerId; Lines[i].ItemId; Lines[i].Quantity; Lines[i].UnitPrice; Lines[i].Allocations[j].BatchId; Lines[i].Allocations[j].Quantity; Paid; PaymentMethod; Notes |
| Exact source field expressions | Name, Phone, CustomerId, Date, Lines[i].Allocations[j].BatchId, Lines[i].Allocations[j].Quantity, Lines[i].ItemId, Lines[i].Quantity, Lines[i].UnitPrice, Notes, Paid, PaymentMethod, RequestKey |
| Validation | FIFO date/order; manual exactsum/date/item/distinct availability; no negative stock; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | FIFO date/order; manual exactsum/date/item/distinct availability; no negative stock; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Saved COGS; no market revaluation/reserved batch |
| Responsive representation | Invoice recipe; Full row editor becomes labelled stacked sections, review below at tablet/mobile. |
| Keyboard accessibility | Shared keyboard rule; visible named Post sale; disclosures and all secondary actions reachable without hover. |
| Preservation | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. FIFO by eligible batch date/ID default; optional per-line Allocations exact sum/no duplicate batch/item/date/availability validation; itemId prefill selects material only. |
| Coverage / source / backlog | S52; shared X01/X11 as applicable; B-S52; Controllers/SalesController.cs, Views/Sales/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s52-salescreate). |

## S53 — Sales/Details

| Specification | Required design |
| --- | --- |
| Purpose | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sales navigation; all source deep links/action destinations; direct existing route. Customer ledger; batches/origin; cancel; list |
| Hierarchy / layout | Revenue/payment; saved COGS/profit/margin; allocations/source estimates; status/cancel |
| Main action | Pay linked sale if existing eligible link |
| Secondary / workflow navigation | Customer ledger; batches/origin; cancel; list |
| Table/list/disclosures | بند البيع; الدفعة; كجم مخصص; تكلفة الكيلو وقت البيع ج.م; التكلفة التاريخية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع; التخصيص; دفعة المصدر; مستند المصدر; المورد; كجم مباع من المصدر تفاصيل تكلفة تخصيصات البيع التاريخية; عرض مصادر الكميات المباعة; إلغاء المستند |
| Search / filters / route | /Sales/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | cancel id; reason; linked payment context |
| Exact source field expressions | id, reason |
| Validation | Zero revenue margin undefined; historical prices/costs retained; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Zero revenue margin undefined; historical prices/costs retained; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Cancel doesn't cancel payments; immutable original plus reversals |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Pay linked sale if existing eligible link; disclosures and all secondary actions reachable without hover. |
| Preservation | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Historical COGS/gross profit/margin; saved allocations/unit cost/source disclosure, zero-revenue dash; cancelled original values labelled audit. |
| Coverage / source / backlog | S53; shared X01/X11 as applicable; B-S53; Controllers/SalesController.cs, Views/Sales/Details.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Sales/_SaleSources.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s53-salesdetails). |

## S54 — Sorting/Index

| Specification | Required design |
| --- | --- |
| Purpose | Finance document history: q number/party (DocumentReadService), from/to,50/page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sorting navigation; all source deep links/action destinations; direct existing route. Details; operations |
| Hierarchy / layout | Finalized sorting date/KG/directcost/status rows |
| Main action | Create sorting |
| Secondary / workflow navigation | Details; operations |
| Table/list/disclosures | الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة None in page/partials. |
| Search / filters / route | /Sorting/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; from; to; page |
| Exact source field expressions | from, q, to |
| Validation | No docs/no match; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No docs/no match; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No editing posted transform |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create sorting; disclosures and all secondary actions reachable without hover. |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination. |
| Coverage / source / backlog | S54; shared X01/X11 as applicable; B-S54; Controllers/SortingController.cs, Views/Sorting/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s54-sortingindex). |

## S55 — Sorting/Create

| Specification | Required design |
| --- | --- |
| Purpose | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. stageId accepted GET but unused. Exact input=output+discarded |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sorting navigation; all source deep links/action destinations; direct existing route. Add/remove input/output/waste; batch/back |
| Hierarchy / layout | Same processing editor without required production stage |
| Main action | Post sorting |
| Secondary / workflow navigation | Add/remove input/output/waste; batch/back |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. دمج كمية من دفعة أخرى; تكلفة إضافية وملاحظات |
| Search / filters / route | /Sorting/Create; arguments: int? batchId, int? stageId. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; Date; Inputs[i].BatchId; Inputs[i].Quantity; Lines[i].ItemId; Lines[i].Quantity; WasteKg; WasteReason; CostPerKg; OtherDirectCost; Notes |
| Exact source field expressions | Lines[0].ItemId, Lines[0].Quantity, CostPerKg, Date, Inputs[i].BatchId, Inputs[i].Quantity, Lines[i].ItemId, Lines[i].Quantity, Notes, OtherDirectCost, RequestKey, WasteKg, WasteReason |
| Validation | stageIdGETunused; exact mass balance, sellable waste versus discarded; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | stageIdGETunused; exact mass balance, sellable waste versus discarded; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Same historical/new cost allocation; no new stage constraint |
| Responsive representation | Transform recipe; Full row editor becomes labelled stacked sections, review below at tablet/mobile. |
| Keyboard accessibility | Shared keyboard rule; visible named Post sorting; disclosures and all secondary actions reachable without hover. |
| Preservation | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. stageId accepted GET but unused. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage. |
| Coverage / source / backlog | S55; shared X01/X11 as applicable; B-S55; Controllers/SortingController.cs, Views/Sorting/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s55-sortingcreate). |

## S56 — Sorting/Details

| Specification | Required design |
| --- | --- |
| Purpose | Output batch continue |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Sorting navigation; all source deep links/action destinations; direct existing route. Sources/input/output/children; list |
| Hierarchy / layout | Historical reconciliation; cost/outputs; evidence; cancel disclosure |
| Main action | Existing eligible sorting cancellation |
| Secondary / workflow navigation | Sources/input/output/children; list |
| Table/list/disclosures | الدفعة الداخلة; المستهلك كجم; تكلفة الكيلو المستهلك ج.م; التكلفة المستهلكة ج.م; الدفعة الناتجة; المادة / المرحلة; كجم أصلي; التكلفة الأصلية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع تفاصيل الكميات والتكلفة; إلغاء المستند |
| Search / filters / route | /Sorting/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | cancel id; reason |
| Exact source field expressions | id, reason |
| Validation | Downstream movement block; signed reversals/history retained; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Downstream movement block; signed reversals/history retained; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No deletion/payment auto reverse |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Existing eligible sorting cancellation; disclosures and all secondary actions reachable without hover. |
| Preservation | Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained. |
| Coverage / source / backlog | S56; shared X01/X11 as applicable; B-S56; Controllers/SortingController.cs, Views/Sorting/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s56-sortingdetails). |

## S57 — Suppliers/Index

| Specification | Required design |
| --- | --- |
| Purpose | Name q/50-page |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Suppliers navigation; all source deep links/action destinations; direct existing route. Edit/detail; accounts tab |
| Hierarchy / layout | Supplier/contact/signed balance rows |
| Main action | Create supplier |
| Secondary / workflow navigation | Edit/detail; accounts tab |
| Table/list/disclosures | الاسم; الحالة;  None in page/partials. |
| Search / filters / route | /Suppliers/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No suppliers/no match; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No suppliers/no match; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No delete |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Create supplier; disclosures and all secondary actions reachable without hover. |
| Preservation | Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented. |
| Coverage / source / backlog | S57; shared X01/X11 as applicable; B-S57; Controllers/SuppliersController.cs, Views/Suppliers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/SupplierService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s57-suppliersindex). |

## S58 — Suppliers/Edit

| Specification | Required design |
| --- | --- |
| Purpose | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Suppliers navigation; all source deep links/action destinations; direct existing route. Back/list/account |
| Hierarchy / layout | Identity/contact; create-only debt/date; notes; edit active |
| Main action | Save supplier/create supplier |
| Secondary / workflow navigation | Back/list/account |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Suppliers/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; OriginalRowVersion; Name; Phone; Address; OpeningBalance; StartDate; Notes; IsActive |
| Exact source field expressions | Address, Id, IsActive, Name, Notes, OpeningBalance, OriginalRowVersion, Phone, StartDate |
| Validation | Opening debt immutable edit; stale conflict; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Opening debt immutable edit; stale conflict; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No new payment via master edit |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save supplier/create supplier; disclosures and all secondary actions reachable without hover. |
| Preservation | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh. |
| Coverage / source / backlog | S58; shared X01/X11 as applicable; B-S58; Controllers/SuppliersController.cs, Views/Suppliers/Edit.cshtml, Services/SupplierService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s58-suppliersedit). |

## S59 — Suppliers/Details

| Specification | Required design |
| --- | --- |
| Purpose | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Suppliers navigation; all source deep links/action destinations; direct existing route. Edit; invoice/batch links; full ledger; cancel eligible payment |
| Hierarchy / layout | Signed account;8 recent; full running ledger/invoices/payments |
| Main action | Record supplier payment |
| Secondary / workflow navigation | Edit; invoice/batch links; full ledger; cancel eligible payment |
| Table/list/disclosures | التاريخ; البيان; @(supplier?"مشتريات / رصيد":"مبيعات / رصيد"); @(supplier?"مدفوع / تسوية":"محصل / تسوية"); الرصيد كشف الحساب الكامل والفواتير والسداد; @p.Date · @p.Amount.ToDisplayNumber() · @Labels.Name(p.Method) · @(p.Cancelled?"ملغى":"مسجل") |
| Search / filters / route | /Suppliers/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | partyId/document context; cancel id/partyId/reason |
| Exact source field expressions | id, partyId, reason |
| Validation | No events; no pagination invented; cheque protected; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No events; no pagination invented; cheque protected; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Same payment cancel consequence as customer |
| Responsive representation | Party recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record supplier payment; disclosures and all secondary actions reachable without hover. |
| Preservation | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected. |
| Coverage / source / backlog | S59; shared X01/X11 as applicable; B-S59; Controllers/SuppliersController.cs, Views/Suppliers/Details.cshtml, Views/Shared/_PartyAccount.cshtml, Services/SupplierService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s59-suppliersdetails). |

## S60 — WorkerAdvances/Index

| Specification | Required design |
| --- | --- |
| Purpose | 50/page original date/amount/deducted/remaining/status and correction audit report |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent WorkerAdvances navigation; all source deep links/action destinations; direct existing route. Full report; eligible financial reversal |
| Hierarchy / layout | Original advances plus deduction/remaining/correction evidence |
| Main action | Record advance |
| Secondary / workflow navigation | Full report; eligible financial reversal |
| Table/list/disclosures | @c; الإجراءات None in page/partials. |
| Search / filters / route | /WorkerAdvances/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Existing dates/worker query; page |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | Zero remaining versus reversed; original-date filtering; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Zero remaining versus reversed; original-date filtering; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Reverse opens S26, no edit amount |
| Responsive representation | Report recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record advance; disclosures and all secondary actions reachable without hover. |
| Preservation | 50/page original date/amount/deducted/remaining/status and correction audit report; create/full report/reversal row links. Corrected remaining zero; not a signed event-date expense report. |
| Coverage / source / backlog | S60; shared X01/X11 as applicable; B-S60; Controllers/WorkerAdvancesController.cs, Views/WorkerAdvances/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ReportService.cs, Services/WorkerAdvanceService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s60-workeradvancesindex). |

## S61 — WorkerAdvances/Create

| Specification | Required design |
| --- | --- |
| Purpose | workerId prefill, active WorkerId, Date, positive two-decimal Amount, Notes, RequestKey |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent WorkerAdvances navigation; all source deep links/action destinations; direct existing route. Worker/history; advances |
| Hierarchy / layout | Worker/date; amount; notes; review |
| Main action | Record worker advance |
| Secondary / workflow navigation | Worker/history; advances |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /WorkerAdvances/Create; arguments: int? workerId. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | RequestKey; Date; Amount; WorkerId; Notes |
| Exact source field expressions | Amount, Date, Notes, RequestKey, WorkerId |
| Validation | Active worker/server rule; exact money; retained error data; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Active worker/server rule; exact money; retained error data; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No payroll deduction performed here |
| Responsive representation | Form recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record worker advance; disclosures and all secondary actions reachable without hover. |
| Preservation | workerId prefill, active WorkerId, Date, positive two-decimal Amount, Notes, RequestKey; success Index. Preserve replay and downstream payroll deductions. |
| Coverage / source / backlog | S61; shared X01/X11 as applicable; B-S61; Controllers/WorkerAdvancesController.cs, Views/WorkerAdvances/Create.cshtml, Services/ReportService.cs, Services/WorkerAdvanceService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s61-workeradvancescreate). |

## S62 — Workers/Index

| Specification | Required design |
| --- | --- |
| Purpose | q/50-page, active first |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Workers navigation; all source deep links/action destinations; direct existing route. Create/edit/details worker; payroll; advances/history |
| Hierarchy / layout | Worker identity/status/wage/advance rows with local work navigation |
| Main action | Record daily attendance |
| Secondary / workflow navigation | Create/edit/details worker; payroll; advances/history |
| Table/list/disclosures | العامل; حالة اليوم; أجر الأسبوع; سلفة حالية; الإجراءات None in page/partials. |
| Search / filters / route | /Workers/Index; arguments: string? q, int page = 1. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | q; page |
| Exact source field expressions | q |
| Validation | No workers/no match; Finance only; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | No workers/no match; Finance only; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No Employee attendance grant |
| Responsive representation | List recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Record daily attendance; disclosures and all secondary actions reachable without hover. |
| Preservation | q/50-page, active first; today attendance/weekly wage/advance balance, archived label; active-only attendance/advance row links. Roster/payroll-create/new worker/attendance/advance/payroll history links. |
| Coverage / source / backlog | S62; shared X01/X11 as applicable; B-S62; Controllers/WorkersController.cs, Views/Workers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/WorkerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s62-workersindex). |

## S63 — Workers/Details

| Specification | Required design |
| --- | --- |
| Purpose | Wage/overtime/current advances |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Workers navigation; all source deep links/action destinations; direct existing route. Edit; attendance/history; payroll/advance links |
| Hierarchy / layout | Identity/rates/start/status;12payroll31attendance30advances |
| Main action | Open existing worker-related action |
| Secondary / workflow navigation | Edit; attendance/history; payroll/advance links |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Workers/Details; arguments: int id. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Read-only worker and bounded related records |
| Exact source field expressions | No literal page fields; shared controls/POST variants remain in source register. |
| Validation | Explicit bounds; no invented full-history endpoint; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Explicit bounds; no invented full-history endpoint; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | Historical snapshots not current wage recalculation |
| Responsive representation | Detail recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Open existing worker-related action; disclosures and all secondary actions reachable without hover. |
| Preservation | Wage/overtime/current advances; last 12 payroll lines, 31 attendance records, 30 advances (bounded not full history), edit/roster/advance/correction/reversal links and reversed state. |
| Coverage / source / backlog | S63; shared X01/X11 as applicable; B-S63; Controllers/WorkersController.cs, Views/Workers/Details.cshtml, Services/WorkerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s63-workersdetails). |

## S64 — Workers/Edit

| Specification | Required design |
| --- | --- |
| Purpose | id=0 create versus edit. Name required <=160, Phone, WeeklyWage/OvertimeRate nonnegative two decimals, StartDate, Notes, IsActive, Id/OriginalRowVersion. Save Index |
| Role | Finance Admin/Owner. Finance layout role gates; never add Employee mutations. |
| Entry points | Existing parent Workers navigation; all source deep links/action destinations; direct existing route. Back to workers |
| Hierarchy / layout | Identity/contact; wage/overtime/start; notes/active |
| Main action | Save worker/create worker |
| Secondary / workflow navigation | Back to workers |
| Table/list/disclosures | No literal headers; report mode columns in report appendix. None in page/partials. |
| Search / filters / route | /Workers/Edit; arguments: int id = 0. ID may be path segment or query.; preserve query/reset/page/hash semantics. Effective report filters are specified in P entries. |
| Form field groups | Id; OriginalRowVersion; Name; Phone; WeeklyWage; OvertimeRate; StartDate; Notes; IsActive |
| Exact source field expressions | Id, IsActive, Name, Notes, OriginalRowVersion, OvertimeRate, Phone, StartDate, WeeklyWage |
| Validation | Version conflict; payroll snapshot values remain immutable; shared validation/focus rule applies, no new required field or relaxed limit. |
| Empty / loading / success / error | Version conflict; payroll snapshot values remain immutable; shared four-state rule applies; existing response/redirect remains authoritative. |
| Confirmation / corrective states | No role/account provisioning |
| Responsive representation | Master recipe; Complete labelled mobile record or stacked field groups; original evidence/actions retained. |
| Keyboard accessibility | Shared keyboard rule; visible named Save worker/create worker; disclosures and all secondary actions reachable without hover. |
| Preservation | id=0 create versus edit. Name required <=160, Phone, WeeklyWage/OvertimeRate nonnegative two decimals, StartDate, Notes, IsActive, Id/OriginalRowVersion. Save Index; refresh existing. Old payroll saved rates remain unchanged. |
| Coverage / source / backlog | S64; shared X01/X11 as applicable; B-S64; Controllers/WorkersController.cs, Views/Workers/Edit.cshtml, Services/WorkerService.cs; [exact register](../ui-ux-audit/screens-and-actions.md#s64-workersedit). |

## Report variants P01–P20

These are complete variants of S50 (P01–P14) and S49 (P15–P20), plus matching management wrappers. All are Finance. Entry: Reports mode/section links and existing module full-report links. Hierarchy: named mode/date basis → effective-filter group → full-result totals only where source supplies them → rows → page/print scope. Preserve ineffective controls and query values with a not-applicable explanation pending C decision; never silently implement filters.

### P01 — Inventory

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Inventory evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Current material stock, not date closing; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No row action; employee does not access Finance report |
| Filters and field groups | itemId,q; dates ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Material; current KG; positive batch count; weighted cost/KG; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Identity/current KG; expandable all remaining columns; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Grouping is material Name, notID; no revaluation |
| Coverage / backlog | P01, S50, X12; B-P01; exact report appendix in audit screens-and-actions. |

### P02 — Purchase

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Purchase evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Finalized purchase document date; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | from,to,partyId,q number,itemId any-line match; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Document; date; party; stage; input/output/discarded KG; total; direct cost; yield; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/date/party/total; expand industrial columns; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Keep finalized/current cancellation inclusion; no extra totals invented |
| Coverage / backlog | P02, S50, X12; B-P02; exact report appendix in audit screens-and-actions. |

### P03 — Sale

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Sale evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Finalized sale document date; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing Details action; full-filtered totals |
| Filters and field groups | from,to,partyId,q number,itemId selected-line scope; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Document; date; customer; KG; revenue; COGS; profit; margin; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/customer/revenue/profit; expand quantity/cost/margin; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Zero revenue margin unavailable; saved historicalCOGS |
| Coverage / backlog | P03, S50, X12; B-P03; exact report appendix in audit screens-and-actions. |

### P04 — Sorting

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Sorting evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Finalized sorting document date; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | from,to,partyId,q number,itemId any-line match; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Document; date; party/stage; input/output/discarded KG; total; direct cost; yield; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/date/input/output; expand cost/loss/yield; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Don't convert report into recipe/stage enforcement |
| Coverage / backlog | P04, S50, X12; B-P04; exact report appendix in audit screens-and-actions. |

### P05 — Production

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Production evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Finalized production document date; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | from,to,partyId,q number,itemId any-line match; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Document; date; party/stage; input/output/discarded KG; total; direct cost; yield; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/stage/input/output; expand remaining columns; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Preserve historical transform costing |
| Coverage / backlog | P05, S50, X12; B-P05; exact report appendix in audit screens-and-actions. |

### P06 — Waste

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Waste evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Operation dates; appended waste-sale revenue dates only; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | from,to,partyId,q; itemId ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Document; date; input KG; good output KG; sellable waste KG; discarded KG; total waste%; appended date-scoped waste-sale revenue row; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Operation/loss/sellable; expand balance and separate revenue row; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Revenue row has different filter scope; distinguish sellable output from discarded |
| Coverage / backlog | P06, S50, X12; B-P06; exact report appendix in audit screens-and-actions. |

### P07 — Expense

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Expense evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Original or reversal event date; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing Details action |
| Filters and field groups | from,to,categoryId,q description; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Date; category; description; signed amount; reference; notes; event; reason; user; UTC; treatment; allocation; operation; batch; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Date/description/signed amount/treatment; expand all14 fields; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Signed corrections in date scope; no capitalization duplication |
| Coverage / backlog | P07, S50, X12; B-P07; exact report appendix in audit screens-and-actions. |

### P08 — Balances

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Balances evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Signed ledger balance at to cutoff; from ignored; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | to,partyId,q name; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Name; party kind; signed balance; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Name/kind/balance/credit label; no missing fields; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Do not relabel as Accounts gross positive debt |
| Coverage / backlog | P08, S50, X12; B-P08; exact report appendix in audit screens-and-actions. |

### P09 — Payroll

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Payroll evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Payroll start date in range; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | from,to; workerId,status,q ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Number; start; end; status; net; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/period/status/net; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | No new worker filtering/payroll reopening |
| Coverage / backlog | P09, S50, X12; B-P09; exact report appendix in audit screens-and-actions. |

### P10 — Cheque

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Cheque evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Due date report; distinct from management ID order; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No report row action; use existing management destination |
| Filters and field groups | from,to,partyId,status; q ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Number; bank; party; direction; due; amount; status; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Number/party/due/amount/status; expand bank/direction; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Status applied after paging remains C; no implied issue-date filter |
| Coverage / backlog | P10, S50, X12; B-P10; exact report appendix in audit screens-and-actions. |

### P11 — Association

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Association evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Active installment due dates; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No report row action; management destination |
| Filters and field groups | from,to; other generic filters ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Name; period; due; amount; effective paid; status; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Name/round/due/amount; expand effective paid/status, with no new report calculation; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Payout is not receipt; exclude corrected payments in paid |
| Coverage / backlog | P11, S50, X12; B-P11; exact report appendix in audit screens-and-actions. |

### P12 — Prices

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Prices evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Monthly weighted prices to cutoff, overlapping calendar scope; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; No existing row action |
| Filters and field groups | to,itemId; from determines overlap; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Material; month; buy KG; weighted buy price; sell KG; weighted sell price; spread; buy/sell percentage changes versus previous observed month; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Material/current prices/change; expand previous observations; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Previous observed month, unlike profitability calendar month |
| Coverage / backlog | P12, S50, X12; B-P12; exact report appendix in audit screens-and-actions. |

### P13 — Attendance

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Attendance evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Attendance dates; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing Edit correction |
| Filters and field groups | from,to,workerId; q ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Worker; date; status; fraction; overtime; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Worker/date/status; expand fraction/overtime; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Locked eligibility and reason/version rules preserved |
| Coverage / backlog | P13, S50, X12; B-P13; exact report appendix in audit screens-and-actions. |

### P14 — Advance

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Advance evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Original advance dates, not correction-event dates; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing Reverse eligibility |
| Filters and field groups | from,to,workerId; q ignored; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Worker; date; original; deducted; remaining; state; correction audit; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. General-report invalid-query response remains current pending C-D06. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Worker/date/remaining/state; expand original/deducted/audit; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Any deduction/draft tie blocks reversal; original retained |
| Coverage / backlog | P14, S50, X12; B-P14; exact report appendix in audit screens-and-actions. |

### P15 — Material

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Material evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Period sold output material profitability; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing evidence links only |
| Filters and field groups | from,to,itemId,stage,supplierId,customerId,batchId; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | ItemID; stage; sold KG; revenue; average price; COGS; average cost; profit; margin; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Material/stage/revenue/profit; expand full economics; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Source filters refer ancestry; null margin distinct; totals all filtered |
| Coverage / backlog | P15, S49, X12; B-P15; exact report appendix in audit screens-and-actions. |

### P16 — Source

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Source evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Sales in period/customer; root lifetime facts/current descendant stock; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing batch trace link |
| Filters and field groups | from,to,itemId,stage,supplierId,customerId,batchId; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Root batch; origin/material; supplier; original KG/cost; current/consumed; descendant remaining; sold KG/revenue/COGS/profit; current value; state; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Root/supplier/current KG/profit; expand lifetime versus period sections; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Item/stage select outputs; estimated origins; never sum current lifetime as period movement |
| Coverage / backlog | P16, S49, X12; B-P16; exact report appendix in audit screens-and-actions. |

### P17 — Monthly

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Monthly evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Per-month commercial result and cutoff balances; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing section links only |
| Filters and field groups | from,to and supported slices; scope can suppress operating result; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Month; revenue; COGS; profit; known factory period expense; unknown signed expense; operating result; cutoff receivables/payables; net collection; completeness; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Month/profit/result-or-unavailable; expand all evidence; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Slice/customer suppress operating result; not final net profit; max100years |
| Coverage / backlog | P17, S49, X12; B-P17; exact report appendix in audit screens-and-actions. |

### P18 — Prices

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Prices evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Weighted prices with previous calendar month baseline; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing section/evidence links only |
| Filters and field groups | from,to,itemId,stage,supplierId,customerId,batchId; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Item/ID; stage; month; buy KG; weighted buy price; sell KG; weighted sell price; average COGS; gross profit/KG; buy/sell/cost changes versus previous calendar month; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Material/prices/change; expand cost/baseline; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Partial first versus full preceding month; supplier filters buy/sold origins,customer sales; opening not buy |
| Coverage / backlog | P18, S49, X12; B-P18; exact report appendix in audit screens-and-actions. |

### P19 — Valuation

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Valuation evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Receipt-date cohort of CURRENT stock; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing section/evidence links only |
| Filters and field groups | from,to,itemId,stage,supplierId,batchId; customer hidden/rejected; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Inventory group; stage; itemID; current KG; current value; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Material/stage/KG/value; expand identity; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Not historical closing; default unbounded; no customer slice |
| Coverage / backlog | P19, S49, X12; B-P19; exact report appendix in audit screens-and-actions. |

### P20 — Expenses

| Specification | Required design |
| --- | --- |
| Purpose / role / entry | Expenses evidence; Finance only; existing report mode/section and module links. |
| Information hierarchy | Signed originals/reversals by event dates, dates only; scope note above metrics/table; no decorative summary not supplied by source. |
| Main / secondary action | Apply same GET filters; existing mode/section navigation and current-page print; Existing section/evidence links only |
| Filters and field groups | from,to; reject nondate slice filters; preserve same names/type/section/page; no server filter alteration. |
| Table and list layout | Date; expenseID; category; description; operation; event; signed amount; treatment/status; complete rows, headers, source-defined totals. |
| Empty/loading/success/error | No matching evidence distinguishes unavailable data; preserve scope and reset links. No GET async spinner; filter success shows effective scope. Profitability validates/catches business errors; preserve messages and null completeness. |
| Validation / confirmation | Same query validation; no mutation or new confirmation. Row actions retain their separate screens/eligibility. |
| Responsive / keyboard | Date/description/signed amount/treatment; expand identity/operation/event; mobile all remaining fields in labelled disclosure; filters stack, logical focus and named actions; print full rendered columns. |
| Workflow / behavior | Unknown,overhead,cancelled-direct completeness gates; no assumed allocation |
| Coverage / backlog | P20, S49, X12; B-P20; exact report appendix in audit screens-and-actions. |

## Active modal specifications
### X06 Supplier and X07 Customer — invoice inline creation
Purpose/role: create active supplier/customer during purchase/sale, Finance only. Entry: existing #new-party action in S47/S52. Hierarchy: party kind/title → Name/Phone → server error → create/cancel. Primary creates via existing CreateInline POST/JSON; secondary close/back, no invoice submit. Form fields Name/Phone and antiforgery preserve exact form ownership; independent form must not nest inside invoice. Grouping cannot capture invoice RequestKey or serialize invoice lines to party endpoint.
Validation keeps server returned errors and focus; pending submit disables only dialog submit after FormData creation. Success adds/selects returned option, raises existing options-updated and retains every invoice row/value/allocation. Empty Name and duplicate/stale/network errors leave invoice intact; no auto retry/close on failure. No extra confirmation.
Desktop640px centred, mobile full width with scrollable body and44px buttons; Escape/close/focus trap and return to trigger/select. Keyboard labels, error announcement and initial Name focus. Related workflow returns to same invoice and selection. Coverage X06/X07,S47/S52; B-X06/B-X07; existing site.js JSON contract.

### X08 Association installment payment
Purpose/role: full or partial payment for exact round, Finance only. Entry: existing due/schedule/round [data-association-payment] triggers. Header names parent and round; remaining amount/due information before amount/date. Primary PayInstallment, secondary close; retain #association-payment, form/description/remaining/amount IDs and dataset id/name/period/remaining/due. Existing hidden id,requestKey,month,page and date/amount names remain; amount default/max comes from selected remaining.
Positive amount<=remaining, service validation/date rules unchanged; no invented prohibition by month summary. On shown focus amount, existing valid-submit busy and pageshow reset. Success redirects month/page/focusId; failed POST also redirects with existing Arabic error, typed amount/date/q may be lost. Proposed baseline error tells user to reopen correct round; automatic restoration is C-D16, not promised here. No new refund/settlement behavior.
Desktop560px, mobile one-column bottom buttons, trap/Escape/return focus; normal POST, never inline JSON. Summary all-association scope unaffected by search/card page. Coverage X08,S04,X09; B-X08; associations.js and existing controller/service.

## Cross-cutting unusual variants X01–X13

### X01 — Every normal page

Sidebar/subnav/logout/notifications/skip/drawer. Planned interface: shared rail/header/notification/focus shell. Preservation: Preserve routes,role visibility,inert/Escape/Tab/focus and all layout consumers. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X01.

### X02 — Account/Login

Password reveal/autocomplete/error/help. Planned interface: isolated olive credential shell. Preservation: Anonymous authentication and identity behavior. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X02.

### X03 — Six master Edit screens id=0 or existing

Create-only opening debt; edit-version; archive where implemented. Planned interface: explicit create/edit master variants. Preservation: Opening debt immutable on edit; exact field differences; unsaved stage Notes honest. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X03.

### X04 — Accounts customers/suppliers

Party kind and credit/positive-balance totals. Planned interface: party-kind tabs and signed-credit labels. Preservation: q/page/tab retention and gross versus net semantics. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X04.

### X05 — Operations?batchId=…

Available/consumed,alternate stages,children,material sale. Planned interface: selected/consumed batch panel with stage alternatives. Preservation: No enforced stage sequence or reserved-sale assumption. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X05.

### X06 — Purchases #new-party

Create via JSON and select supplier,keep invoice rows. Planned interface: inline supplier modal above. Preservation: Token/name/phone/JSON/errors/disabled/focus/options-updated. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X06.

### X07 — Sales #new-party

Create via JSON and select customer. Planned interface: inline customer modal above. Preservation: Same precise contracts; no invoice loss. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X07.

### X08 — Associations #association-payment

Nextdue/schedule/round full or partial payment. Planned interface: installment payment modal above. Preservation: id/max/default/key/month/page/date/busy/focus/error redirect. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X08.

### X09 — Expense,WorkerAdvance,AssociationPayment

Same preview,completed/block/eligible states. Planned interface: eligible/blocked/completed full-reversal evidence screen. Preservation: Original date..today,full negative amount,version/key,advance block,no COGS revaluation. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X09.

### X10 — Material/opening/payment/payroll

Disclosure/browser confirm/reason/state post. Planned interface: distinct existing cancellation/adjustment disclosures with consequences. Preservation: Keep different reversal/state contracts and linked-payment retention. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X10.

### X11 — Dynamic rows and all number inputs

Datasets/renumber/restore/Arabic errors. Planned interface: precise numeric fields and contiguous indexed row editor. Preservation: Precision before display/submit,contiguous arrays,identity/error labels,server authority. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X11.

### X12 — General/profitability reports

Current rendered page print; hidden chrome/disclosures. Planned interface: current-page print with all supplied columns/evidence. Preservation: No claim of whole report export; column/readability and expanded state. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X12.

### X13 — Home/Privacy; _AssociationManagement; scoped layout CSS

Source exists but inactive. Planned interface: inactive-source retention inventory, no reachable redesign. Preservation: Do not resurrect/count as implemented without separate decision. Entry/action/role follows containing S entries; no additional capability. Runtime verification: Verify every listed mode/trigger/state; cross-module context; keyboard/mobile/failure. Backlog B-X13.
