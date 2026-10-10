# Implementation risks and technical safety

Audit 2026-10-09. Documentation only. No runtime/database-writing tests executed. This assesses redesign hazards, not a security penetration test. Exact controls, models and routes live in screens-and-actions.md; coverage row IDs live in redesign-coverage-matrix.md.

## Highest-risk contracts

| Risk | UI dependencies | Preservation requirement |
|---|---|---|
| R01 stock/cost/lineage | Purchase/opening/transform/sale forms, batch details and report disclosures | Keep KG,active IDs,stage matching,input/output/waste balance,consumed history,estimated origins,cost residuals,FIFO/manual selection; no recomputation from rendered prices |
| R02 indexed MVC binding | Lines[i],Inputs[i],Rows[i],Lines[i].Allocations[j] | Contiguous zero-based names after add/remove; preserve nested parents; normal/waste outputs one Lines collection; no disabled missing required fields |
| R03 precision | DecimalInputTagHelper,DecimalFormatting,decimal-format.js,raw number values | Display rounding must never become calculation/post precision. Preserve data-precise-value/data-display-value, restoration on click/submit/formdata/Enter/reset; no server formula changes |
| R04 replay and stale forms | RequestKey,Version,OriginalRowVersion,expected payroll states | Keys stable through failed submission/exact replay, new for fresh forms; payload mutation with old key rejected. Do not refresh stale tokens silently. Not every Atomic action has replay |
| R05 permissions | Finance policy plus role-conditional Razor | Employee cannot gain costs/financial routes through shared detail redesign; authentication/policy checks remain server-side. Preserve Anonymous login/error |
| R06 finance semantics | documentId/partyId,linked payments,cheque transition,expense treatment/correction | Keep invoice remainder distinct from account credit, pending cheque nonsettlement, direct cost not capitalized twice, full financial correction not stock revaluation |
| R07 payroll | inclusive range/WorkingDays=6,Rows,adjustment line/payroll IDs,status actions | Keep missing-date absence,prehire exclusion,snapshotted rates,atomic advance reservation,distinct Finalize/MarkPaid and locks; do not call old Generate |
| R08 associations | installment ID/Version/Confirmed,IsInstallment,Restore installmentOnly,modal remaining/key/month/page | Keep payment-history guards,soft deletion/query filters,standalone restore constraints,payout informational and correction-aware paid totals |
| R09 reports | type/section/filter/paging/ActionLinks/Notices/Totals | Preserve effective filters,whole totals versus page,receipt-cohort current valuation,unknown/unavailable results and monthly completeness gates |
| R10 shared cascade/focus | site.css/figma.css/login.css,_Layout,figma.js/site.js | Local visual fix can affect all85 Razor files. Respect load order/RTL/global classes/conditional role content and accessibility behavior |

## Exact JavaScript binding surface

| File | Selectors/data/names | Events and dynamic behavior |
|---|---|---|
| wwwroot/js/workflow.js | #workflow; #lines > .line-row; #waste-lines; #inputs > .input-row; .allocation-row/.allocation-rows; .quantity/.price/.input-quantity/.batch-select/.batch-availability; #add-line/#add-input/#add-waste; .remove-row/.add-allocation; #batch-options; #waste-template/#output-template; named Paid,WasteKg,WasteReason,CostPerKg,OtherDirectCost,ProductionStageId; data-transformation,data-available,data-date | Clones rows/templates, renumbers Lines/Inputs/Allocations names and IDs/labels, calculates invoice/mass/yield/cost, availability custom validity, discarded-reason requirement; input/change/click/submit; empty optional allocation quantities removed before binding |
| wwwroot/js/decimal-format.js | [data-decimal-input],data-precise-value,data-display-value | Initial display, focusin restores precision, input capture updates precise value, focusout rounds display, click/submit/Enter restores, formdata rewrites precise values, reset restores defaults. Cloning must clear stale datasets |
| wwwroot/js/site.js | [data-confirm],.nav-toggle,#all-present,.attendance-roster radio Present,[data-filter-select],target select ID,[data-inline-party],[data-inline-error],data-target-select,details,validation classes,[data-client-errors] | Native confirm; all-present; native select filtering with cached options/options-updated; fetch/FormData/JSON party modal; hash opens HTMLDetails; hidden validation details opened; capture invalid/input/change errors, summary and focus |
| wwwroot/js/figma.js | #main-nav,.nav-toggle,.drawer-overlay,.drawer-close,body.drawer-open,.section-nav a; matchMedia760 | Sidebar inert while closed mobile, overlay,Escape/Tab focus trap/restore,breakpoint reset,subnav active detection |
| wwwroot/js/associations.js | #association-payment/#association-payment-form,#association-payment-description/#association-payment-remaining/#association-payment-amount; [data-association-payment] data-id/name/period/remaining/due; form names id,amount | Click default/max/description then Bootstrap show; shown focus; valid submit disabled; pageshow reset; focusId scroll. Native normal POST, not AJAX payment |
| wwwroot/js/opening-inventory.js | #Quantity/#HistoricalCost/#opening-unit-cost | input computes display unit cost from precise datasets; formatter fallback import |
| wwwroot/js/login.js | .login-password-toggle,#Password | hidden reveal control enabled, click password/text and aria-pressed/label |

Inline Expenses/_TreatmentFields script is an additional dependency: AccountingTreatment, direct-expense-fields,DocumentId,InventoryBatchId,ConfirmIncludedInOperationCost,Reference and server-generated BatchOperationMap. Toggle direct fields hidden/disabled/required; clear inappropriate values; option.hidden/disabled only operation-related batches; initialize immediately. Reusing partial twice would collide IDs unless deliberately adapted.

Inline window.print on reports, SVG _Icon, Bootstrap data-bs-target/toggle/dismiss, inline stock/progress style widths and named anchors are contracts too. The current UI does not use an API to reload inventories or validate all stock asynchronously; server rechecks on posting. Do not invent an existing AJAX workflow beyond inline parties.

## Forms, validation and state safety

Program suppresses implicit required for nonnullable references and converts empty strings without nulling; many services perform validation beyond VM attributes. Preserve explicit required/range/maxlength/date/enum constraints and service error display. Numeric Arabic model-binding errors are configured centrally. Do not treat browser validation as enough.

Razor form tag helpers/explicit token preserve antiforgery. Dynamic HTML created in workflow.js is not automatically re-parsed by jQuery unobtrusive; current global native validation supports inserted controls. Disabled inputs do not post; direct expense script depends on this intentionally. Checkbox IsActive/Confirmed generated hidden false values must survive refactoring. Read DTOs/BindNever display fields are not writable targets.

Keys: invoice/transformation/opening/payment/expense/expense-review/advance/attendance-correction/financial-reversal/association-payment use PostingService.Idempotent. Material cancellation, master saves, single/day attendance,cheque create/change,association create/edit/delete/restore,payroll generate/adjust/transitions use Atomic with rule/uniqueness/expected-state protections but not generic fingerprint replay. Some VMs have RequestKey that is neither posted nor used; do not claim universal replay.

Explicit OriginalRowVersion on item/party/worker edits and attendance correction; Version on association edits/deletion previews,expense review,financial reversal. Underlying EF rowversion alone does not guarantee rejection of browser-stale values when controller/service reload fresh entity without client token. Preserve current distinctions; added stale protections need separate scope.

Errors: FactoryController.Attempt handles BusinessException/concurrency/DB exceptions into Arabic ModelState; forms redisplay and action feedback often TempData.Error then redirect. ReportsController.Profitability catches business errors; general Index does not. _Notifications success role=status/error role=alert. site.js focuses known server/native errors; dynamic disclosures open. Normal posting forms have no universal busy/timeout recovery; do not auto-resubmit.

Permissions: per-controller/method Finance plus authenticated fallback; Inventory hides costs/actions only, still shows source supplier/quantities. Identity persistent=false and lockout enabled, global cookie Login/Denied. Sidebar is not authorization. No role editor exists.

## Responsive/accessibility architecture and reuse

figma.css breakpoints:1500,1200,1100,760,480; site.css retains900/760 and association1100/600; login.css900/680; reduced-motion and print rules. Below760 sidebar offcanvas; tables min-width560, kanban275-card horizontal scroll, quick action185-card scroll, form grids stack; association cards/rounds have separate layouts. Logical borders/margins and rtl html coexist with physical left/right rules and standard Bootstrap. Review computed behavior at breakpoints, not stylesheet existence alone.

Safe reuse candidates with semantic audit: _Icon,_Notifications,_AccountsNav,layout focus/skip logic,existing Cairo font,shared native validation,decimal helper,shared historical summaries. Redesign candidates: generic pagination/report filter/table patterns,wide operational rows,master forms,history/detail disclosures,association cards/modal and workbench journey. Safe reuse means retain contracts and test; not assurance that accessibility is complete.

## Automated tests available, not freshly run

There is one .csproj, a custom executable --self-test runner, not xUnit/dotnet test. Program dispatches FactoryFlowTests.Run; it changes connection to PlasticFactory_Test_GUID, applies migrations, posts cases and removes disposable database. scripts/test.ps1 builds and executes it. Under this audit's no-database-change rule, these were inventoried, not run, even though they are designed for disposable databases.

| Test sources | Verified areas from source |
|---|---|
| FactoryFlowTests; CoreReplayTests | purchase→sort→production→sale,stock/cost/origin,rollback,cancellation,request replay |
| CrossMonthFactoryTests | carried cost across months,partial realization,remainder,rounding/concurrency; no new waste policy assumed |
| OpeningInventoryTests | opening source,no fabricated finance,reversal/downstream guards |
| SalesCogsTests; SalesCogsMigrationTests | saved sale allocation cost/unit-cost,migration evidence validation |
| ProductionCostAllocationTests | input/direct/output historical cost and residuals |
| ProfitabilityReportTests | section/filter/source/month/valuation/expense gates |
| MasterDataConcurrencyTests | explicit stale item/party/worker forms |
| FinancialIdempotencyTests; FinancialCorrectionTests | financial replay/full corrections/advance blocks |
| ExpenseClassificationTests; ExpenseClassificationMigrationTests | direct reference/cap,unknown historical reviews,classification migration evidence |
| AssociationOverviewTests; AssociationEditingTests | due-month summary,schedule/edit/trash/restore and payments |
| PayrollCalculationTests; DailyAttendanceTests; AttendanceCorrectionTests | old/new payroll,roster atomicity,locks/snapshots/correction propagation |

HTTP scripts: verify-opening-http.py,verify-production-cost-http.py,verify-sales-cogs-http.py,verify-profitability-http.py,verify-expense-classification-http.py,verify-figma-http.py create/use disposable SQL fixtures, start application and exercise POSTs. They are not read-only checks. Inspect exact environment/cleanup before any later approved use. verify-ui-contracts.py is read-only but tied to .artifacts/ui-baseline.json and .artifacts/ui-before from a prior migration; old-baseline mismatch is not proof of a new redesign defect. verify-decimal-workflow.cjs is mocked JS arithmetic/formatter evidence, not full real-browser interaction. Historical README/log counts are not fresh passes.

Test/source lists and direct links are in application-inventory.md. Missing automated proof: complete browser keyboard/assistive/mobile/contrast/print acceptance and every conditional visual state. Backend tests do not prove UI preservation.

## Required manual verification after approved implementation

1. Route/action coverage: every S endpoint,41 POST declarations,20 report modes,create/edit variants,3modals and13 secondary matrix rows. Finance/non-Finance/anonymous paths; unknown/deleted IDs; all links/anchors.
2. Dynamic invoice: add/remove middle rows,nested allocations,full/partial/zero-price lines,four-decimal price/three-decimal KG,inline party validation/network failure,initial settlement and precise submission.
3. Transform: partial consume/multiple inputs/multiple good outputs/sellable waste/discarded reason/mass mismatch/date/stock failure; retained failed values; historical output/input cost and source disclaimers.
4. Stock opening/trace: stage mismatch,zero-cost/three-decimal receipt,Employee hidden costs,opening-origin propagation,consumed children,reversed downstream guard and audit records.
5. Finance: linked/on-account credit,cancel invoice with existing settlement,separate noncheque payment cancellation,pending/terminal cheque and exact alert focus,direct cap/unique reference/related batch/historical review/full reversal/stale preview.
6. Workers: active/inactive/start-date eligibility,partial roster/all-present/error atomicity,duplicate/concurrent roster,locked day,reason/stale correction,draft refresh/snapshot rate,new/legacy payroll,overlap/unrecorded days,adjustment/finalize/pay/advance carry/block.
7. Associations: month prepay/overdue overlap,partial/complete/corrected installment,modal target/maximum/key,big schedule/card paging/search+focus,paid-history edit/shrink,whole/round deletion/restore constraints.
8. Reports: each actual filter and ignored field; multi-page whole totals; empty/zero revenue/missing evidence; cancellation and correction crossing periods; previous-observed versus calendar month; current receipt-cohort valuation; unknown/overhead gates; print current page.
9. Accessibility/responsiveness: keyboard only,drawer/modal/disclosure focus and Escape,associated labels/legend/error announcement,RTL long names and numeric/code direction,200% zoom,320/360/760/1100 widths,touch/contrast/reduced motion,wide-table print.

## Preservation review procedure

Freeze current sources/form contracts before approved edits. Validate unchanged backend/data code and exact route/model/action parity; record intentional exceptions. Use controlled disposable fixtures after authorization, never seed/migrate the live application as part of visual verification. A functional issue discovered here is an item for separately reviewed implementation, not permission to silently repair it. Unknown policies remain explicit unavailable states.
