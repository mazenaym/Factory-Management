# B00 — Purchase Entry — Purchases/Create

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S47](../ui-ux-audit/screens-and-actions.md#s47-purchasescreate), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S47, X06, X11, X01; related S46/S48/S58/S59.

Role: Finance Admin/Owner; ordinary creation not a draft editor.

## Complete visual layout and hierarchy


Header title “إضافة وارد”, single line source purpose and outlined “رجوع للسجل” /Purchases. Inside form: right wide editing column 760 px and left 368 px summary at 1440,24 px gap; at 1366 right 730, left 348. Natural DOM reading order supplier/date→lines→payment→advanced→submit; side review is visual layout, not a second form.
Context band: date 280 px plus supplier group remaining width; supplier search input and native select are separate controls, with “+ مورد جديد” aligned beside select label. Keep supplier list search visible, not replaced by new asynchronous autocomplete.
Line ledger: row ordinal, item select, quantity KG, unit price, total preview and named removal. Minimum item width 250, KG120, price 140, total 130; at 1366 use row header/item full width when needed rather than shrink font. Add line below ledger. No visible lot/warehouse/tax/discount/upload controls.
Summary: invoice total, editable Paid “المدفوع الآن”, remaining; small note combined invoice/stock/payment posting. Payment method/notes in existing advanced disclosure with Cash, BankTransfer, Other and cheque-account note. Submit olive “حفظ الوارد”; safe Back neutral, aligned in normal-flow footer. Row remove quiet contextual danger, no posted purchase delete.
Inline supplier dialog 560 px: title, close, Name required max 160, Phone optional max 50, inline error; primary “حفظ واختيار المورد”, secondary “رجوع للفاتورة”. Dialog belongs to independent form; selected supplier changes only after successful JSON, invoice stays intact.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | P47-01 | Context | Date native; SupplierId select plus separate search data-filter-select=SupplierId; new supplier trigger #new-party. | Context band |
| [ ] | P47-02 | Line editor | Lines[i].ItemId/Quantity/UnitPrice; computed line-total; quantity .001, price .0001, min nonnegative price; each remove. | Ledger |
| [ ] | P47-03 | Add line | Existing #add-line plus correct first/middle/last row remove/renumber. | Ledger footer |
| [ ] | P47-04 | Payment summary | document-total; Paid .01>=0; remaining-total, ج.م. | Review column |
| [ ] | P47-05 | Advanced | PaymentMethod Cash/BankTransfer/Other; Notes; cheque through Accounts and counts upon cashing. | Disclosure |
| [ ] | P47-06 | Submission/back | حفظ الوارد existing POST; header/footer /Purchases (back); combined posting note. | Normal footer |
| [ ] | P47-07 | Token/errors | Hidden RequestKey, antiforgery, ModelState All, raw numeric datasets; not visible form fields. | Implementation annotation |
| [ ] | P47-08 | Supplier modal | Name<=160 required, Phone<=50 optional; close, cancel, save/select; explicit token and FormData POST /Suppliers/CreateInline, JSON{id, name}; HTTP400 errors. | Dialog state |
| [ ] | P47-09 | Success navigation | Purchase POST→/Purchases/Details new ID; modal stays in invoice, append/select option, options-updated, focus selector. | Storyboard only |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px;760 editor/368 review/24 gap; line columns measured, review top aligned, footer below same form. |
| 1366 | 1102 px;730 editor/348 review/24 gap; item may first row then quantity/price/total subrow; never use 10 px labels. |
| 1024 | 776 px; single column, context 2 columns where fits; line item first then three quantity/price/total cells; payment review below items, submit normal flow. |
| 768 | 736 px drawer; line item full row, quantity/price/preview second; per-row remove beside item; context supplier/date wrap by min width. |
| 360 | 336 px; date then Supplier search/select/new link; each line named “الصنف1” with item select full width; KG and price two~160 px fields below, amount preview+remove next line. Add line full width; invoice total row then Paid field then remaining row; advanced method/notes full width; submit/back normal flow. Supplier dialog near full width, Name then Phone, error above footer, keyboard can scroll to close/save. This is an item editor, not cards replacing complete fields. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| One-line/many lines | One complete initial row; two-line and a 100-line extreme fixture, no quantity prefilled invented rules. |
| Precision focus/blur | Raw KG 1.001 and price 1.2345 on focus; formatted display rounded baseline on blur; designer annotation raw values preserved. |
| Supplier dialog open/error/busy/success | Retain invoice values; disable only valid dialog submission after FormData; error retains name/phone; success select and focus, no invoice posting. |
| Invalid invoice | Empty Supplier, non positive quantity, paid greater than total, invalid unit price or server failure: preserve exact Arabic ModelState. Purchases do not have a stock-availability maximum. |
| Invoice busy | After valid serialized POST, busy button; server authority, no auto-retry; key retained on failure. |
| Empty catalog/search | No select options versus no search match; do not invent item-create inline or material upload. |
| Success | Existing details route finalized; no stay in draft/save again label. |

## Fixture data and numeric specimens

Illustrative supplier “شركة النور لتوريد الخامات”; first line 500 KG×8.25=4,125.00ج.م; second 125 KG×12.40=1,550.00; total 5,675.00, paid 2,000.00, remaining 3,675.00. Separate precision frame raw 1.001 KG and price 1.2345 (do not infer posted total from rounded display). Modal fixture “مؤسسة الأمانة”, Phone optional.

## Functional preservation warnings


Source-limit annotation: positive KG up to 999999999 with 3 decimals; money up to 999999999 with 2 decimals; unit/per-KG prices up to 999999 with 4 decimals where the existing Rules contract applies. Preserve original VM/native/service checks and messages; do not add a new client range that changes server behavior.
Server rounded line totals authoritative;1..100 active items, positive KG3 decimals, price 4, paid<=total. Creates finalized invoice, lots, self origin, supplier debt and optional initial settlement together; no invoice edit/draft/tax/discount/upload. Supplier modal must not nest inside invoice form or lose RequestKey/lines. No universal retry; preserve idempotent key and global antiforgery. Unposted row remove is not purchase cancellation.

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

SCREEN: Purchase Entry — Purchases/Create; sourceID S47; Arabic workingtitle إضافة وارد.
Role: Finance Admin/Owner; ordinary creation not a draft editor.


## Complete visual layout and hierarchy


Header title “إضافة وارد”, single line source purpose and outlined “رجوع للسجل” /Purchases. Inside form: right wide editing column 760 px and left 368 px summary at 1440,24 px gap; at 1366 right 730, left 348. Natural DOM reading order supplier/date→lines→payment→advanced→submit; side review is visual layout, not a second form.
Context band: date 280 px plus supplier group remaining width; supplier search input and native select are separate controls, with “+ مورد جديد” aligned beside select label. Keep supplier list search visible, not replaced by new asynchronous autocomplete.
Line ledger: row ordinal, item select, quantity KG, unit price, total preview and named removal. Minimum item width 250, KG120, price 140, total 130; at 1366 use row header/item full width when needed rather than shrink font. Add line below ledger. No visible lot/warehouse/tax/discount/upload controls.
Summary: invoice total, editable Paid “المدفوع الآن”, remaining; small note combined invoice/stock/payment posting. Payment method/notes in existing advanced disclosure with Cash, BankTransfer, Other and cheque-account note. Submit olive “حفظ الوارد”; safe Back neutral, aligned in normal-flow footer. Row remove quiet contextual danger, no posted purchase delete.
Inline supplier dialog 560 px: title, close, Name required max 160, Phone optional max 50, inline error; primary “حفظ واختيار المورد”, secondary “رجوع للفاتورة”. Dialog belongs to independent form; selected supplier changes only after successful JSON, invoice stays intact.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | P47-01 | Context | Date native; SupplierId select plus separate search data-filter-select=SupplierId; new supplier trigger #new-party. | Context band |
| [ ] | P47-02 | Line editor | Lines[i].ItemId/Quantity/UnitPrice; computed line-total; quantity .001, price .0001, min nonnegative price; each remove. | Ledger |
| [ ] | P47-03 | Add line | Existing #add-line plus correct first/middle/last row remove/renumber. | Ledger footer |
| [ ] | P47-04 | Payment summary | document-total; Paid .01>=0; remaining-total, ج.م. | Review column |
| [ ] | P47-05 | Advanced | PaymentMethod Cash/BankTransfer/Other; Notes; cheque through Accounts and counts upon cashing. | Disclosure |
| [ ] | P47-06 | Submission/back | حفظ الوارد existing POST; header/footer /Purchases (back); combined posting note. | Normal footer |
| [ ] | P47-07 | Token/errors | Hidden RequestKey, antiforgery, ModelState All, raw numeric datasets; not visible form fields. | Implementation annotation |
| [ ] | P47-08 | Supplier modal | Name<=160 required, Phone<=50 optional; close, cancel, save/select; explicit token and FormData POST /Suppliers/CreateInline, JSON{id, name}; HTTP400 errors. | Dialog state |
| [ ] | P47-09 | Success navigation | Purchase POST→/Purchases/Details new ID; modal stays in invoice, append/select option, options-updated, focus selector. | Storyboard only |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px;760 editor/368 review/24 gap; line columns measured, review top aligned, footer below same form. |
| 1366 | 1102 px;730 editor/348 review/24 gap; item may first row then quantity/price/total subrow; never use 10 px labels. |
| 1024 | 776 px; single column, context 2 columns where fits; line item first then three quantity/price/total cells; payment review below items, submit normal flow. |
| 768 | 736 px drawer; line item full row, quantity/price/preview second; per-row remove beside item; context supplier/date wrap by min width. |
| 360 | 336 px; date then Supplier search/select/new link; each line named “الصنف1” with item select full width; KG and price two~160 px fields below, amount preview+remove next line. Add line full width; invoice total row then Paid field then remaining row; advanced method/notes full width; submit/back normal flow. Supplier dialog near full width, Name then Phone, error above footer, keyboard can scroll to close/save. This is an item editor, not cards replacing complete fields. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| One-line/many lines | One complete initial row; two-line and a 100-line extreme fixture, no quantity prefilled invented rules. |
| Precision focus/blur | Raw KG 1.001 and price 1.2345 on focus; formatted display rounded baseline on blur; designer annotation raw values preserved. |
| Supplier dialog open/error/busy/success | Retain invoice values; disable only valid dialog submission after FormData; error retains name/phone; success select and focus, no invoice posting. |
| Invalid invoice | Empty Supplier, non positive quantity, paid greater than total, invalid unit price or server failure: preserve exact Arabic ModelState. Purchases do not have a stock-availability maximum. |
| Invoice busy | After valid serialized POST, busy button; server authority, no auto-retry; key retained on failure. |
| Empty catalog/search | No select options versus no search match; do not invent item-create inline or material upload. |
| Success | Existing details route finalized; no stay in draft/save again label. |

## Fixture data and numeric specimens

Illustrative supplier “شركة النور لتوريد الخامات”; first line 500 KG×8.25=4,125.00ج.م; second 125 KG×12.40=1,550.00; total 5,675.00, paid 2,000.00, remaining 3,675.00. Separate precision frame raw 1.001 KG and price 1.2345 (do not infer posted total from rounded display). Modal fixture “مؤسسة الأمانة”, Phone optional.

## Functional preservation warnings


Source-limit annotation: positive KG up to 999999999 with 3 decimals; money up to 999999999 with 2 decimals; unit/per-KG prices up to 999999 with 4 decimals where the existing Rules contract applies. Preserve original VM/native/service checks and messages; do not add a new client range that changes server behavior.
Server rounded line totals authoritative;1..100 active items, positive KG3 decimals, price 4, paid<=total. Creates finalized invoice, lots, self origin, supplier debt and optional initial settlement together; no invoice edit/draft/tax/discount/upload. Supplier modal must not nest inside invoice form or lose RequestKey/lines. No universal retry; preserve idempotent key and global antiforgery. Unposted row remove is not purchase cancellation.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

Required frame variants: OneLine, TwoLines, PrecisionFocused, AdvancedOpen, NewSupplier, InlineError, InvoiceValidation, PaidAboveTotal, Saving, SuccessDetailsLink, Long 100 Lines.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S47/{width}/{state}. Required widths 1440,1366,1024,768,360. States: OneLine, TwoLines, PrecisionFocused, AdvancedOpen, NewSupplier, InlineError, InvoiceValidation, PaidAboveTotal, Saving, SuccessDetailsLink, Long 100 Lines. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/Purchases/Create.cshtml](../../Views/Purchases/Create.cshtml)

```html
<form id="workflow" method="post" class="panel">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control" />
<input type="search" class="form-control mb-2" data-filter-select="SupplierId" placeholder="ابحث عن المورد" aria-label="ابحث عن المورد"/>
<select asp-for="SupplierId" class="form-select" required>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
<input asp-for="Lines[i].UnitPrice" type="number" step=".0001" min="0" class="form-control price" required/>
<input asp-for="Paid" type="number" class="form-control" min="0" step=".01"/>
<select asp-for="PaymentMethod" class="form-select">
<textarea asp-for="Notes" class="form-control">
<form action="/Suppliers/CreateInline" method="post" data-inline-party data-target-select="SupplierId">
<input id="new-party-name" name="Name" class="form-control" maxlength="160" required/>
<input id="new-party-phone" name="Phone" class="form-control" maxlength="50"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: طريقة الدفع وملاحظات

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Purchases/Create.cshtml:3 | رجوع للسجل ← |  href="/Purchases" class="btn btn-outline-secondary" |
| Views/Purchases/Create.cshtml:9 | + مورد جديد |  type="button" class="btn btn-sm btn-outline-primary" data-bs-toggle="modal" data-bs-target="#new-party" |
| Views/Purchases/Create.cshtml:20 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Purchases/Create.cshtml:22 | + إضافة صنف |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Purchases/Create.cshtml:25 | حفظ الوارد |  class="btn btn-primary btn-lg" |
| Views/Purchases/Create.cshtml:25 | رجوع |  href="/Purchases" |
| Views/Purchases/Create.cshtml:27 | Icon/conditional |  type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق" |
| Views/Purchases/Create.cshtml:27 | حفظ واختيار المورد |  class="btn btn-primary" |
| Views/Purchases/Create.cshtml:27 | رجوع للفاتورة |  type="button" class="btn btn-light" data-bs-dismiss="modal" |
