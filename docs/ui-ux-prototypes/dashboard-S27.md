# B00 — Dashboard — Home/Index

Status: design specification and prompt only; not rendered or visually approved. No production changes.

Mandatory references: [source register S27](../ui-ux-audit/screens-and-actions.md#s27-homeindex), [feature preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [component library](component-library-spec.md), [visual direction](visual-direction.md).

Coverage: S27, X01; related S31/S36/S47/S52/S23/S37/S15/S04/S03/S49/S50.

Role: Finance Admin/Owner; Home still redirects non-Finance to Inventory.

## Complete visual layout and hierarchy


Header 72 px: small existing “دفتر يومك”,24 px heading “أهلاً، نبدأ شغل اليوم”, brief work subtitle and business-date label. No avatar greeting/new account summary.
Zone 1 task ledger: five equally discoverable compact actions in one bordered horizontal register at 1440/1366,~88 px high; labels and one-line help, small optional single-purpose icons. Purchase first in RTL reading order. Do not turn these into giant bright cards.
Zone 2 period control on a shared heading row; Today/7 days/month and “فترة أخرى” disclosure containing from/to date fields and عرض. Under it four small financial register cells: sales, purchases, expenses, collections, each period-labelled. Numbers 24 px, not 56 px.
Zone 3 current-work area: right two-thirds current stock total+top-five linked materials with exact existing proportional tracks; left third “محتاج متابعة” dues list plus top-three positive debts. Both explicitly “الآن”; custom historical dates never relabel these as history. Thin rules divide rows.
Zone 4 signed current customer/supplier net balances in a compact two-value strip plus فتح الحسابات. Distinguish from Accounts positive-debt totals.
Zone 5 recent activity table: process, party/reference, ج.م, date, existing Details; eight records as bounded source provides. Reports link in header.
Zone 6 full-width disclosure “تفاصيل التشغيل والأجور للفترة”: seven existing metrics only, displayed in quiet labelled rows on open. All source notices and empty sentences remain meaningful; no new trend charts or comparisons.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | D27-01 | Header/date | Existing title, subtitle, business-date chip; no new avatar/account metric. | Top header |
| [ ] | D27-02 | Five quick actions | + إضافة وارد → /Purchases/Create; + تشغيل دفعة → /Operations; + إضافة صادر → /Sales/Create; + تسجيل مصروف → /Expenses/Create; + تحصيل / سداد → /Payments/Pay; keep short source help. | Task register, all widths |
| [ ] | D27-03 | Period filters | اليوم /; ٧أيام from=today−6, to=today; الشهر month start..today; فترةأخرى from/to + عرض. | Above period metrics; GET |
| [ ] | D27-04 | Four period metrics | قيمة المبيعات, قيمة المشتريات, المصروفات, التحصيلات; existing metric values and ج.م. | Small register cells |
| [ ] | D27-05 | Current stock | Current KG total, top five material name/KG and proportional track; /Inventory, /Inventory?itemId={id}. | Current section |
| [ ] | D27-06 | Dues | Upcoming 7 days+overdue; cheque amount, party, due, status→ /Cheques?focusId={id}#cheque-{id}; installment effective remaining, name, due→ /Associations?focusId={association Id}#association-{association Id}. | Follow-up rows |
| [ ] | D27-07 | Positive debts | Top three positive debts, name/kind/balance; customer/supplier Details/{id}. | Below dues |
| [ ] | D27-08 | Signed net balances | Current net customer/supplier balances, Accounts links and tab=suppliers. | Balance strip |
| [ ] | D27-09 | Recent activity | Process, party/reference, amount, date, source URL; bounded eight; /Reports. | Recent ledger |
| [ ] | D27-10 | Advanced metrics | تكاليف التشغيل; مدخلات التصنيع والفرز كجم; الناتج الجيد كجم; نسبة الناتج الجيد%; الهالك المستبعد كجم; صافي أجور الفترة; السلف المتبقية. | Labelled disclosure |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px content; five 220 px-ish actions in continuous register;4 metric cells; current stock/follow-up roughly 740/388 with 24 gap; full ledger. |
| 1366 | 1102 px content; action cells shrink only help wraps; current zone~700/378; table 14 px and wrapped names; no lost dues/debt. |
| 1024 | 776 px content; actions 3+2 within same register; metrics 2×2; stock then follow-up full width; compact recent table. |
| 768 | 736 px content, nav drawer; actions 3+2; period custom fields wrap; stock/follow-up sequential; recent still five-column only if measured fit, otherwise two-line ledger rows with explicit labels. |
| 360 | 336 px content; five full-width task rows ~56 px, not swipe cards; period links wrap and custom range two stacked dates; metrics 2×2 small cells; stock uses name and KG then thintrack; dues amount/due under identity; two net balances separate rows; recent event uses process+date top, party/reference below, amount+Details bottom; all seven advanced metrics as labelled rows. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Default/today | All source values represented; current facts visually separated from selected-period figures. |
| Custom period/open | from/to values and العرض present; current stock/debt still label الآن; no invented comparison. |
| No stock/dues/debt/recent | Each empty state independent:source stock notice, no nearby cheques/installments, no positive debt explanation, no period transactions; retain existing navigation. |
| Advanced/open | All seven operation/payroll metrics, including 0/negative where source, not only first three. |
| GET error/navigation | No new inline backend validation contract; retain actual existing response; prototype may annotate error destination rather than invent a dashboard error API. |
| Finance/unauthorized | Render only Finance; non Finance storyboard redirects Inventory, not disabled fake dashboard. |

## Fixture data and numeric specimens

Illustrative date 2026-10-09; selected month; stock total 2,500 KG with five materials and shares consistent; sales 18,000ج.م, purchases 12,000, expenses 1,600, collections 7,000; one overdue cheque and one upcoming installment; customer/supplier signed balances including credit in alternate frame. Recent rows eight, or label bounded source. Fixtures are not audited production data.

## Functional preservation warnings

Period collections preserve current cancellation semantics and differ from Monthly signed settlement events. Stock/balances are current, not date closing. No new net profit, sparkline, total count, global search or receipt. Installment remaining excludes corrected payments. Keep every focusId/hash and itemId deep link; current source search context resets are not silently fixed.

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

SCREEN: Dashboard — Home/Index; sourceID S27; Arabic workingtitle دفتر اليوم.
Role: Finance Admin/Owner; Home still redirects non-Finance to Inventory.


## Complete visual layout and hierarchy


Header 72 px: small existing “دفتر يومك”,24 px heading “أهلاً، نبدأ شغل اليوم”, brief work subtitle and business-date label. No avatar greeting/new account summary.
Zone 1 task ledger: five equally discoverable compact actions in one bordered horizontal register at 1440/1366,~88 px high; labels and one-line help, small optional single-purpose icons. Purchase first in RTL reading order. Do not turn these into giant bright cards.
Zone 2 period control on a shared heading row; Today/7 days/month and “فترة أخرى” disclosure containing from/to date fields and عرض. Under it four small financial register cells: sales, purchases, expenses, collections, each period-labelled. Numbers 24 px, not 56 px.
Zone 3 current-work area: right two-thirds current stock total+top-five linked materials with exact existing proportional tracks; left third “محتاج متابعة” dues list plus top-three positive debts. Both explicitly “الآن”; custom historical dates never relabel these as history. Thin rules divide rows.
Zone 4 signed current customer/supplier net balances in a compact two-value strip plus فتح الحسابات. Distinguish from Accounts positive-debt totals.
Zone 5 recent activity table: process, party/reference, ج.م, date, existing Details; eight records as bounded source provides. Reports link in header.
Zone 6 full-width disclosure “تفاصيل التشغيل والأجور للفترة”: seven existing metrics only, displayed in quiet labelled rows on open. All source notices and empty sentences remain meaningful; no new trend charts or comparisons.

## Feature coverage checklist

Every row below must be visible, reachable or annotated as an existing conditional/hidden contract. Complete it against rendered frames; all are currently unchecked.

| Review | FeatureID | Visible feature/control | Exact requirement / destination | Placement |
| --- | --- | --- | --- | --- |
| [ ] | D27-01 | Header/date | Existing title, subtitle, business-date chip; no new avatar/account metric. | Top header |
| [ ] | D27-02 | Five quick actions | + إضافة وارد → /Purchases/Create; + تشغيل دفعة → /Operations; + إضافة صادر → /Sales/Create; + تسجيل مصروف → /Expenses/Create; + تحصيل / سداد → /Payments/Pay; keep short source help. | Task register, all widths |
| [ ] | D27-03 | Period filters | اليوم /; ٧أيام from=today−6, to=today; الشهر month start..today; فترةأخرى from/to + عرض. | Above period metrics; GET |
| [ ] | D27-04 | Four period metrics | قيمة المبيعات, قيمة المشتريات, المصروفات, التحصيلات; existing metric values and ج.م. | Small register cells |
| [ ] | D27-05 | Current stock | Current KG total, top five material name/KG and proportional track; /Inventory, /Inventory?itemId={id}. | Current section |
| [ ] | D27-06 | Dues | Upcoming 7 days+overdue; cheque amount, party, due, status→ /Cheques?focusId={id}#cheque-{id}; installment effective remaining, name, due→ /Associations?focusId={association Id}#association-{association Id}. | Follow-up rows |
| [ ] | D27-07 | Positive debts | Top three positive debts, name/kind/balance; customer/supplier Details/{id}. | Below dues |
| [ ] | D27-08 | Signed net balances | Current net customer/supplier balances, Accounts links and tab=suppliers. | Balance strip |
| [ ] | D27-09 | Recent activity | Process, party/reference, amount, date, source URL; bounded eight; /Reports. | Recent ledger |
| [ ] | D27-10 | Advanced metrics | تكاليف التشغيل; مدخلات التصنيع والفرز كجم; الناتج الجيد كجم; نسبة الناتج الجيد%; الهالك المستبعد كجم; صافي أجور الفترة; السلف المتبقية. | Labelled disclosure |

## Width-specific layout requirements

| Viewport | Intentional adaptation |
| --- | --- |
| 1440 | 1152 px content; five 220 px-ish actions in continuous register;4 metric cells; current stock/follow-up roughly 740/388 with 24 gap; full ledger. |
| 1366 | 1102 px content; action cells shrink only help wraps; current zone~700/378; table 14 px and wrapped names; no lost dues/debt. |
| 1024 | 776 px content; actions 3+2 within same register; metrics 2×2; stock then follow-up full width; compact recent table. |
| 768 | 736 px content, nav drawer; actions 3+2; period custom fields wrap; stock/follow-up sequential; recent still five-column only if measured fit, otherwise two-line ledger rows with explicit labels. |
| 360 | 336 px content; five full-width task rows ~56 px, not swipe cards; period links wrap and custom range two stacked dates; metrics 2×2 small cells; stock uses name and KG then thintrack; dues amount/due under identity; two net balances separate rows; recent event uses process+date top, party/reference below, amount+Details bottom; all seven advanced metrics as labelled rows. |

## Important interaction, empty and error states

| State | Required visual/behavior treatment |
| --- | --- |
| Default/today | All source values represented; current facts visually separated from selected-period figures. |
| Custom period/open | from/to values and العرض present; current stock/debt still label الآن; no invented comparison. |
| No stock/dues/debt/recent | Each empty state independent:source stock notice, no nearby cheques/installments, no positive debt explanation, no period transactions; retain existing navigation. |
| Advanced/open | All seven operation/payroll metrics, including 0/negative where source, not only first three. |
| GET error/navigation | No new inline backend validation contract; retain actual existing response; prototype may annotate error destination rather than invent a dashboard error API. |
| Finance/unauthorized | Render only Finance; non Finance storyboard redirects Inventory, not disabled fake dashboard. |

## Fixture data and numeric specimens

Illustrative date 2026-10-09; selected month; stock total 2,500 KG with five materials and shares consistent; sales 18,000ج.م, purchases 12,000, expenses 1,600, collections 7,000; one overdue cheque and one upcoming installment; customer/supplier signed balances including credit in alternate frame. Recent rows eight, or label bounded source. Fixtures are not audited production data.

## Functional preservation warnings

Period collections preserve current cancellation semantics and differ from Monthly signed settlement events. Stock/balances are current, not date closing. No new net profit, sparkline, total count, global search or receipt. Installment remaining excludes corrected payments. Keep every focusId/hash and itemId deep link; current source search context resets are not silently fixed.

## Keyboard and focus handoff

Follow the visual reading order in logical DOM order. Annotate Tab route from header/context through each control to footer and subsequent evidence. Link the validation summary to exact fields and open containing disclosures. No hover-only action. Row removal returns focus to the adjacent row/add control; dialog close/success returns to trigger or selected supplier. Navigation drawer traps focus with background inert, Escape and return focus. Native select/radio/date behavior stays intact; do not simulate an inaccessible custom control. Verify 200%zoom and long Arabic copy. Corrective states never receive automatic submit focus.

Required frame variants: Default, today/customperiod, allpanelsempty, dues+credit, longnames, advancedopen, navdrawer/keyboardfocus.
Output: editable visual frames at the five widths, component variants, annotated navigation/hotspots, all required state frames and a featureID→frame/layer mapping. Show all content, not just a hero screenshot. Return unresolved design decisions and rendering issues. No production code or visual-approval claim.

````

## Figma delivery manifest

Frameprefix B00/S27/{width}/{state}. Required widths 1440,1366,1024,768,360. States: Default, today/customperiod, allpanelsempty, dues+credit, longnames, advancedopen, navdrawer/keyboardfocus. Use shared component instances with explicit overrides; featureIDs above map to frame/layernames. Default at all five widths; every state at 1440 and 360 at minimum, with 768 dialog/error variant when applicable. Include natural scrolling and linked continuations for complete content. Review remaining widths for each state before approval.

## Literal source parity appendix

The following source register is preserved verbatim as a contract checklist, not as artwork or a request to implement Razor. Check every form tag,input,link,button,dataset and conditional expression against the design and eventual integration. Shared shell controls also apply. No feature may disappear because a prompt shortened its description.

### Exact inputs/forms

[Views/Home/Index.cshtml](../../Views/Home/Index.cshtml)

```html
<form class="toolbar" method="get">
<input name="from" aria-label="من" type="date" value="@Model.From.ToString("yyyy-MM-dd")" class="form-control"/>
<input name="to" aria-label="إلى" type="date" value="@Model.To.ToString("yyyy-MM-dd")" class="form-control"/>
```

- Table columns: العملية; الطرف / المرجع; القيمة ج.م; التاريخ; التفاصيل
- Disclosures: فترة أخرى; تفاصيل التشغيل والأجور للفترة

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Home/Index.cshtml:6 | + إضافة واردنقلة جديدة أو شراء خام |  href="/Purchases/Create" |
| Views/Home/Index.cshtml:7 | + تشغيل دفعةفرز، كسارة أو خرازة |  href="/Operations" |
| Views/Home/Index.cshtml:8 | + إضافة صادربيع وتحصيل في خطوة |  href="/Sales/Create" |
| Views/Home/Index.cshtml:9 | + تسجيل مصروفسجل مصروفك بسرعة |  href="/Expenses/Create" |
| Views/Home/Index.cshtml:10 | + تحصيل / سدادقبض من عميل أو دفع لمورد |  href="/Payments/Pay" |
| Views/Home/Index.cshtml:12 | اليوم |  href="/" |
| Views/Home/Index.cshtml:12 | ٧ أيام |  href="/?from=@today.AddDays(-6).ToString("yyyy-MM-dd")&to=@today.ToString("yyyy-MM-dd")" |
| Views/Home/Index.cshtml:12 | الشهر |  href="/?from=@(new DateOnly(today.Year,today.Month,1).ToString("yyyy-MM-dd"))&to=@today.ToString("yyyy-MM-dd")" |
| Views/Home/Index.cshtml:12 | عرض |  class="btn btn-primary" |
| Views/Home/Index.cshtml:20 | عرض المخزون ← |  href="/Inventory" |
| Views/Home/Index.cshtml:20 | @s.Name@s.Quantity.ToDisplayNumber() كجم 0 ? Math.Clamp(s.Quantity / m["المخزون الحالي كجم"] * 100, 0, 100) : 0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%"> |  href="/Inventory?itemId=@s.ItemId" |
| Views/Home/Index.cshtml:22 | شيك @c.Amount.ToDisplayNumber() ج.م @c.Party.Name · @c.DueDate.ToString("dd/MM") · @(c.DueDate← |  class="activity-row" href="/Cheques?focusId=@c.Id#cheque-@c.Id" |
| Views/Home/Index.cshtml:23 | @i.SavingAssociation.Name · @((i.Amount-i.Payments.Where(p => p.Correction == null).Sum(p => p.Amount)).ToDisplayNumber()) ج.م مستحق @i.DueDate.ToString("dd/MM")← |  class="activity-row" href="/Associations?focusId=@i.SavingAssociationId#association-@i.SavingAssociationId" |
| Views/Home/Index.cshtml:25 | @p.Name @(p.Kind==PartyKind.Customer?"لينا عنده":"له عندنا")@p.Balance.ToDisplayNumber() |  class="activity-row" href="/@(p.Kind==PartyKind.Customer?"Customers":"Suppliers")/Details/@p.Id" |
| Views/Home/Index.cshtml:28 | لينا عند العملاء · صافي الرصيد@m["مستحق على العملاء"].ToDisplayNumber() ج.م |  href="/Accounts" |
| Views/Home/Index.cshtml:29 | علينا للموردين · صافي الرصيد@m["مستحق للموردين"].ToDisplayNumber() ج.م |  href="/Accounts?tab=suppliers" |
| Views/Home/Index.cshtml:30 | فتح الحسابات ← |  class="btn btn-outline-secondary" href="/Accounts" |
| Views/Home/Index.cshtml:32 | التقارير ← |  href="/Reports" |
| Views/Home/Index.cshtml:34 | عرض ← |  href="@activity.Url" |
