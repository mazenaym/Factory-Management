# B00 — General Report — Reports/Index, dense Expense example

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S50](../ui-ux-audit/screens-and-actions.md#s50-reportsindex), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S50, P01–P14; primary dense example P07; X12, X01; related S22/S24/S25/S26/S31/S49.

Role: Finance Admin/Owner; default type remains Inventory; Expense is an explicit prototype mode, not changed default.

## Complete visual layout and hierarchy


Header:title“التقارير · المصروفات”; report type chooser visibly prominent, and existing Profitability link styled as neutral destination, not competing oversized primary CTA. Preserve source notices above results and SalesSummary conditional panel in Sale variant.
Filter panel split by applicability:Expense main group type, from, to, categoryId, q; below label “مرشحات لا تؤثر في هذا التقرير” with explanation and disclosure containing itemId, partyId, workerId, status still enabled and retaining selected values. Apply button “عرض التقرير” normal olive; print “طباعة الصفحة الحالية” outline; Inventory trace link secondary. Scope sentence immediately before results says signed original/correction events, dates mean event date, not all results printed.
Desktop dense expense ledger two complementary visual bands in same table:primary columns date, category, description, signed amount, event, treatment, allocation status; remaining reference, notes, reason, user, UTC, operation, batch in labelled row evidence disclosure or all-column view. All 14 source data columns available; no field truncation. The existing row ActionLinks destination preserved with source label. The audit’s general _ReportTable provides one action url per row; do not invent 3 new direct buttons for review/reverse—Details provides those actions when eligible.
At 1440 default 7-column scan ledger with expanded representative evidence row and exact 14 column anatomy annotation; print shows full 14 columns on landscape rendered page. At 1366 keep same representation, wrap description rather than 10 px font. Signed correction amount uses minus and“عكس”text; no full red row. Category classification is different from accounting treatment. Unknown/unallocated/completed corrected states readable.
Bottom previous/page/next exact source heuristic; no total record count, last page of N, count-aware disabled Next or automatic load more. No expense grand total invented—the source has none for this mode. Page print copies rendered 50 or less, not all query results.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | R50-01 | Destinations | /Reports/Profitability existing full label; Inventory trace /Inventory; report title and Model.Notices. | Header+scope |
| [ ] | R50-02 | Mode chooser | type with all 14 values Inventory, Purchase, Sale, Sorting, Production, Waste, Expense, Balances, Payroll, Cheque, Association, Prices, Attendance, Advance. | Prominent native select |
| [ ] | R50-03 | Complete filter form | from, to, itemId, partyId, workerId, categoryId, status, q; existing choices/selected values; type; GE Tsame names. | Applicable/ignored groups |
| [ ] | R50-04 | Apply/print | عرض التقرير submit; window.print current rendered page only; existing Inventory link. | Filter footer |
| [ ] | R50-05 | Expense primary columns | Date, category, description, signed amount, event, treatment, allocation status. | Scanledger |
| [ ] | R50-06 | Expense evidence columns | Reference, Notes, Reason, CreatedBy/user, CreatedAt UTC, operation, batch. | Full labelled disclosure; all 14 print |
| [ ] | R50-07 | Row actions | Existing Model.ActionLinks index/url and ActionLabel preserved; Expense Details then eligible Review/Reverse. | Row action |
| [ ] | R50-08 | Sales conditional | SalesSummary only if source provides; whole filtered set notice, item scope, current Cancelled exclusion;_SaleCostSummary exact fields from source. | Sale alter native frame |
| [ ] | R50-09 | Empty/paging | Source no matching data; Previous if page>1, always Next generic, page 50; preserve all query via source pagination. | Results/footer |
| [ ] | R50-10 | Numeric/scope warnings | Current Inventory, Balances cutoff, operational current cancellation, weighted prices and unknown dash; mode-specific scope. | Above ledger |
| [ ] | R50-11 | Expense event history | Original and financial correction signed rows, reason/user UTC/treatment/evidence; none silently removed/merged. | Original/reversal paired example |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; filter type/header row, applied inputs 2–3 columns; table date 90, category 130, description~260, amount 130, event 90, treatment 160, allocation 130 plus action wraps; all 14 fields via evidence and print. |
| 1366 | 1102 px; description flex+wrap; keep money/readable labels; seven primary fields maycombine event/treatment in one labelled cell while all attributes remain; evidence full width. |
| 1024 | 776 px; filters 2 columns; scanledger date/description/signed amount/action with category, event, treatment, status as labelled subrow; all seven other fields evidence. |
| 768 | 736 px drawer; event ledger similar 1024; scope/applied filters always visible outside ignored group; print secondary, not in a popover. |
| 360 | 336 px; Expense mode+from/to stacked, category/q full width; ignored filters disclosure explicitly count 4 and still submitted. Each event is a ruled band:date+event type top, description/category next, signed amount at readable 20 px+currency, then treatment/allocation text. Existing Details link and“أدلة العملية” disclosure show reference, notes, reason, user UTC, operation, batch—all fields labelled. Preserve related original/reversal separate events, not merged amount. No 14 column scroll as only mobile view. Other modes use identity/date/primary amount and their entire source columns in mode-specific labelled rows; not Expense field names for Inventory. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Expense/default | Applicable five controls visible; ignored 4 fields preserved in labelled disclosure; all 14 columns present where expanded. |
| Ignored filter selected | itemId selected and submitted but scope explicitly says does not affect Expenses; never“active filter”chip; do notdisable or clear. |
| Original+negative correction | Separate event dates/signed amount/reason user UTC; lineage evidence and Details source URL unchanged. |
| Unknown/direct/overhead | Treatment/status source strings; unallocated not assumed cost; operation/batch optional empty distinct from 0. |
| No matching data | Preserve filter values/applied scope, no invented expense total, reset button or fetch retry. |
| Invalid query | Current general controller does not check ModelState/catch BusinessException; unsupported type/invalid date behavior not“fixed”in mock flow. Show error storyboard annotation for actual failure rather than claim new inline validation. Capprovalneeded for new response. |
| Cheque/paging defect | Status after Skip/Take may empty page despite later matches; label current basis and test fixture, not backend fix. |
| Sale alter native | Source _SaleCostSummary+whole filtered notice; caption scope and field visibility not Expenseformula. |
| Print preview | A4 landscape, current page, all 14 expense columns/repeating headers/filter date basis; closed disclosures expanded for proposed print presentation; no all row export. |

## Fixture data and numeric specimens

Illustrative Expense originals 2026-10-03 +1,200.00ج.م and 2026-10-05 +350.00; full financial reversal 2026-10-09 −1,200.00 for first original with reason, user/UTC. Date filter 2026-10-09 contains reversal only, not itsoriginaldated 3 Oct. Use period classification and separate Directalreadyincludedcasewithoperation/batch. No total supposed expense KPI. Fixture ActionLinks must match type of original/correction rowas source produces.

## Functional preservation warnings

Preserve the nine form controls type, from, to, itemId, partyId, workerId, categoryId, status, q plus page pagination query. Applicable versus ignored means presentation annotation, not disabling, clearing, removing or implementing filters. General report validation and cheque filtering after pagination remain separate C defects. Precise raw values cannot be reconstructed from formatted report strings; do not fabricate an exact-value popover. Null/dash is not zero; event dates are not historical closing. Print only the rendered page. No CSV/PDF export, new grand total or search API.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

## All fourteen modes: effective versus ignored filters

Every generic control remains present and enabled in the same form, with preserved values. “Ignored” is descriptive; it does not mean disabled or omitted. Scope text updates to the chosen mode only upon the existing GET result.

| type value | Effective filters | Ignored filters | Date/meaning caveat |
| --- | --- | --- | --- |
| Inventory | itemId, q (material name) | from, to, partyId, workerId, categoryId, status | Current stock grouped by Item.Name; not closing |
| Purchase | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Sale | from, to document date; partyId; q number; itemId selected lines | workerId, categoryId, status | Whole filtered totals; cancelled excluded currently |
| Sorting | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Production | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Waste | from, to operation date; partyId; q | itemId, workerId, categoryId, status | Appended waste-sale revenue dates only, not other filters |
| Expense | from, to event date; categoryId; q description | itemId, partyId, workerId, status | Original+correction events in their own dates |
| Balances | to cutoff; partyId; q name | from, itemId, workerId, categoryId, status | Signed credits included |
| Payroll | from, to period Start | itemId, partyId, workerId, categoryId, status, q | No worker/status search despite controls |
| Cheque | from, to Due Date; partyId; status after paging | itemId, workerId, categoryId, q | Filter-after paging defect not fixed |
| Association | from, to Due Date | itemId, partyId, workerId, categoryId, status, q | Active dues; effective paid excludes corrections |
| Prices | to, itemId; from overlapping month | partyId, workerId, categoryId, status, q | Previous OBSERVE Dmonth; weighted price |
| Attendance | from, to attendance Date; workerId | itemId, partyId, categoryId, status, q | Existing Edit row action |
| Advance | from, to original Date; workerId | itemId, partyId, categoryId, status, q | Existing Reverse row action; correction date not filter |

### Conditional Sale summary control register

```html
@model SaleCostSummaryViewModel
<section class="panel" aria-labelledby="sale-cost-title">
    <h2 id="sale-cost-title">إيراد البيع وتكلفة البضاعة المباعة</h2>
    <dl>
        <dt>إيراد البيع</dt><dd>@Model.Revenue.ToDisplayNumber() ج.م</dd>
        <dt>تكلفة البضاعة المباعة</dt><dd>@Model.CostOfGoodsSold.ToDisplayNumber() ج.م</dd>
        <dt>مجمل الربح</dt><dd>@Model.GrossProfit.ToDisplayNumber() ج.م</dd>
        <dt>هامش الربح من الإيراد</dt><dd>@(Model.GrossMarginPercentage?.ToDisplayNumber() ?? "—") %</dd>
    </dl>
    <p class="muted">التكلفة من تخصيصات المخزون المحفوظة وقت البيع؛ مجمل الربح = الإيراد − تكلفة البضاعة المباعة. الهامش = مجمل الربح ÷ الإيراد × 100؛ لا يُحسب عند انعدام الإيراد. لا يشمل هذا البيان مصاريف المصنع العامة أو صافي ربح المصنع.</p>
</section>


```

## Complete Google Stitch prompt

Paste the following complete block for this screen. It includes shared direction and all screen requirements; no external file access is assumed. Developer/source labels are annotations, not visual product copy.

````text

Design original, production-quality visual prototype frames for an Arabic RTL factory management product. This is a design handoff, not a request for production code. Do not invent features, routes, calculations, authorization or server behavior. Do not claim visual approval.
Art direction: carefully ruled industrial business ledger, warm paper #F4F2E9, surface #FFFEF8, ink #263128, secondary #5C6658, provisional olive #4D5B32 with white labels, hover #3B4825, input border #7A826A, decorative rule #D8D9CC, focus #775C16, danger #9B3431, warning #785312. Palette is a candidate; provide an alternative restrained olive swatch on the same composition, not a second unrelated product. Flat color, radius 4 px fields/6 px panels, no gradients, glow, giant KPI cards, glass, decorative charts, generic Bootstrap admin styling or excessive icons.
Use Cairo Arabic: title 24 px, section 18 px, body 16 px, field 15 px, table 14 px, helper 13 px. Arabic RTL reading order, isolated LTR IDs/dates/tabular numbers/signs and existing ج.م units. Preserve precise underlying values and baseline formatted display; numerical truth never comes from rounded screenshots. Minimum 44 px controls with visible 2 px focus ring+2 px gap. Normaltext 4.5:1 and essential boundaries 3:1 contrast; validate rendered states.
Shared shell: right rail with اليوم، الوارد، التشغيل، المخزون، الصادر، الحسابات، العمال والأجور، التقارير; الإعدادات footer, existing account/logout utility. No global search, new notification feed or role-management features. Finance means existing Admin/Owner; do not add Employee finance access. Ordinary creation can be olive primary; corrective/destructive actions must be separate outlined-danger regions, never global olive primary simply because only mutation.
Build independent frames at 1440,1366,1024,768,360 px. At 1440 rail 240/margins 24/content 1152;1366 rail 216/margins 24/content 1102;1024 rail 216/margins 16/content 776;768 drawer/margins 16/content 736;360 drawer/margins 12/content 336. Use real reflow/Auto Layout, not scaled screenshots. Long pages scroll naturally and show every below-fold section or linked continuation. Mobile composition must follow this screen-specific specification, not a generic “convert tables into cards”.
Attach exact route/binding/precision/safety notes outside product artwork. Keep model names/tokens as developer annotations, not user-facing jargon. Draw default and named variants, supplied fixtures only illustrative, and inspect long Arabic labels, errors, keyboard focus, drawer/dialog and print if applicable. Prototype interactions are labelled simulations of existing GET/POST outcomes, not actual transactions.

SCREEN: General Report — Reports/Index, dense Expense example; sourceID S50; Arabic workingtitle التقارير · المصروفات.
Role: Finance Admin/Owner; default type remains Inventory; Expense is an explicit prototype mode, not changed default.


## Complete visual layout and hierarchy


Header:title“التقارير · المصروفات”; report type chooser visibly prominent, and existing Profitability link styled as neutral destination, not competing oversized primary CTA. Preserve source notices above results and SalesSummary conditional panel in Sale variant.
Filter panel split by applicability:Expense main group type, from, to, categoryId, q; below label “مرشحات لا تؤثر في هذا التقرير” with explanation and disclosure containing itemId, partyId, workerId, status still enabled and retaining selected values. Apply button “عرض التقرير” normal olive; print “طباعة الصفحة الحالية” outline; Inventory trace link secondary. Scope sentence immediately before results says signed original/correction events, dates mean event date, not all results printed.
Desktop dense expense ledger two complementary visual bands in same table:primary columns date, category, description, signed amount, event, treatment, allocation status; remaining reference, notes, reason, user, UTC, operation, batch in labelled row evidence disclosure or all-column view. All 14 source data columns available; no field truncation. The existing row ActionLinks destination preserved with source label. The audit’s general _ReportTable provides one action url per row; do not invent 3 new direct buttons for review/reverse—Details provides those actions when eligible.
At 1440 default 7-column scan ledger with expanded representative evidence row and exact 14 column anatomy annotation; print shows full 14 columns on landscape rendered page. At 1366 keep same representation, wrap description rather than 10 px font. Signed correction amount uses minus and“عكس”text; no full red row. Category classification is different from accounting treatment. Unknown/unallocated/completed corrected states readable.
Bottom previous/page/next exact source heuristic; no total record count, last page of N, count-aware disabled Next or automatic load more. No expense grand total invented—the source has none for this mode. Page print copies rendered 50 or less, not all query results.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | R50-01 | Destinations | /Reports/Profitability existing full label; Inventory trace /Inventory; report title and Model.Notices. | Header+scope |
| [ ] | R50-02 | Mode chooser | type with all 14 values Inventory, Purchase, Sale, Sorting, Production, Waste, Expense, Balances, Payroll, Cheque, Association, Prices, Attendance, Advance. | Prominent native select |
| [ ] | R50-03 | Complete filter form | from, to, itemId, partyId, workerId, categoryId, status, q; existing choices/selected values; type; GE Tsame names. | Applicable/ignored groups |
| [ ] | R50-04 | Apply/print | عرض التقرير submit; window.print current rendered page only; existing Inventory link. | Filter footer |
| [ ] | R50-05 | Expense primary columns | Date, category, description, signed amount, event, treatment, allocation status. | Scanledger |
| [ ] | R50-06 | Expense evidence columns | Reference, Notes, Reason, CreatedBy/user, CreatedAt UTC, operation, batch. | Full labelled disclosure; all 14 print |
| [ ] | R50-07 | Row actions | Existing Model.ActionLinks index/url and ActionLabel preserved; Expense Details then eligible Review/Reverse. | Row action |
| [ ] | R50-08 | Sales conditional | SalesSummary only if source provides; whole filtered set notice, item scope, current Cancelled exclusion;_SaleCostSummary exact fields from source. | Sale alter native frame |
| [ ] | R50-09 | Empty/paging | Source no matching data; Previous if page>1, always Next generic, page 50; preserve all query via source pagination. | Results/footer |
| [ ] | R50-10 | Numeric/scope warnings | Current Inventory, Balances cutoff, operational current cancellation, weighted prices and unknown dash; mode-specific scope. | Above ledger |
| [ ] | R50-11 | Expense event history | Original and financial correction signed rows, reason/user UTC/treatment/evidence; none silently removed/merged. | Original/reversal paired example |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; filter type/header row, applied inputs 2–3 columns; table date 90, category 130, description~260, amount 130, event 90, treatment 160, allocation 130 plus action wraps; all 14 fields via evidence and print. |
| 1366 | 1102 px; description flex+wrap; keep money/readable labels; seven primary fields maycombine event/treatment in one labelled cell while all attributes remain; evidence full width. |
| 1024 | 776 px; filters 2 columns; scanledger date/description/signed amount/action with category, event, treatment, status as labelled subrow; all seven other fields evidence. |
| 768 | 736 px drawer; event ledger similar 1024; scope/applied filters always visible outside ignored group; print secondary, not in a popover. |
| 360 | 336 px; Expense mode+from/to stacked, category/q full width; ignored filters disclosure explicitly count 4 and still submitted. Each event is a ruled band:date+event type top, description/category next, signed amount at readable 20 px+currency, then treatment/allocation text. Existing Details link and“أدلة العملية” disclosure show reference, notes, reason, user UTC, operation, batch—all fields labelled. Preserve related original/reversal separate events, not merged amount. No 14 column scroll as only mobile view. Other modes use identity/date/primary amount and their entire source columns in mode-specific labelled rows; not Expense field names for Inventory. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Expense/default | Applicable five controls visible; ignored 4 fields preserved in labelled disclosure; all 14 columns present where expanded. |
| Ignored filter selected | itemId selected and submitted but scope explicitly says does not affect Expenses; never“active filter”chip; do notdisable or clear. |
| Original+negative correction | Separate event dates/signed amount/reason user UTC; lineage evidence and Details source URL unchanged. |
| Unknown/direct/overhead | Treatment/status source strings; unallocated not assumed cost; operation/batch optional empty distinct from 0. |
| No matching data | Preserve filter values/applied scope, no invented expense total, reset button or fetch retry. |
| Invalid query | Current general controller does not check ModelState/catch BusinessException; unsupported type/invalid date behavior not“fixed”in mock flow. Show error storyboard annotation for actual failure rather than claim new inline validation. Capprovalneeded for new response. |
| Cheque/paging defect | Status after Skip/Take may empty page despite later matches; label current basis and test fixture, not backend fix. |
| Sale alter native | Source _SaleCostSummary+whole filtered notice; caption scope and field visibility not Expenseformula. |
| Print preview | A4 landscape, current page, all 14 expense columns/repeating headers/filter date basis; closed disclosures expanded for proposed print presentation; no all row export. |

## Fixture data and numeric specimens

Illustrative Expense originals 2026-10-03 +1,200.00ج.م and 2026-10-05 +350.00; full financial reversal 2026-10-09 −1,200.00 for first original with reason, user/UTC. Date filter 2026-10-09 contains reversal only, not itsoriginaldated 3 Oct. Use period classification and separate Directalreadyincludedcasewithoperation/batch. No total supposed expense KPI. Fixture ActionLinks must match type of original/correction rowas source produces.

## Functional preservation warnings

Preserve the nine form controls type, from, to, itemId, partyId, workerId, categoryId, status, q plus page pagination query. Applicable versus ignored means presentation annotation, not disabling, clearing, removing or implementing filters. General report validation and cheque filtering after pagination remain separate C defects. Precise raw values cannot be reconstructed from formatted report strings; do not fabricate an exact-value popover. Null/dash is not zero; event dates are not historical closing. Print only the rendered page. No CSV/PDF export, new grand total or search API.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

## All fourteen modes: effective versus ignored filters

Every generic control remains present and enabled in the same form, with preserved values. “Ignored” is descriptive; it does not mean disabled or omitted. Scope text updates to the chosen mode only upon the existing GET result.

| type value | Effective filters | Ignored filters | Date/meaning caveat |
| --- | --- | --- | --- |
| Inventory | itemId, q (material name) | from, to, partyId, workerId, categoryId, status | Current stock grouped by Item.Name; not closing |
| Purchase | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Sale | from, to document date; partyId; q number; itemId selected lines | workerId, categoryId, status | Whole filtered totals; cancelled excluded currently |
| Sorting | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Production | from, to document date; partyId; q number; itemId any line | workerId, categoryId, status | Current Finalized only |
| Waste | from, to operation date; partyId; q | itemId, workerId, categoryId, status | Appended waste-sale revenue dates only, not other filters |
| Expense | from, to event date; categoryId; q description | itemId, partyId, workerId, status | Original+correction events in their own dates |
| Balances | to cutoff; partyId; q name | from, itemId, workerId, categoryId, status | Signed credits included |
| Payroll | from, to period Start | itemId, partyId, workerId, categoryId, status, q | No worker/status search despite controls |
| Cheque | from, to Due Date; partyId; status after paging | itemId, workerId, categoryId, q | Filter-after paging defect not fixed |
| Association | from, to Due Date | itemId, partyId, workerId, categoryId, status, q | Active dues; effective paid excludes corrections |
| Prices | to, itemId; from overlapping month | partyId, workerId, categoryId, status, q | Previous OBSERVE Dmonth; weighted price |
| Attendance | from, to attendance Date; workerId | itemId, partyId, categoryId, status, q | Existing Edit row action |
| Advance | from, to original Date; workerId | itemId, partyId, categoryId, status, q | Existing Reverse row action; correction date not filter |

### Conditional Sale summary control register

```html
@model SaleCostSummaryViewModel
<section class="panel" aria-labelledby="sale-cost-title">
    <h2 id="sale-cost-title">إيراد البيع وتكلفة البضاعة المباعة</h2>
    <dl>
        <dt>إيراد البيع</dt><dd>@Model.Revenue.ToDisplayNumber() ج.م</dd>
        <dt>تكلفة البضاعة المباعة</dt><dd>@Model.CostOfGoodsSold.ToDisplayNumber() ج.م</dd>
        <dt>مجمل الربح</dt><dd>@Model.GrossProfit.ToDisplayNumber() ج.م</dd>
        <dt>هامش الربح من الإيراد</dt><dd>@(Model.GrossMarginPercentage?.ToDisplayNumber() ?? "—") %</dd>
    </dl>
    <p class="muted">التكلفة من تخصيصات المخزون المحفوظة وقت البيع؛ مجمل الربح = الإيراد − تكلفة البضاعة المباعة. الهامش = مجمل الربح ÷ الإيراد × 100؛ لا يُحسب عند انعدام الإيراد. لا يشمل هذا البيان مصاريف المصنع العامة أو صافي ربح المصنع.</p>
</section>


```

Required frame variants: ExpenseDense, ExpenseEvidenceOpen, IgnoredFilterSelected, OriginalAndReversal, UnknownTreatment, Empty, SaleSummary, ChequeSparsePage, InvalidQueryAnnotation, PrintLandscape.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S50/{width}/{state}. Required widths 1440,1366,1024,768,360. States: ExpenseDense, ExpenseEvidenceOpen, IgnoredFilterSelected, OriginalAndReversal, UnknownTreatment, Empty, SaleSummary, ChequeSparsePage, InvalidQueryAnnotation, PrintLandscape. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/Reports/Index.cshtml](../../Views/Reports/Index.cshtml)

```html
<form method="get" class="panel">
<select name="type" class="form-select">
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control"/>
<select name="itemId" class="form-select">
<select name="partyId" class="form-select">
<select name="workerId" class="form-select">
<select name="categoryId" class="form-select">
<select name="status" class="form-select">
<input name="q" value="@Context.Request.Query["q"]" class="form-control"/>
```

- Table columns: @c; الإجراءات
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Reports/Index.cshtml:3 | ربحية الشغل والأصناف والدفعات · فرق الأسعار · قيمة المخزون · مصاريف المصنع |  href="/Reports/Profitability" class="btn btn-primary" |
| Views/Reports/Index.cshtml:6 | عرض التقرير |  class="btn btn-primary mt-3" |
| Views/Reports/Index.cshtml:6 | طباعة |  type="button" onclick="window.print()" class="btn btn-light mt-3" |
| Views/Reports/Index.cshtml:6 | تتبع الدفعات |  href="/Inventory" class="btn btn-light mt-3" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |
