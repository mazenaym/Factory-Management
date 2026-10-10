# B00 — prototype review checklist
Status: specifications/prompts complete; rendered designs not yet supplied or approved. These checkboxes apply to future rendered prototypes. A complete document is not evidence that a visual or interaction check passed. Record reviewer, date, frameURL, width, state and outcome for each decision.

## Review evidence record
| Screen |1440 |1366 |1024 |768 |360 | All features/states | Decision |
|---|---|---|---|---|---|---|---|
| S27 Dashboard |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S36 Workbench |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S47 Purchase |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S42 Production |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S14 Attendance |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S50 General/Expense report |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|
| S26 Reversal |Not rendered|Not rendered|Not rendered|Not rendered|Not rendered|Unchecked|Pending|

Record A: candidate direction accepted/revise; B: page composition accepted/revise; C: feature/state coverage complete/incomplete; D: unresolved functional decisions. These are independent. No approval of a mock-up authorizes production code or fixes C defects.

## Aesthetics and originality
- [ ] Feels like a working industrial ledger: meaningful rules, lot/document references, quantity/money alignment and restrained olive; no generic card dashboard or Bootstrap visual clone.
- [ ] Typography and spacing remain confident at 1366 and 360, not merely generous at 1440.
- [ ] Palette alternatives compared using identical S47 composition; preferred direction and rationale recorded.
- [ ] No glow, excess gradients, oversized metrics, unnecessary icons or decorative charts.
- [ ] Hierarchy remains useful in grayscale; corrected/blocked/unknown remain textual states.
- [ ] Arabic copy is idiomatic, readable for nontechnical factory users, and reviewed by an Arabic reader. Latin IDs/amounts do not collide with Arabic.
- [ ] Component rules are visually distinctive and coherent across seven screens, with intentional screen-specific structures.
- [ ] Numbers, large amounts, long names and multi-line notes do not clip or create arbitrary white space.

## Usability and action hierarchy
- [ ] Frequent five dashboard actions and relevant creation actions immediately discoverable.
- [ ] S26 original evidence and safe return are emphasized; outlined-danger action only in correction area, never olive/header primary. Blocked/completed variants contain no mutation.
- [ ] Contextual row removal clearly removes an unsaved line; it does not look like cancellation of posted document.
- [ ] Advanced inputs can be found without opening unrelated menus and are visible in invalid states.
- [ ] Distinguishes current facts, selected-period metrics, historical posted costs, signed credit and linked invoice remainder.
- [ ] Native date/select/radio controls have clear labels; no fictional custom picker/async API.
- [ ] Inline supplier creation keeps invoice intact and returns focus/selection; dialog submit does not submit purchase.
- [ ] Attendance all-present and save are distinct; atomic consequence visible, recorded/locked groups preserved.
- [ ] Reconciliation in production distinguishes sellable waste from discarded loss and new costs from inherited costs.

## Accessibility
- [ ] Measured rendered text contrast≥4.5:1 (large≥3); essential boundary/focus≥3. Token ratios alone do not pass.
- [ ] Focus ring visible in every state;44 px targets minimum,48 px worker choices; touch and keyboard can reach all actions.
- [ ] Tab order matches logical Arabic reading, includes advanced/reason fields and return links; no CSS visual reordering mismatch.
- [ ] Unique labels/IDs, fieldset worker legends, caption and scoped headers designed; errors link to exact fields and open disclosure.
- [ ] Dialog/drawer trap focus, Escape closes, background inert, focus returns; hidden content not tabbable.
- [ ]200%zoom, text spacing, longArabic and narrow-width reflow tested; no focus obscured by sticky controls/keyboard.
- [ ] Color never sole status/error indicator; motion restrained and reducible.
- [ ] RTL/LTR isolation keeps negative sign, currency, decimal and UTC date intact.
- [ ] Read-only/blocked states explained; do not show unexplained disabled ghost forms.

## Screen-specific mobile review
- [ ] S27: all five action rows, custom dates, four period metrics, stock tracks, dues, debt, net balance, recent events and seven advanced metrics accessible.
- [ ] S36: selected lot/facts, journey guidance, suggested and alternate paths, origins/children, vertical stage groups and every batchcost/date/trace/select visible; no stagecarousel.
- [ ] S47: per-item select/KG/price/preview/remove and addline; payment summary, advanced fields and independent supplierdialog retain full inputs.
- [ ] S42: inputs/normaloutputs/sellablewaste/discardedloss separately readable; all mass figures, reason, costs, warning andadvanced fields retained.
- [ ] S14: worker-specific native status choices, overtime, fraction/notes, bulkpresent andone save; locked/recorded lists withlinks remain.
- [ ] S50: readable eventbands withall 14 fields through labelled evidence; appliedscope outsideignoredfilter disclosure; no horizontal-scroll-only compromise.
- [ ] S26: original→warning→eligibleform or completed/block evidence; no sticky red footer or editable amount.
- [ ] All five specified widths have independent compositions;1024 withrail is not a scaled desktop;768 drawer and 360 keyboard state reviewed.

## Exact feature coverage and consistency
- [ ] Every featureID in each handoff mapped to concrete frame/layer or clearly existing conditional/hidden annotation.
- [ ] Every literal audit input/form, button/link, attribute and referenced partial covered—not just visual summary features.
- [ ] Navigation destinations/queries/focusId/hash retain source semantics; reset/lost context not silently repaired.
- [ ] Exactbinding names, dynamic arrays, form ownership, RequestKey/Version andantiforgery documented; no new or duplicate submitted field.
- [ ] Role visibility preserved: all seven pagesFinance; Employee stays authorizedInventory flow.
- [ ] Same typography, button families, input dimensions, rules, status language, disclosure/error behavior across screens.
- [ ] Copy changes are label-only; existing Arabic validation and eligibility meanings untouched.
- [ ] All 14 general report typechoices preserved, with accurate mode-specific filters andscope; inactive fields remain enabled/named/retained, never presented as applied.
- [ ] Sale summary conditionalfields and notices, emptytables, paginationheuristics, Expense original/correction evidence andprintscope preserved.
- [ ] Same source values are represented at desktop/mobile/print; no amount/history column discarded because it is difficult to fit.

## Numeric, financial and history safeguards
- [ ] Precise input focus versus formatted blur shown and annotated;0.001 KG,4 decimalprice, negative signed correction andmoney 2 tested.
- [ ] Production visually balanced based on actual validation, not rounded 0 discrepancy; no autobalance/recipe/reservation/revaluation.
- [ ] Expense report does not fabricate exact raw values from formattedstrings, grandtotals or a newnetprofit metric.
- [ ] Purchase no draft/edit/tax/discount/upload; server totals, paid ceiling andcombined stock/financial posting explained.
- [ ] Reversal full negative amount, Date original..today, reason 1000, history retained; no partialrefund/undo/payrollreopen.
- [ ] Advance deduction/draftblock andassociation restore-first eligibility represented by actual serverstate; nooverride button.
- [ ] Keys/versions survive failed attempt in proposed interaction; no universalreplay/automaticretry promise.
- [ ] Print existing renderedpage only; all 14 expensefields, title/effectivefilters/page/datebasis visible; landscape verified, no all-result export claim.
- [ ] General report invalidquery and cheque filter-afterpaging defects remain annotated C items, not “fixed” prototype behavior.

## Required task walkthroughs
| Walkthrough | Expected evidence |
|---|---|
| Record two-line purchase, addsupplier, partpayment |Correct row/precision/paymentreview; independent dialog; finalizeddetails outcome |
| Transform two batches withsellable anddiscarded waste |Full control coverage, exactmass error, rawvalue distinction, newdirectcost warning |
| Save roster withoneunset/partial worker |Focus row error, oneatomicsave, recorded/locked separation |
| Select andconsume workbenchlot |Suggested/alternates/origin estimate, childnavigation, item-only saleprefill |
| Filter Expense byevent date andignoredmaterial |Ignored field preserved andexplicitly ineffective; original/reversal separate |
| Reverse eligibleexpense, viewcompleted, openblockedadvance |Danger hierarchy, date/reason/tokens, immutable evidence, noforminblocked/completed |
| Review dashboard historicalperiod |Periodmetrics change; currentstock/debt still “الآن”; all source deeplinks |

Use identical fixture values across related frames; no unexplained recalculation. Run these as rendered prototype walkthroughs with users who perform the work. Record observed confusion instead of claiming tested usability from static specifications.

## Approval and production gate
A blocking defect includes missing source feature, changed meaning, unreadable Arabic, hidden mobile evidence, incorrect permission, rounding rawvalues or dominant destructive action. Fix design and re-review before visual approval.

Visual approval requires actual reviewed renders with evidence/status updated above. Production integration remains a separate explicit approval. Later runtime verification of bindings, authorization, transactions and business invariants is required even after visual approval; Figma/Stitch screens cannot prove server correctness.

## Documentation validation completed
Ten Markdown files created: seven screen handoffs plus visual direction, component library and this review checklist. Verified seven standalone Stitch prompts, 71 explicit feature checklist rows, all five requested viewport specifications per screen, named state manifests and unchanged literal source appendices. Local document links and Markdown fences checked. SHA-256 comparison found all 402 pre-existing source/configuration/audit/blueprint files unchanged. No application startup, database writes or rendered visual review performed.
These checks establish documentation integrity, not visual approval or runtime correctness.
