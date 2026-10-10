# B00 — Production Transformation — Production/Create

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S42](../ui-ux-audit/screens-and-actions.md#s42-productioncreate), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S42, X11, X01; related S36/S43/S32/S55.

Role: Finance Admin/Owner; active ProductionStageId required; sorting variant is not this screen.

## Complete visual layout and hierarchy


Header: التشغيل eyebrow, تشغيل الدفعة title, source estimate disclaimer and اختيار دفعة أخرى /Operations. No recipe progress tracker or automatic next stage.
At 1440/1366 use full-width context band for Date and ProductionStageId, then two substantial quantity ledgers on right/main 8 columns and compact reconciliation evidence left 4 columns. Inputs precede outputs in logical reading order. Input row: batch select displaying item/lot/available, availability/date helper, KG and remove. Existing “دمج كمية من دفعة أخرى” disclosure holds add-input. Output ledger contains normal active output items/KG/remove and add-line.
Separate waste section directly after normal outputs: “هالك قابل للبيع” is an output item ledger with add-waste, not a write-off; then WasteKg “هالك تالف كجم” and WasteReason. Preserve normal and sellable rows as one Lines array. Do not hide waste controls solely because quantity is 0.
Reconciliation area displays exact source output concepts: total input, good output, combined sellable+discarded waste, difference, mass-message; manufacturing-total new cost, yield-rate, waste-rate. The discrepancy state has readable text in addition to border; never mark balanced from rounded figures alone.
Cost area: CostPerKg (new operation only), source warning that consumed material/prior costs transfer automatically, no double entry/overhead; advanced OtherDirectCost and Notes. Confirm-transformation is normal olive creation submit at footer with /Operations return. New cost preview is not total historical output cost. Preserve all source notices.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | T42-01 | Context | Date native and ProductionStageId active stage select; title/estimate note; /Operations links. | Top context |
| [ ] | T42-02 | Inputs | Inputs[i].BatchId/Quantity; batch option item, number, available, data-available, data-date; availability helper; remove row. | Input ledger |
| [ ] | T42-03 | Merge | Existing disclosure “دمج كمية من دفعة أخرى”,#add-input; distinct selected batches. | Below inputs |
| [ ] | T42-04 | Normal outputs | Lines[i].ItemId/Quantity, normal item options, each removal,#add-line and output-template. | Output ledger |
| [ ] | T42-05 | Sellable waste | SellableWaste item/quantity rows in #waste-lines;#add-waste and waste-template; part of same Lines binding. | Separate output subsection |
| [ ] | T42-06 | Discarded loss | WasteKg .001>=0; WasteReason required when discarded>0; reason label includes measurement difference. | After sellable waste |
| [ ] | T42-07 | Mass preview | mass-input, mass-good, mass-waste, mass-difference, mass-difference-card, mass-message; combined waste and exact balance distinct. | Reconciliation |
| [ ] | T42-08 | New direct costs | CostPerKg .0001>=0; manufacturing-total, yield-rate, waste-rate; OtherDirectCost .01 and Notes in advanced disclosure. | Cost group |
| [ ] | T42-09 | Cost warning | Prior/material cost transfers; enter only new eligible costs; no repeated cost in perKG/additional; no automatic factory overhead. | Visible under new cost |
| [ ] | T42-10 | Submit/state | confirm-transformation “تأكيد التشغيل”, return /Operations; ModelState, RequestKey, antiforgery,#workflow data-transformation. | Footer and annotations |
| [ ] | T42-11 | Success | Same finalized Production Details new ID; no editable draft; source trace/cancellation on existing detail only. | Linked result frame |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; editing 760 px/reconciliation 368 px/24 gap; context 2 fields; inputs and outputs sequenced, not independent browser tabs that hide errors. |
| 1366 | 1102 px; editing 730/review 348/24 gap; input batch select full row if lot label long; quantity/remove next row; all mass fields visible. |
| 1024 | 776 px; single main column:context→inputs→outputs→waste→mass→cost→advanced→submit; mass figures 2×2. |
| 768 | 736 px, nav drawer; batch rows name/select with KG at side when fits; outputs same; waste separate ruled subsection; mass 2×2 and cost preview wraps. |
| 360 | 336 px; full width stage/date, then named input fieldsets: batch select, availability/date, KG+remove; add-input disclosure beneath. Output item andKG below each; normal and sellable outputs visibly different subheadings. WasteKg and reason stacked. Four mass metrics as two-column ruled matrix, blocking mass-message full width below. CostPerKg, manufacturing-total, rates then warning and advanced fields. One ordinary submit at page end; no tiny sidebar, no swipe progress tabs, no collapsed hidden invalid losses. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Prefilled batch/stage | Source batchId/stageId prefill only; stage suggestion does not establish mandatory order. |
| Merged inputs/multi output | At least 2 inputs plus normal and sellable outputs; indices remain one consistent source graph. |
| Exact imbalance | Input 1.001 versus output 1.000 difference 0.001:rounded display may 0; existing validation remains blocking. Exact difference explanatory treatment is a proposed presentation variant, not approved formatter replacement. |
| Discarded reason missing | WasteKg>0 opens loss reason error with source message; no generated reason/auto balance action. |
| Batch unavailable/date/stale | Existing availability/date/stock server errors point to row; no auto replace/reserve. |
| Cost advanced open | OtherDirectCost and Notes visible; warning about double entry and overhead stays. |
| Saving/error/success | Serialize precise values/key/token before busy; server authoritative; invalid redisplay retains arrays; success details, not draft. |
| No stage/items/batches | Specific missing choices; existing Operations back link; no invented all-discarded posting or catalog import. |

## Fixture data and numeric specimens

Illustrative input 1,000.000 KG, normal output 920.000, sellable waste 50.000, discarded 30.000 with reason “شوائب مستبعدة”; balanced. New CostPerKg 0.7500, OtherDirectCost 100.00 gives new direct 850.00, subject to server calculation. Historical consumed cost is additional saved cost, not re-entered here. Separate tiny-imbalance 1.001/1.000 frame and multiple-origin estimate frame.

## Functional preservation warnings


Source-limit annotation: positive KG up to 999999999 with 3 decimals; money up to 999999999 with 2 decimals; unit/per-KG prices up to 999999 with 4 decimals where the existing Rules contract applies. Preserve original VM/native/service checks and messages; do not add a new client range that changes server behavior.
Exact input=all outputs+discarded; positive distinct available inputs;1..100 active output lines, all-discarded unsupported. Sellable waste receives output cost. Service does not enforce a fixed recipe or specifically require a non-waste good output; do not invent either restriction. Historical consumed cost+new direct cost allocated by weight 6 decimals with residual; display 2 may not reconcile visually. No auto-overhead or stock revalue. Keep workflow templates, selectors, names, keys and all source errors.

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

SCREEN: Production Transformation — Production/Create; sourceID S42; Arabic workingtitle تشغيل الدفعة.
Role: Finance Admin/Owner; active ProductionStageId required; sorting variant is not this screen.


## Complete visual layout and hierarchy


Header: التشغيل eyebrow, تشغيل الدفعة title, source estimate disclaimer and اختيار دفعة أخرى /Operations. No recipe progress tracker or automatic next stage.
At 1440/1366 use full-width context band for Date and ProductionStageId, then two substantial quantity ledgers on right/main 8 columns and compact reconciliation evidence left 4 columns. Inputs precede outputs in logical reading order. Input row: batch select displaying item/lot/available, availability/date helper, KG and remove. Existing “دمج كمية من دفعة أخرى” disclosure holds add-input. Output ledger contains normal active output items/KG/remove and add-line.
Separate waste section directly after normal outputs: “هالك قابل للبيع” is an output item ledger with add-waste, not a write-off; then WasteKg “هالك تالف كجم” and WasteReason. Preserve normal and sellable rows as one Lines array. Do not hide waste controls solely because quantity is 0.
Reconciliation area displays exact source output concepts: total input, good output, combined sellable+discarded waste, difference, mass-message; manufacturing-total new cost, yield-rate, waste-rate. The discrepancy state has readable text in addition to border; never mark balanced from rounded figures alone.
Cost area: CostPerKg (new operation only), source warning that consumed material/prior costs transfer automatically, no double entry/overhead; advanced OtherDirectCost and Notes. Confirm-transformation is normal olive creation submit at footer with /Operations return. New cost preview is not total historical output cost. Preserve all source notices.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | T42-01 | Context | Date native and ProductionStageId active stage select; title/estimate note; /Operations links. | Top context |
| [ ] | T42-02 | Inputs | Inputs[i].BatchId/Quantity; batch option item, number, available, data-available, data-date; availability helper; remove row. | Input ledger |
| [ ] | T42-03 | Merge | Existing disclosure “دمج كمية من دفعة أخرى”,#add-input; distinct selected batches. | Below inputs |
| [ ] | T42-04 | Normal outputs | Lines[i].ItemId/Quantity, normal item options, each removal,#add-line and output-template. | Output ledger |
| [ ] | T42-05 | Sellable waste | SellableWaste item/quantity rows in #waste-lines;#add-waste and waste-template; part of same Lines binding. | Separate output subsection |
| [ ] | T42-06 | Discarded loss | WasteKg .001>=0; WasteReason required when discarded>0; reason label includes measurement difference. | After sellable waste |
| [ ] | T42-07 | Mass preview | mass-input, mass-good, mass-waste, mass-difference, mass-difference-card, mass-message; combined waste and exact balance distinct. | Reconciliation |
| [ ] | T42-08 | New direct costs | CostPerKg .0001>=0; manufacturing-total, yield-rate, waste-rate; OtherDirectCost .01 and Notes in advanced disclosure. | Cost group |
| [ ] | T42-09 | Cost warning | Prior/material cost transfers; enter only new eligible costs; no repeated cost in perKG/additional; no automatic factory overhead. | Visible under new cost |
| [ ] | T42-10 | Submit/state | confirm-transformation “تأكيد التشغيل”, return /Operations; ModelState, RequestKey, antiforgery,#workflow data-transformation. | Footer and annotations |
| [ ] | T42-11 | Success | Same finalized Production Details new ID; no editable draft; source trace/cancellation on existing detail only. | Linked result frame |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; editing 760 px/reconciliation 368 px/24 gap; context 2 fields; inputs and outputs sequenced, not independent browser tabs that hide errors. |
| 1366 | 1102 px; editing 730/review 348/24 gap; input batch select full row if lot label long; quantity/remove next row; all mass fields visible. |
| 1024 | 776 px; single main column:context→inputs→outputs→waste→mass→cost→advanced→submit; mass figures 2×2. |
| 768 | 736 px, nav drawer; batch rows name/select with KG at side when fits; outputs same; waste separate ruled subsection; mass 2×2 and cost preview wraps. |
| 360 | 336 px; full width stage/date, then named input fieldsets: batch select, availability/date, KG+remove; add-input disclosure beneath. Output item andKG below each; normal and sellable outputs visibly different subheadings. WasteKg and reason stacked. Four mass metrics as two-column ruled matrix, blocking mass-message full width below. CostPerKg, manufacturing-total, rates then warning and advanced fields. One ordinary submit at page end; no tiny sidebar, no swipe progress tabs, no collapsed hidden invalid losses. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Prefilled batch/stage | Source batchId/stageId prefill only; stage suggestion does not establish mandatory order. |
| Merged inputs/multi output | At least 2 inputs plus normal and sellable outputs; indices remain one consistent source graph. |
| Exact imbalance | Input 1.001 versus output 1.000 difference 0.001:rounded display may 0; existing validation remains blocking. Exact difference explanatory treatment is a proposed presentation variant, not approved formatter replacement. |
| Discarded reason missing | WasteKg>0 opens loss reason error with source message; no generated reason/auto balance action. |
| Batch unavailable/date/stale | Existing availability/date/stock server errors point to row; no auto replace/reserve. |
| Cost advanced open | OtherDirectCost and Notes visible; warning about double entry and overhead stays. |
| Saving/error/success | Serialize precise values/key/token before busy; server authoritative; invalid redisplay retains arrays; success details, not draft. |
| No stage/items/batches | Specific missing choices; existing Operations back link; no invented all-discarded posting or catalog import. |

## Fixture data and numeric specimens

Illustrative input 1,000.000 KG, normal output 920.000, sellable waste 50.000, discarded 30.000 with reason “شوائب مستبعدة”; balanced. New CostPerKg 0.7500, OtherDirectCost 100.00 gives new direct 850.00, subject to server calculation. Historical consumed cost is additional saved cost, not re-entered here. Separate tiny-imbalance 1.001/1.000 frame and multiple-origin estimate frame.

## Functional preservation warnings


Source-limit annotation: positive KG up to 999999999 with 3 decimals; money up to 999999999 with 2 decimals; unit/per-KG prices up to 999999 with 4 decimals where the existing Rules contract applies. Preserve original VM/native/service checks and messages; do not add a new client range that changes server behavior.
Exact input=all outputs+discarded; positive distinct available inputs;1..100 active output lines, all-discarded unsupported. Sellable waste receives output cost. Service does not enforce a fixed recipe or specifically require a non-waste good output; do not invent either restriction. Historical consumed cost+new direct cost allocated by weight 6 decimals with residual; display 2 may not reconcile visually. No auto-overhead or stock revalue. Keep workflow templates, selectors, names, keys and all source errors.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

Required frame variants: Balanced, MultiInput, MultiOutputSellableWaste, DiscardReasonError, TinyExactMismatch, BatchUnavailable, AdvancedCost, LongLabels, Saving, SuccessDetails.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S42/{width}/{state}. Required widths 1440,1366,1024,768,360. States: Balanced, MultiInput, MultiOutputSellableWaste, DiscardReasonError, TinyExactMismatch, BatchUnavailable, AdvancedCost, LongLabels, Saving, SuccessDetails. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/Production/Create.cshtml](../../Views/Production/Create.cshtml)

```html
<form id="workflow" method="post" class="panel" data-transformation>
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control"/>
<select asp-for="ProductionStageId" class="form-select" required>
<select asp-for="Inputs[i].BatchId" class="form-select batch-select">
<input asp-for="Inputs[i].Quantity" type="number" step=".001" min=".001" class="form-control input-quantity" required/>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" min=".001" step=".001" class="form-control quantity" required/>
<input asp-for="WasteKg" type="number" class="form-control" step=".001" min="0"/>
<input asp-for="WasteReason" class="form-control"/>
<input asp-for="CostPerKg" type="number" class="form-control" step=".0001" min="0"/>
<input asp-for="OtherDirectCost" type="number" class="form-control" step=".01" min="0"/>
<textarea asp-for="Notes" class="form-control">
<select name="Lines[0].ItemId" class="form-select" required>
<input name="Lines[0].Quantity" type="number" min=".001" step=".001" class="form-control quantity" required/>
<select name="Lines[0].ItemId" class="form-select" required>
<input name="Lines[0].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: دمج كمية من دفعة أخرى; تكلفة إضافية وملاحظات

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Production/Create.cshtml:3 | اختيار دفعة أخرى ← |  href="/Operations" |
| Views/Production/Create.cshtml:9 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:10 | + إضافة دفعة داخلة |  type="button" id="add-input" class="btn btn-outline-secondary mt-2" |
| Views/Production/Create.cshtml:14 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:15 | + إضافة ناتج |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Production/Create.cshtml:19 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:20 | + تسجيل هالك قابل للبيع |  type="button" id="add-waste" class="btn btn-sm btn-outline-secondary" |
| Views/Production/Create.cshtml:25 | تأكيد التشغيل |  class="btn btn-primary btn-lg" id="confirm-transformation" |
| Views/Production/Create.cshtml:25 | رجوع |  href="/Operations" |
| Views/Production/Create.cshtml:27 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:28 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
