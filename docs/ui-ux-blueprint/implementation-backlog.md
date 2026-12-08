# Implementation backlog — approval required

## Full application implementation update — 2026-10-10

The attached master request approved application-wide implementation and superseded Task 01’s stop before Dashboard and the historical approval gates below. All 64 audited endpoints and 20 report modes now have presentation implementation; the 13 cross-cutting rows have explicit dispositions (X13 remains inactive). Source preservation and compiled browser fixtures passed; authenticated/database transaction outcomes remain unverified. See [delivery report](../ui-ux-implementation/full-redesign.md), [97-row coverage](../ui-ux-implementation/full-redesign-coverage.md) and [41 POST register](../ui-ux-implementation/full-redesign-post-register.md). Historical specifications and functional requirements below remain authoritative; no business invariant is marked runtime-pass.
Documentation only; zero tasks implemented. This is a set of bounded slices, not permission to execute them. The97 coverage tasks each own a page/mode/shared variant, with small foundation and indexed-editor subtasks. Shared-file tasks run sequentially; “independently testable” does not mean safe simultaneous edits to one Razor file.

## Sequence and ownership
1. B00 prototypes/tokens; approve visual direction.
2. Shared shell/form/number/dialog/correction foundations B-X01–B-X12; X13 retention check only.
3. Low-risk page pilots, then each S task separately; form row adapters precede invoice/transform work.
4. S49/S50 report shells, then each P mode separately on its existing renderer.
5. B98 release gate across97rows/41POST.
C-Dxx and D features are excluded from automatic dependencies. A baseline annotation may proceed without a C fix; do not bundle it.

Relevant source controllers/VM/services in the audit are read-only contracts for these A/B tasks. Editable scope is the listed view/component/style/script only unless explicitly stated (S02 presentation renderer). Do not alter schema,service calculations,route declaration,authorization or business validation. A task touching server presentation still requires approved scope. New UI labels are examples; existing Arabic validation messages remain verbatim.

## B00 — approve representative static visual prototypes and tokens
Objective: validate Industrial Olive density/learnability before integrating shared CSS.
Scope: static fixtures for Overview S27, Workbench S36, Sale S52, Attendance S14, Expense review/reversal S25/S26 and wide Expense/Source reports P07/P16 at1366/360; no application changes or network transactions.
Files: future prototype artifacts in a separate approved location; docs/ui-ux-blueprint/design-system.md is specification.
Dependencies: explicit user approval to start prototype.
Preservation: fixtures distinguish current/period,exact raw values/rounded display,null/zero,role cost visibility and destructive states.
Acceptance: visual approval recorded for color/type/density/layout and all fields/actions are representable.
Validation: keyboard walkthrough,static payload/control checklist,contrast and1366/360 snapshots; no DB.
Risk: Low. Category A/prototype.


## B-S01 — Implement the approved Login presentation for /Account/Login

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Anonymous login shell,brand then credential form then combined error. Main action prominence: Sign in. Retain all Reveal password. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S01; Views/Account/Login.cshtml, Views/Shared/_ValidationScriptsPartial.cshtml; read-only contract evidence: Controllers/AccountController.cs, Views/Account/Login.cshtml, Views/Shared/_ValidationScriptsPartial.cshtml |
| Dependencies | B-X02; visual and implementation approval; no C/D auto dependency |
| Preservation | Existing Identity login: required Email/Password, reveal toggle and autocomplete; combined invalid/locked error, success Home then non-Finance Inventory. ReturnUrl not consumed. Anonymous; token preserved.; literal source controls/destinations and server validation/messages unchanged. POST01 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S02 — Implement the approved Recovery presentation for /Account/Denied

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Approved B presentation-only exception: replace plain Content rendering with same authorized denial message and safe existing Inventory/back recovery. No policy/authentication/route change. If not approved, retain current Content and mark visual gap explicitly. |
| Screens / files | S02; Controllers/AccountController.cs, Views/Account/Denied.cshtml (proposed new renderer); read-only contract evidence: Controllers/AccountController.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Plain Arabic permission-denial Content, authenticated fallback, no layout/recovery link.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S03 — Implement the approved List presentation for /Accounts/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Customer/supplier tabs; positive-debt metrics; party rows and signed credit badges. Main action prominence: Record payment. Retain all Create customer/supplier; party details; expenses/cheques/associations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S03; Views/Accounts/Index.cshtml, Views/Shared/_AccountsNav.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/AccountsController.cs, Views/Accounts/Index.cshtml, Views/Shared/_AccountsNav.cshtml, Views/Shared/_Pagination.cshtml, Services/WorkbenchReadService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | tab customers/default or suppliers; q/50-page. Positive receivables/payables before credits, near/overdue cheque count, signed current-month expenses. Party details/create/payment; negative balance credit label. Unlike dashboard net balance.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S04 — Implement the approved Association presentation for /Associations/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: All-association due-month summary;12 cards; complete schedule/history disclosures. Main action prominence: Create association. Retain all Round payment/edit/delete; parent edit/delete; trash; report; reverse payment evidence. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S04; Views/Associations/Index.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Index.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | month current default; q/12 cards-page; focusId can add outside filter/page. All-association due-month totals/schedule, uncorrected payments, overdue overlap, next future due; each card payout turn/month/current calendar/paid-progress, installment full/partial modal, edit/delete/trash/report/payment-reversal history. Payout is informational not receipt. Search doesn't scope month totals.; literal source controls/destinations and server validation/messages unchanged. POST08 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S05 — Implement the approved Form presentation for /Associations/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/start; monthly amount; duration/turn/day; review. Main action prominence: Create association. Retain all Back to associations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S05; Views/Associations/Create.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Create.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Date,Name,Amount positive two decimals,Months1..120,PayoutTurn1..Months,PaymentDay1..31; monthly dues clamp last day; no payout collection. RequestKey exists VM but not form/service replay.; literal source controls/destinations and server validation/messages unchanged. POST03 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S06 — Implement the approved Form presentation for /Associations/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity; schedule defaults; protected-payment-history explanation; change review. Main action prominence: Save association changes. Retain all Back to focused association. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S06; Views/Associations/Edit.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Edit.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Id/Version,Name<=160,MonthlyAmount,PaymentDay,Start,Months,PayoutTurn,ApplyToUnpaid. Only rounds with Payments.Count=0 can receive defaults/shrink-to-trash (even reversed payment history protects). Added duration creates missing new periods; deleted periods not silently recreated; save focusId.; literal source controls/destinations and server validation/messages unchanged. POST04 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S07 — Implement the approved Form presentation for /Associations/EditInstallment

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Fixed parent/round; effective paid; amount/date; review. Main action prominence: Save this round. Retain all Back to focused association. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S07; Views/Associations/EditInstallment.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/EditInstallment.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Id/Version,positive Amount>=uncorrected paid,DueDate; fixed association/period shown. Changes only this round; save focusId; original payments retained.; literal source controls/destinations and server validation/messages unchanged. POST05 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S08 — Implement the approved Correction presentation for /Associations/Delete

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Parent identity; original amount/paid; soft-delete consequence; confirmation. Main action prominence: Move association to trash. Retain all Cancel/back; refresh preview. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S08; Views/Associations/Delete.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Delete.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Whole-association Delete preview amount/paid, Id/IsInstallment=false/Version/Confirmed; POST ConfirmDelete; browser+server confirmation, refresh/cancel. Soft delete hides active summaries/alerts/payments; not refund.; literal source controls/destinations and server validation/messages unchanged. POST06 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S09 — Implement the approved Correction presentation for /Associations/DeleteInstallment

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Round identity; amount/paid; scoped soft deletion. Main action prominence: Move this round to trash. Retain all Cancel/back; refresh preview. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S09; Views/Associations/Delete.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Delete.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Shared Delete template with IsInstallment=true, amount/paid/Version/Confirmed. POST ConfirmDelete, recoverable only this round; other periods unchanged.; literal source controls/destinations and server validation/messages unchanged. POST06 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S10 — Implement the approved Recovery presentation for /Associations/Trash

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Separate deleted parents and deleted rounds of active parents; full prior payment evidence. Main action prominence: Restore selected record. Retain all Back to associations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S10; Views/Associations/Trash.cshtml; read-only contract evidence: Controllers/AssociationsController.cs, Views/Associations/Trash.cshtml, Services/AssociationReadService.cs, Services/AssociationService.cs |
| Dependencies | B-X01, B-X11, B-X08; visual and implementation approval; no C/D auto dependency |
| Preservation | Unpaginated deleted associations and individually deleted rounds under active associations; empty states, Restore id/optional installmentOnly. Whole restore doesn't restore separately deleted rounds; round restore needs active parent and period within Months.; literal source controls/destinations and server validation/messages unchanged. POST07 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S11 — Implement the approved Report presentation for /Attendance/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Attendance history table with worker/date/status/fraction/overtime and Edit. Main action prominence: Open daily attendance. Retain all Single record; full report; row correction. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S11; Views/Attendance/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/AttendanceController.cs, Views/Attendance/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/AttendanceService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | 50/page report wrapper with Create single/full report and row Edit correction/history. from/to date supported via query, no inline filters.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S12 — Implement the approved Form presentation for /Attendance/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Worker/date; status radio; conditional fraction; overtime/notes. Main action prominence: Record single attendance. Retain all Daily roster; history. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S12; Views/Attendance/Create.cshtml; read-only contract evidence: Controllers/AttendanceController.cs, Views/Attendance/Create.cshtml, Services/AttendanceService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Legacy single-record route still active: Date, active WorkerId after start date, AttendanceStatus, fraction, overtime, notes. Duplicate date/payroll locks enforced. Present=1 absent=0 partial strictly 0..1, three decimals; overtime 0..24 three decimals. RequestKey VM unused by Atomic service.; literal source controls/destinations and server validation/messages unchanged. POST10 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S13 — Implement the approved Correction presentation for /Attendance/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Immutable worker/date; original/current values; correction fields; latest50 audit. Main action prominence: Save attendance correction. Retain all Worker/draft payroll/history links. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S13; Views/Attendance/Edit.cshtml; read-only contract evidence: Controllers/AttendanceController.cs, Views/Attendance/Edit.cshtml, Services/AttendanceService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Worker/date immutable. Status, fraction/overtime/notes/reason, OriginalRowVersion, RequestKey. Locked payroll read-only; draft rates and recalculation links; latest 50 before/after corrections with user/UTC/payroll changes. Snapshot rates retained, stale/no-op/negative-net correction rejected.; literal source controls/destinations and server validation/messages unchanged. POST09 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S14 — Implement the approved Attendance presentation for /Attendance/Day

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Date/eligibility; editable worker rows; separately recorded/locked; completeness review. Main action prominence: Save entire daily roster. Retain all All present; change date; history; single entry. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S14; Views/Attendance/Day.cshtml; read-only contract evidence: Controllers/AttendanceController.cs, Views/Attendance/Day.cshtml, Services/AttendanceService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11, B-X11a; visual and implementation approval; no C/D auto dependency |
| Preservation | date GET; atomic indexed Rows WorkerId/nullable required Status/OvertimeHours/DayFraction/Notes, all-present button. Exact eligible unrecorded worker set required; recorded and finalized/paid locked workers shown separately; no partial save. Errors retain rows and reload context.; literal source controls/destinations and server validation/messages unchanged. POST11 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S15 — Implement the approved Cheque presentation for /Cheques/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Management basis; pending status/actions;50 rows; expandable evidence. Main action prominence: Create cheque. Retain all Pending transitions; full due-date report; focus/hash disclosures. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S15; Views/Cheques/Index.cshtml, Views/Cheques/_ChequeManagement.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ChequesController.cs, Views/Cheques/Index.cshtml, Views/Cheques/_ChequeManagement.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ChequeService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | 50 management rows by descending ID ignore from/to; focusId can insert extra record; hash opens details. Pending-only ChangeStatus Cashed/Returned/Cancelled. Separate report uses due-date filtering/order. Cashed creates once-only settlement today, pending does not change debt.; literal source controls/destinations and server validation/messages unchanged. POST13 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S16 — Implement the approved Form presentation for /Cheques/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Party/amount; issue/due; bank/reference; review. Main action prominence: Record cheque. Retain all Party accounts; management. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S16; Views/Cheques/Create.cshtml; read-only contract evidence: Controllers/ChequesController.cs, Views/Cheques/Create.cshtml, Services/ChequeService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Date, Amount positive two decimals, active PartyId determines direction, Reference cheque number, Bank, DueDate>=Date, Notes. RequestKey exists in VM but not posted or used for replay; no invoice-link field.; literal source controls/destinations and server validation/messages unchanged. POST12 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S17 — Implement the approved List presentation for /Customers/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Customer list name/contact/balance with textual credit. Main action prominence: Create customer. Retain all Edit/detail; accounts tab. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S17; Views/Customers/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/CustomersController.cs, Views/Customers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/CustomerService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S18 — Implement the approved Master presentation for /Customers/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/contact; create-only opening debt/date; notes; edit active state. Main action prominence: Save customer/create customer. Retain all Back/list/account. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S18; Views/Customers/Edit.cshtml; read-only contract evidence: Controllers/CustomersController.cs, Views/Customers/Edit.cshtml, Services/CustomerService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh.; literal source controls/destinations and server validation/messages unchanged. POST15 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S19 — Implement the approved Party presentation for /Customers/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Signed account summary;8 recent events; full running ledger/invoice/payment disclosures. Main action prominence: Record customer payment. Retain all Edit; invoice/detail links; full ledger; cancel eligible payment. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S19; Views/Customers/Details.cshtml, Views/Shared/_PartyAccount.cshtml; read-only contract evidence: Controllers/CustomersController.cs, Views/Customers/Details.cshtml, Views/Shared/_PartyAccount.cshtml, Services/CustomerService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected.; literal source controls/destinations and server validation/messages unchanged. POST24 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S20 — Implement the approved List presentation for /ExpenseCategories/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Name rows; current state column labelled not applicable. Main action prominence: Create category. Retain all Edit; back to catalogs. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S20; Views/ExpenseCategories/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ExpenseCategoriesController.cs, Views/ExpenseCategories/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ExpenseCategoryService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Name q/50-page; new Edit id=0 and row edit. State column shows dash because entity has no active/archive state; no archive action.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S21 — Implement the approved Master presentation for /ExpenseCategories/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Create/edit identity only, compact name form. Main action prominence: Save category. Retain all Back to categories. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S21; Views/ExpenseCategories/Edit.cshtml; read-only contract evidence: Controllers/ExpenseCategoriesController.cs, Views/ExpenseCategories/Edit.cshtml, Services/ExpenseCategoryService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | Create/edit Name,Id only; unused VM IsActive/Notes are not exposed/saved; Name required and VM limit160, entity has no explicit MaxLength. Save Index.; literal source controls/destinations and server validation/messages unchanged. POST16 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S22 — Implement the approved Report presentation for /Expenses/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Signed original/correction event table; treatment/allocation evidence. Main action prominence: Record expense. Retain all Full report; Details; review/reverse through evidence. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S22; Views/Expenses/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ExpensesController.cs, Views/Expenses/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | 50/page signed original/reversal-event report, treatment/evidence columns, create/full report link, row Details/review/reverse. Dates apply to each event date.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S23 — Implement the approved Form presentation for /Expenses/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/amount/date; treatment; direct-only existing operation/batch evidence; review. Main action prominence: Record expense. Retain all Category catalog; back to expenses. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S23; Views/Expenses/Create.cshtml, Views/Expenses/_TreatmentFields.cshtml; read-only contract evidence: Controllers/ExpensesController.cs, Views/Expenses/Create.cshtml, Views/Expenses/_TreatmentFields.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Category, Amount, Date, Name<=500, Notes<=2000, Method noncheque, Reference, RequestKey, explicit AccountingTreatment. Direct-only operation/batch/confirmation toggled and filtered by inline script. Direct cost already included in operation; unique normalized reference <=100, optional related batch, amount within undocumented DirectCost. Shared overhead stays unallocated; period does not change stock.; literal source controls/destinations and server validation/messages unchanged. POST17 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S24 — Implement the approved Detail presentation for /Expenses/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Expense identity/value; treatment/allocation; source links; user/UTC; correction history. Main action prominence: Review unknown expense if eligible. Retain all Financial reverse; operation/batch; back to expenses. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S24; Views/Expenses/Details.cshtml; read-only contract evidence: Controllers/ExpensesController.cs, Views/Expenses/Details.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Original/category/date/amount/reference/notes/treatment/allocation status, operation/batch links, user/UTC and reviewed/corrected evidence. Unknown active gets Review; uncorrected gets financial reversal. No original amount/date edit.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S25 — Implement the approved Correction presentation for /Expenses/Review

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Immutable expense; treatment/evidence; reason; audit review. Main action prominence: Save expense treatment review. Retain all Back to expense details. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S25; Views/Expenses/Review.cshtml, Views/Expenses/_TreatmentFields.cshtml; read-only contract evidence: Controllers/ExpensesController.cs, Views/Expenses/Review.cshtml, Views/Expenses/_TreatmentFields.cshtml, Services/ExpenseClassificationService.cs, Services/ExpenseService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Unknown active unreversed only; GET redirects ineligible to Details. Id/Version/RequestKey/treatment fields/Reason<=1000; separate audited review preserves original and does not increase inventory.; literal source controls/destinations and server validation/messages unchanged. POST18 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S26 — Implement the approved Correction presentation for /FinancialCorrections/Reverse

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Original identity/full amount; eligibility/completed/block panel; effective date/reason. Main action prominence: Post full financial reversal. Retain all Original expense/advance/association; cancel/back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S26; Views/FinancialCorrections/Reverse.cshtml; read-only contract evidence: Controllers/FinancialCorrectionsController.cs, Views/FinancialCorrections/Reverse.cshtml, Services/FinancialCorrectionService.cs |
| Dependencies | B-X01, B-X11, B-X09; visual and implementation approval; no C/D auto dependency |
| Preservation | kind Expense/WorkerAdvance/AssociationPayment, id. Completed evidence or blocking reason or full-reversal form Date/Reason<=1000/Version/RequestKey. Date original..today; negative full correction retains original. Advance deduction/draft ties block reversal. Expense reversal does not revalue operation/COGS.; literal source controls/destinations and server validation/messages unchanged. POST19 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S27 — Implement the approved Dashboard presentation for /Home/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Compact current-vs-period labels; five actions; stock/debt; due evidence; activity. Main action prominence: Existing five daily quick actions. Retain all Period controls; stock/debt/activity/due links; payroll/operations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S27; Views/Home/Index.cshtml, Views/Shared/_Icon.cshtml; read-only contract evidence: Controllers/HomeController.cs, Views/Home/Index.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Today/7 days/current month/custom from/to. Five quick actions: purchase, operations, sale, expense, payment. Top five current stock/top three positive debts; eight recent activity; near/overdue cheque and installment focusId/hash links; expandable operations/payroll. Date filters do not time-travel current balances. Non-Finance redirects Inventory.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S28 — Implement the approved Recovery presentation for /Home/Error

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Arabic recovery text; request ID isolated LTR. Main action prominence: Return to authorized home. Retain all Request ID support evidence. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S28; Views/Shared/Error.cshtml, Views/Shared/_Icon.cshtml; read-only contract evidence: Controllers/HomeController.cs, Views/Shared/Error.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Anonymous error/request ID and Home recovery. Preserve advice to verify outcome before repost; no custom not-found page found.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S29 — Implement the approved Form presentation for /Inventory/Opening

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Material/stage/date; historical quantity/total cost; unit cost preview; review. Main action prominence: Post opening stock. Retain all Back to inventory. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S29; Views/Inventory/Opening.cshtml; read-only contract evidence: Controllers/InventoryController.cs, Views/Inventory/Opening.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Finance: active material search, separate matching Stage, Date, Quantity, HistoricalCost, Notes, RequestKey. Live derived unit cost. Positive three-decimal KG, two-decimal nonnegative historical total <=999999999, Notes<=2000; total authoritative; no supplier/debt/payment.; literal source controls/destinations and server validation/messages unchanged. POST20 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S30 — Implement the approved Detail presentation for /Inventory/OpeningDetails

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Original opening totals/batch; status/movements; reversal disclosure. Main action prominence: Reverse opening if eligible. Retain all Batch trace; inventory. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S30; Views/Inventory/OpeningDetails.cshtml; read-only contract evidence: Controllers/InventoryController.cs, Views/Inventory/OpeningDetails.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Original/cancelled audit user/UTC, batch and continue links; finalized-only ReverseOpening reason/browser checkbox. Any subsequent movement blocks reversal even if reversed later; retain original receipt/cost.; literal source controls/destinations and server validation/messages unchanged. POST21 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S31 — Implement the approved Inventory presentation for /Inventory/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Current KG/lot/stage; consumed included; Finance-only costs/actions. Main action prominence: Open batch details. Retain all Finance opening stock; search/reset/page; operations links where authorized. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S31; Views/Inventory/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/InventoryController.cs, Views/Inventory/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Authenticated all batches including consumed. q batch/material; controller/deep-link itemId has no picker and search form drops it. 50/page. Finance-only remaining cost/opening. No explicit empty row.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S32 — Implement the approved Trace presentation for /Inventory/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/current KG; value Finance only; origin proportions; receipts/consumption/children. Main action prominence: Follow existing source/child/document link. Retain all Inventory; authorized operation/opening links. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S32; Views/Inventory/Details.cshtml; read-only contract evidence: Controllers/InventoryController.cs, Views/Inventory/Details.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/OpeningInventoryService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Authenticated original/current KG, sources/current proportional shares, parents/children/descendants/downstream sales and signed reversal movements in disclosure. Finance-only cost/source-document/sale-detail/operation links. Saved ancestry is estimated, not measured; preserve disclaimers.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S33 — Implement the approved List presentation for /Items/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Name/code/category/stage/status rows. Main action prominence: Create material. Retain all Edit; catalogs. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S33; Views/Items/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ItemsController.cs, Views/Items/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ItemService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S34 — Implement the approved Master presentation for /Items/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/code; category/stage; notes/active; create/edit title. Main action prominence: Save material. Retain all Back to materials. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S34; Views/Items/Edit.cshtml; read-only contract evidence: Controllers/ItemsController.cs, Views/Items/Edit.cshtml, Services/ItemService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | Create/edit Name required<=160,Code required<=40 unique,Category,Stage,Notes,IsActive,Id/OriginalRowVersion. Stage cannot change after any document line; save Index/refresh.; literal source controls/destinations and server validation/messages unchanged. POST22 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S35 — Implement the approved Directory presentation for /More/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Compact named settings groups; all More destinations retained. Main action prominence: Open catalog destination. Retain all Existing inventory/report links. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S35; Views/More/Index.cshtml; read-only contract evidence: Controllers/MoreController.cs, Views/More/Index.cshtml |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Cards to Items, ProductionStages, ExpenseCategories, Reports, Inventory; Finance only.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Low; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S36 — Implement the approved Workbench presentation for /Operations/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Grouped stage columns on desktop; selected batch identity/actions;30 groups; child evidence. Main action prominence: Open selected batch task. Retain all Stage alternatives; children; sorting/production/sale/history. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S36; Views/Operations/Index.cshtml, Views/Shared/_Icon.cshtml; read-only contract evidence: Controllers/OperationsController.cs, Views/Operations/Index.cshtml, Views/Shared/_Icon.cshtml, Services/WorkbenchReadService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | q batch/item/origin supplier; 30/page grouped by MaterialStage with page-local counts. batchId selected even consumed; origins/children and alternate sorting/manufacturing/merge links. Mixed suggests sorting, SortedRaw/Crushed suggests configurable stage by Arabic name, others sale. Sale passes itemId not batch allocation/reservation. Suggestions are not enforced process rules.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S37 — Implement the approved Form presentation for /Payments/Pay

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Party and optional invoice; separate ledger/remainder; amount/method/date; review. Main action prominence: Record payment. Retain all Party details; linked invoice details; cancel/back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S37; Views/Payments/Pay.cshtml; read-only contract evidence: Controllers/PaymentsController.cs, Views/Payments/Pay.cshtml, Services/LedgerService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | partyId/documentId context: linked invoice hides party select, otherwise active-party searchable select. Amount>0 two decimals, Date, noncheque Method, optional Reference/Notes, RequestKey. Linked party/date/finalized document validated; standalone payment can create credit. Success party account.; literal source controls/destinations and server validation/messages unchanged. POST23 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S38 — Implement the approved List presentation for /Payroll/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: 50 payroll rows status/period/net/action. Main action prominence: Create payroll period. Retain all Details; attendance; workers. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S38; Views/Payroll/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/PayrollController.cs, Views/Payroll/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/PayrollService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | 50/page number/start/end/state/net list, create/details; no date filter or explicit empty content; old weekly and new period records coexist.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S39 — Implement the approved Form presentation for /Payroll/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Inclusive period; recorded-days prerequisite; fixed divisor explanation; review. Main action prominence: Create payroll draft. Retain all Attendance/history; payroll list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S39; Views/Payroll/Create.cshtml; read-only contract evidence: Controllers/PayrollController.cs, Views/Payroll/Create.cshtml, Services/PayrollService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Inclusive Date/EndDate with hidden WorkingDays=6; nonoverlap and workers required. Calls GeneratePeriod, not legacy Generate. Daily weekly wage/6. Every unrecorded date including rest counts absent; preemployment excluded; draft first.; literal source controls/destinations and server validation/messages unchanged. POST25 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S40 — Implement the approved Payroll presentation for /Payroll/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Period/state; per-worker snapshot calculation/advances/net; draft adjustment; finalize/pay panels. Main action prominence: Finalize draft or mark finalized paid. Retain all Adjust draft with reason; worker/attendance links; list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S40; Views/Payroll/Details.cshtml; read-only contract evidence: Controllers/PayrollController.cs, Views/Payroll/Details.cshtml, Services/PayrollService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Common basic/absence/overtime/advance/adjustment/net columns; period-only attendance counts/unrecorded absence/day fraction/daily wage. Draft signed amount/reason adjustments, then FinalizePayroll; Finalized MarkPaid; Paid read-only. Distinct expected-state actions, advance deductions finalize atomically; final records do not recalculate.; literal source controls/destinations and server validation/messages unchanged. POST26,POST27,POST28 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S41 — Implement the approved List presentation for /Production/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Finalized production rows date/stage/KG/directcost/details. Main action prominence: Create production. Retain all Details; operations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S41; Views/Production/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ProductionController.cs, Views/Production/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S42 — Implement the approved Transform presentation for /Production/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Active stage/date; batch inputs; outputs/sellable waste; discarded loss; direct cost; reconciliation. Main action prominence: Post production. Retain all Add/remove input/output/waste; batch/operation back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S42; Views/Production/Create.cshtml; read-only contract evidence: Controllers/ProductionController.cs, Views/Production/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs |
| Dependencies | B-X01, B-X11, B-X11c; visual and implementation approval; no C/D auto dependency |
| Preservation | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. ProductionStageId active required; stageId prefill. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage.; literal source controls/destinations and server validation/messages unchanged. POST29 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S43 — Implement the approved Detail presentation for /Production/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Historical input/output/cost reconciliation; child links; status; cancel disclosure. Main action prominence: Existing eligible production cancellation. Retain all Input/output/source links; payment evidence if present; list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S43; Views/Production/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml; read-only contract evidence: Controllers/ProductionController.cs, Views/Production/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/ProductionService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained.; literal source controls/destinations and server validation/messages unchanged. POST30 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S44 — Implement the approved List presentation for /ProductionStages/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Name/status rows; note persistence caveat in edit. Main action prominence: Create stage. Retain all Edit; catalogs. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S44; Views/ProductionStages/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ProductionStagesController.cs, Views/ProductionStages/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/ProductionStageService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S45 — Implement the approved Master presentation for /ProductionStages/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Name/active; existing notes with nonpersistence warning. Main action prominence: Save stage. Retain all Back to stages. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S45; Views/ProductionStages/Edit.cshtml; read-only contract evidence: Controllers/ProductionStagesController.cs, Views/ProductionStages/Edit.cshtml, Services/ProductionStageService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | Create/edit Name,IsActive,Notes,Id. Notes binds but entity has no Notes and service ignores it. Name VM<=160 versus model<=100. No posted version token. Save Index.; literal source controls/destinations and server validation/messages unchanged. POST31 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S46 — Implement the approved List presentation for /Purchases/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Supplier/date/number/amount/status rows. Main action prominence: Create purchase. Retain all Details; opening stock link. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S46; Views/Purchases/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/PurchasesController.cs, Views/Purchases/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S47 — Implement the approved Invoice presentation for /Purchases/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Supplier/date; item lines; total/initial paid/method; final review. Main action prominence: Post purchase. Retain all Inline supplier; add/remove lines; cancel/back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S47; Views/Purchases/Create.cshtml; read-only contract evidence: Controllers/PurchasesController.cs, Views/Purchases/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs |
| Dependencies | B-X01, B-X11, B-X06, B-X11b; visual and implementation approval; no C/D auto dependency |
| Preservation | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. Each line creates source lot/origin and supplier debt.; literal source controls/destinations and server validation/messages unchanged. POST32,POST38 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S48 — Implement the approved Detail presentation for /Purchases/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Invoice/status; line KG/prices; total/settlements/remainder; sources; cancel. Main action prominence: Pay linked purchase if existing eligible link. Retain all Supplier ledger; batches; cancel; list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S48; Views/Purchases/Details.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_DocumentCancellation.cshtml; read-only contract evidence: Controllers/PurchasesController.cs, Views/Purchases/Details.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/PurchaseService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Source/output batch trace/continue links.; literal source controls/destinations and server validation/messages unchanged. POST33 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S49 — Implement the approved Report presentation for /Reports/Profitability

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Section title/date basis; applicable filter groups; full-result totals/completeness; table. Main action prominence: Apply profitability filters. Retain all Section modes; print current page; evidence links. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S49; Views/Reports/Profitability.cshtml; read-only contract evidence: Controllers/ReportsController.cs, Views/Reports/Profitability.cshtml, Services/BusinessException.cs, Services/ProfitabilityReportService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Six sections with validated section/dates/IDs/stage/page and evidence. Dates default month/today except valuation unbounded. Filter variants, totals all matching rows, 50/page with RowCount, current-page print, Source batch links, unavailable results explicit. Section switches retain dates only; no final historical/net-profit close.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S50 — Implement the approved Report presentation for /Reports/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Mode title; effective/ignored scope note; totals where existing; rows. Main action prominence: Apply general report filters. Retain all Fourteen type modes; print current page; existing row actions. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S50; Views/Reports/Index.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/ReportsController.cs, Views/Reports/Index.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/BusinessException.cs, Services/ProfitabilityReportService.cs, Services/ReportService.cs |
| Dependencies | B-X01, B-X11, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Fourteen type modes; all filters always visible: from/to, itemId, partyId, workerId, categoryId,status,q,page. Mode-specific effective filters documented separately. 50/page, print current DOM, inventory trace link, sale totals all matching lines, selective row actions. Invalid general filters lack controller ModelState handling.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S51 — Implement the approved List presentation for /Sales/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Customer/date/number/revenue/status rows. Main action prominence: Create sale. Retain all Details; operations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S51; Views/Sales/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/SalesController.cs, Views/Sales/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S52 — Implement the approved Invoice presentation for /Sales/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Customer/date; item rows with manual allocation disclosure; total/initial paid; review. Main action prominence: Post sale. Retain all Inline customer; add/remove lines/allocations; back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S52; Views/Sales/Create.cshtml; read-only contract evidence: Controllers/SalesController.cs, Views/Sales/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs |
| Dependencies | B-X01, B-X11, B-X07, B-X11d; visual and implementation approval; no C/D auto dependency |
| Preservation | Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. FIFO by eligible batch date/ID default; optional per-line Allocations exact sum/no duplicate batch/item/date/availability validation; itemId prefill selects material only.; literal source controls/destinations and server validation/messages unchanged. POST14,POST34 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S53 — Implement the approved Detail presentation for /Sales/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Revenue/payment; saved COGS/profit/margin; allocations/source estimates; status/cancel. Main action prominence: Pay linked sale if existing eligible link. Retain all Customer ledger; batches/origin; cancel; list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S53; Views/Sales/Details.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Sales/_SaleSources.cshtml, Views/Shared/_DocumentCancellation.cshtml; read-only contract evidence: Controllers/SalesController.cs, Views/Sales/Details.cshtml, Views/Shared/_SaleCostSummary.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Sales/_SaleSources.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SalesService.cs, Services/SalesTraceabilityService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Historical COGS/gross profit/margin; saved allocations/unit cost/source disclosure, zero-revenue dash; cancelled original values labelled audit.; literal source controls/destinations and server validation/messages unchanged. POST35 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S54 — Implement the approved List presentation for /Sorting/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Finalized sorting date/KG/directcost/status rows. Main action prominence: Create sorting. Retain all Details; operations. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S54; Views/Sorting/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/SortingController.cs, Views/Sorting/Index.cshtml, Views/Shared/_DocumentList.cshtml, Views/Shared/_Pagination.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S55 — Implement the approved Transform presentation for /Sorting/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Same processing editor without required production stage. Main action prominence: Post sorting. Retain all Add/remove input/output/waste; batch/back. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S55; Views/Sorting/Create.cshtml; read-only contract evidence: Controllers/SortingController.cs, Views/Sorting/Create.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs |
| Dependencies | B-X01, B-X11, B-X11c; visual and implementation approval; no C/D auto dependency |
| Preservation | Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. stageId accepted GET but unused. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage.; literal source controls/destinations and server validation/messages unchanged. POST36 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S56 — Implement the approved Detail presentation for /Sorting/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Historical reconciliation; cost/outputs; evidence; cancel disclosure. Main action prominence: Existing eligible sorting cancellation. Retain all Sources/input/output/children; list. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S56; Views/Sorting/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml; read-only contract evidence: Controllers/SortingController.cs, Views/Sorting/Details.cshtml, Views/Shared/_BatchOutputs.cshtml, Views/Shared/_TransformationCosts.cshtml, Views/Shared/_DocumentLines.cshtml, Views/Shared/_DocumentCancellation.cshtml, Services/CancellationService.cs, Services/DocumentReadService.cs, Services/SortingService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained.; literal source controls/destinations and server validation/messages unchanged. POST37 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S57 — Implement the approved List presentation for /Suppliers/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Supplier/contact/signed balance rows. Main action prominence: Create supplier. Retain all Edit/detail; accounts tab. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S57; Views/Suppliers/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/SuppliersController.cs, Views/Suppliers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/SupplierService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows always active; no archive implemented.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S58 — Implement the approved Master presentation for /Suppliers/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/contact; create-only debt/date; notes; edit active. Main action prominence: Save supplier/create supplier. Retain all Back/list/account. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S58; Views/Suppliers/Edit.cshtml; read-only contract evidence: Controllers/SuppliersController.cs, Views/Suppliers/Edit.cshtml, Services/SupplierService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh.; literal source controls/destinations and server validation/messages unchanged. POST39 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S59 — Implement the approved Party presentation for /Suppliers/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Signed account;8 recent; full running ledger/invoices/payments. Main action prominence: Record supplier payment. Retain all Edit; invoice/batch links; full ledger; cancel eligible payment. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S59; Views/Suppliers/Details.cshtml, Views/Shared/_PartyAccount.cshtml; read-only contract evidence: Controllers/SuppliersController.cs, Views/Suppliers/Details.cshtml, Views/Shared/_PartyAccount.cshtml, Services/SupplierService.cs |
| Dependencies | B-X01, B-X11, B-X10; visual and implementation approval; no C/D auto dependency |
| Preservation | Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected.; literal source controls/destinations and server validation/messages unchanged. POST24 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S60 — Implement the approved Report presentation for /WorkerAdvances/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Original advances plus deduction/remaining/correction evidence. Main action prominence: Record advance. Retain all Full report; eligible financial reversal. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S60; Views/WorkerAdvances/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/WorkerAdvancesController.cs, Views/WorkerAdvances/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml, Services/ReportService.cs, Services/WorkerAdvanceService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | 50/page original date/amount/deducted/remaining/status and correction audit report; create/full report/reversal row links. Corrected remaining zero; not a signed event-date expense report.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S61 — Implement the approved Form presentation for /WorkerAdvances/Create

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Worker/date; amount; notes; review. Main action prominence: Record worker advance. Retain all Worker/history; advances. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S61; Views/WorkerAdvances/Create.cshtml; read-only contract evidence: Controllers/WorkerAdvancesController.cs, Views/WorkerAdvances/Create.cshtml, Services/ReportService.cs, Services/WorkerAdvanceService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | workerId prefill, active WorkerId, Date, positive two-decimal Amount, Notes, RequestKey; success Index. Preserve replay and downstream payroll deductions.; literal source controls/destinations and server validation/messages unchanged. POST40 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S62 — Implement the approved List presentation for /Workers/Index

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Worker identity/status/wage/advance rows with local work navigation. Main action prominence: Record daily attendance. Retain all Create/edit/details worker; payroll; advances/history. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S62; Views/Workers/Index.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: Controllers/WorkersController.cs, Views/Workers/Index.cshtml, Views/Shared/_Pagination.cshtml, Services/WorkerService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | q/50-page, active first; today attendance/weekly wage/advance balance, archived label; active-only attendance/advance row links. Roster/payroll-create/new worker/attendance/advance/payroll history links.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Medium; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S63 — Implement the approved Detail presentation for /Workers/Details

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/rates/start/status;12payroll31attendance30advances. Main action prominence: Open existing worker-related action. Retain all Edit; attendance/history; payroll/advance links. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S63; Views/Workers/Details.cshtml; read-only contract evidence: Controllers/WorkersController.cs, Views/Workers/Details.cshtml, Services/WorkerService.cs |
| Dependencies | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| Preservation | Wage/overtime/current advances; last 12 payroll lines, 31 attendance records, 30 advances (bounded not full history), edit/roster/advance/correction/reversal links and reversed state.; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-S64 — Implement the approved Master presentation for /Workers/Edit

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only this page renderer: Identity/contact; wage/overtime/start; notes/active. Main action prominence: Save worker/create worker. Retain all Back to workers. Shared components are dependencies, not a license to change other pages. |
| Screens / files | S64; Views/Workers/Edit.cshtml; read-only contract evidence: Controllers/WorkersController.cs, Views/Workers/Edit.cshtml, Services/WorkerService.cs |
| Dependencies | B-X01, B-X11, B-X03; visual and implementation approval; no C/D auto dependency |
| Preservation | id=0 create versus edit. Name required <=160, Phone, WeeklyWage/OvertimeRate nonnegative two decimals, StartDate, Notes, IsActive, Id/OriginalRowVersion. Save Index; refresh existing. Old payroll saved rates remain unchanged.; literal source controls/destinations and server validation/messages unchanged. POST41 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P01 — Implement the approved P01 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Inventory mode-specific header/scope/filter presentation/row representation: Material; current KG; positive batch count; weighted cost/KG. No report service edit; same effective/ignored filters itemId,q; dates ignored. |
| Screens / files | P01; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Current material stock, not date closing; Grouping is material Name, notID; no revaluation; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P02 — Implement the approved P02 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Purchase mode-specific header/scope/filter presentation/row representation: Document; date; party; stage; input/output/discarded KG; total; direct cost; yield. No report service edit; same effective/ignored filters from,to,partyId,q number,itemId any-line match. |
| Screens / files | P02; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Finalized purchase document date; Keep finalized/current cancellation inclusion; no extra totals invented; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P03 — Implement the approved P03 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Sale mode-specific header/scope/filter presentation/row representation: Document; date; customer; KG; revenue; COGS; profit; margin. No report service edit; same effective/ignored filters from,to,partyId,q number,itemId selected-line scope. |
| Screens / files | P03; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Finalized sale document date; Zero revenue margin unavailable; saved historicalCOGS; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P04 — Implement the approved P04 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Sorting mode-specific header/scope/filter presentation/row representation: Document; date; party/stage; input/output/discarded KG; total; direct cost; yield. No report service edit; same effective/ignored filters from,to,partyId,q number,itemId any-line match. |
| Screens / files | P04; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Finalized sorting document date; Don't convert report into recipe/stage enforcement; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P05 — Implement the approved P05 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Production mode-specific header/scope/filter presentation/row representation: Document; date; party/stage; input/output/discarded KG; total; direct cost; yield. No report service edit; same effective/ignored filters from,to,partyId,q number,itemId any-line match. |
| Screens / files | P05; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Finalized production document date; Preserve historical transform costing; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P06 — Implement the approved P06 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Waste mode-specific header/scope/filter presentation/row representation: Document; date; input KG; good output KG; sellable waste KG; discarded KG; total waste%; appended date-scoped waste-sale revenue row. No report service edit; same effective/ignored filters from,to,partyId,q; itemId ignored. |
| Screens / files | P06; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Operation dates; appended waste-sale revenue dates only; Revenue row has different filter scope; distinguish sellable output from discarded; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P07 — Implement the approved P07 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Expense mode-specific header/scope/filter presentation/row representation: Date; category; description; signed amount; reference; notes; event; reason; user; UTC; treatment; allocation; operation; batch. No report service edit; same effective/ignored filters from,to,categoryId,q description. |
| Screens / files | P07; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Original or reversal event date; Signed corrections in date scope; no capitalization duplication; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P08 — Implement the approved P08 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Balances mode-specific header/scope/filter presentation/row representation: Name; party kind; signed balance. No report service edit; same effective/ignored filters to,partyId,q name. |
| Screens / files | P08; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Signed ledger balance at to cutoff; from ignored; Do not relabel as Accounts gross positive debt; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P09 — Implement the approved P09 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Payroll mode-specific header/scope/filter presentation/row representation: Number; start; end; status; net. No report service edit; same effective/ignored filters from,to; workerId,status,q ignored. |
| Screens / files | P09; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Payroll start date in range; No new worker filtering/payroll reopening; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P10 — Implement the approved P10 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Cheque mode-specific header/scope/filter presentation/row representation: Number; bank; party; direction; due; amount; status. No report service edit; same effective/ignored filters from,to,partyId,status; q ignored. |
| Screens / files | P10; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Due date report; distinct from management ID order; Status applied after paging remains C; no implied issue-date filter; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P11 — Implement the approved P11 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Association mode-specific header/scope/filter presentation/row representation: Name; period; due; amount; effective paid; status. No report service edit; same effective/ignored filters from,to; other generic filters ignored. |
| Screens / files | P11; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Active installment due dates; Payout is not receipt; exclude corrected payments in paid; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P12 — Implement the approved P12 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Prices mode-specific header/scope/filter presentation/row representation: Material; month; buy KG; weighted buy price; sell KG; weighted sell price; spread; buy/sell percentage changes versus previous observed month. No report service edit; same effective/ignored filters to,itemId; from determines overlap. |
| Screens / files | P12; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Monthly weighted prices to cutoff, overlapping calendar scope; Previous observed month, unlike profitability calendar month; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P13 — Implement the approved P13 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Attendance mode-specific header/scope/filter presentation/row representation: Worker; date; status; fraction; overtime. No report service edit; same effective/ignored filters from,to,workerId; q ignored. |
| Screens / files | P13; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Attendance dates; Locked eligibility and reason/version rules preserved; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P14 — Implement the approved P14 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Advance mode-specific header/scope/filter presentation/row representation: Worker; date; original; deducted; remaining; state; correction audit. No report service edit; same effective/ignored filters from,to,workerId; q ignored. |
| Screens / files | P14; Views/Reports/Index.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ReportService; ReportPageViewModel; Views/Reports/Index; _ReportTable; _Pagination |
| Dependencies | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Original advance dates, not correction-event dates; Any deduction/draft tie blocks reversal; original retained; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P15 — Implement the approved P15 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Material mode-specific header/scope/filter presentation/row representation: ItemID; stage; sold KG; revenue; average price; COGS; average cost; profit; margin. No report service edit; same effective/ignored filters from,to,itemId,stage,supplierId,customerId,batchId. |
| Screens / files | P15; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Period sold output material profitability; Source filters refer ancestry; null margin distinct; totals all filtered; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P16 — Implement the approved P16 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Source mode-specific header/scope/filter presentation/row representation: Root batch; origin/material; supplier; original KG/cost; current/consumed; descendant remaining; sold KG/revenue/COGS/profit; current value; state. No report service edit; same effective/ignored filters from,to,itemId,stage,supplierId,customerId,batchId. |
| Screens / files | P16; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Sales in period/customer; root lifetime facts/current descendant stock; Item/stage select outputs; estimated origins; never sum current lifetime as period movement; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P17 — Implement the approved P17 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Monthly mode-specific header/scope/filter presentation/row representation: Month; revenue; COGS; profit; known factory period expense; unknown signed expense; operating result; cutoff receivables/payables; net collection; completeness. No report service edit; same effective/ignored filters from,to and supported slices; scope can suppress operating result. |
| Screens / files | P17; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Per-month commercial result and cutoff balances; Slice/customer suppress operating result; not final net profit; max100years; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P18 — Implement the approved P18 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Prices mode-specific header/scope/filter presentation/row representation: Item/ID; stage; month; buy KG; weighted buy price; sell KG; weighted sell price; average COGS; gross profit/KG; buy/sell/cost changes versus previous calendar month. No report service edit; same effective/ignored filters from,to,itemId,stage,supplierId,customerId,batchId. |
| Screens / files | P18; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Weighted prices with previous calendar month baseline; Partial first versus full preceding month; supplier filters buy/sold origins,customer sales; opening not buy; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P19 — Implement the approved P19 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Valuation mode-specific header/scope/filter presentation/row representation: Inventory group; stage; itemID; current KG; current value. No report service edit; same effective/ignored filters from,to,itemId,stage,supplierId,batchId; customer hidden/rejected. |
| Screens / files | P19; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Receipt-date cohort of CURRENT stock; Not historical closing; default unbounded; no customer slice; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-P20 — Implement the approved P20 report variant

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Only Expenses mode-specific header/scope/filter presentation/row representation: Date; expenseID; category; description; operation; event; signed amount; treatment/status. No report service edit; same effective/ignored filters from,to; reject nondate slice filters. |
| Screens / files | P20; Views/Reports/Profitability.cshtml, Views/Shared/_ReportTable.cshtml, Views/Shared/_Pagination.cshtml; read-only contract evidence: ReportsController; ProfitabilityReportService; ProfitabilityReportViewModel; Views/Reports/Profitability |
| Dependencies | B-S49, B-X12; visual and implementation approval; no C/D auto dependency |
| Preservation | Signed originals/reversals by event dates, dates only; Unknown,overhead,cancelled-direct completeness gates; no assumed allocation; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable. No service filter/date/count changes. |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 RV10 every effective/ignored/rejected filter,>50 rows,totals and print. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X01 — Implement Every normal page presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Apply rail/header/notification/skip-link tokens and role-specific navigation; adapt drawer breakpoint/focus. No business-page content changes. |
| Screens / files | X01; Views/Shared/_Layout.cshtml, Views/Shared/_Sidebar.cshtml, Views/Shared/_Notifications.cshtml, Views/Shared/_AccountsNav.cshtml, wwwroot/css/site.css, wwwroot/css/figma.css, wwwroot/js/figma.js, wwwroot/js/site.js; read-only contract evidence: Shared _Layout/_Sidebar/_Notifications/_AccountsNav; site/figma CSS+JS |
| Dependencies | B00; visual and implementation approval; no C/D auto dependency |
| Preservation | Preserve routes,role visibility,inert/Escape/Tab/focus and all layout consumers; literal source controls/destinations and server validation/messages unchanged. POST02 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X02 — Implement Account/Login presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Apply login-only tokens and password-reveal labels/focus, preserving anonymous Identity form. |
| Screens / files | X02; Views/Shared/_LoginLayout.cshtml, Views/Account/Login.cshtml, wwwroot/css/login.css, wwwroot/js/login.js; read-only contract evidence: _LoginLayout; Account/Login; login.css/js; _ValidationScriptsPartial |
| Dependencies | B00; visual and implementation approval; no C/D auto dependency |
| Preservation | Anonymous authentication and identity behavior; literal source controls/destinations and server validation/messages unchanged. POST01 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X03 — Implement Six master Edit screens id=0 or existing presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Establish create/edit title and field-group pattern across six master views only; no model/service edit. Page-specific restyling follows S tasks. |
| Screens / files | X03; Views/Items/Edit.cshtml, Views/Suppliers/Edit.cshtml, Views/Customers/Edit.cshtml, Views/Workers/Edit.cshtml, Views/ProductionStages/Edit.cshtml, Views/ExpenseCategories/Edit.cshtml; read-only contract evidence: Items/Suppliers/Customers/Workers/ProductionStages/ExpenseCategories controller/view/VM/services |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Opening debt immutable on edit; exact field differences; unsaved stage Notes honest; literal source controls/destinations and server validation/messages unchanged. POST15,POST16,POST22,POST31,POST39,POST41 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X04 — Implement Accounts customers/suppliers presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Style customer/supplier tabs and positive debt/credit definitions only; same tab/q/page. |
| Screens / files | X04; Views/Accounts/Index.cshtml, Views/Shared/_AccountsNav.cshtml; read-only contract evidence: AccountsController; WorkbenchReadService; Accounts/Index |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | q/page/tab retention and gross versus net semantics; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X05 — Implement Operations?batchId=… presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Style selected/consumed batch,alternatives and children only; no read-service journey change. |
| Screens / files | X05; Views/Operations/Index.cshtml; read-only contract evidence: WorkbenchReadService; Operations/Index |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | No enforced stage sequence or reserved-sale assumption; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X06 — Implement Purchases #new-party presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Restyle supplier modal and its existing JSON error/focus/option interaction only. |
| Screens / files | X06; Views/Purchases/Create.cshtml, wwwroot/js/site.js; read-only contract evidence: SuppliersController/Service; CreatePartyInlineViewModel; Purchases/Create; site.js |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Token/name/phone/JSON/errors/disabled/focus/options-updated; literal source controls/destinations and server validation/messages unchanged. POST38 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X07 — Implement Sales #new-party presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Restyle customer modal and its existing JSON error/focus/option interaction only. |
| Screens / files | X07; Views/Sales/Create.cshtml, wwwroot/js/site.js; read-only contract evidence: CustomersController/Service; CreatePartyInlineViewModel; Sales/Create; site.js |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Same precise contracts; no invoice loss; literal source controls/destinations and server validation/messages unchanged. POST14 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X08 — Implement Associations #association-payment presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Restyle installment dialog/default/max/busy/focus only; normal POST redirect unchanged. |
| Screens / files | X08; Views/Associations/Index.cshtml, wwwroot/js/associations.js; read-only contract evidence: Associations/Index; associations.js; AssociationService |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | id/max/default/key/month/page/date/busy/focus/error redirect; literal source controls/destinations and server validation/messages unchanged. POST08 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X09 — Implement Expense,WorkerAdvance,AssociationPayment presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Style allthree reversal kinds in eligible/blocked/completed states; no new eligible reversal. |
| Screens / files | X09; Views/FinancialCorrections/Reverse.cshtml; read-only contract evidence: FinancialCorrectionsController/Service; Reverse VM/view |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Original date..today,full negative amount,version/key,advance block,no COGS revaluation; literal source controls/destinations and server validation/messages unchanged. POST19 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X10 — Implement Material/opening/payment/payroll presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Restyle existing cancellation and adjustment disclosures and add explanatory consequence text; no new backend transition. Payroll optional UI confirmation must preserve one same POST and be separately tested. |
| Screens / files | X10; Views/Shared/_DocumentCancellation.cshtml, Views/Shared/_PartyAccount.cshtml, Views/Inventory/OpeningDetails.cshtml, Views/Payroll/Details.cshtml; read-only contract evidence: _DocumentCancellation/_PartyAccount; OpeningDetails; Payroll/Details |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Keep different reversal/state contracts and linked-payment retention; literal source controls/destinations and server validation/messages unchanged. POST21,POST24,POST26,POST27,POST28,POST30,POST33,POST35,POST37 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X11 — Implement Dynamic rows and all number inputs presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Establish label/error/raw-precision/busy-serialization adapter acceptance contract and small common UI helpers only; per-editor adapters are separate subtasks below. |
| Screens / files | X11; wwwroot/js/decimal-format.js, wwwroot/js/workflow.js, wwwroot/js/site.js; read-only contract evidence: Decimal helpers; decimal-format.js; workflow.js; site.js |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | Precision before display/submit,contiguous arrays,identity/error labels,server authority; literal source controls/destinations and server validation/messages unchanged. POST29,POST32,POST34,POST36 |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X12 — Implement General/profitability reports presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | A/B; Print current rendered page with scope/header/full supplied fields and temporary disclosure expansion; no export/new query. |
| Screens / files | X12; Views/Reports/Index.cshtml, Views/Reports/Profitability.cshtml, wwwroot/css/site.css, wwwroot/css/figma.css; read-only contract evidence: Reports views; site.css/figma.css print |
| Dependencies | B00, B-X01; visual and implementation approval; no C/D auto dependency |
| Preservation | No claim of whole report export; column/readability and expanded state; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | High; implementation stops on contract discrepancy; separate any newly found defect into C. |

## B-X13 — Implement Home/Privacy; _AssociationManagement; scoped layout CSS presentation contract

| Task requirement | Specification |
| --- | --- |
| Category / exact scope | Documentation-only retention check; Confirm inactive files remain untouched/unrouted and exclude them from redesign completion claims; documentation parity only. |
| Screens / files | X13; Views/Home/Privacy.cshtml, Views/Associations/_AssociationManagement.cshtml, Views/Shared/_Layout.cshtml.css; read-only contract evidence: Named source files |
| Dependencies | B00; visual and implementation approval; no C/D auto dependency |
| Preservation | Do not resurrect/count as implemented without separate decision; literal source controls/destinations and server validation/messages unchanged. No POST owned; preserve all navigation/conditional actions. |
| Acceptance | Approved layout at1366/360,all source data/columns/actions available,RTL readable,labels/focus/empty/error correct; identical payloads/results/eligibility and history where mutable.  |
| Validation steps | 1 Compare exact source register and before/after DOM/FormData. 2 Exercise normal/empty/invalid/locked/corrected conditional fixtures and each audited link. 3 Keyboard/role/1366/360/200%zoom. 4 Use relevant RV01–RV10 cases in preservation matrix, including owned POST replay/conflict if supported. 5 Record evidence,review diff excludes business files. |
| Risk | Low; implementation stops on contract discrepancy; separate any newly found defect into C. |

## Indexed-editor subtasks (after B-X11, before corresponding page slice)
These own one editor adapter each, not a new workflow.

### B-X11a

| Requirement | Value |
| --- | --- |
| Objective/scope | Add semantic fieldsets and status labels/card layout; all-present and one atomic submit stay unchanged. |
| Screens/files | S14; Views/Attendance/Day.cshtml; wwwroot/js/site.js |
| Dependencies | B-X11 and approved tokens; shared JS edits serialized |
| Preservation | Rows[i] worker/status/fraction/overtime/notes; exact eligible set; all existing selectors/events/templates/antiforgery/keys retained |
| Acceptance | Same exact FormData/model graph and calculated/server values; every field labelled and usable at360/1366; no duplicate IDs or hidden active inputs |
| Validation | RV02/RV08, all unset/mixed statuses/locks/errors, no per-row save; focusin/blur/click/Enter/formdata/reset/pageshow and mobile keyboard |
| Risk | High; money/stock or payroll binding. No helper business calculation edit. |

### B-X11b

| Requirement | Value |
| --- | --- |
| Objective/scope | Add row labels/IDs and responsive cards only, keep totals/input raw serialization. |
| Screens/files | S47; Views/Purchases/Create.cshtml; wwwroot/js/workflow.js |
| Dependencies | B-X11 and approved tokens; shared JS edits serialized |
| Preservation | Lines[i] item/KG/unitprice; Paid/PaymentMethod/key; all existing selectors/events/templates/antiforgery/keys retained |
| Acceptance | Same exact FormData/model graph and calculated/server values; every field labelled and usable at360/1366; no duplicate IDs or hidden active inputs |
| Validation | RV02/RV03,1/100rows,first/middle delete,0.001KG/fourdecimalprice and invalid redisplay; focusin/blur/click/Enter/formdata/reset/pageshow and mobile keyboard |
| Risk | High; money/stock or payroll binding. No helper business calculation edit. |

### B-X11c

| Requirement | Value |
| --- | --- |
| Objective/scope | Same shared transformation renderer adapter, preserve contiguous indexes across both output containers. |
| Screens/files | S42/S55; Views/Production/Create.cshtml; Views/Sorting/Create.cshtml; wwwroot/js/workflow.js |
| Dependencies | B-X11 and approved tokens; shared JS edits serialized |
| Preservation | Inputs[i]; normal and sellable-waste Lines[i]; WasteKg/WasteReason; direct costs; all existing selectors/events/templates/antiforgery/keys retained |
| Acceptance | Same exact FormData/model graph and calculated/server values; every field labelled and usable at360/1366; no duplicate IDs or hidden active inputs |
| Validation | RV02/RV04, mixed input/loss/sellable waste, exact mass discrepancy and cost residual,stage differences; focusin/blur/click/Enter/formdata/reset/pageshow and mobile keyboard |
| Risk | High; money/stock or payroll binding. No helper business calculation edit. |

### B-X11d

| Requirement | Value |
| --- | --- |
| Objective/scope | Same manual allocation disclosure/card representation, no reservation or FIFO change. |
| Screens/files | S52; Views/Sales/Create.cshtml; wwwroot/js/workflow.js |
| Dependencies | B-X11 and approved tokens; shared JS edits serialized |
| Preservation | Lines[i].Allocations[j] batch/KG nested in item line; all existing selectors/events/templates/antiforgery/keys retained |
| Acceptance | Same exact FormData/model graph and calculated/server values; every field labelled and usable at360/1366; no duplicate IDs or hidden active inputs |
| Validation | RV02/RV04, multiple allocations,remove middle line/allocation, empty allocation cleanup,dates/available/exactsum; focusin/blur/click/Enter/formdata/reset/pageshow and mobile keyboard |
| Risk | High; money/stock or payroll binding. No helper business calculation edit. |

## B98 — complete integration evidence
Objective/scope: validate all97 planned coverage rows,41 POST declarations,all audited controls and role conditions after approved slices; fix only approved A/B regressions.
Screens/files: all listed S/P/X renderers/shared assets; controllers/VM/services are read-only contract checks. Dependencies: every approved A/B slice and indexed subtask; unresolved C items documented with baseline behavior.
Preservation: complete RV01–RV10,exact messages/antiforgery/replay/version/calculations/history/lineage.
Acceptance: coverage ledger97/97 with evidence,POST41/41,all actions discoverable,1920/1366/768/360/320,keyboard/zoom/print; zero unapproved business diffs; C/D remain separate.
Validation: static diff/form contracts plus disposable-database integration fixtures,role HTTP tests and browser accessibility/device/print checks. Do not run destructive selftests against production. Record limits of automated tests and manual checks.
Risk: High; incomplete coverage blocks release.

## Separate approval queue (not A/B tasks)
C-D04 ineffective report filter semantics; C-D05 cheque status paging; C-D06 general-report validation/error handling; C-D08 stage Notes/Name; C-D16 association failed-input retention; C-D19 login ReturnUrl. Each needs explicit desired behavior,payload/query compatibility,data implications and dedicated regression before implementation. D features listed in ux-issues-and-decisions.md are outside scope and have no implementation dependency.

## First prototype order
Overview → Operations selected/consumed batch → Sale with manual allocations → Daily attendance → Expense review/full reversal → Expense and source profitability reports. Together these test olive density, Arabic numerics, complex editing, corrective states,wide evidence and mobile completeness. Prototype approval precedes code changes.
