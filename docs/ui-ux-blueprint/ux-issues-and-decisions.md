# UX issues, decisions and approval boundaries
Documentation only. Source behavior is authoritative; observed static defects are not permission to repair them. Read [current issues](../ui-ux-audit/current-ux-issues.md) and [risks](../ui-ux-audit/implementation-risks.md) alongside this register. Runtime appearance, actual data, contrast in rendered states and browser behavior remain unverified.

## Categories
A = pure visual, no DOM/binding/action/meaning change. B = interaction or semantic presentation improvement preserving business outputs, payloads, roles and eligibility. C = confirmed source-level functional defect; explicit independent approval required. D = new capability, excluded. A/B are also unimplemented pending approval. A newly discovered defect joins C instead of becoming a convenient redesign dependency.

| Decision | Audit refs | Category | Planned treatment / approval gate |
|---|---|---|---|
| D01 Navigation | U08/U09/X01/X05 | B | Promote Stock and daily attendance; retain all routes and item-prefill versus batch identity. No forced stage progression. |
| D02 Olive language | U13/U19/X01/X02 | A | One restrained token system; visual approval first. Consolidating CSS later must preserve every consumer and conditional rule. |
| D03 Form hierarchy | U12/U15/X11 | B | Labels, grouped inputs, review strip, focus errors; native validation and server Arabic errors remain authoritative. Busy controls only after serialization. |
| D04 Ignored report controls | U01 | B/C split | B: annotate effective/ignored filters, keep submitted names/values. Hiding/removing fields or making them effective needs separate C decision with compatibility tests. No filter implementation in redesign. |
| D05 Cheque report paging | U02 | C | Status applied after Skip/Take can miss matches; fix order only with approval. Management ignores date queries; preserve it and label its basis meanwhile. |
| D06 General report errors | U03 | C | Invalid filter handling is unlike profitability. Controller validation/error changes require approval; redesign retains existing responses and tests them. |
| D07 Decimal display | U04 | B / decision | Preserve exact input/submit precision and current two-decimal display. Read-only exact-value expansion may expose existing raw values without recalculation; wider report display precision requires approved policy. Never round submitted KG/prices. |
| D08 Stage notes/length | U05 | C | Notes currently do not persist; model Name max100 versus VM160. Explicit approval needed for persistence or aligned limits. Baseline form retains contract and warns that Notes are not stored; no fictional saved notes. |
| D09 Attendance/payroll | U06 | B | Explain every date including rest-day absence, weekly/6 snapshot and finalize/pay distinction; no rest-day automation, cancellation, reopening or alternate divisor. |
| D10 Pagination | U07 | B/D split | Keep existing page size/next heuristic. Label page, avoid false totals/end. Exact count/last-page service capability is D unless separately scoped. Profitability has genuine RowCount. |
| D11 Context | U08 | B | Preserve existing query context in GET links when supported; do not silently change POST redirects, focus/hash contracts or section-reset behavior. Explicitly label filter reset on section switch. |
| D12 Metrics | U10/U11 | B | Label gross positive debt versus net balance; current facts versus period movement; observed-month versus calendar-month prices; unavailable versus zero. No merged formulas. |
| D13 Accessibility/mobile | U12/U13 | B | Associated labels, captions/scope, keyboard/focus, cards and full details. Same data/action eligibility; no mobile truncation or separate query. |
| D14 History limits | U14 | B/D split | Show existing bounds (8/12/31/30/50) and full ledger when existing. New unbounded history/export endpoint is D. |
| D15 Submission/replay | U15 | B/D split | Submission status and existing keys only. Universal replay support, autosave or retry queue is D; never simulate keys for Atomic-only endpoints. |
| D16 Lost inputs | U16 | B/C split | Explain actual redirect behavior in association payment; modal error input restoration needs explicit controller/state approval. Treatment field clearing remains unless separately approved. |
| D17 Cancel/credit | U17/X09/X10 | B | Preview exact consequences; cancellation retains settlements; credit and linked invoice remainder are distinct. No automatic refund/reallocation. |
| D18 Print | U18/X12 | A/B | Current rendered page and expanded evidence; print scope label and repeated headers. Whole report PDF/Excel export is D. |
| D19 Denied/recovery | U20/S02/S28 | B/C split | Planned authenticated recovery view with same policy; requires explicit future presentation controller task. ReturnUrl consumption is C decision; login redirect unchanged by default. |
| D20 Catalog variants | U21/X03/X13 | B/D split | Category has no active state; label dash as not applicable, retain state column. Do not expose unsaved VM fields, revive Privacy/unused partial, or add archive semantics. |
| D21 Corrective states | X09/X10 | B | Preserve eligible, blocked and already-corrected variants and original immutable evidence. Never replace them with generic delete. |

## Business questions to resolve before dependent implementation
| Question | Evidence / interim baseline | Dependent work |
|---|---|---|
| Should stage Notes persist and should Name limit be100 or160? | Confirmed mismatch; retain current server behavior and explanatory text | C-D08 only; visual form independent |
| What display precision should quantities, unit prices and allocation costs use? | Inputs3/4 decimals, calculations up to6; current display2 | B-S32/B-Pxx exact-value treatment; any global precision policy separately approved |
| Should ineffective general-report filters be removed or implemented? | Modes vary; neither automatic | C-D04; baseline annotation remains useful |
| Approve cheque filtering before pagination and report validation? | Confirmed source defects, no redesign fix | C-D05/C-D06 |
| Should association failed payment retain typed amount/date and search context? | Redirect retains month/page/focus, loses q/input | C-D16; baseline error/reopen tested |
| Is login ReturnUrl behavior intended? | Currently ignored | C-D19; no change by default |

These questions do not block this planning deliverable. They gate only the corresponding future changes. User testing of Arabic labels, density and olive direction is recommended on prototypes, not a prerequisite imposed on this documentation.

## Excluded D capabilities
New inventory closing/net profit, export of all report rows, global search, recipes/enforced stages, batch reservation, stock revaluation, drafts/editing posted invoices, payroll reopen/cancel, attendance calendars/rest-day automation, cheque invoice linking, role/reset UI, association payout receipt/refund, universal idempotency, new history queries, new notifications and automatic overhead allocation. None are hidden in the A/B backlog.

## Definition of approved completion
All97 coverage rows and41 POST contracts verified, Arabic/RTL keyboard/device/print evidence recorded, every C/D item either explicitly authorized in a separate scope or left unchanged, server invariants compared using disposable fixtures. Visual consistency alone is insufficient.
