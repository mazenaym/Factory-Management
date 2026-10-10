# Information architecture — Industrial Olive blueprint
Planning date: 2026-10-09. Documentation only; implementation and visual direction require explicit approval. Existing controller routes remain canonical. This plan reads all seven [audit documents](../ui-ux-audit/application-inventory.md) and preserves their literal control register.

## Navigation model
A right-hand navigation rail anchors daily work. The header contains page title, breadcrumb and one primary action; no global search, notification backend, new permissions or new dashboard calculations are proposed. Finance means the existing Admin/Owner policy, not a new finance role. Employee sees Inventory only; Home retains its redirect. Administrative catalog pages retain Finance access, including Owner.

| Destination / Arabic label | Existing landing | Children and contextual screens | Access |
|---|---|---|---|
| اليوم / Overview | Home/Index S27 | Existing period controls, five quick actions, current stock/debt, activity, due cheques/association deep links | Finance |
| الوارد / Incoming | Purchases/Index S46 | Purchase S47/S48; opening stock S29/S30, also reachable from Inventory; inline supplier X06 | Finance |
| التشغيل / Operations | Operations/Index S36 | Sorting S54–S56; Production S41–S43; selected/consumed batch X05; cost and source links | Finance |
| المخزون / Stock | Inventory/Index S31 | Batch details S32, opening stock S29/S30 Finance only; item context, consumed stock | Authenticated; cost/actions remain conditional |
| الصادر / Outgoing | Sales/Index S51 | Sales S52/S53; inline customer X07; FIFO/manual allocations | Finance |
| الحسابات / Accounts | Accounts/Index S03 | Customer/supplier tabs X04; Customers S17–S19, Suppliers S57–S59; Payment S37; Expenses S22–S25; Cheques S15/S16; Associations S04–S10; financial reversal S26 | Finance |
| العمال والأجور / Workers and pay | Workers/Index S62 | Worker S63/S64; daily Attendance S14, history S11, single entry S12, correction S13; Advances S60/S61; Payroll S38–S40 | Finance |
| التقارير / Reports | Reports/Index S50 | Fourteen general modes P01–P14; profitability S49, six sections P15–P20; print X12 | Finance |
| الإعدادات / Catalogs (rail footer) | More/Index S35 | Items S33/S34; stages S44/S45; expense categories S20/S21; existing More stock/report links retained | Finance |
| Account utilities | Account/Login S01 | Logout POST; password reveal X02; Denied S02; Error S28 recovery | Existing anonymous/authenticated rules |

This makes Inventory a persistent destination rather than burying it inside Operations/More. “Accounts” keeps customer/supplier tab identity; no forced combination of party kinds. All old destinations remain reachable by their existing links, with secondary menus arranged consistently.

## Action taxonomy and placement
| Kind | Placement and concrete existing actions | Safety |
|---|---|---|
| Navigation | Rail destinations, local tabs for history/management/report modes, breadcrumb parent | GET; retain route/query/hash/focusId behavior |
| Primary | One header action: new purchase/sale/expense, daily attendance, create payroll; form submit in review strip | Same POST and validation; finalized invoices are not drafts |
| Secondary | Print current page, cancel editing/back, open full ledger/schedule, single attendance entry, catalogs | Always textual label; available without hover |
| Contextual | Batch sorting/production, sale by item; party payment; installment payment/edit; expense review/reversal | Show exact selected object and eligibility; no invented batch reservation |
| Destructive/corrective | Material/opening/payment cancellation; financial reversal; association/round soft deletion | Distinct vocabulary, reason/confirmation/version where existing; separate disclosures |
| Administrative | Materials, stages, expense categories, worker/party master maintenance | Finance policy unchanged; no role management/reset UI invented |
| Report views | Named mode/section choices; management-to-report links; cost/lineage evidence | Show effective scope/date basis; never imply net profit or historical closing |

Primary quick actions on Overview remain purchase, operations, sale, expense and payment. Daily attendance is the first action in Workers, and a direct link from its existing worker navigation; no Employee attendance privilege added. Do not turn Logout into GET.

## Page families and discoverability
Every S01–S64 endpoint is assigned in the table above; every P/X variant is specified in [page specifications](page-by-page-ux.md) and [preservation matrix](feature-preservation-matrix.md). Master Edit endpoints retain both id=0 create and existing-ID edit. Association whole/round deletion share a renderer but remain separate entry destinations. Denied is currently plain Content: a designed recovery renderer is a later B presentation task, with policy unchanged. Error keeps request ID; Privacy and the unused association partial remain inactive (X13).

Desktop local subnavigation remains visible beneath the title; at tablet/mobile use a labelled expandable list, never an unlabeled icon or a tab clipped off-screen. Breadcrumb reads parent → object → task in logical RTL order, with document/batch IDs isolated LTR. Back links use known existing parents; retaining additional context in new links is a B task with explicit query regression, not a changed redirect in a POST.

## Proposed journeys
1. Incoming list → purchase → same supplier select/inline create → item lines → existing totals/payment → finalized details → batches or supplier ledger.
2. Operations → selected batch → sorting/production → inputs, outputs and discarded loss → existing weight/cost review → historical details → children/stock.
3. Stock → batch trace → authorized next operation or item-prefilled sale. The sale link means item prefill; it does not select/reserve that batch.
4. Accounts → party account → payment or cheque management; expenses → treatment evidence → review/reversal. Cancellation and reversal stay different.
5. Workers → daily attendance → correction/history → payroll period → draft details/adjustment → finalize → mark paid.
6. Associations → due schedule → partial/full payment → retained payment evidence; trash → eligible restore.
7. Reports → named mode → relevant scope explanation → current page print → existing evidence link.

## Approval boundary
Approve the visual prototype and A/B implementation slices separately from C defect fixes and D additions. No new route, calculation, schema, service workflow, report total, pagination count or recovery transaction is authorized by this blueprint.
