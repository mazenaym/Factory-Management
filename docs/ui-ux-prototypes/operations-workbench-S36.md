# B00 — Operations Workbench — Operations/Index

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S36](../ui-ux-audit/screens-and-actions.md#s36-operationsindex), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S36, X05, X01; related S31/S32/S47/S54/S55/S41/S42/S52.

Role: Finance Admin/Owner; displayed costs remain Finance data.

## Complete visual layout and hierarchy


Header: existing title/subtitle and “السجلات والمخزون” disclosure with Inventory, Sorting history, Production history. No new scheduling control or dragging.
Selected view at 1440/1366 uses right 360 px evidence/task column and left remaining browse ledger,24 px gap. Selected object panel starts item name, lot number and stored material stage; four facts original suppliers/origins, original receipt dates, original KG, available KG. Five-stage existing journey labels remain a quiet textual rail with current marker, captioned guidance—not a mandatory progress wizard. Below, ordinary suggested creation action, then alter native-operation/merge disclosure. Origin disclosure and child-batch links below, with source estimate warning.
Browse ledger has title “دفعة أخرى” when selected or “اختر الدفعة / النقلة” without selection; add purchase link; search q by supplier/material/lot; page-result count. Replace visually separate kanban cards with stage-grouped compact ledger bands; each stage heading retains source labels/count/conditional empty. Each lot row contains Inventory trace ID link, item, available KG, receipt date, available cost/KG and its Operations select link. No drag/drop, scheduling, state move or invented stage filter.
When no selection, browse full width; selected state uses same data and alignment. Show all supplied stage groups in vertical natural flow—no forced seven-column strip. Per-page counts not global inventory counts. Preserve skipped empty SellableWaste/Other groups.
Children below selected panel show name, ID, available KG and Operations?batchId; consumed selected lot replaces production/sale creation actions with source consumption notice and child navigation. Search/paging do not silently retain lost selected context; document current behavior.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | O36-01 | Header/history | Title/help; disclosure /Inventory,/Sorting,/Production. | Header secondary |
| [ ] | O36-02 | Selected facts | Item, number, stage, origins/original suppliers, original receipt dates, original KG, available KG. | Right detail panel |
| [ ] | O36-03 | Journey | وارد, فرز, كسارة, خرازة, منتج نهائي, current stage marker; existing estimate/current stage disclaimer. | Quiet guide |
| [ ] | O36-04 | Suggested creation | Mixed→/Sorting/Create?batchId; SortedRaw/Crushed→/Production/Create?batchId&stageId={suggested}; other available→/Sales/Create?itemId. | Ordinary olive contextual action |
| [ ] | O36-05 | Alternatives | تشغيل آخر / دمج دفعات→Sorting?batchId or Production?batchId without forced stage. | Disclosure always reachable |
| [ ] | O36-06 | Consumed/children | Consumed notice; child item, number, available KG→/Operations?batchId={child}; no disabled fake post. | Selected panel |
| [ ] | O36-07 | Origin trace | Origin lot/party-or-opening/original KG; estimated proportion note;/Inventory/Details/{selected Id}. | Evidence disclosure |
| [ ] | O36-08 | Browse/search | q field+بحث; add purchase /Purchases/Create; current page count. | Browseheader |
| [ ] | O36-09 | Stage ledger | Every provided MaterialStage group, existing guidance heading/count, conditional empty; not only four stages. | Vertical stagebands |
| [ ] | O36-10 | Batch rows | Lot trace /Inventory/Details/{id}, item, available KG, date, cost/KG, select Operations?batchId; selected highlight. | Every lot row |
| [ ] | O36-11 | Pagination | Previous iffpage>1; next iff current count 30; sameq query; no claimed total/end. | Browsefooter |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; right 360 px selected evidence, left 768 px grouped browse,24 gap; no seven min width kanban columns. |
| 1366 | 1102 px; right 344 px, left 734 px,24 gap; row name wraps, amount/tabular column fixed, select action wraps under name if needed. |
| 1024 | 776 px; selected summary full width before browser; four facts 2×2; journey wraps without cropping; stage ledger full width. |
| 768 | 736 px drawer; same selected-before-browse order; facts 2 columns; children two-line links; batch row name+ID and quantity/cost columns, date+select second line. |
| 360 | 336 px; selected lot compact header, original/available two-value row, origins/date text rows; journey two-line labelled guide; creation action then alternatives; source/children disclosures; search above vertical stagebands. Lot rows use ID+material first line, available/date second, unit cost+select third, trace I Dlink retained. No horizontal stage carousel, draggesture or generic status cards. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| No selection | Browse all provided current page stages, existing source selection links; no fake workflow empty. |
| Available/Mixed | Sorting suggested; stage facts and alternatives visible. |
| Available/SortedRaw-or-Crushed | Suggested Production with existing stageId; missing/mismatched suggestion acknowledged, not invented required stage. |
| Available/other | Sale link says from material, not this reserved batch; itemId only. |
| Consumed with children | No suggested mutation; child links and full origin trace remain. |
| Source opening/multiple | Opening origin labelled opening, not supplier name; estimated ancestry note. |
| Empty search/stage | No matching available lot; stage empty as provided; ignored conditional empty groups not revived. |
| Pagination/search | q submission and paging currently lose batch context; design does not promise persistent selection. |
| Long data/focus | Long item/suppliers wrap; keyboard reaches select, trace, alternates, source; no hover-only actions. |

## Fixture data and numeric specimens

Illustrative Mixed LOT-2026-001 available 1,000.00 KG, original 1,200.00 KG; two origins including supplier/opening; child LOT-2026-006 available 600 KG. Provide consumed alternate and SortedRaw suggested stage cases. Browse fixture includes all supplied stages including SellableWaste where non empty. Values for illustrativecost 4.25ج.م/KG remain display-only.

## Functional preservation warnings

Journey labels and stage suggestion are guidance, not enforced recipe. Source sale prefill selects item only; FIFO may consume another lot. No stock reservation, dragmove, new stage filter/cross page count. Origin contributions are estimates. Current search/paging may reset selection; preserve routeparams rather than silently repairing queries. Costs historical available cost/KG, no market revalue.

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

SCREEN: Operations Workbench — Operations/Index; sourceID S36; Arabic workingtitle تشغيل دفعة.
Role: Finance Admin/Owner; displayed costs remain Finance data.


## Complete visual layout and hierarchy


Header: existing title/subtitle and “السجلات والمخزون” disclosure with Inventory, Sorting history, Production history. No new scheduling control or dragging.
Selected view at 1440/1366 uses right 360 px evidence/task column and left remaining browse ledger,24 px gap. Selected object panel starts item name, lot number and stored material stage; four facts original suppliers/origins, original receipt dates, original KG, available KG. Five-stage existing journey labels remain a quiet textual rail with current marker, captioned guidance—not a mandatory progress wizard. Below, ordinary suggested creation action, then alter native-operation/merge disclosure. Origin disclosure and child-batch links below, with source estimate warning.
Browse ledger has title “دفعة أخرى” when selected or “اختر الدفعة / النقلة” without selection; add purchase link; search q by supplier/material/lot; page-result count. Replace visually separate kanban cards with stage-grouped compact ledger bands; each stage heading retains source labels/count/conditional empty. Each lot row contains Inventory trace ID link, item, available KG, receipt date, available cost/KG and its Operations select link. No drag/drop, scheduling, state move or invented stage filter.
When no selection, browse full width; selected state uses same data and alignment. Show all supplied stage groups in vertical natural flow—no forced seven-column strip. Per-page counts not global inventory counts. Preserve skipped empty SellableWaste/Other groups.
Children below selected panel show name, ID, available KG and Operations?batchId; consumed selected lot replaces production/sale creation actions with source consumption notice and child navigation. Search/paging do not silently retain lost selected context; document current behavior.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | O36-01 | Header/history | Title/help; disclosure /Inventory,/Sorting,/Production. | Header secondary |
| [ ] | O36-02 | Selected facts | Item, number, stage, origins/original suppliers, original receipt dates, original KG, available KG. | Right detail panel |
| [ ] | O36-03 | Journey | وارد, فرز, كسارة, خرازة, منتج نهائي, current stage marker; existing estimate/current stage disclaimer. | Quiet guide |
| [ ] | O36-04 | Suggested creation | Mixed→/Sorting/Create?batchId; SortedRaw/Crushed→/Production/Create?batchId&stageId={suggested}; other available→/Sales/Create?itemId. | Ordinary olive contextual action |
| [ ] | O36-05 | Alternatives | تشغيل آخر / دمج دفعات→Sorting?batchId or Production?batchId without forced stage. | Disclosure always reachable |
| [ ] | O36-06 | Consumed/children | Consumed notice; child item, number, available KG→/Operations?batchId={child}; no disabled fake post. | Selected panel |
| [ ] | O36-07 | Origin trace | Origin lot/party-or-opening/original KG; estimated proportion note;/Inventory/Details/{selected Id}. | Evidence disclosure |
| [ ] | O36-08 | Browse/search | q field+بحث; add purchase /Purchases/Create; current page count. | Browseheader |
| [ ] | O36-09 | Stage ledger | Every provided MaterialStage group, existing guidance heading/count, conditional empty; not only four stages. | Vertical stagebands |
| [ ] | O36-10 | Batch rows | Lot trace /Inventory/Details/{id}, item, available KG, date, cost/KG, select Operations?batchId; selected highlight. | Every lot row |
| [ ] | O36-11 | Pagination | Previous iffpage>1; next iff current count 30; sameq query; no claimed total/end. | Browsefooter |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px; right 360 px selected evidence, left 768 px grouped browse,24 gap; no seven min width kanban columns. |
| 1366 | 1102 px; right 344 px, left 734 px,24 gap; row name wraps, amount/tabular column fixed, select action wraps under name if needed. |
| 1024 | 776 px; selected summary full width before browser; four facts 2×2; journey wraps without cropping; stage ledger full width. |
| 768 | 736 px drawer; same selected-before-browse order; facts 2 columns; children two-line links; batch row name+ID and quantity/cost columns, date+select second line. |
| 360 | 336 px; selected lot compact header, original/available two-value row, origins/date text rows; journey two-line labelled guide; creation action then alternatives; source/children disclosures; search above vertical stagebands. Lot rows use ID+material first line, available/date second, unit cost+select third, trace I Dlink retained. No horizontal stage carousel, draggesture or generic status cards. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| No selection | Browse all provided current page stages, existing source selection links; no fake workflow empty. |
| Available/Mixed | Sorting suggested; stage facts and alternatives visible. |
| Available/SortedRaw-or-Crushed | Suggested Production with existing stageId; missing/mismatched suggestion acknowledged, not invented required stage. |
| Available/other | Sale link says from material, not this reserved batch; itemId only. |
| Consumed with children | No suggested mutation; child links and full origin trace remain. |
| Source opening/multiple | Opening origin labelled opening, not supplier name; estimated ancestry note. |
| Empty search/stage | No matching available lot; stage empty as provided; ignored conditional empty groups not revived. |
| Pagination/search | q submission and paging currently lose batch context; design does not promise persistent selection. |
| Long data/focus | Long item/suppliers wrap; keyboard reaches select, trace, alternates, source; no hover-only actions. |

## Fixture data and numeric specimens

Illustrative Mixed LOT-2026-001 available 1,000.00 KG, original 1,200.00 KG; two origins including supplier/opening; child LOT-2026-006 available 600 KG. Provide consumed alternate and SortedRaw suggested stage cases. Browse fixture includes all supplied stages including SellableWaste where non empty. Values for illustrativecost 4.25ج.م/KG remain display-only.

## Functional preservation warnings

Journey labels and stage suggestion are guidance, not enforced recipe. Source sale prefill selects item only; FIFO may consume another lot. No stock reservation, dragmove, new stage filter/cross page count. Origin contributions are estimates. Current search/paging may reset selection; preserve routeparams rather than silently repairing queries. Costs historical available cost/KG, no market revalue.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

Required frame variants: NoSelection, SelectedMixed, SelectedCrushed, SelectedConsumedChildren, OpeningOrigins, NoMatches, LongArabic, SourceOpen, AlternativesOpen.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S36/{width}/{state}. Required widths 1440,1366,1024,768,360. States: NoSelection, SelectedMixed, SelectedCrushed, SelectedConsumedChildren, OpeningOrigins, NoMatches, LongArabic, SourceOpen, AlternativesOpen. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/Operations/Index.cshtml](../../Views/Operations/Index.cshtml)

```html
<form class="toolbar" method="get">
<input name="q" value="@Model.Query" class="form-control" placeholder="ابحث بالمورد أو الصنف أو رقم الدفعة" aria-label="بحث الدفعات"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: السجلات والمخزون; تشغيل آخر / دمج دفعات; عرض مصدر الدفعة

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Operations/Index.cshtml:3 | المخزون |  href="/Inventory" |
| Views/Operations/Index.cshtml:3 | سجل الفرز |  href="/Sorting" |
| Views/Operations/Index.cshtml:3 | سجل التشغيل |  href="/Production" |
| Views/Operations/Index.cshtml:8 | ابدأ الفرز ← |  class="btn btn-primary btn-lg" href="/Sorting/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:8 | @(b.Item.Stage==MaterialStage.SortedRaw?"إرسال للكسارة":"إرسال للخرازة") ← |  class="btn btn-primary btn-lg" href="/Production/Create?batchId=@b.Id&stageId=@Model.SuggestedStageId" |
| Views/Operations/Index.cshtml:8 | إضافة صادر من هذا الصنف ← |  class="btn btn-primary btn-lg" href="/Sales/Create?itemId=@b.ItemId" |
| Views/Operations/Index.cshtml:8 | فرز |  href="/Sorting/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:8 | مرحلة تصنيع أخرى أو دمج |  href="/Production/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:9 | التتبع والحركة بالتفصيل ← |  href="/Inventory/Details/@b.Id" |
| Views/Operations/Index.cshtml:10 | @child.ChildBatch.Item.Name@child.ChildBatch.Number@child.ChildBatch.AvailableKg.ToDisplayNumber() كجم متاح ← |  class="batch-choice" href="/Operations?batchId=@child.ChildBatchId" |
| Views/Operations/Index.cshtml:12 | + إضافة وارد |  href="/Purchases/Create" |
| Views/Operations/Index.cshtml:13 | بحث |  class="btn btn-outline-primary" |
| Views/Operations/Index.cshtml:20 | @row.Number |  href="/Inventory/Details/@row.Id" |
| Views/Operations/Index.cshtml:20 | @(stage == MaterialStage.Granulated ? "عرض الدفعة" : "كمّل التشغيل") ← |  class="btn @(stage == MaterialStage.Granulated ? "btn-outline-secondary" : "btn-primary")" href="/Operations?batchId=@row.Id" |
| Views/Operations/Index.cshtml:25 | السابق |  class="btn btn-light" asp-action="Index" asp-route-page="@(Model.Page-1)" asp-route-q="@Model.Query" |
| Views/Operations/Index.cshtml:25 | التالي |  class="btn btn-light" asp-action="Index" asp-route-page="@(Model.Page+1)" asp-route-q="@Model.Query" |
