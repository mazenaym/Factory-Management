# B00 — Financial Reversal — FinancialCorrections/Reverse

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S26](../ui-ux-audit/screens-and-actions.md#s26-financialcorrectionsreverse), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S26, X09; related S24/S25/S60/S04/S10; X11 tokens/precision as applicable.

Role: Finance Admin/Owner; three existing kinds Expense, WorkerAdvance, AssociationPayment.

## Complete visual layout and hierarchy


Header only title and clearly visible safe “رجوع للسجل” link. No olive confirm button, no new hero amount, no generic Delete copy. Main paper panel max 760 px at 1440/1366, aligned right in content to follow reading, not giant centered marketing card; remaining width quiet space, not fake insights.
Original evidence block:Description, Object ID, OriginalDate, positive original Amount ج.م and type context; compact label/value ledger. Expense kind includes source warning that classification/reviews remain and stock cost/COGS are not revalued here.
Eligible variant:below strong structural rule, correction area headed “عكس الأثر المالي بالكامل”; consequence text original record retained, full negative correction and correct-date semantics. Date and Reason fields, Date min OriginalDate max BusinessClock.Today, Reason required<=1000; RequestKey, Kind, Id, Version hidden annotations. Exact immutable amount shown as evidence, not editable field. Outlined danger submit lower in area at 44 px high, visually subordinate to safe header navigation; do not give olive primary treatment because it is only mutation. No added confirm checkbox/modal/reason prefill.
Completed variant:replace correction form with actual full signed Correction.Amount, Correction.Date, Reason, CreatedBy, CreatedAt UTC; label original and correction separately. Safe Back only; no second reverse, undo, edit amount or“tryagain”.
Blocked variant:original evidence plus actual BlockReason readable warm warning; safe Back; no disabled submit fake form. Underlying record must satisfy service rules; prototype doesn't unblock it.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | F26-01 | Safe navigation | Expense→/Expenses; WorkerAdvance→/WorkerAdvances; AssociationPayment→/Associations; title. | Header; visually dominant safe path |
| [ ] | F26-02 | Original | Description, Id, OriginalDate, Amount read-only and kind context. | First evidence block |
| [ ] | F26-03 | Expense warning | Retain original/classification/reviews; financial effect reversed by correction date; recorded operation cost/COGS not revalued. | Visible Expense variant |
| [ ] | F26-04 | Eligible consequence | Full amount negative correction; original retained; new correct operation may be recorded through separate existing workflow. | Correction area |
| [ ] | F26-05 | Date/reason | Date native OriginalDate..Today; Reason textarea required maxlength 1000; source ModelState. | Correction fields |
| [ ] | F26-06 | Hidden contracts | RequestKey, Kind, Id, Version, antiforgery; no editable amount, no fake version field. | Implementation notes |
| [ ] | F26-07 | Corrective submit | Existing POST “عكس الأثر المالي بالكامل”; outlined danger in area, not header/olive primary. | Bottom correction area |
| [ ] | F26-08 | Completed | Correction.Amount/Date/Reason/CreatedBy/CreatedAt yyyy-MM-ddHH:mm:ssUTC; no form. | Read-only result |
| [ ] | F26-09 | Blocked | BlockReason in lieu of form; advance/draft/association deletion restriction evidence as existing. | Warning state |
| [ ] | F26-10 | Three kinds | Expense, WorkerAdvance, Association Payment each Eligible/Blocked/Completed; appropriate return. | 9 variant frames |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px shellcontent; main panel 760 px rightaligned; original label/value grid 2 columns; date 280 px and reason full width below; outlined danger lower. |
| 1366 | 1102 px content; main max 760 px, same clear spacing, narrowed quiet margin; title/back readable. |
| 1024 | 776 px content; panel uses full width; original facts 2 columns; correction section stacks date/reason; no new sidebar. |
| 768 | 736 px drawer; original facts wrap, long Description multi-line; full reason and UT Clinewrap; Back header wrap if needed. |
| 360 | 336 px; title+safe Back first; Description then original date/object ID; amount read-only ledger row; Expense warning next; eligible correction separate heading/consequence→Date→Reason→outlined danger button at normal page end. Completed shows original then negative correction/date/reason/user UTC; blocked shows reason then Back, never disabled amount form. No sticky red footer or full-screen red alert. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Eligible/Expense | Source expense warning+immutable original, Date/Reason/outlined danger. |
| Eligible/Advance | Full advance, reversal eligibility valid; no payroll adjustment automatic. |
| Eligible/AssociationPayment | Effective payment eligible and active parent/round; no delete/refund/payout receipt assumption. |
| Blocked | Advance deduction/any deduction/draft ties or deleted association targets require existing recovery; reason text from service, no invented restore button in S26. |
| Already completed | Original retained and signed correction evidence, user UTC; no form. |
| Validation | Required reason, invalid date, stale version/changed record; exact server errors, posted token version retained; no silent rebase. |
| Busy | Only after valid serialized precise key/token submission; no automatic retry/new key generation. |
| Success | Same Reverse preview with Correction evidence; not deleted original or back-to-empty list. |
| Empty/notfound | Missing original actual NotFound/preview failure; prototype annotates current response, no fictional eligible form. |

## Fixture data and numeric specimens

Illustrative Expense original 1,200.00ج.م dated 2026-10-03; reversal Date 2026-10-09; Reason “سُجل المصروف مرتين”; completed Correction−1,200.00 with CreatedBy/user UTC. Advance blocked fixture deducted partly and draft payroll tie. Association Payment completed fixture reflects effective paid reduced while original payment retained. No fictional refund receipt.

## Functional preservation warnings

Full negative correction only, original..today; immutable original amount/date/history. Expense reversal does not revalue inventory/COGS; worker advance any deduction/draft ties block; association targets deleted must restore through existing flow first, effective paid/versions change on correction. Preserve RequestKey fingerprint, Version, antiforgery and server eligible checks. No new cancel/partial reverse/refund/reopen/override/automatic retry. Critical hierarchy override:corrective action is not normal primary.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

## Complete Google Stitch prompt

Paste the following complete block for this screen. It includes shared direction and all screen requirements; no external file access is assumed. Developer/source labels are annotations, not visual product copy.

````text

Design original, production-quality visual prototype frames for an Arabic RTL factory management product. This is a design handoff, not a request for production code. Do not invent features, routes, calculations, authorization or server behavior. Do not claim visual approval.
Art direction: carefully ruled industrial business ledger, warm paper #F4F2E9, surface #FFFEF8, ink #263128, secondary #5C6658, provisional olive #4D5B32 with white labels, hover #3B4825, input border #7A826A, decorative rule #D8D9CC, focus #775C16, danger #9B3431, warning #785312. Palette is a candidate; provide an alternative restrained olive swatch on the same composition, not a second unrelated product. Flat color, radius 4 px fields/6 px panels, no gradients, glow, giant KPI cards, glass, decorative charts, generic Bootstrap admin styling or excessive icons.
Use Cairo Arabic: title 24 px, section 18 px, body 16 px, field 15 px, table 14 px, helper 13 px. Arabic RTL reading order, isolated LTR IDs/dates/tabular numbers/signs and existing ج.م units. Preserve precise underlying values and baseline formatted display; numerical truth never comes from rounded screenshots. Minimum 44 px controls with visible 2 px focus ring+2 px gap. Normaltext 4.5:1 and essential boundaries 3:1 contrast; validate rendered states.
Shared shell: right rail with اليوم، الوارد، التشغيل، المخزون، الصادر، الحسابات، العمال والأجور، التقارير; الإعدادات footer, existing account/logout utility. No global search, new notification feed or role-management features. Finance means existing Admin/Owner; do not add Employee finance access. Ordinary creation can be olive primary; corrective/destructive actions must be separate outlined-danger regions, never global olive primary simply because only mutation.
Build independent frames at 1440,1366,1024,768,360 px. At 1440 rail 240/margins 24/content 1152;1366 rail 216/margins 24/content 1102;1024 rail 216/margins 16/content 776;768 drawer/margins 16/content 736;360 drawer/margins 12/content 336. Use real reflow/Auto Layout, not scaled screenshots. Long pages scroll naturally and show every below-fold section or linked continuation. Mobile composition must follow this screen-specific specification, not a generic “convert tables into cards”.
Attach exact route/binding/precision/safety notes outside product artwork. Keep model names/tokens as developer annotations, not user-facing jargon. Draw default and named variants, supplied fixtures only illustrative, and inspect long Arabic labels, errors, keyboard focus, drawer/dialog and print if applicable. Prototype interactions are labelled simulations of existing GET/POST outcomes, not actual transactions.

SCREEN: Financial Reversal — FinancialCorrections/Reverse; sourceID S26; Arabic workingtitle عكس عملية مالية.
Role: Finance Admin/Owner; three existing kinds Expense, WorkerAdvance, AssociationPayment.


## Complete visual layout and hierarchy


Header only title and clearly visible safe “رجوع للسجل” link. No olive confirm button, no new hero amount, no generic Delete copy. Main paper panel max 760 px at 1440/1366, aligned right in content to follow reading, not giant centered marketing card; remaining width quiet space, not fake insights.
Original evidence block:Description, Object ID, OriginalDate, positive original Amount ج.م and type context; compact label/value ledger. Expense kind includes source warning that classification/reviews remain and stock cost/COGS are not revalued here.
Eligible variant:below strong structural rule, correction area headed “عكس الأثر المالي بالكامل”; consequence text original record retained, full negative correction and correct-date semantics. Date and Reason fields, Date min OriginalDate max BusinessClock.Today, Reason required<=1000; RequestKey, Kind, Id, Version hidden annotations. Exact immutable amount shown as evidence, not editable field. Outlined danger submit lower in area at 44 px high, visually subordinate to safe header navigation; do not give olive primary treatment because it is only mutation. No added confirm checkbox/modal/reason prefill.
Completed variant:replace correction form with actual full signed Correction.Amount, Correction.Date, Reason, CreatedBy, CreatedAt UTC; label original and correction separately. Safe Back only; no second reverse, undo, edit amount or“tryagain”.
Blocked variant:original evidence plus actual BlockReason readable warm warning; safe Back; no disabled submit fake form. Underlying record must satisfy service rules; prototype doesn't unblock it.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | F26-01 | Safe navigation | Expense→/Expenses; WorkerAdvance→/WorkerAdvances; AssociationPayment→/Associations; title. | Header; visually dominant safe path |
| [ ] | F26-02 | Original | Description, Id, OriginalDate, Amount read-only and kind context. | First evidence block |
| [ ] | F26-03 | Expense warning | Retain original/classification/reviews; financial effect reversed by correction date; recorded operation cost/COGS not revalued. | Visible Expense variant |
| [ ] | F26-04 | Eligible consequence | Full amount negative correction; original retained; new correct operation may be recorded through separate existing workflow. | Correction area |
| [ ] | F26-05 | Date/reason | Date native OriginalDate..Today; Reason textarea required maxlength 1000; source ModelState. | Correction fields |
| [ ] | F26-06 | Hidden contracts | RequestKey, Kind, Id, Version, antiforgery; no editable amount, no fake version field. | Implementation notes |
| [ ] | F26-07 | Corrective submit | Existing POST “عكس الأثر المالي بالكامل”; outlined danger in area, not header/olive primary. | Bottom correction area |
| [ ] | F26-08 | Completed | Correction.Amount/Date/Reason/CreatedBy/CreatedAt yyyy-MM-ddHH:mm:ssUTC; no form. | Read-only result |
| [ ] | F26-09 | Blocked | BlockReason in lieu of form; advance/draft/association deletion restriction evidence as existing. | Warning state |
| [ ] | F26-10 | Three kinds | Expense, WorkerAdvance, Association Payment each Eligible/Blocked/Completed; appropriate return. | 9 variant frames |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px shellcontent; main panel 760 px rightaligned; original label/value grid 2 columns; date 280 px and reason full width below; outlined danger lower. |
| 1366 | 1102 px content; main max 760 px, same clear spacing, narrowed quiet margin; title/back readable. |
| 1024 | 776 px content; panel uses full width; original facts 2 columns; correction section stacks date/reason; no new sidebar. |
| 768 | 736 px drawer; original facts wrap, long Description multi-line; full reason and UT Clinewrap; Back header wrap if needed. |
| 360 | 336 px; title+safe Back first; Description then original date/object ID; amount read-only ledger row; Expense warning next; eligible correction separate heading/consequence→Date→Reason→outlined danger button at normal page end. Completed shows original then negative correction/date/reason/user UTC; blocked shows reason then Back, never disabled amount form. No sticky red footer or full-screen red alert. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Eligible/Expense | Source expense warning+immutable original, Date/Reason/outlined danger. |
| Eligible/Advance | Full advance, reversal eligibility valid; no payroll adjustment automatic. |
| Eligible/AssociationPayment | Effective payment eligible and active parent/round; no delete/refund/payout receipt assumption. |
| Blocked | Advance deduction/any deduction/draft ties or deleted association targets require existing recovery; reason text from service, no invented restore button in S26. |
| Already completed | Original retained and signed correction evidence, user UTC; no form. |
| Validation | Required reason, invalid date, stale version/changed record; exact server errors, posted token version retained; no silent rebase. |
| Busy | Only after valid serialized precise key/token submission; no automatic retry/new key generation. |
| Success | Same Reverse preview with Correction evidence; not deleted original or back-to-empty list. |
| Empty/notfound | Missing original actual NotFound/preview failure; prototype annotates current response, no fictional eligible form. |

## Fixture data and numeric specimens

Illustrative Expense original 1,200.00ج.م dated 2026-10-03; reversal Date 2026-10-09; Reason “سُجل المصروف مرتين”; completed Correction−1,200.00 with CreatedBy/user UTC. Advance blocked fixture deducted partly and draft payroll tie. Association Payment completed fixture reflects effective paid reduced while original payment retained. No fictional refund receipt.

## Functional preservation warnings

Full negative correction only, original..today; immutable original amount/date/history. Expense reversal does not revalue inventory/COGS; worker advance any deduction/draft ties block; association targets deleted must restore through existing flow first, effective paid/versions change on correction. Preserve RequestKey fingerprint, Version, antiforgery and server eligible checks. No new cancel/partial reverse/refund/reopen/override/automatic retry. Critical hierarchy override:corrective action is not normal primary.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

Required frame variants: ExpenseEligible, ExpenseBlocked, ExpenseCompleted, AdvanceEligible, AdvanceBlocked, AdvanceCompleted, AssociationEligible, AssociationBlocked, AssociationCompleted, InvalidReason, StaleVersion, Saving.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S26/{width}/{state}. Required widths 1440,1366,1024,768,360. States: ExpenseEligible, ExpenseBlocked, ExpenseCompleted, AdvanceEligible, AdvanceBlocked, AdvanceCompleted, AssociationEligible, AssociationBlocked, AssociationCompleted, InvalidReason, StaleVersion, Saving. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/FinancialCorrections/Reverse.cshtml](../../Views/FinancialCorrections/Reverse.cshtml)

```html
<form method="post">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Kind" type="hidden"/>
<input asp-for="Id" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Date" type="date" min="@Model.OriginalDate.ToString("yyyy-MM-dd")" max="@BusinessClock.Today.ToString("yyyy-MM-dd")" class="form-control" required/>
<textarea asp-for="Reason" class="form-control" rows="3" maxlength="1000" required>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/FinancialCorrections/Reverse.cshtml:3 | رجوع للسجل |  href="@back" |
| Views/FinancialCorrections/Reverse.cshtml:16 | عكس الأثر المالي بالكامل |  class="btn btn-danger mt-3" |
