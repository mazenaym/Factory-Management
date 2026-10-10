# Recommended redesign phases

Audit: 2026-10-09. Documentation completed; no redesign implemented. Start implementation only after explicit user approval. The phases below are recommendations, not ongoing or scheduled work.

## Concise audit summary

64 GET-compatible page endpoints,41 POST action declarations,20 report modes,3 active modal workflows and18 business workflow groups. 85 Razor files include62 reachable full-page templates,one orphan,20 partial/layout files and2 configuration files. DeleteInstallment shares Delete; Denied is plain text. Endpoint aliases,create/edit modes,tabs and conditional states are not counted as separate routes. [Inventory](application-inventory.md), [screen register](screens-and-actions.md) and [coverage matrix](redesign-coverage-matrix.md) contain evidence.

Most serious confirmed UX issues: report filters appear applicable when ignored; cheque status filtering after pagination and mismatch between management/report scope; missing general-report invalid-filter recovery; two-decimal displays obscure valid KG precision; stage Notes silently unsaved. Payroll missing/rest-day consequences and consequential transitions need clearer review. These are findings, not repaired behavior.

Highest-risk changes: dynamic field names/selectors,precise decimal submission,request keys/version tokens,role gates,cancellation/payment/cheque semantics,saved cost/estimated lineage,payroll snapshots/advance reservations,association recovery and reporting completeness gates. All financial/stock history and uncommon correction screens must remain covered.

Important functionality not to lose: opening stock separate from purchases; partial processing/merge/split/sellable versus discarded waste; alternative configurable stages; FIFO/manual sale allocation; invoice-linked versus account settlement and credits; immutable historical COGS; cancellation retaining payments; pending cheque nonsettlement; direct expense evidence without second capitalization; unknown expense audited review; locked attendance/draft refresh; new and legacy payroll; partial association payments,individual round edit/deletion/restore; source trace and unavailable-report explanations.

Recommended order: preserve contracts and agree scope → shared visual/accessible shell → master/list surfaces → linked read/detail/report surfaces → purchase/sale/stock forms → processing/cost → finance corrections → workers/payroll → associations → integrated acceptance. Report filter bug fixes and business-policy changes require separate scope rather than being slipped into visual redesign.

## Phase 0 — Scope, contracts and acceptance baseline

Approve redesign explicitly, choose target devices and primary roles, confirm Arabic terminology and density. Record all S/P/X rows,41 POST declarations,form names/selectors,permissions and unchanged backend/data fingerprints. Decide which U findings are cosmetic,display-policy changes or separately approved functional fixes. Capture representative runtime states with safe existing data or authorized disposable fixture; no changes to live database from audit.

Exit: every screen/secondary action has owner/acceptance criteria,existing behavior and approved changes distinguished,unknown policies unresolved rather than guessed.

## Phase 1 — Shared shell and accessible design foundation

Normal/login layouts,sidebar/context nav,notifications,typography/tokens,button roles,focus/skip,RTL,breakpoints and reduced motion. Preserve Cairo local assets,load order and drawer inert/Tab/Escape/return-focus. Keep login/logout/role routing. Document legacy CSS override migration before removing or renaming global selectors.

Exit: Finance/Employee/anonymous shell,keyboard-only/mobile/zoom verified; common CSS does not obscure unrelated screens or validations.

## Phase 2 — Catalog and list/search surfaces

Items,suppliers/customers,workers,stages,expense categories; all create/edit differences,archive indicators and search/pagination patterns. Honest stage Notes/expense-category state handling must follow approved issue scope. Do not make opening party debt editable or change item Stage guard.

Exit: every create/edit/list/action available;empty/invalid/stale state checked;entity name constraints preserved.

## Phase 3 — Read-only detail, trace and report presentation

Dashboard,Accounts,document details,Inventory trace,workbench read state,historical cost/COGS/party/worker disclosures and20 report modes. Clarify dates/current/estimated/undefined/unavailable scopes. Ensure source links,focusId/hash,reversal status,bounded histories,current-page print and all filter applicability are understood.

Exit: page and whole-result totals agree with existing services;Employee sees no cost leak;source lineage/cancelled history intact;print/long-table/mobile acceptance. Separately approved report bug fixes get independent review/tests.

## Phase 4 — Purchase/sale and opening forms

Dynamic lines,party modal,select filtering,precise numeric review,initial settlement,optional manual allocation,FIFO default,opening stage/total/unit-cost disclosure. Preserve names,RequestKey,antiforgery,post destinations and user-entered failed state. Do not reserve selected lot unless separately approved.

Exit: add/remove middle/nested rows,modal errors/retry,precision,invalid totals,availability/date,duplicate request and downstream trace verified.

## Phase 5 — Sorting/manufacturing and cost review

Workbench actionable states,configurable/alternative stage selection,multiple inputs/outputs,normal/sellable-waste sections,discarded reason,balance/yield/cost displays and historical reconciliation. Keep merge/split and all active secondary details accessible. Labels must not imply measured ancestry or automatic overhead allocation.

Exit: mass balance/stock/date failure paths,exact submission indexes,input costs/output residuals/origins/cancellation blocks verified with controlled fixture.

## Phase 6 — Finance and audit corrections

Payments,cheques,expense treatments/unknown reviews,financial reversal and cancellation flows;account balances/credit distinctions. Safe confirmation/recovery with original/date/reason/version context. Direct expense stays evidence already included,cheque cashing stays settlement only,financial reversals do not revalue cost.

Exit: linked/on-account/credit,cheque pending/terminal,partial/direct-cost caps,stale reviews,advance reversal blocks,signed correction dates and protected historical evidence verified.

## Phase 7 — Workers, roster and payroll

Day roster/single legacy entry/correction history,worker accounts/advances,payroll inclusive range review/adjust/finalize/pay. Improve review clarity while retaining exact missing/rest-day absence andfixed divisor,snapshot/advance rules. Include read-only locked state and old weekly records.

Exit: atomic eligible roster,stale/duplicate/correction/draft-refresh,range overlap,partial days,advance carry/finalization and distinct paid transition verified.

## Phase 8 — Associations and recovery

Monthly obligations/cards/schedule,shared full/partial modal,turn/month labels,payment reversal,whole/round edits,deletion previews/trash/restore. Retain search versus all-association totals,overdue overlap and paid-history rules;fix no policy by assumption.

Exit: prepayment/month,paging/focus/modal target,partial/corrected payments,duration edit,deleted period identity and parent/round restore constraints verified.

## Phase 9 — Cross-module release acceptance

Trace purchase/opening → partial sorting → merge/split production → partial sale → collection and optional cancellation;classification/report/correction across months;roster→payroll/advance lock;association pay/delete/restore. Complete97 coverage rows (64 S,20 P,13 X),all41 POST declarations andspecified conditional states.

Run suitable existing backend/HTTP checks only after authorization for disposable database work. Browser keyboard/RTL/zoom/contrast/mobile/print checks are separate from backend passes. Review diff/fingerprints to ensure no unapproved service/data/route/calculation change. Publish a validation record with actual executed results andremaining limitations.

## Missing information and decisions

- Deployment/production schema andactual data volumes,old records/migration state were not queried; which environment should runtime acceptance use?
- Primary users,devices/browser,role split and daily high-frequency workflows; which actions need fastest entry versus review?
- Approved display precision for KG/unit price/historical cost; existingtwo-decimal display is verified but exact inputs are preserved.
- Whether confirmed functional gaps (ignored filters,cheque paging,stage Notes,name length,filter errors,duplicate/stale protection) are in redesign scope.
- Business confirmation ofrest/missing-day payroll interpretation; currentimplementation includes every unrecorded range date as absence. Do not alter withoutapproval.
- Approved shared-overhead/direct-cost correction/sellable-waste policy; absent rules remain absent. Current weight-based waste valuation must survive.
- Need for true historical period closing,complete net profit,association payout accounting,full report export,user management or measured lineage; these are new features,not existing UI.
- Arabic label tone,brand references,print requirements andaccessibility target are unspecified. Actual contrast/assistive tech need runtime checks.
- Directory is not a Git repository in this environment; commit provenance/diff baseline unavailable. Content hashes verify application sources during audit; docs/local artifact timestamps do not prove deploy version.

None of these prevents completing this static audit. They constrain later runtime/design choices. No additional approval question is needed to deliver the requested documentation; explicit approval is needed before implementation because the user instructed that boundary.
