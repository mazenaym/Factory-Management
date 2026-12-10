# TASK-061 — صفحة لكل قسم بدل القوايم المنسدلة

## الفكرة
- **مصدر واحد**: `Helpers/NavigationConfig.cs` فيه كل قسم (key, label, icon, route, description, primary action, children[label, route, icon, description, badgeSource, permission, keywords]) + جدول `Mounts` اللي بيحدد كل controller بقى تحت أنهي URL.
  السايدبار، صفحة القسم، التابات، الـ Breadcrumb، البحث Ctrl+K، "+ جديد"، الـ Bottom Nav، كروت الأقسام في الرئيسية — **والـ routes نفسها** (`Helpers/NavigationRouting.cs`) — كلهم بيقروا من الملف ده.
- **الصلاحيات**: كل شاشة `Permission = "Finance"` (Admin/Owner) إلا أرصدة المخزون ونواقص المخزون (متاحين للموظف زي قبل كده). الشاشة الممنوعة مش بتظهر في السايدبار ولا الكروت ولا التابات ولا البحث، والقسم اللي مالوش ولا شاشة متاحة بيختفي ويرجع 403.
- **مفيش أي تغيير في Backend أو API**: نفس الـ controllers والـ actions؛ اللي اتغير بس الـ URL. صفحة القسم (`ModulesController.Hub`) بتقرا أرقامها من نفس الخدمات اللي الداشبورد بيستخدمها (`WorkbenchReadService.Daily`، `StockAlertService.LowCount`، `OrderReadService.Dashboard`).

## الـ Redirects
- الـ route القديم `{controller}/{action}/{id?}` لسه متسجل، فأي **POST** من صفحة قديمة مفتوحة شغال.
- أي **GET** وصل لـ controller اتنقل عن طريق الـ route القديم بيتعمله **301** للـ URL الجديد مع الـ query string (`UseLegacyNavigationRedirects`). الـ URL الجديد بيتولد من نفس الـ routes، فمفيش جدول redirects منفصل ممكن يبوظ.
- الروابط اللي بتتولد بـ `asp-action`/`Url.Action` في كل الشاشات بقت تطلع الـ URL الجديد تلقائيًا. الروابط المكتوبة يدويًا (`href="/Sales/Create"`) شغالة عن طريق الـ redirect.
- **تعارض متوقع**: `/Sales`, `/Inventory`, `/Production`, `/Purchases`, `/Treasury`, `/Accounts`, `/Workers`, `/Reports` (القوايم القديمة) بقت هي نفسها صفحات الأقسام (الـ path مش case-sensitive). عشان الروابط القديمة اللي فيها فلاتر ماتتكسرش: لو فيه query string بيتعمل 302 للقائمة (`/Sales?q=x` ← `/sales/invoices?q=x`، `/Inventory?itemId=5` ← `/inventory/balances?itemId=5`). من غير query بيفتح صفحة القسم.

## الجدول: القسم ← الشاشة ← الـ route القديم ← الـ route الجديد

| القسم (Hub) | الشاشة | القديم | الجديد |
|---|---|---|---|
| الإنتاج `/production` | لوحة التشغيل | `/Operations` | `/production/workbench` |
| | سجل الفرز | `/Sorting` | `/production/sorting` |
| | أوامر التشغيل | `/Production` | `/production/orders` |
| | مراحل الإنتاج | `/ProductionStages` | `/production/stages` |
| المخزون `/inventory` | أرصدة المخزون | `/Inventory` | `/inventory/balances` |
| | نواقص المخزون | `/StockAlerts` | `/inventory/alerts` |
| | جرد المخزون | `/StockCounts` | `/inventory/counts` |
| | تسويات المخزون | `/InventoryAdjustments` | `/inventory/adjustments` |
| | الأصناف | `/Items` | `/inventory/items` |
| | رصيد افتتاحي | `/Inventory/Opening` | `/inventory/opening` (+ `/inventory/opening/details/{id}`) |
| المبيعات `/sales` | فواتير البيع | `/Sales` | `/sales/invoices` |
| | أوامر البيع | `/SalesOrders` | `/sales/orders` |
| | عروض الأسعار | `/Quotations` | `/sales/quotations` |
| | مرتجعات البيع | `/SalesReturns` | `/sales/returns` |
| | العملاء | `/Customers` | `/sales/customers` |
| | قوائم الأسعار | `/PriceLists` | `/sales/price-lists` |
| المشتريات `/purchases` | فواتير الشراء | `/Purchases` | `/purchases/invoices` |
| | أوامر الشراء | `/PurchaseOrders` | `/purchases/orders` |
| | مرتجعات الشراء | `/PurchaseReturns` | `/purchases/returns` |
| | الموردين | `/Suppliers` | `/purchases/suppliers` |
| الخزينة `/treasury` | الخزائن والبنوك | `/Treasury` | `/treasury/accounts` |
| | ملخص اليوم | `/Treasury/Daily` | `/treasury/daily` |
| | حركة الخزينة | `/Treasury/Movements` | `/treasury/movements` |
| | سند قبض / صرف | `/Payments/Pay` | `/treasury/payments/Pay` |
| | تحويل بين الحسابات | `/Treasury/Transfer` | `/treasury/transfer` |
| | الشيكات | `/Cheques` | `/treasury/cheques` |
| | التسوية البنكية | `/Reconciliations` | `/treasury/reconciliations` |
| الحسابات `/accounts` | أرصدة العملاء والموردين | `/Accounts` | `/accounts/balances` |
| | المصروفات | `/Expenses` | `/accounts/expenses` |
| | أعمار الديون | `/CommercialTerms/Aging` | `/accounts/aging` (+ `/accounts/aging/party/{id}`) |
| | المحاسبة العامة | `/Accounting` | `/accounts/general` |
| | دفتر اليومية | `/Accounting/Journal` | `/accounts/journal` |
| | الجمعيات | `/Associations` | `/accounts/associations` |
| | السنوات المالية | `/Fiscal` | `/accounts/fiscal` |
| العمال `/workers` | العمال | `/Workers` | `/workers/staff` |
| | حضور اليوم | `/Attendance/Day` | `/workers/attendance/Day` |
| | الأجور | `/Payroll` | `/workers/payroll` |
| | السلف | `/WorkerAdvances` | `/workers/advances` |
| التقارير `/reports` | التقارير التشغيلية | `/Reports` | `/reports/operations` |
| | الربحية | `/Reports/Profitability` | `/reports/profitability` |
| | ميزان المراجعة | `/FinancialReports/TrialBalance` | `/reports/financial/TrialBalance` |
| | قائمة الدخل | `/FinancialReports/IncomeStatement` | `/reports/financial/IncomeStatement` |
| | الميزانية العمومية | `/FinancialReports/BalanceSheet` | `/reports/financial/BalanceSheet` |
| الإعدادات `/settings` | بيانات الشركة والطباعة | `/CompanySettings` | `/settings/company` |
| | إعدادات المحاسبة | `/Accounting/Settings` | `/settings/accounting` |
| | تصنيفات المصروفات | `/ExpenseCategories` | `/settings/expense-categories` |
| | شروط البيع والائتمان | `/CommercialTerms` | `/settings/commercial-terms` |
| | كل الإعدادات | `/More` | `/settings/all` |

باقي الـ actions بتمشي بنفس القاعدة: `/Sales/Details/5` ← `/sales/invoices/Details/5`، `/Treasury/Statement/1` ← `/treasury/accounts/Statement/1`.
اللي **فضل زي ما هو** (مش تحت قسم): `/` (الرئيسية)، `/Account/*`، `/Documents/*`، `/Export/*`، `/FinancialCorrections/*`، `/Factory/*`، `/Home/*`.

## الموبايل والتابلت (< 1024px)
- السايدبار بيختفي، ويظهر Bottom Navigation: الرئيسية، المبيعات، الخزينة، المخزون + "المزيد" (Bottom Sheet فيه باقي الأقسام كـ Grid). جوه قسم من "المزيد"، الزرار بيبقى active ويكتب اسم القسم.
- "+ جديد" بقى FAB عائم بيفتح Bottom Sheet بنفس قائمة الإنشاء.
- الـ Sheets معمولة بـ HTML `popover`، فبتفتح وتقفل (Esc / ضغطة بره) من غير JavaScript.
- زر رجوع في الهيدر: من أي شاشة ← صفحة القسم؛ من صفحة القسم ← الرئيسية.
- التابات sticky تحت الـ Topbar، بتتسحب أفقيًا، والتاب النشط بيتوسّط تلقائيًا. أهداف اللمس ≥ 44px.

## الاختبارات
`e2e/navigation/navigation.spec.cjs` (القائمة المتوقعة في `modules.cjs`) — على 375 و768 و1440:
لكل قسم: فتح من السايدبار / الـ Bottom Nav / "المزيد" ← الكروت بنفس ترتيب الـ config ← كل كارت يفتح الشاشة والتاب الصح active ← المرور على كل التابات ← "نظرة عامة" ترجع للـ Hub؛ مفيش أوفرفلو أفقي؛ اختبار Bottom Nav وSheets وFAB؛ كل الـ redirects القديمة (الحالة + Location)؛ البحث و"+ جديد".
الصور في `docs/ui-audit/nav/`. التشغيل: `cd e2e && npx playwright test` (الاتنين: ui-smoke + navigation).

## محتاج قرار منك
1. **"العملاء" كقسم**: الطلب ذكر "العملاء" ضمن الأقسام، لكن السايدبار الحالي فيه **العمال** والعملاء تحت المبيعات. خليت **العمال** قسم والعملاء تحت المبيعات. لو تقصد قسم مستقل للعملاء (العملاء + الموردين + الأرصدة + أعمار الديون) قولّي.
2. **الأرصدة والأعمار مكررة المعنى**: "أرصدة العملاء والموردين" و"أعمار الديون" في الحسابات، بينما "العملاء" و"الموردين" في المبيعات والمشتريات.
3. **إعدادات المحاسبة** و**شروط البيع والائتمان** و**تصنيفات المصروفات** حطيتهم في الإعدادات، والشاشات التشغيلية بتاعتهم (دفتر اليومية، أعمار الديون، المصروفات) في الحسابات.
4. **شاشات مش في القائمة** وبتاخد مكان القسم بتاع الـ controller: `/treasury/accounts/Transfers` و `/treasury/accounts/Cheques` (محفظة الشيكات) تحت "الخزائن والبنوك"؛ `/sales/orders/Shortfall` و`/sales/orders/Settings` تحت أوامر البيع؛ `/accounts/general/Activation|Integrity|Ledger|Manual` تحت المحاسبة العامة. هل حد منهم يستاهل كارت خاص؟
5. **شاشات فضلت برّه الأقسام**: `/FinancialCorrections` (عكس المصروفات/القيود) و`/Documents`. مقترح: التصحيحات تحت الحسابات.
6. **صفحة الموظف**: الرئيسية للموظف لسه بتحوّله على `/inventory/balances`. ممكن نخليها صفحة قسم المخزون `/inventory` بدل كده.
7. **301 دائم**: المتصفحات بتحفظ الـ 301. لو متوقع تغيّر الـ URLs تاني قريب، نخليها 302 مؤقتًا.
