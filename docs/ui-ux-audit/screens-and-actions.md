# Screens and actions

Audit: 2026-10-09 (Africa/Cairo), E:/Projects/inventory. Static source audit. Only these seven Markdown files were written. No application code, database, migrations, calculations or routes were changed. No application startup, seed, migration or database-writing test was run. Runtime rendering, accessibility, actual data and deployed schema remain unverified.

## Register conventions

S01-S64 cover all page endpoints. Every profile states purpose/features/states/workflow, query/paging and preservation dependencies. Literal source controls below preserve exact fields, validation constraints, selectors, transitive partials, buttons and destinations. Razor expressions remain for conditional content. No action defaults current; omitted method defaults GET. Common layout navigation/logout/notifications and scripts also apply.

Global Rules: positive weights <=999999999 with three decimals, nonnegative money <=999999999 with two, material unit price <=999999 with four. Services are authoritative even with sparse annotations. Global antiforgery validates unsafe methods. Razor form helpers or explicit tokens supply tokens. Business forms mostly use native/site.js validation; Login adds unobtrusive validation. Source tags are not rendered-DOM evidence.

## S01: Account/Login

- Route: /Account/Login; arguments: none. ID may be path segment or query.
- Access: Anonymous allowed.
- Purpose, interactions, states and preservation: Existing Identity login: required Email/Password, reveal toggle and autocomplete; combined invalid/locked error, success Home then non-Finance Inventory. ReturnUrl not consumed. Anonymous; token preserved.
- Evidence: [Controllers/AccountController.cs](../../Controllers/AccountController.cs), declaration line 10.
- Views/partials: [Views/Account/Login.cshtml](../../Views/Account/Login.cshtml), [Views/Shared/_ValidationScriptsPartial.cshtml](../../Views/Shared/_ValidationScriptsPartial.cshtml).

### Exact inputs/forms

[Views/Account/Login.cshtml](../../Views/Account/Login.cshtml)

```html
<form asp-controller="Account" asp-action="Login" method="post" class="login-form">
<input asp-for="Email" class="form-control" autocomplete="username" dir="ltr" placeholder="name@example.com" aria-describedby="email-error" spellcheck="false" autocapitalize="none" />
<input asp-for="Password" class="form-control" autocomplete="current-password" dir="ltr" placeholder="أدخل كلمة المرور" aria-describedby="password-error" />
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Account/Login.cshtml:8 | ♻ دفتر المصنعكل شغل اليوم، في مكان واحد |  class="login-brand" asp-controller="Home" asp-action="Index" |
| Views/Account/Login.cshtml:40 | إظهار |  type="button" class="login-password-toggle" aria-controls="Password" aria-pressed="false" aria-label="إظهار كلمة المرور" hidden |
| Views/Account/Login.cshtml:44 | تسجيل الدخول ← |  type="submit" class="btn btn-primary login-submit" |

## S02: Account/Denied

- Route: /Account/Denied; arguments: none. ID may be path segment or query.
- Access: Authenticated.
- Purpose, interactions, states and preservation: Plain Arabic permission-denial Content, authenticated fallback, no layout/recovery link.
- Evidence: [Controllers/AccountController.cs](../../Controllers/AccountController.cs), declaration line 33.
- Content response; no Razor controls.

## S03: Accounts/Index

- Route: /Accounts/Index; arguments: string tab = "customers", string? q = null, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: tab customers/default or suppliers; q/50-page. Positive receivables/payables before credits, near/overdue cheque count, signed current-month expenses. Party details/create/payment; negative balance credit label. Unlike dashboard net balance.
- Evidence: [Controllers/AccountsController.cs](../../Controllers/AccountsController.cs), declaration line 10.
- Views/partials: [Views/Accounts/Index.cshtml](../../Views/Accounts/Index.cshtml), [Views/Shared/_AccountsNav.cshtml](../../Views/Shared/_AccountsNav.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Accounts/Index.cshtml](../../Views/Accounts/Index.cshtml)

```html
<form method="get" class="toolbar">
<input type="hidden" name="tab" value="@Model.Tab"/>
<input name="q" value="@Model.Query" class="form-control" placeholder="ابحث بالاسم" aria-label="ابحث بالاسم"/>
```

- Table columns: الاسم; @(suppliers?"المتبقي له":"المتبقي عليه"); الإجراء
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Accounts/Index.cshtml:3 | + تحصيل / سداد |  class="btn btn-primary" href="/Payments/Pay" |
| Views/Accounts/Index.cshtml:3 | + مصروف |  class="btn btn-outline-primary" href="/Expenses/Create" |
| Views/Accounts/Index.cshtml:4 | شيكات قريبة ومتأخرة@Model.Cheques.Count |  class="metric" href="/Cheques" |
| Views/Accounts/Index.cshtml:4 | مصروفات الشهر@Model.MonthExpenses.ToDisplayNumber() ج.م |  class="metric" href="/Expenses" |
| Views/Accounts/Index.cshtml:6 | + @(suppliers?"مورد جديد":"عميل جديد") |  class="btn btn-outline-primary" href="/@(suppliers?"Suppliers":"Customers")/Edit" |
| Views/Accounts/Index.cshtml:7 | بحث |  class="btn btn-light" |
| Views/Accounts/Index.cshtml:8 | @p.Name |  href="/@(suppliers?"Suppliers":"Customers")/Details/@p.Id" |
| Views/Accounts/Index.cshtml:8 | @(suppliers?"دفع مبلغ":"تحصيل مبلغ") |  class="btn btn-sm btn-outline-primary" href="/Payments/Pay?partyId=@p.Id" |
| Views/Shared/_AccountsNav.cshtml:1 | العملاء |  href="/Accounts" |
| Views/Shared/_AccountsNav.cshtml:1 | الموردين |  href="/Accounts?tab=suppliers" |
| Views/Shared/_AccountsNav.cshtml:1 | المصاريف |  href="/Expenses" |
| Views/Shared/_AccountsNav.cshtml:1 | الشيكات |  href="/Cheques" |
| Views/Shared/_AccountsNav.cshtml:1 | الجمعيات |  href="/Associations" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S04: Associations/Index

- Route: /Associations/Index; arguments: string? month, int page = 1, int? focusId = null, string? q = null. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: month current default; q/12 cards-page; focusId can add outside filter/page. All-association due-month totals/schedule, uncorrected payments, overdue overlap, next future due; each card payout turn/month/current calendar/paid-progress, installment full/partial modal, edit/delete/trash/report/payment-reversal history. Payout is informational not receipt. Search doesn't scope month totals.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 11.
- Views/partials: [Views/Associations/Index.cshtml](../../Views/Associations/Index.cshtml).

### Exact inputs/forms

[Views/Associations/Index.cshtml](../../Views/Associations/Index.cshtml)

```html
<form method="get" class="month-picker">
<input id="association-month" name="month" type="month" value="@month" class="form-control" required/>
<form method="get" class="toolbar">
<input type="hidden" name="month" value="@month"/>
<input name="q" value="@Model.Query" class="form-control" placeholder="ابحث باسم الجمعية" aria-label="ابحث باسم الجمعية"/>
<form asp-action="PayInstallment" method="post" id="association-payment-form">
<input name="requestKey" type="hidden" value="@Guid.NewGuid()"/>
<input name="id" type="hidden"/>
<input name="month" value="@month" type="hidden"/>
<input name="page" value="@Model.Page" type="hidden"/>
<input id="association-payment-amount" name="amount" type="number" min=".01" step=".01" class="form-control" required/>
<input id="association-payment-date" name="date" type="date" value="@Model.Today.ToString("yyyy-MM-dd")" class="form-control" required/>
```

- Table columns: الدور; موعد القسط; المدفوع; المتبقي; الدفعات المسجلة
- Disclosures: تفاصيل المدفوعات

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Index.cshtml:3 | + جمعية جديدة |  asp-action="Create" class="btn btn-primary" |
| Views/Associations/Index.cshtml:3 | المحذوفات |  asp-action="Trash" class="btn btn-outline-secondary" |
| Views/Associations/Index.cshtml:5 | عرض |  class="btn btn-outline-primary" |
| Views/Associations/Index.cshtml:8 | تسجيل دفعة |  class="btn btn-outline-primary" type="button" data-association-payment data-id="@next.Id" data-name="@next.SavingAssociation.Name" data-period="@next.Period" data-remaining="@remaining.ToString(System.Globalization.CultureInfo.InvariantCulture)" data-due="@next.DueDate.ToString("dd/MM/yyyy")" |
| Views/Associations/Index.cshtml:11 | @i.SavingAssociation.Name |  href="/Associations?month=@month&focusId=@i.SavingAssociationId#association-@i.SavingAssociationId" |
| Views/Associations/Index.cshtml:11 | دفع |  type="button" class="btn btn-sm btn-primary" data-association-payment data-id="@i.Id" data-name="@i.SavingAssociation.Name" data-period="@i.Period" data-remaining="@remaining.ToString(System.Globalization.CultureInfo.InvariantCulture)" data-due="@i.DueDate.ToString("dd/MM/yyyy")" |
| Views/Associations/Index.cshtml:13 | التقرير والطباعة ← |  href="/Reports?type=Association" |
| Views/Associations/Index.cshtml:14 | بحث |  class="btn btn-light" |
| Views/Associations/Index.cshtml:16 | @association.Name · دوري @association.PayoutTurn |  href="#association-@association.Id" |
| Views/Associations/Index.cshtml:21 | تعديل الجمعية |  class="btn btn-sm btn-outline-primary" href="/Associations/Edit/@a.Id" |
| Views/Associations/Index.cshtml:21 | حذف الجمعية |  class="btn btn-sm btn-outline-danger" href="/Associations/Delete/@a.Id" |
| Views/Associations/Index.cshtml:21 | @if(next!=null){var remaining=next.Amount-next.Payments.Where(p => p.Correction == null).Sum(x => x.Amount);أول قسط لسه عليه مبلغ: @next.DueDate.ToString("dd/MM/yyyy") · @remaining.ToDisplayNumber() ج.م @if(next.DueDateمتأخر}تسجيل دفعة}else{@(ordered.Count==0?"لا توجد أقساط نشطة. راجع المحذوفات لاسترجاع قسط.":"✓ كل الأقساط الموجودة مدفوعة")} الأدوار: المدفوع واللي لسه✓ مدفوع◐ جزئي★ دوري @foreach(var i in ordered){var roundPaid=i.Payments.Where(p => p.Correction == null).Sum(x => x.Amount);var remaining=i.Amount-roundPaid;var state=remaining==0?"paid":roundPaid>0?"partial":i.DueDateالدور @i.Period@if(own){★ دوري}@i.DueDate.ToString("dd/MM/yyyy")@(remaining==0?"✓ مدفوع":roundPaid>0?"◐ مدفوع جزء":i.DueDate@if(remaining>0){@remaining.ToDisplayNumber() ج.م متبقي@(roundPaid>0?"تكملة القسط":"دفع القسط")}else{تم سداد @roundPaid.ToDisplayNumber() ج.م}تعديل القسط | .Start?"لم تبدأ":Model.Today<new DateOnly(a.Start.Year,a.Start.Month,1).AddMonths(a.Months)?"لا يوجد قسط للشهر":"انتهت المدة")</strong |
| Views/Associations/Index.cshtml:26 | حذف |  class="text-danger" href="/Associations/DeleteInstallment/@i.Id" |
| Views/Associations/Index.cshtml:28 | عرض / عكس |  href="/FinancialCorrections/Reverse?kind=AssociationPayment&id=@p.Id" |
| Views/Associations/Index.cshtml:31 | إضافة جمعية جديدة |  href="/Associations/Create" |
| Views/Associations/Index.cshtml:32 | السابق |  class="btn btn-light" asp-action="Index" asp-route-month="@month" asp-route-q="@Model.Query" asp-route-page="@(Model.Page-1)" |
| Views/Associations/Index.cshtml:32 | التالي |  class="btn btn-light" asp-action="Index" asp-route-month="@month" asp-route-q="@Model.Query" asp-route-page="@(Model.Page+1)" |
| Views/Associations/Index.cshtml:33 | Icon/conditional |  type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق" |
| Views/Associations/Index.cshtml:33 | حفظ الدفعة |  class="btn btn-primary" |
| Views/Associations/Index.cshtml:33 | رجوع |  type="button" class="btn btn-light" data-bs-dismiss="modal" |

## S05: Associations/Create

- Route: /Associations/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Date,Name,Amount positive two decimals,Months1..120,PayoutTurn1..Months,PaymentDay1..31; monthly dues clamp last day; no payout collection. RequestKey exists VM but not form/service replay.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 19.
- Views/partials: [Views/Associations/Create.cshtml](../../Views/Associations/Create.cshtml).

### Exact inputs/forms

[Views/Associations/Create.cshtml](../../Views/Associations/Create.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="Date" type="date" class="form-control" />
<input asp-for="Name" type="text" class="form-control" required/>
<input asp-for="Amount" type="number" class="form-control" step=".01" min=".01" required/>
<input asp-for="Months" type="number" class="form-control" min="1" max="120"/>
<input asp-for="PayoutTurn" type="number" class="form-control" min="1"/>
<input asp-for="PaymentDay" type="number" class="form-control" min="1" max="31"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Create.cshtml:19 | حفظ الجمعية |  class="btn btn-primary mt-4" |

## S06: Associations/Edit

- Route: /Associations/Edit; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Id/Version,Name<=160,MonthlyAmount,PaymentDay,Start,Months,PayoutTurn,ApplyToUnpaid. Only rounds with Payments.Count=0 can receive defaults/shrink-to-trash (even reversed payment history protects). Added duration creates missing new periods; deleted periods not silently recreated; save focusId.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 34.
- Views/partials: [Views/Associations/Edit.cshtml](../../Views/Associations/Edit.cshtml).

### Exact inputs/forms

[Views/Associations/Edit.cshtml](../../Views/Associations/Edit.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="Id" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Name" class="form-control" required maxlength="160"/>
<input asp-for="MonthlyAmount" type="number" step=".01" min=".01" class="form-control" required/>
<input asp-for="PaymentDay" type="number" min="1" max="31" class="form-control" required/>
<input asp-for="Start" type="date" class="form-control" required/>
<input asp-for="Months" type="number" min="1" max="120" class="form-control" required/>
<input asp-for="PayoutTurn" type="number" min="1" max="120" class="form-control" required/>
<input asp-for="ApplyToUnpaid"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: لو هتغير عدد الأدوار

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Edit.cshtml:3 | رجوع للجمعية ← |  href="/Associations?focusId=@Model.Id" |
| Views/Associations/Edit.cshtml:12 | حفظ التعديلات |  class="btn btn-primary" |
| Views/Associations/Edit.cshtml:12 | تحديث البيانات |  href="/Associations/Edit/@Model.Id" |

## S07: Associations/EditInstallment

- Route: /Associations/EditInstallment; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Id/Version,positive Amount>=uncorrected paid,DueDate; fixed association/period shown. Changes only this round; save focusId; original payments retained.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 50.
- Views/partials: [Views/Associations/EditInstallment.cshtml](../../Views/Associations/EditInstallment.cshtml).

### Exact inputs/forms

[Views/Associations/EditInstallment.cshtml](../../Views/Associations/EditInstallment.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="Id" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Amount" type="number" step=".01" min="@Math.Max(.01m,Model.Paid).ToString(System.Globalization.CultureInfo.InvariantCulture)" class="form-control" required/>
<input asp-for="DueDate" type="date" class="form-control" required/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/EditInstallment.cshtml:3 | رجوع للجمعية ← |  href="/Associations?focusId=@Model.AssociationId" |
| Views/Associations/EditInstallment.cshtml:9 | حفظ تعديل القسط |  class="btn btn-primary" |
| Views/Associations/EditInstallment.cshtml:9 | تحديث البيانات |  href="/Associations/EditInstallment/@Model.Id" |

## S08: Associations/Delete

- Route: /Associations/Delete; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Whole-association Delete preview amount/paid, Id/IsInstallment=false/Version/Confirmed; POST ConfirmDelete; browser+server confirmation, refresh/cancel. Soft delete hides active summaries/alerts/payments; not refund.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 73.
- Views/partials: [Views/Associations/Delete.cshtml](../../Views/Associations/Delete.cshtml).

### Exact inputs/forms

[Views/Associations/Delete.cshtml](../../Views/Associations/Delete.cshtml)

```html
<form asp-action="ConfirmDelete" method="post" class="panel compact-form">
<input asp-for="Id" type="hidden"/>
<input asp-for="IsInstallment" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Confirmed" required/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Delete.cshtml:9 | تأكيد الحذف |  class="btn btn-danger" |
| Views/Associations/Delete.cshtml:9 | إلغاء ورجوع |  href="/Associations?focusId=@Model.AssociationId" |
| Views/Associations/Delete.cshtml:9 | تحديث البيانات |  href="/Associations/@(Model.IsInstallment?"DeleteInstallment":"Delete")/@Model.Id" |

## S09: Associations/DeleteInstallment

- Route: /Associations/DeleteInstallment; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Shared Delete template with IsInstallment=true, amount/paid/Version/Confirmed. POST ConfirmDelete, recoverable only this round; other periods unchanged.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 74.
- Views/partials: [Views/Associations/Delete.cshtml](../../Views/Associations/Delete.cshtml).

### Exact inputs/forms

[Views/Associations/Delete.cshtml](../../Views/Associations/Delete.cshtml)

```html
<form asp-action="ConfirmDelete" method="post" class="panel compact-form">
<input asp-for="Id" type="hidden"/>
<input asp-for="IsInstallment" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Confirmed" required/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Delete.cshtml:9 | تأكيد الحذف |  class="btn btn-danger" |
| Views/Associations/Delete.cshtml:9 | إلغاء ورجوع |  href="/Associations?focusId=@Model.AssociationId" |
| Views/Associations/Delete.cshtml:9 | تحديث البيانات |  href="/Associations/@(Model.IsInstallment?"DeleteInstallment":"Delete")/@Model.Id" |

## S10: Associations/Trash

- Route: /Associations/Trash; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Unpaginated deleted associations and individually deleted rounds under active associations; empty states, Restore id/optional installmentOnly. Whole restore doesn't restore separately deleted rounds; round restore needs active parent and period within Months.
- Evidence: [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs), declaration line 117.
- Views/partials: [Views/Associations/Trash.cshtml](../../Views/Associations/Trash.cshtml).

### Exact inputs/forms

[Views/Associations/Trash.cshtml](../../Views/Associations/Trash.cshtml)

```html
<form asp-action="Restore" method="post">
<input type="hidden" name="id" value="@a.Id"/>
<form asp-action="Restore" method="post">
<input type="hidden" name="id" value="@i.Id"/>
<input type="hidden" name="installmentOnly" value="true"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Associations/Trash.cshtml:3 | الجمعيات ← |  href="/Associations" |
| Views/Associations/Trash.cshtml:4 | استرجاع الجمعية |  class="btn btn-outline-primary" |
| Views/Associations/Trash.cshtml:5 | استرجاع القسط |  class="btn btn-outline-primary" |

## S11: Attendance/Index

- Route: /Attendance/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: 50/page report wrapper with Create single/full report and row Edit correction/history. from/to date supported via query, no inline filters.
- Evidence: [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs), declaration line 11.
- Views/partials: [Views/Attendance/Index.cshtml](../../Views/Attendance/Index.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

- Table columns: @c; الإجراءات
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Attendance/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/Attendance/Index.cshtml:3 | التقرير والفلاتر |  href="/Reports?type=@Model.Type" class="btn btn-light" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S12: Attendance/Create

- Route: /Attendance/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Legacy single-record route still active: Date, active WorkerId after start date, AttendanceStatus, fraction, overtime, notes. Duplicate date/payroll locks enforced. Present=1 absent=0 partial strictly 0..1, three decimals; overtime 0..24 three decimals. RequestKey VM unused by Atomic service.
- Evidence: [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs), declaration line 16.
- Views/partials: [Views/Attendance/Create.cshtml](../../Views/Attendance/Create.cshtml).

### Exact inputs/forms

[Views/Attendance/Create.cshtml](../../Views/Attendance/Create.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Date" type="date" class="form-control" />
<select asp-for="WorkerId" class="form-select" required>
<select asp-for="AttendanceStatus" class="form-select">
<input asp-for="DayFraction" type="number" class="form-control" min="0" max="1" step=".001"/>
<input asp-for="OvertimeHours" type="number" class="form-control" min="0" max="24" step=".001"/>
<textarea asp-for="Notes" class="form-control">
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Attendance/Create.cshtml:15 | حفظ |  class="btn btn-primary mt-4" |

## S13: Attendance/Edit

- Route: /Attendance/Edit; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Worker/date immutable. Status, fraction/overtime/notes/reason, OriginalRowVersion, RequestKey. Locked payroll read-only; draft rates and recalculation links; latest 50 before/after corrections with user/UTC/payroll changes. Snapshot rates retained, stale/no-op/negative-net correction rejected.
- Evidence: [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs), declaration line 22.
- Views/partials: [Views/Attendance/Edit.cshtml](../../Views/Attendance/Edit.cshtml).

### Exact inputs/forms

[Views/Attendance/Edit.cshtml](../../Views/Attendance/Edit.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="Id" type="hidden"/>
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="OriginalRowVersion" type="hidden"/>
<select asp-for="Status" class="form-select">
<input asp-for="DayFraction" type="number" min="0" max="1" step=".001" class="form-control"/>
<input asp-for="OvertimeHours" type="number" min="0" max="24" step=".001" class="form-control" required/>
<textarea asp-for="Notes" class="form-control" rows="2">
<textarea asp-for="Reason" class="form-control" rows="3" maxlength="1000" required>
```

- Table columns: البيانات; قبل; بعد
- Disclosures: @correction.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") UTC · @correction.CreatedBy · @correction.Reason

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Attendance/Edit.cshtml:3 | رجوع لليوم |  href="/Attendance/Day?date=@attendance.Date.ToString("yyyy-MM-dd")" |
| Views/Attendance/Edit.cshtml:9 | أجور @line.Payroll.Start — @line.Payroll.End |  href="/Payroll/Details/@line.PayrollId" |
| Views/Attendance/Edit.cshtml:16 | حفظ التصحيح وتحديث المسودة |  class="btn btn-primary" |
| Views/Attendance/Edit.cshtml:16 | فتح أحدث نسخة |  asp-action="Edit" asp-route-id="@Model.Id" |
| Views/Attendance/Edit.cshtml:28 | مسودة @change.PayrollLine.Payroll.Number |  href="/Payroll/Details/@change.PayrollLine.PayrollId" |

## S14: Attendance/Day

- Route: /Attendance/Day; arguments: DateOnly? date. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: date GET; atomic indexed Rows WorkerId/nullable required Status/OvertimeHours/DayFraction/Notes, all-present button. Exact eligible unrecorded worker set required; recorded and finalized/paid locked workers shown separately; no partial save. Errors retain rows and reload context.
- Evidence: [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs), declaration line 62.
- Views/partials: [Views/Attendance/Day.cshtml](../../Views/Attendance/Day.cshtml).

### Exact inputs/forms

[Views/Attendance/Day.cshtml](../../Views/Attendance/Day.cshtml)

```html
<form method="get" class="toolbar">
<input id="attendance-date" type="date" name="date" value="@Model.Date.ToString("yyyy-MM-dd")" class="form-control"/>
<form method="post" class="panel">
<input asp-for="Date" type="hidden"/>
<input asp-for="Rows[i].WorkerId" type="hidden"/>
<input type="radio" asp-for="Rows[i].Status" value="@status" id="status-@i-@status" required/>
<input asp-for="Rows[i].OvertimeHours" id="overtime-@i" type="number" min="0" max="24" step=".001" class="form-control"/>
<input asp-for="Rows[i].DayFraction" type="number" min=".001" max=".999" step=".001" class="form-control"/>
<input asp-for="Rows[i].Notes" class="form-control"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: جزء يوم / ملاحظة

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Attendance/Day.cshtml:3 | العمال ← |  href="/Workers" |
| Views/Attendance/Day.cshtml:4 | عرض اليوم |  class="btn btn-outline-primary" |
| Views/Attendance/Day.cshtml:6 | تحديد الكل حاضر |  type="button" class="btn btn-outline-primary" id="all-present" |
| Views/Attendance/Day.cshtml:8 | حفظ حضور اليوم |  class="btn btn-primary btn-lg" |
| Views/Attendance/Day.cshtml:11 | عرض أجور الفترة |  href="/Payroll/Details/@line.PayrollId" |
| Views/Attendance/Day.cshtml:12 | تصحيح / السجل |  href="/Attendance/Edit/@a.Id" |

## S15: Cheques/Index

- Route: /Cheques/Index; arguments: DateOnly? from, DateOnly? to, int page = 1, int? focusId = null. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: 50 management rows by descending ID ignore from/to; focusId can insert extra record; hash opens details. Pending-only ChangeStatus Cashed/Returned/Cancelled. Separate report uses due-date filtering/order. Cashed creates once-only settlement today, pending does not change debt.
- Evidence: [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs), declaration line 11.
- Views/partials: [Views/Cheques/Index.cshtml](../../Views/Cheques/Index.cshtml), [Views/Cheques/_ChequeManagement.cshtml](../../Views/Cheques/_ChequeManagement.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Cheques/_ChequeManagement.cshtml](../../Views/Cheques/_ChequeManagement.cshtml)

```html
<form asp-action="ChangeStatus" method="post" class="toolbar">
<input name="id" type="hidden" value="@c.Id"/>
<select name="status" class="form-select">
```

- Table columns: @c; الإجراءات
- Disclosures: @c.Number — @c.Party.Name — @c.Amount.ToDisplayNumber() ج.م · @Labels.Name(c.Status) @(c.Status==ChequeStatus.Pending?(c.DueDate<today?"متأخر":c.DueDate==today?"مستحق اليوم":"قادم"):"")

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Cheques/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/Cheques/Index.cshtml:3 | التقرير والفلاتر |  href="/Reports?type=@Model.Type" class="btn btn-light" |
| Views/Cheques/_ChequeManagement.cshtml:2 | تأكيد |  class="btn btn-primary" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S16: Cheques/Create

- Route: /Cheques/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Date, Amount positive two decimals, active PartyId determines direction, Reference cheque number, Bank, DueDate>=Date, Notes. RequestKey exists in VM but not posted or used for replay; no invoice-link field.
- Evidence: [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs), declaration line 23.
- Views/partials: [Views/Cheques/Create.cshtml](../../Views/Cheques/Create.cshtml).

### Exact inputs/forms

[Views/Cheques/Create.cshtml](../../Views/Cheques/Create.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Date" type="date" class="form-control" />
<input asp-for="Amount" type="number" class="form-control" step=".01" min=".01" required/>
<select asp-for="PartyId" class="form-select" required>
<input asp-for="Reference" type="text" class="form-control" required/>
<input asp-for="Bank" type="text" class="form-control" required/>
<input asp-for="DueDate" type="date" class="form-control" />
<textarea asp-for="Notes" class="form-control">
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Cheques/Create.cshtml:19 | حفظ |  class="btn btn-primary mt-4" |

## S17: Customers/Index

- Route: /Customers/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows dash in state column; no archive implemented.
- Evidence: [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs), declaration line 23.
- Views/partials: [Views/Customers/Index.cshtml](../../Views/Customers/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Customers/Index.cshtml](../../Views/Customers/Index.cshtml)

```html
<form method="get" class="d-flex gap-2">
<input name="q" value="@Context.Request.Query["q"]" placeholder="بحث بالاسم" class="form-control"/>
```

- Table columns: الاسم; الحالة; 
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Customers/Index.cshtml:3 | إضافة جديد |  asp-action="Edit" class="btn btn-primary" |
| Views/Customers/Index.cshtml:3 | بحث |  class="btn btn-light" |
| Views/Customers/Index.cshtml:3 | تعديل |  asp-action="Edit" asp-route-id="@row.Id" |
| Views/Customers/Index.cshtml:3 | كشف الحساب |  asp-action="Details" asp-route-id="@row.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S18: Customers/Edit

- Route: /Customers/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh.
- Evidence: [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs), declaration line 29.
- Views/partials: [Views/Customers/Edit.cshtml](../../Views/Customers/Edit.cshtml).

### Exact inputs/forms

[Views/Customers/Edit.cshtml](../../Views/Customers/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="OriginalRowVersion" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
<input asp-for="Phone" type="text" class="form-control" />
<input asp-for="Address" type="text" class="form-control" />
<input asp-for="OpeningBalance" type="number" class="form-control" step=".01" min="0"/>
<input asp-for="StartDate" type="date" class="form-control" />
<textarea asp-for="Notes" class="form-control">
<input asp-for="IsActive"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Customers/Edit.cshtml:18 | حفظ |  class="btn btn-primary mt-4" |
| Views/Customers/Edit.cshtml:19 | فتح أحدث نسخة |  asp-action="Edit" asp-route-id="@Model.Id" class="btn btn-light mt-4" |

## S19: Customers/Details

- Route: /Customers/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected.
- Evidence: [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs), declaration line 60.
- Views/partials: [Views/Customers/Details.cshtml](../../Views/Customers/Details.cshtml), [Views/Shared/_PartyAccount.cshtml](../../Views/Shared/_PartyAccount.cshtml).

### Exact inputs/forms

[Views/Shared/_PartyAccount.cshtml](../../Views/Shared/_PartyAccount.cshtml)

```html
<form asp-controller="Payments" asp-action="CancelPayment" method="post">
<input name="id" value="@p.Id" type="hidden"/>
<input name="partyId" value="@Model.Id" type="hidden"/>
<input name="reason" placeholder="سبب إلغاء السداد" required class="form-control"/>
```

- Table columns: التاريخ; البيان; @(supplier?"مشتريات / رصيد":"مبيعات / رصيد"); @(supplier?"مدفوع / تسوية":"محصل / تسوية"); الرصيد
- Disclosures: كشف الحساب الكامل والفواتير والسداد; @p.Date · @p.Amount.ToDisplayNumber() · @Labels.Name(p.Method) · @(p.Cancelled?"ملغى":"مسجل")

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Shared/_PartyAccount.cshtml:4 | @(supplier?"دفع مبلغ":"تحصيل مبلغ") |  class="btn btn-primary btn-lg" href="/Payments/Pay?partyId=@Model.Id" |
| Views/Shared/_PartyAccount.cshtml:6 | عرض ← |  href="@DocumentLinks.Details(e.Document)" |
| Views/Shared/_PartyAccount.cshtml:7 | تعديل بيانات @(supplier?"المورد":"العميل") |  href="/@(supplier?"Suppliers":"Customers")/Edit/@Model.Id" |
| Views/Shared/_PartyAccount.cshtml:8 | فتح |  href="@DocumentLinks.Details(e.Document!)" |
| Views/Shared/_PartyAccount.cshtml:8 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_PartyAccount.cshtml:8 | إلغاء السداد |  class="btn btn-outline-danger mt-2" data-confirm="هل تريد إلغاء السداد؟" |

## S20: ExpenseCategories/Index

- Route: /ExpenseCategories/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows dash in state column; no archive implemented.
- Evidence: [Controllers/ExpenseCategoriesController.cs](../../Controllers/ExpenseCategoriesController.cs), declaration line 11.
- Views/partials: [Views/ExpenseCategories/Index.cshtml](../../Views/ExpenseCategories/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/ExpenseCategories/Index.cshtml](../../Views/ExpenseCategories/Index.cshtml)

```html
<form method="get" class="d-flex gap-2">
<input name="q" value="@Context.Request.Query["q"]" placeholder="بحث بالاسم" class="form-control"/>
```

- Table columns: الاسم; الحالة; 
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/ExpenseCategories/Index.cshtml:3 | إضافة جديد |  asp-action="Edit" class="btn btn-primary" |
| Views/ExpenseCategories/Index.cshtml:3 | بحث |  class="btn btn-light" |
| Views/ExpenseCategories/Index.cshtml:3 | تعديل |  asp-action="Edit" asp-route-id="@row.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S21: ExpenseCategories/Edit

- Route: /ExpenseCategories/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Create/edit Name,Id only; unused VM IsActive/Notes are not exposed/saved; Name VM<=160; entity has no explicit MaxLength. Save Index.
- Evidence: [Controllers/ExpenseCategoriesController.cs](../../Controllers/ExpenseCategoriesController.cs), declaration line 17.
- Views/partials: [Views/ExpenseCategories/Edit.cshtml](../../Views/ExpenseCategories/Edit.cshtml).

### Exact inputs/forms

[Views/ExpenseCategories/Edit.cshtml](../../Views/ExpenseCategories/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/ExpenseCategories/Edit.cshtml:9 | حفظ |  class="btn btn-primary mt-4" |

## S22: Expenses/Index

- Route: /Expenses/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: 50/page signed original/reversal-event report, treatment/evidence columns, create/full report link, row Details/review/reverse. Dates apply to each event date.
- Evidence: [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs), declaration line 11.
- Views/partials: [Views/Expenses/Index.cshtml](../../Views/Expenses/Index.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

- Table columns: @c; الإجراءات
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Expenses/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/Expenses/Index.cshtml:3 | التقرير والفلاتر |  href="/Reports?type=@Model.Type" class="btn btn-light" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S23: Expenses/Create

- Route: /Expenses/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Category, Amount, Date, Name<=500, Notes<=2000, Method noncheque, Reference, RequestKey, explicit AccountingTreatment. Direct-only operation/batch/confirmation toggled and filtered by inline script. Direct cost already included in operation; unique normalized reference <=100, optional related batch, amount within undocumented DirectCost. Shared overhead stays unallocated; period does not change stock.
- Evidence: [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs), declaration line 16.
- Views/partials: [Views/Expenses/Create.cshtml](../../Views/Expenses/Create.cshtml), [Views/Expenses/_TreatmentFields.cshtml](../../Views/Expenses/_TreatmentFields.cshtml).

### Exact inputs/forms

[Views/Expenses/Create.cshtml](../../Views/Expenses/Create.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="RequestKey" type="hidden"/>
<select asp-for="CategoryId" class="form-select" required>
<input asp-for="Amount" type="number" class="form-control" min=".01" step=".01" required/>
<input asp-for="Date" type="date" class="form-control"/>
<textarea asp-for="Notes" class="form-control" rows="2">
<input asp-for="Name" class="form-control" required maxlength="500"/>
<select asp-for="Method" class="form-select">
```

[Views/Expenses/_TreatmentFields.cshtml](../../Views/Expenses/_TreatmentFields.cshtml)

```html
<select asp-for="AccountingTreatment" class="form-select" required>
<select asp-for="DocumentId" class="form-select">
<select asp-for="InventoryBatchId" class="form-select">
<input asp-for="ConfirmIncludedInOperationCost"/>
<input asp-for="Reference" class="form-control"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: تفاصيل الدفع

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Expenses/Create.cshtml:3 | الرئيسية ← |  href="/" |
| Views/Expenses/Create.cshtml:9 | حفظ المصروف |  class="btn btn-primary btn-lg" |
| Views/Expenses/Create.cshtml:9 | رجوع |  href="/Accounts" |

## S24: Expenses/Details

- Route: /Expenses/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Original/category/date/amount/reference/notes/treatment/allocation status, operation/batch links, user/UTC and reviewed/corrected evidence. Unknown active gets Review; uncorrected gets financial reversal. No original amount/date edit.
- Evidence: [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs), declaration line 32.
- Views/partials: [Views/Expenses/Details.cshtml](../../Views/Expenses/Details.cshtml).

### Exact inputs/forms

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Expenses/Details.cshtml:6 | @state.OperationId |  href="@(Model.DirectCostLink?.Document.Kind==DocumentKind.Sorting?"/Sorting/Details/":"/Production/Details/")@state.OperationId" |
| Views/Expenses/Details.cshtml:7 | دفعة @state.BatchId |  href="/Inventory/Details/@state.BatchId" |
| Views/Expenses/Details.cshtml:12 | مراجعة المعالجة المحاسبية |  href="/Expenses/Review/@Model.Id" class="btn btn-primary" |
| Views/Expenses/Details.cshtml:13 | عكس المصروف بسبب موثق |  href="/FinancialCorrections/Reverse?kind=Expense&id=@Model.Id" class="btn btn-outline-danger" |
| Views/Expenses/Details.cshtml:14 | المصروفات |  href="/Expenses" class="btn btn-light" |

## S25: Expenses/Review

- Route: /Expenses/Review; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Unknown active unreversed only; GET redirects ineligible to Details. Id/Version/RequestKey/treatment fields/Reason<=1000; separate audited review preserves original and does not increase inventory.
- Evidence: [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs), declaration line 37.
- Views/partials: [Views/Expenses/Review.cshtml](../../Views/Expenses/Review.cshtml), [Views/Expenses/_TreatmentFields.cshtml](../../Views/Expenses/_TreatmentFields.cshtml).

### Exact inputs/forms

[Views/Expenses/Review.cshtml](../../Views/Expenses/Review.cshtml)

```html
<form method="post" class="panel">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Id" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<textarea asp-for="Reason" class="form-control" required maxlength="1000">
```

[Views/Expenses/_TreatmentFields.cshtml](../../Views/Expenses/_TreatmentFields.cshtml)

```html
<select asp-for="AccountingTreatment" class="form-select" required>
<select asp-for="DocumentId" class="form-select">
<select asp-for="InventoryBatchId" class="form-select">
<input asp-for="ConfirmIncludedInOperationCost"/>
<input asp-for="Reference" class="form-control"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Expenses/Review.cshtml:7 | اعتماد مراجعة التصنيف |  class="btn btn-primary mt-3" |
| Views/Expenses/Review.cshtml:7 | رجوع |  href="/Expenses/Details/@Model.Id" |

## S26: FinancialCorrections/Reverse

- Route: /FinancialCorrections/Reverse; arguments: FinancialCorrectionKind kind, int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: kind Expense/WorkerAdvance/AssociationPayment, id. Completed evidence or blocking reason or full-reversal form Date/Reason<=1000/Version/RequestKey. Date original..today; negative full correction retains original. Advance deduction/draft ties block reversal. Expense reversal does not revalue operation/COGS.
- Evidence: [Controllers/FinancialCorrectionsController.cs](../../Controllers/FinancialCorrectionsController.cs), declaration line 10.
- Views/partials: [Views/FinancialCorrections/Reverse.cshtml](../../Views/FinancialCorrections/Reverse.cshtml).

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

## S27: Home/Index

- Route: /Home/Index; arguments: DateOnly? from, DateOnly? to. ID may be path segment or query.
- Access: Authenticated; non-Finance redirect.
- Purpose, interactions, states and preservation: Today/7 days/current month/custom from/to. Five quick actions: purchase, operations, sale, expense, payment. Top five current stock/top three positive debts; eight recent activity; near/overdue cheque and installment focusId/hash links; expandable operations/payroll. Date filters do not time-travel current balances. Non-Finance redirects Inventory.
- Evidence: [Controllers/HomeController.cs](../../Controllers/HomeController.cs), declaration line 12.
- Views/partials: [Views/Home/Index.cshtml](../../Views/Home/Index.cshtml), [Views/Shared/_Icon.cshtml](../../Views/Shared/_Icon.cshtml).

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

## S28: Home/Error

- Route: /Home/Error; arguments: none. ID may be path segment or query.
- Access: Anonymous allowed.
- Purpose, interactions, states and preservation: Anonymous error/request ID and Home recovery. Preserve advice to verify outcome before repost; no custom not-found page found.
- Evidence: [Controllers/HomeController.cs](../../Controllers/HomeController.cs), declaration line 20.
- Views/partials: [Views/Shared/Error.cshtml](../../Views/Shared/Error.cshtml), [Views/Shared/_Icon.cshtml](../../Views/Shared/_Icon.cshtml).

### Exact inputs/forms

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Shared/Error.cshtml:5 | العودة للرئيسية |  class="btn btn-primary" href="/" |

## S29: Inventory/Opening

- Route: /Inventory/Opening; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Finance: active material search, separate matching Stage, Date, Quantity, HistoricalCost, Notes, RequestKey. Live derived unit cost. Positive three-decimal KG, two-decimal nonnegative historical total <=999999999, Notes<=2000; total authoritative; no supplier/debt/payment.
- Evidence: [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs), declaration line 13.
- Views/partials: [Views/Inventory/Opening.cshtml](../../Views/Inventory/Opening.cshtml).

### Exact inputs/forms

[Views/Inventory/Opening.cshtml](../../Views/Inventory/Opening.cshtml)

```html
<form asp-action="Opening" method="post" class="panel">
<input asp-for="RequestKey" type="hidden" />
<input type="search" data-filter-select="ItemId" class="form-control mb-2" placeholder="ابحث عن المادة" aria-label="ابحث عن المادة" />
<select asp-for="ItemId" class="form-select" required>
<select asp-for="Stage" class="form-select" required>
<input asp-for="Date" type="date" class="form-control" required />
<input asp-for="Quantity" type="number" min=".001" max="999999999" step=".001" class="form-control" required />
<input asp-for="HistoricalCost" type="number" min="0" max="999999999" step=".01" class="form-control" required />
<textarea asp-for="Notes" class="form-control" maxlength="2000">
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Inventory/Opening.cshtml:35 | حفظ الرصيد الافتتاحي |  class="btn btn-primary btn-lg" |
| Views/Inventory/Opening.cshtml:36 | رجوع للمخزون |  asp-action="Index" |

## S30: Inventory/OpeningDetails

- Route: /Inventory/OpeningDetails; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Original/cancelled audit user/UTC, batch and continue links; finalized-only ReverseOpening reason/browser checkbox. Any subsequent movement blocks reversal even if reversed later; retain original receipt/cost.
- Evidence: [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs), declaration line 30.
- Views/partials: [Views/Inventory/OpeningDetails.cshtml](../../Views/Inventory/OpeningDetails.cshtml).

### Exact inputs/forms

[Views/Inventory/OpeningDetails.cshtml](../../Views/Inventory/OpeningDetails.cshtml)

```html
<form asp-action="ReverseOpening" method="post">
<input name="id" type="hidden" value="@Model.Id" />
<input id="opening-reversal-reason" name="reason" class="form-control" required />
<input type="checkbox" required />
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: عكس الرصيد الافتتاحي للتصحيح

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Inventory/OpeningDetails.cshtml:18 | @batch.Number — @batch.Item.Name |  asp-action="Details" asp-route-id="@batch.Id" |
| Views/Inventory/OpeningDetails.cshtml:25 | تشغيل هذه الدفعة |  class="btn btn-primary" href="/Operations?batchId=@batch.Id" |
| Views/Inventory/OpeningDetails.cshtml:39 | عكس الرصيد |  class="btn btn-outline-danger mt-3" |
| Views/Inventory/OpeningDetails.cshtml:43 | رجوع للمخزون |  asp-action="Index" |

## S31: Inventory/Index

- Route: /Inventory/Index; arguments: int? itemId, string? q, int page = 1. ID may be path segment or query.
- Access: Authenticated.
- Purpose, interactions, states and preservation: Authenticated all batches including consumed. q batch/material; controller/deep-link itemId has no picker and search form drops it. 50/page. Finance-only remaining cost/opening. No explicit empty row.
- Evidence: [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs), declaration line 53.
- Views/partials: [Views/Inventory/Index.cshtml](../../Views/Inventory/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Inventory/Index.cshtml](../../Views/Inventory/Index.cshtml)

```html
<form class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="رقم الدفعة أو المادة" class="form-control"/>
```

- Table columns: الدفعة; المادة; المرحلة; الأصل; التاريخ; أصلي كجم; متاح كجم; التكلفة المتبقية
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Inventory/Index.cshtml:3 | + رصيد افتتاحي |  asp-action="Opening" class="btn btn-primary mb-3" |
| Views/Inventory/Index.cshtml:3 | بحث |  class="btn btn-primary" |
| Views/Inventory/Index.cshtml:3 | @b.Number |  href="/Inventory/Details/@b.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S32: Inventory/Details

- Route: /Inventory/Details; arguments: int id. ID may be path segment or query.
- Access: Authenticated.
- Purpose, interactions, states and preservation: Authenticated original/current KG, sources/current proportional shares, parents/children/descendants/downstream sales and signed reversal movements in disclosure. Finance-only cost/source-document/sale-detail/operation links. Saved ancestry is estimated, not measured; preserve disclaimers.
- Evidence: [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs), declaration line 64.
- Views/partials: [Views/Inventory/Details.cshtml](../../Views/Inventory/Details.cshtml).

### Exact inputs/forms

- Table columns: دفعة المصدر; الأصل / المورد; من أصل الناتج كجم; من المتبقي الحالي كجم; المستند; النوع; كجم + / −; عكس حركة
- Disclosures: عرض مصدر الدفعة والحركة

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Inventory/Details.cshtml:3 | المستند المصدر: @Model.Batch.DocumentLine.Document.Number |  href="@DocumentLinks.Details(Model.Batch.DocumentLine.Document)" |
| Views/Inventory/Details.cshtml:3 | تشغيل هذه الدفعة ← |  class="btn btn-primary mb-3" href="/Operations?batchId=@Model.Batch.Id" |
| Views/Inventory/Details.cshtml:4 | @o.SourceBatch.Number |  href="/Inventory/Details/@o.SourceBatchId" |
| Views/Inventory/Details.cshtml:5 | @l.ParentBatch.Number |  href="/Inventory/Details/@l.ParentBatchId" |
| Views/Inventory/Details.cshtml:5 | @l.ChildBatch.Number |  href="/Inventory/Details/@l.ChildBatchId" |
| Views/Inventory/Details.cshtml:6 | @o.Batch.Number — @o.Batch.Item.Name |  href="/Inventory/Details/@o.BatchId" |
| Views/Inventory/Details.cshtml:6 | @a.DocumentLine.Document.Number |  href="@DocumentLinks.Details(a.DocumentLine.Document)" |
| Views/Inventory/Details.cshtml:6 | الدفعة @a.BatchId |  href="/Inventory/Details/@a.BatchId" |

## S33: Items/Index

- Route: /Items/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows dash in state column; no archive implemented.
- Evidence: [Controllers/ItemsController.cs](../../Controllers/ItemsController.cs), declaration line 11.
- Views/partials: [Views/Items/Index.cshtml](../../Views/Items/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Items/Index.cshtml](../../Views/Items/Index.cshtml)

```html
<form method="get" class="d-flex gap-2">
<input name="q" value="@Context.Request.Query["q"]" placeholder="بحث بالاسم" class="form-control"/>
```

- Table columns: الاسم; الحالة; 
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Items/Index.cshtml:3 | إضافة جديد |  asp-action="Edit" class="btn btn-primary" |
| Views/Items/Index.cshtml:3 | بحث |  class="btn btn-light" |
| Views/Items/Index.cshtml:3 | تعديل |  asp-action="Edit" asp-route-id="@row.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S34: Items/Edit

- Route: /Items/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Create/edit Name required<=160,Code required<=40 unique,Category,Stage,Notes,IsActive,Id/OriginalRowVersion. Stage cannot change after any document line; save Index/refresh.
- Evidence: [Controllers/ItemsController.cs](../../Controllers/ItemsController.cs), declaration line 17.
- Views/partials: [Views/Items/Edit.cshtml](../../Views/Items/Edit.cshtml).

### Exact inputs/forms

[Views/Items/Edit.cshtml](../../Views/Items/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="OriginalRowVersion" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
<input asp-for="Code" type="text" class="form-control" required/>
<input asp-for="Category" type="text" class="form-control" />
<select asp-for="Stage" class="form-select">
<textarea asp-for="Notes" class="form-control">
<input asp-for="IsActive"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Items/Edit.cshtml:14 | حفظ |  class="btn btn-primary mt-4" |
| Views/Items/Edit.cshtml:15 | فتح أحدث نسخة |  asp-action="Edit" asp-route-id="@Model.Id" class="btn btn-light mt-4" |

## S35: More/Index

- Route: /More/Index; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Cards to Items, ProductionStages, ExpenseCategories, Reports, Inventory; Finance only.
- Evidence: [Controllers/MoreController.cs](../../Controllers/MoreController.cs), declaration line 9.
- Views/partials: [Views/More/Index.cshtml](../../Views/More/Index.cshtml).

### Exact inputs/forms

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/More/Index.cshtml:3 | ◈الموادالأصناف والمراحل والأرشفة |  class="panel feature-card" href="/Items" |
| Views/More/Index.cshtml:3 | ↻مراحل التصنيعالكسارة والخرازة وأي مرحلة أخرى |  class="panel feature-card" href="/ProductionStages" |
| Views/More/Index.cshtml:3 | ≡فئات المصروفاتإعداد أنواع المصاريف |  class="panel feature-card" href="/ExpenseCategories" |
| Views/More/Index.cshtml:3 | ▤التقاريرتفاصيل النشاط والأسعار والأرصدة |  class="panel feature-card" href="/Reports" |
| Views/More/Index.cshtml:3 | ▦المخزون ومصدر الدفعاتالكميات والحركة والتتبع الكامل |  class="panel feature-card" href="/Inventory" |

## S36: Operations/Index

- Route: /Operations/Index; arguments: int? batchId, string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: q batch/item/origin supplier; 30/page grouped by MaterialStage with page-local counts. batchId selected even consumed; origins/children and alternate sorting/manufacturing/merge links. Mixed suggests sorting, SortedRaw/Crushed suggests configurable stage by Arabic name, others sale. Sale passes itemId not batch allocation/reservation. Suggestions are not enforced process rules.
- Evidence: [Controllers/OperationsController.cs](../../Controllers/OperationsController.cs), declaration line 10.
- Views/partials: [Views/Operations/Index.cshtml](../../Views/Operations/Index.cshtml), [Views/Shared/_Icon.cshtml](../../Views/Shared/_Icon.cshtml).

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

## S37: Payments/Pay

- Route: /Payments/Pay; arguments: int partyId = 0, int? documentId = null. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: partyId/documentId context: linked invoice hides party select, otherwise active-party searchable select. Amount>0 two decimals, Date, noncheque Method, optional Reference/Notes, RequestKey. Linked party/date/finalized document validated; standalone payment can create credit. Success party account.
- Evidence: [Controllers/PaymentsController.cs](../../Controllers/PaymentsController.cs), declaration line 11.
- Views/partials: [Views/Payments/Pay.cshtml](../../Views/Payments/Pay.cshtml).

### Exact inputs/forms

[Views/Payments/Pay.cshtml](../../Views/Payments/Pay.cshtml)

```html
<form class="panel compact-form" method="post">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="DocumentId" type="hidden"/>
<input asp-for="PartyId" type="hidden"/>
<input type="search" data-filter-select="PartyId" class="form-control mb-2" placeholder="ابحث بالاسم" aria-label="ابحث بالاسم"/>
<select asp-for="PartyId" class="form-select" required>
<input asp-for="Amount" type="number" step=".01" min=".01" class="form-control" required/>
<input asp-for="Date" type="date" class="form-control"/>
<select asp-for="Method" class="form-select">
<input asp-for="Reference" class="form-control"/>
<textarea asp-for="Notes" class="form-control">
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: مرجع وملاحظات

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Payments/Pay.cshtml:6 | حفظ المبلغ |  class="btn btn-primary btn-lg" |
| Views/Payments/Pay.cshtml:6 | رجوع |  href="/Accounts" |

## S38: Payroll/Index

- Route: /Payroll/Index; arguments: int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: 50/page number/start/end/state/net list, create/details; no date filter or explicit empty content; old weekly and new period records coexist.
- Evidence: [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs), declaration line 11.
- Views/partials: [Views/Payroll/Index.cshtml](../../Views/Payroll/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Payroll/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary mb-3" |
| Views/Payroll/Index.cshtml:3 | @p.Number |  asp-action="Details" asp-route-id="@p.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S39: Payroll/Create

- Route: /Payroll/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Inclusive Date/EndDate with hidden WorkingDays=6; nonoverlap and workers required. Calls GeneratePeriod, not legacy Generate. Daily weekly wage/6. Every unrecorded date including rest counts absent; preemployment excluded; draft first.
- Evidence: [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs), declaration line 17.
- Views/partials: [Views/Payroll/Create.cshtml](../../Views/Payroll/Create.cshtml).

### Exact inputs/forms

[Views/Payroll/Create.cshtml](../../Views/Payroll/Create.cshtml)

```html
<form method="post" class="panel compact-form">
<input asp-for="Date" type="date" class="form-control" />
<input asp-for="EndDate" type="date" class="form-control" />
<input asp-for="WorkingDays" type="hidden" />
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Payroll/Create.cshtml:11 | عرض أجور كل العمال للمراجعة |  class="btn btn-primary mt-4" |

## S40: Payroll/Details

- Route: /Payroll/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Common basic/absence/overtime/advance/adjustment/net columns; period-only attendance counts/unrecorded absence/day fraction/daily wage. Draft signed amount/reason adjustments, then FinalizePayroll; Finalized MarkPaid; Paid read-only. Distinct expected-state actions, advance deductions finalize atomically; final records do not recalculate.
- Evidence: [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs), declaration line 27.
- Views/partials: [Views/Payroll/Details.cshtml](../../Views/Payroll/Details.cshtml).

### Exact inputs/forms

[Views/Payroll/Details.cshtml](../../Views/Payroll/Details.cshtml)

```html
<form asp-action="@(Model.Status==PayrollStatus.Draft?"FinalizePayroll":"MarkPaid")" method="post">
<input name="id" type="hidden" value="@Model.Id"/>
<form asp-action="Adjust" method="post" class="panel">
<input type="hidden" name="id" value="@l.Id"/>
<input type="hidden" name="payrollId" value="@Model.Id"/>
<input type="number" name="amount" step=".01" value="@l.Adjustment.ToString(System.Globalization.CultureInfo.InvariantCulture)" data-decimal-input data-precise-value="@l.Adjustment.ToString(System.Globalization.CultureInfo.InvariantCulture)" data-display-value="@l.Adjustment.ToInputNumber()" class="form-control"/>
<input name="reason" value="@l.AdjustmentReason" class="form-control" required/>
```

- Table columns: العامل; حضور; غياب; يوم جزئي; أيام مستحقة; أجر اليوم; الأساسي; خصم غياب; إضافي; خصم سلفة; تعديل; الصافي
- Disclosures: تعديل أجر @l.Worker.Name

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Payroll/Details.cshtml:3 | @(Model.Status==PayrollStatus.Draft?"اعتماد الأجور":"تأكيد دفع الأجور") |  class="btn btn-primary" |
| Views/Payroll/Details.cshtml:3 | حفظ التعديل |  class="btn btn-outline-primary mt-3" |

## S41: Production/Index

- Route: /Production/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.
- Evidence: [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs), declaration line 11.
- Views/partials: [Views/Production/Index.cshtml](../../Views/Production/Index.cshtml), [Views/Shared/_DocumentList.cshtml](../../Views/Shared/_DocumentList.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Production/Index.cshtml](../../Views/Production/Index.cshtml)

```html
<form method="get" class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="رقم المستند أو الطرف" aria-label="بحث برقم المستند أو الطرف" class="form-control"/>
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control" aria-label="من"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control" aria-label="إلى"/>
```

- Table columns: الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Production/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/Production/Index.cshtml:3 | بحث |  class="btn btn-outline-secondary" |
| Views/Shared/_DocumentList.cshtml:2 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S42: Production/Create

- Route: /Production/Create; arguments: int? batchId, int? stageId. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. ProductionStageId active required; stageId prefill. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage.
- Evidence: [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs), declaration line 17.
- Views/partials: [Views/Production/Create.cshtml](../../Views/Production/Create.cshtml).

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

## S43: Production/Details

- Route: /Production/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained.
- Evidence: [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs), declaration line 41.
- Views/partials: [Views/Production/Details.cshtml](../../Views/Production/Details.cshtml), [Views/Shared/_BatchOutputs.cshtml](../../Views/Shared/_BatchOutputs.cshtml), [Views/Shared/_TransformationCosts.cshtml](../../Views/Shared/_TransformationCosts.cshtml), [Views/Shared/_DocumentLines.cshtml](../../Views/Shared/_DocumentLines.cshtml), [Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml).

### Exact inputs/forms

[Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml)

```html
<form asp-action="Cancel" method="post">
<input name="id" type="hidden" value="@Model.Id"/>
<input name="reason" class="form-control" required/>
<input type="checkbox" required/>
```

- Table columns: الدفعة الداخلة; المستهلك كجم; تكلفة الكيلو المستهلك ج.م; التكلفة المستهلكة ج.م; الدفعة الناتجة; المادة / المرحلة; كجم أصلي; التكلفة الأصلية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع
- Disclosures: تفاصيل الكميات والتكلفة; إلغاء المستند

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Production/Details.cshtml:8 | @i.Batch.Number |  href="/Inventory/Details/@i.BatchId" |
| Views/Shared/_BatchOutputs.cshtml:2 | @b.Number — @b.Item.Name |  href="/Inventory/Details/@b.Id" |
| Views/Shared/_BatchOutputs.cshtml:2 | تشغيل / متابعة ← |  class="btn btn-sm btn-primary" href="/Operations?batchId=@b.Id" |
| Views/Shared/_TransformationCosts.cshtml:11 | @input.Batch.Number |  href="/Inventory/Details/@input.BatchId" |
| Views/Shared/_TransformationCosts.cshtml:34 | @output.Number |  href="/Inventory/Details/@output.Id" |
| Views/Shared/_DocumentLines.cshtml:2 | @a.Batch.Number |  href="/Inventory/Details/@a.BatchId" |
| Views/Shared/_DocumentCancellation.cshtml:2 | إلغاء المستند |  class="btn btn-outline-danger mt-3" |

## S44: ProductionStages/Index

- Route: /ProductionStages/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Name q/50-page; new Edit id=0 and row edit; active/archive indicator where entity supports it. ExpenseCategories shows dash in state column; no archive implemented.
- Evidence: [Controllers/ProductionStagesController.cs](../../Controllers/ProductionStagesController.cs), declaration line 11.
- Views/partials: [Views/ProductionStages/Index.cshtml](../../Views/ProductionStages/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/ProductionStages/Index.cshtml](../../Views/ProductionStages/Index.cshtml)

```html
<form method="get" class="d-flex gap-2">
<input name="q" value="@Context.Request.Query["q"]" placeholder="بحث بالاسم" class="form-control"/>
```

- Table columns: الاسم; الحالة; 
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/ProductionStages/Index.cshtml:3 | إضافة جديد |  asp-action="Edit" class="btn btn-primary" |
| Views/ProductionStages/Index.cshtml:3 | بحث |  class="btn btn-light" |
| Views/ProductionStages/Index.cshtml:3 | تعديل |  asp-action="Edit" asp-route-id="@row.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S45: ProductionStages/Edit

- Route: /ProductionStages/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Create/edit Name,IsActive,Notes,Id. Notes binds but entity has no Notes and service ignores it. Name VM<=160 versus model<=100. No posted version token. Save Index.
- Evidence: [Controllers/ProductionStagesController.cs](../../Controllers/ProductionStagesController.cs), declaration line 17.
- Views/partials: [Views/ProductionStages/Edit.cshtml](../../Views/ProductionStages/Edit.cshtml).

### Exact inputs/forms

[Views/ProductionStages/Edit.cshtml](../../Views/ProductionStages/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
<textarea asp-for="Notes" class="form-control">
<input asp-for="IsActive"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/ProductionStages/Edit.cshtml:10 | حفظ |  class="btn btn-primary mt-4" |

## S46: Purchases/Index

- Route: /Purchases/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.
- Evidence: [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs), declaration line 11.
- Views/partials: [Views/Purchases/Index.cshtml](../../Views/Purchases/Index.cshtml), [Views/Shared/_DocumentList.cshtml](../../Views/Shared/_DocumentList.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Purchases/Index.cshtml](../../Views/Purchases/Index.cshtml)

```html
<form method="get" class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="رقم المستند أو الطرف" aria-label="بحث برقم المستند أو الطرف" class="form-control"/>
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control" aria-label="من"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control" aria-label="إلى"/>
```

- Table columns: الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Purchases/Index.cshtml:3 | + إضافة الوارد |  asp-action="Create" class="btn btn-primary" |
| Views/Purchases/Index.cshtml:3 | بحث |  class="btn btn-outline-secondary" |
| Views/Shared/_DocumentList.cshtml:2 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S47: Purchases/Create

- Route: /Purchases/Create; arguments: none. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. Each line creates source lot/origin and supplier debt.
- Evidence: [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs), declaration line 17.
- Views/partials: [Views/Purchases/Create.cshtml](../../Views/Purchases/Create.cshtml).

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

## S48: Purchases/Details

- Route: /Purchases/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Source/output batch trace/continue links.
- Evidence: [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs), declaration line 33.
- Views/partials: [Views/Purchases/Details.cshtml](../../Views/Purchases/Details.cshtml), [Views/Shared/_DocumentLines.cshtml](../../Views/Shared/_DocumentLines.cshtml), [Views/Shared/_BatchOutputs.cshtml](../../Views/Shared/_BatchOutputs.cshtml), [Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml).

### Exact inputs/forms

[Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml)

```html
<form asp-action="Cancel" method="post">
<input name="id" type="hidden" value="@Model.Id"/>
<input name="reason" class="form-control" required/>
<input type="checkbox" required/>
```

- Table columns: المادة; كجم; السعر; القيمة ج.م; دفعات البيع
- Disclosures: إلغاء المستند

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Purchases/Details.cshtml:5 | @Model.Party!.Name — كشف الحساب |  href="@DocumentLinks.Party(Model.Party!)" |
| Views/Purchases/Details.cshtml:7 | تسجيل سداد / تحصيل |  class="btn btn-primary" href="/Payments/Pay?partyId=@Model.PartyId&documentId=@Model.Id" |
| Views/Shared/_DocumentLines.cshtml:2 | @a.Batch.Number |  href="/Inventory/Details/@a.BatchId" |
| Views/Shared/_BatchOutputs.cshtml:2 | @b.Number — @b.Item.Name |  href="/Inventory/Details/@b.Id" |
| Views/Shared/_BatchOutputs.cshtml:2 | تشغيل / متابعة ← |  class="btn btn-sm btn-primary" href="/Operations?batchId=@b.Id" |
| Views/Shared/_DocumentCancellation.cshtml:2 | إلغاء المستند |  class="btn btn-outline-danger mt-3" |

## S49: Reports/Profitability

- Route: /Reports/Profitability; arguments: ProfitabilityFilter filter. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Six sections with validated section/dates/IDs/stage/page and evidence. Dates default month/today except valuation unbounded. Filter variants, totals all matching rows, 50/page with RowCount, current-page print, Source batch links, unavailable results explicit. Section switches retain dates only; no final historical/net-profit close.
- Evidence: [Controllers/ReportsController.cs](../../Controllers/ReportsController.cs), declaration line 13.
- Views/partials: [Views/Reports/Profitability.cshtml](../../Views/Reports/Profitability.cshtml).

### Exact inputs/forms

[Views/Reports/Profitability.cshtml](../../Views/Reports/Profitability.cshtml)

```html
<form method="get" class="panel">
<input type="hidden" name="section" value="@f.Section" />
<input id="from" name="from" type="date" value="@f.From?.ToString("yyyy-MM-dd")" class="form-control" />
<input id="to" name="to" type="date" value="@f.To?.ToString("yyyy-MM-dd")" class="form-control" />
<select id="itemId" name="itemId" class="form-select">
<select id="stage" name="stage" class="form-select">
<select id="supplierId" name="supplierId" class="form-select">
<select id="customerId" name="customerId" class="form-select">
<select id="batchId" name="batchId" class="form-select">
```

- Table columns: @column
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Reports/Profitability.cshtml:6 | كل التقارير |  href="/Reports" class="btn btn-light" |
| Views/Reports/Profitability.cshtml:8 | @reportSection.Value |  href="@Url.Action("Profitability", new { section = reportSection.Key, from = f.From?.ToString("yyyy-MM-dd"), to = f.To?.ToString("yyyy-MM-dd") })" class="btn @(reportSection.Key == f.Section ? "btn-primary" : "btn-light")" |
| Views/Reports/Profitability.cshtml:27 | عرض النتائج |  class="btn btn-primary mt-3" |
| Views/Reports/Profitability.cshtml:28 | طباعة |  type="button" onclick="window.print()" class="btn btn-light mt-3" |
| Views/Reports/Profitability.cshtml:37 | @row[c] |  href="/Inventory/Details/@batch.Id" |
| Views/Reports/Profitability.cshtml:42 | السابق |  class="btn btn-light" href="@Url.Action("Profitability", new { section = f.Section, from = f.From?.ToString("yyyy-MM-dd"), to = f.To?.ToString("yyyy-MM-dd"), itemId = f.ItemId, stage = f.Stage, supplierId = f.SupplierId, customerId = f.CustomerId, batchId = f.BatchId, page = f.Page - 1 })" |
| Views/Reports/Profitability.cshtml:43 | التالي |  class="btn btn-light" href="@Url.Action("Profitability", new { section = f.Section, from = f.From?.ToString("yyyy-MM-dd"), to = f.To?.ToString("yyyy-MM-dd"), itemId = f.ItemId, stage = f.Stage, supplierId = f.SupplierId, customerId = f.CustomerId, batchId = f.BatchId, page = f.Page + 1 })" |

## S50: Reports/Index

- Route: /Reports/Index; arguments: string type = "Inventory", DateOnly? from = null, DateOnly? to = null, int page = 1, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Fourteen type modes; all filters always visible: from/to, itemId, partyId, workerId, categoryId,status,q,page. Mode-specific effective filters documented separately. 50/page, print current DOM, inventory trace link, sale totals all matching lines, selective row actions. Invalid general filters lack controller ModelState handling.
- Evidence: [Controllers/ReportsController.cs](../../Controllers/ReportsController.cs), declaration line 35.
- Views/partials: [Views/Reports/Index.cshtml](../../Views/Reports/Index.cshtml), [Views/Shared/_SaleCostSummary.cshtml](../../Views/Shared/_SaleCostSummary.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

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

## S51: Sales/Index

- Route: /Sales/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.
- Evidence: [Controllers/SalesController.cs](../../Controllers/SalesController.cs), declaration line 11.
- Views/partials: [Views/Sales/Index.cshtml](../../Views/Sales/Index.cshtml), [Views/Shared/_DocumentList.cshtml](../../Views/Shared/_DocumentList.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Sales/Index.cshtml](../../Views/Sales/Index.cshtml)

```html
<form method="get" class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="رقم المستند أو الطرف" aria-label="بحث برقم المستند أو الطرف" class="form-control"/>
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control" aria-label="من"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control" aria-label="إلى"/>
```

- Table columns: الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Sales/Index.cshtml:3 | + إضافة الصادر |  asp-action="Create" class="btn btn-primary" |
| Views/Sales/Index.cshtml:3 | بحث |  class="btn btn-outline-secondary" |
| Views/Shared/_DocumentList.cshtml:2 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S52: Sales/Create

- Route: /Sales/Create; arguments: int? itemId. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. FIFO by eligible batch date/ID default; optional per-line Allocations exact sum/no duplicate batch/item/date/availability validation; itemId prefill selects material only.
- Evidence: [Controllers/SalesController.cs](../../Controllers/SalesController.cs), declaration line 17.
- Views/partials: [Views/Sales/Create.cshtml](../../Views/Sales/Create.cshtml).

### Exact inputs/forms

[Views/Sales/Create.cshtml](../../Views/Sales/Create.cshtml)

```html
<form id="workflow" method="post" class="panel">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control" />
<input type="search" class="form-control mb-2" data-filter-select="CustomerId" placeholder="ابحث عن العميل" aria-label="ابحث عن العميل"/>
<select asp-for="CustomerId" class="form-select" required>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
<input asp-for="Lines[i].UnitPrice" type="number" step=".0001" min="0" class="form-control price" required/>
<select asp-for="Lines[i].Allocations[j].BatchId" class="form-select">
<input asp-for="Lines[i].Allocations[j].Quantity" type="number" step=".001" min=".001" class="form-control"/>
<input asp-for="Paid" type="number" class="form-control" min="0" step=".01"/>
<select asp-for="PaymentMethod" class="form-select">
<textarea asp-for="Notes" class="form-control">
<form action="/Customers/CreateInline" method="post" data-inline-party data-target-select="CustomerId">
<input id="new-party-name" name="Name" class="form-control" maxlength="160" required/>
<input id="new-party-phone" name="Phone" class="form-control" maxlength="50"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: اختيار الدفعات يدويًا (اختياري); طريقة الدفع وملاحظات

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Sales/Create.cshtml:3 | رجوع للسجل ← |  href="/Sales" class="btn btn-outline-secondary" |
| Views/Sales/Create.cshtml:9 | + عميل جديد |  type="button" class="btn btn-sm btn-outline-primary" data-bs-toggle="modal" data-bs-target="#new-party" |
| Views/Sales/Create.cshtml:20 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sales/Create.cshtml:23 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sales/Create.cshtml:24 | إضافة تخصيص |  type="button" class="btn btn-sm btn-outline-secondary add-allocation mt-2" |
| Views/Sales/Create.cshtml:26 | + إضافة صنف |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Sales/Create.cshtml:29 | حفظ الصادر |  class="btn btn-primary btn-lg" |
| Views/Sales/Create.cshtml:29 | رجوع |  href="/Sales" |
| Views/Sales/Create.cshtml:32 | Icon/conditional |  type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق" |
| Views/Sales/Create.cshtml:32 | حفظ واختيار العميل |  class="btn btn-primary" |
| Views/Sales/Create.cshtml:32 | رجوع للفاتورة |  type="button" class="btn btn-light" data-bs-dismiss="modal" |

## S53: Sales/Details

- Route: /Sales/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Invoice date/state/notes/original value/cancel reason, lines, party account and linked-payment totals/history; finalized-only Pay and cancellation reason/browser checkbox; linked payments retained as credits after invoice cancel. Historical COGS/gross profit/margin; saved allocations/unit cost/source disclosure, zero-revenue dash; cancelled original values labelled audit.
- Evidence: [Controllers/SalesController.cs](../../Controllers/SalesController.cs), declaration line 35.
- Views/partials: [Views/Sales/Details.cshtml](../../Views/Sales/Details.cshtml), [Views/Shared/_SaleCostSummary.cshtml](../../Views/Shared/_SaleCostSummary.cshtml), [Views/Shared/_DocumentLines.cshtml](../../Views/Shared/_DocumentLines.cshtml), [Views/Sales/_SaleSources.cshtml](../../Views/Sales/_SaleSources.cshtml), [Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml).

### Exact inputs/forms

[Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml)

```html
<form asp-action="Cancel" method="post">
<input name="id" type="hidden" value="@Model.Id"/>
<input name="reason" class="form-control" required/>
<input type="checkbox" required/>
```

- Table columns: بند البيع; الدفعة; كجم مخصص; تكلفة الكيلو وقت البيع ج.م; التكلفة التاريخية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع; التخصيص; دفعة المصدر; مستند المصدر; المورد; كجم مباع من المصدر
- Disclosures: تفاصيل تكلفة تخصيصات البيع التاريخية; عرض مصادر الكميات المباعة; إلغاء المستند

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Sales/Details.cshtml:3 | الرجوع لصفحة الصادر |  asp-controller="Sales" asp-action="Index" class="btn btn-outline-primary" |
| Views/Sales/Details.cshtml:7 | @Model.Party!.Name — كشف الحساب |  href="@DocumentLinks.Party(Model.Party!)" |
| Views/Sales/Details.cshtml:12 | @allocation.Batch.Number |  href="/Inventory/Details/@allocation.BatchId" |
| Views/Sales/Details.cshtml:15 | تسجيل سداد / تحصيل |  class="btn btn-primary" href="/Payments/Pay?partyId=@Model.PartyId&documentId=@Model.Id" |
| Views/Shared/_DocumentLines.cshtml:2 | @a.Batch.Number |  href="/Inventory/Details/@a.BatchId" |
| Views/Sales/_SaleSources.cshtml:2 | @source.BatchNumber |  href="/Inventory/Details/@source.SourceBatchId" |
| Views/Shared/_DocumentCancellation.cshtml:2 | إلغاء المستند |  class="btn btn-outline-danger mt-3" |

## S54: Sorting/Index

- Route: /Sorting/Index; arguments: DateOnly? from, DateOnly? to, string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Finance document history: q number/party (DocumentReadService), from/to,50/page; create and number Details; number,date,kind,party/stage,total,state. Cancelled records retained; shared DocumentList/Pagination.
- Evidence: [Controllers/SortingController.cs](../../Controllers/SortingController.cs), declaration line 11.
- Views/partials: [Views/Sorting/Index.cshtml](../../Views/Sorting/Index.cshtml), [Views/Shared/_DocumentList.cshtml](../../Views/Shared/_DocumentList.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Sorting/Index.cshtml](../../Views/Sorting/Index.cshtml)

```html
<form method="get" class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="رقم المستند أو الطرف" aria-label="بحث برقم المستند أو الطرف" class="form-control"/>
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control" aria-label="من"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control" aria-label="إلى"/>
```

- Table columns: الرقم; التاريخ; النوع; الطرف / المرحلة; القيمة ج.م; الحالة
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Sorting/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/Sorting/Index.cshtml:3 | بحث |  class="btn btn-outline-secondary" |
| Views/Shared/_DocumentList.cshtml:2 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S55: Sorting/Create

- Route: /Sorting/Create; arguments: int? batchId, int? stageId. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. stageId accepted GET but unused. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage.
- Evidence: [Controllers/SortingController.cs](../../Controllers/SortingController.cs), declaration line 17.
- Views/partials: [Views/Sorting/Create.cshtml](../../Views/Sorting/Create.cshtml).

### Exact inputs/forms

[Views/Sorting/Create.cshtml](../../Views/Sorting/Create.cshtml)

```html
<form id="workflow" method="post" class="panel" data-transformation>
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control"/>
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
| Views/Sorting/Create.cshtml:3 | اختيار دفعة أخرى ← |  href="/Operations" |
| Views/Sorting/Create.cshtml:9 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sorting/Create.cshtml:10 | + إضافة دفعة داخلة |  type="button" id="add-input" class="btn btn-outline-secondary mt-2" |
| Views/Sorting/Create.cshtml:14 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sorting/Create.cshtml:15 | + إضافة ناتج |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Sorting/Create.cshtml:19 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sorting/Create.cshtml:20 | + تسجيل هالك قابل للبيع |  type="button" id="add-waste" class="btn btn-sm btn-outline-secondary" |
| Views/Sorting/Create.cshtml:25 | تأكيد الفرز |  class="btn btn-primary btn-lg" id="confirm-transformation" |
| Views/Sorting/Create.cshtml:25 | رجوع |  href="/Operations" |
| Views/Sorting/Create.cshtml:27 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Sorting/Create.cshtml:28 | حذف |  type="button" class="btn btn-outline-danger remove-row" |

## S56: Sorting/Details

- Route: /Sorting/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Output batch continue; historical consumed input costs + new direct cost vs saved output costs, rounding difference notices; expandable lines/input/waste/yield/direct-cost. Finalized cancellation reason/browser checkbox; downstream movement blocks; costs retained.
- Evidence: [Controllers/SortingController.cs](../../Controllers/SortingController.cs), declaration line 40.
- Views/partials: [Views/Sorting/Details.cshtml](../../Views/Sorting/Details.cshtml), [Views/Shared/_BatchOutputs.cshtml](../../Views/Shared/_BatchOutputs.cshtml), [Views/Shared/_TransformationCosts.cshtml](../../Views/Shared/_TransformationCosts.cshtml), [Views/Shared/_DocumentLines.cshtml](../../Views/Shared/_DocumentLines.cshtml), [Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml).

### Exact inputs/forms

[Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml)

```html
<form asp-action="Cancel" method="post">
<input name="id" type="hidden" value="@Model.Id"/>
<input name="reason" class="form-control" required/>
<input type="checkbox" required/>
```

- Table columns: الدفعة الداخلة; المستهلك كجم; تكلفة الكيلو المستهلك ج.م; التكلفة المستهلكة ج.م; الدفعة الناتجة; المادة / المرحلة; كجم أصلي; التكلفة الأصلية المخصصة ج.م; المادة; كجم; السعر; القيمة ج.م; دفعات البيع
- Disclosures: تفاصيل الكميات والتكلفة; إلغاء المستند

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Sorting/Details.cshtml:8 | @i.Batch.Number |  href="/Inventory/Details/@i.BatchId" |
| Views/Shared/_BatchOutputs.cshtml:2 | @b.Number — @b.Item.Name |  href="/Inventory/Details/@b.Id" |
| Views/Shared/_BatchOutputs.cshtml:2 | تشغيل / متابعة ← |  class="btn btn-sm btn-primary" href="/Operations?batchId=@b.Id" |
| Views/Shared/_TransformationCosts.cshtml:11 | @input.Batch.Number |  href="/Inventory/Details/@input.BatchId" |
| Views/Shared/_TransformationCosts.cshtml:34 | @output.Number |  href="/Inventory/Details/@output.Id" |
| Views/Shared/_DocumentLines.cshtml:2 | @a.Batch.Number |  href="/Inventory/Details/@a.BatchId" |
| Views/Shared/_DocumentCancellation.cshtml:2 | إلغاء المستند |  class="btn btn-outline-danger mt-3" |

## S57: Suppliers/Index

- Route: /Suppliers/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Name q/50-page; new Edit id=0 and row edit/account Details; active/archive indicator where entity supports it. ExpenseCategories shows dash in state column; no archive implemented.
- Evidence: [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs), declaration line 23.
- Views/partials: [Views/Suppliers/Index.cshtml](../../Views/Suppliers/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Suppliers/Index.cshtml](../../Views/Suppliers/Index.cshtml)

```html
<form method="get" class="d-flex gap-2">
<input name="q" value="@Context.Request.Query["q"]" placeholder="بحث بالاسم" class="form-control"/>
```

- Table columns: الاسم; الحالة; 
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Suppliers/Index.cshtml:3 | إضافة جديد |  asp-action="Edit" class="btn btn-primary" |
| Views/Suppliers/Index.cshtml:3 | بحث |  class="btn btn-light" |
| Views/Suppliers/Index.cshtml:3 | تعديل |  asp-action="Edit" asp-route-id="@row.Id" |
| Views/Suppliers/Index.cshtml:3 | كشف الحساب |  asp-action="Details" asp-route-id="@row.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S58: Suppliers/Edit

- Route: /Suppliers/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Create/edit Name<=160,Phone,Address,Notes,IsActive,Id/OriginalRowVersion. Creation-only nonnegative two-decimal OpeningBalance/StartDate creates ledger; edit cannot change opening debt. Save Index/refresh.
- Evidence: [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs), declaration line 29.
- Views/partials: [Views/Suppliers/Edit.cshtml](../../Views/Suppliers/Edit.cshtml).

### Exact inputs/forms

[Views/Suppliers/Edit.cshtml](../../Views/Suppliers/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="OriginalRowVersion" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
<input asp-for="Phone" type="text" class="form-control" />
<input asp-for="Address" type="text" class="form-control" />
<input asp-for="OpeningBalance" type="number" class="form-control" step=".01" min="0"/>
<input asp-for="StartDate" type="date" class="form-control" />
<textarea asp-for="Notes" class="form-control">
<input asp-for="IsActive"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Suppliers/Edit.cshtml:18 | حفظ |  class="btn btn-primary mt-4" |
| Views/Suppliers/Edit.cshtml:19 | فتح أحدث نسخة |  asp-action="Edit" asp-route-id="@Model.Id" class="btn btn-light mt-4" |

## S59: Suppliers/Details

- Route: /Suppliers/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Party details/contact, finalized invoice totals, uncancelled payment totals, authoritative signed ledger with credit label; recent eight events and expandable full running ledger/invoices/payments/notes/edit; all history loaded no pagination. Non-cheque payment cancel with reason/data-confirm; cheque settlement protected.
- Evidence: [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs), declaration line 60.
- Views/partials: [Views/Suppliers/Details.cshtml](../../Views/Suppliers/Details.cshtml), [Views/Shared/_PartyAccount.cshtml](../../Views/Shared/_PartyAccount.cshtml).

### Exact inputs/forms

[Views/Shared/_PartyAccount.cshtml](../../Views/Shared/_PartyAccount.cshtml)

```html
<form asp-controller="Payments" asp-action="CancelPayment" method="post">
<input name="id" value="@p.Id" type="hidden"/>
<input name="partyId" value="@Model.Id" type="hidden"/>
<input name="reason" placeholder="سبب إلغاء السداد" required class="form-control"/>
```

- Table columns: التاريخ; البيان; @(supplier?"مشتريات / رصيد":"مبيعات / رصيد"); @(supplier?"مدفوع / تسوية":"محصل / تسوية"); الرصيد
- Disclosures: كشف الحساب الكامل والفواتير والسداد; @p.Date · @p.Amount.ToDisplayNumber() · @Labels.Name(p.Method) · @(p.Cancelled?"ملغى":"مسجل")

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Shared/_PartyAccount.cshtml:4 | @(supplier?"دفع مبلغ":"تحصيل مبلغ") |  class="btn btn-primary btn-lg" href="/Payments/Pay?partyId=@Model.Id" |
| Views/Shared/_PartyAccount.cshtml:6 | عرض ← |  href="@DocumentLinks.Details(e.Document)" |
| Views/Shared/_PartyAccount.cshtml:7 | تعديل بيانات @(supplier?"المورد":"العميل") |  href="/@(supplier?"Suppliers":"Customers")/Edit/@Model.Id" |
| Views/Shared/_PartyAccount.cshtml:8 | فتح |  href="@DocumentLinks.Details(e.Document!)" |
| Views/Shared/_PartyAccount.cshtml:8 | @d.Number |  href="@DocumentLinks.Details(d)" |
| Views/Shared/_PartyAccount.cshtml:8 | إلغاء السداد |  class="btn btn-outline-danger mt-2" data-confirm="هل تريد إلغاء السداد؟" |

## S60: WorkerAdvances/Index

- Route: /WorkerAdvances/Index; arguments: DateOnly? from, DateOnly? to, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: 50/page original date/amount/deducted/remaining/status and correction audit report; create/full report/reversal row links. Corrected remaining zero; not a signed event-date expense report.
- Evidence: [Controllers/WorkerAdvancesController.cs](../../Controllers/WorkerAdvancesController.cs), declaration line 11.
- Views/partials: [Views/WorkerAdvances/Index.cshtml](../../Views/WorkerAdvances/Index.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

- Table columns: @c; الإجراءات
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/WorkerAdvances/Index.cshtml:3 | تسجيل جديد |  asp-action="Create" class="btn btn-primary" |
| Views/WorkerAdvances/Index.cshtml:3 | التقرير والفلاتر |  href="/Reports?type=@Model.Type" class="btn btn-light" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S61: WorkerAdvances/Create

- Route: /WorkerAdvances/Create; arguments: int? workerId. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: workerId prefill, active WorkerId, Date, positive two-decimal Amount, Notes, RequestKey; success Index. Preserve replay and downstream payroll deductions.
- Evidence: [Controllers/WorkerAdvancesController.cs](../../Controllers/WorkerAdvancesController.cs), declaration line 16.
- Views/partials: [Views/WorkerAdvances/Create.cshtml](../../Views/WorkerAdvances/Create.cshtml).

### Exact inputs/forms

[Views/WorkerAdvances/Create.cshtml](../../Views/WorkerAdvances/Create.cshtml)

```html
<form method="post" class="panel">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control" />
<input asp-for="Amount" type="number" class="form-control" step=".01" min=".01" required/>
<select asp-for="WorkerId" class="form-select" required>
<textarea asp-for="Notes" class="form-control">
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/WorkerAdvances/Create.cshtml:13 | حفظ |  class="btn btn-primary mt-4" |

## S62: Workers/Index

- Route: /Workers/Index; arguments: string? q, int page = 1. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: q/50-page, active first; today attendance/weekly wage/advance balance, archived label; active-only attendance/advance row links. Roster/payroll-create/new worker/attendance/advance/payroll history links.
- Evidence: [Controllers/WorkersController.cs](../../Controllers/WorkersController.cs), declaration line 11.
- Views/partials: [Views/Workers/Index.cshtml](../../Views/Workers/Index.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).

### Exact inputs/forms

[Views/Workers/Index.cshtml](../../Views/Workers/Index.cshtml)

```html
<form method="get" class="toolbar">
<input name="q" value="@Context.Request.Query["q"]" placeholder="ابحث باسم العامل" aria-label="اسم العامل" class="form-control"/>
```

- Table columns: العامل; حالة اليوم; أجر الأسبوع; سلفة حالية; الإجراءات
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Workers/Index.cshtml:3 | تسجيل حضور اليوم |  class="btn btn-primary btn-lg" href="/Attendance/Day" |
| Views/Workers/Index.cshtml:3 | أجور الفترة |  class="btn btn-outline-primary" href="/Payroll/Create" |
| Views/Workers/Index.cshtml:4 | + عامل جديد |  href="/Workers/Edit" |
| Views/Workers/Index.cshtml:4 | سجل الحضور |  href="/Attendance" |
| Views/Workers/Index.cshtml:4 | السلف |  href="/WorkerAdvances" |
| Views/Workers/Index.cshtml:4 | سجل الأجور |  href="/Payroll" |
| Views/Workers/Index.cshtml:5 | بحث |  class="btn btn-light" |
| Views/Workers/Index.cshtml:6 | @row.Worker.Name |  href="/Workers/Details/@row.Worker.Id" |
| Views/Workers/Index.cshtml:6 | حضور/غياب |  href="/Attendance/Day#worker-@row.Worker.Id" |
| Views/Workers/Index.cshtml:6 | سلفة |  href="/WorkerAdvances/Create?workerId=@row.Worker.Id" |
| Views/Workers/Index.cshtml:6 | عرض الحساب |  href="/Workers/Details/@row.Worker.Id" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |

## S63: Workers/Details

- Route: /Workers/Details; arguments: int id. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: Wage/overtime/current advances; last 12 payroll lines, 31 attendance records, 30 advances (bounded not full history), edit/roster/advance/correction/reversal links and reversed state.
- Evidence: [Controllers/WorkersController.cs](../../Controllers/WorkersController.cs), declaration line 19.
- Views/partials: [Views/Workers/Details.cshtml](../../Views/Workers/Details.cshtml).

### Exact inputs/forms

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Workers/Details.cshtml:3 | تعديل بيانات العامل |  href="/Workers/Edit/@Model.Worker.Id" |
| Views/Workers/Details.cshtml:3 | + سلفة |  class="btn btn-primary" href="/WorkerAdvances/Create?workerId=@Model.Worker.Id" |
| Views/Workers/Details.cshtml:3 | حضور اليوم |  href="/Attendance/Day#worker-@Model.Worker.Id" |
| Views/Workers/Details.cshtml:4 | @p.Payroll.Start — @p.Payroll.End @Labels.Name(p.Payroll.Status)الصافي @p.Net.ToDisplayNumber() |  class="activity-row" href="/Payroll/Details/@p.PayrollId" |
| Views/Workers/Details.cshtml:5 | تصحيح / السجل |  href="/Attendance/Edit/@a.Id" |
| Views/Workers/Details.cshtml:5 | عرض / عكس |  href="/FinancialCorrections/Reverse?kind=WorkerAdvance&id=@a.Id" |

## S64: Workers/Edit

- Route: /Workers/Edit; arguments: int id = 0. ID may be path segment or query.
- Access: Finance Admin/Owner.
- Purpose, interactions, states and preservation: id=0 create versus edit. Name required <=160, Phone, WeeklyWage/OvertimeRate nonnegative two decimals, StartDate, Notes, IsActive, Id/OriginalRowVersion. Save Index; refresh existing. Old payroll saved rates remain unchanged.
- Evidence: [Controllers/WorkersController.cs](../../Controllers/WorkersController.cs), declaration line 33.
- Views/partials: [Views/Workers/Edit.cshtml](../../Views/Workers/Edit.cshtml).

### Exact inputs/forms

[Views/Workers/Edit.cshtml](../../Views/Workers/Edit.cshtml)

```html
<form method="post" class="panel">
<input asp-for="Id" type="hidden"/>
<input asp-for="OriginalRowVersion" type="hidden"/>
<input asp-for="Name" type="text" class="form-control" required/>
<input asp-for="Phone" type="text" class="form-control" />
<input asp-for="WeeklyWage" type="number" class="form-control" step=".01" min="0"/>
<input asp-for="OvertimeRate" type="number" class="form-control" step=".01" min="0"/>
<input asp-for="StartDate" type="date" class="form-control" />
<textarea asp-for="Notes" class="form-control">
<input asp-for="IsActive"/>
```

- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

### Actions/destinations

| Source | Button/link text | Exact attributes |
|---|---|---|
| Views/Workers/Edit.cshtml:18 | حفظ |  class="btn btn-primary mt-4" |
| Views/Workers/Edit.cshtml:19 | فتح أحدث نسخة |  asp-action="Edit" asp-route-id="@Model.Id" class="btn btn-light mt-4" |

## All 41 POST declarations

| Endpoint | Parameters/input model | Evidence |
|---|---|---|
| /Account/Login | LoginViewModel f | [Controllers/AccountController.cs](../../Controllers/AccountController.cs):12 |
| /Account/Logout |  | [Controllers/AccountController.cs](../../Controllers/AccountController.cs):26 |
| /Associations/Create | CreateAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):25 |
| /Associations/Edit | EditAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):42 |
| /Associations/EditInstallment | EditAssociationInstallmentViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):58 |
| /Associations/ConfirmDelete | DeleteAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):102 |
| /Associations/Restore | int id, bool installmentOnly | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):126 |
| /Associations/PayInstallment | int id, decimal amount, DateOnly date, Guid requestKey, string? month, int page = 1 | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):149 |
| /Attendance/Edit | EditAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):30 |
| /Attendance/Create | RecordAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):53 |
| /Attendance/Day | DailyAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):75 |
| /Cheques/Create | CreateChequeViewModel input | [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs):29 |
| /Cheques/ChangeStatus | int id, ChequeStatus status | [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs):49 |
| /Customers/CreateInline | CreatePartyInlineViewModel input | [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs):11 |
| /Customers/Edit | EditCustomerViewModel input | [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs):52 |
| /ExpenseCategories/Edit | EditExpenseCategoryViewModel input | [Controllers/ExpenseCategoriesController.cs](../../Controllers/ExpenseCategoriesController.cs):35 |
| /Expenses/Create | CreateExpenseViewModel input | [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs):22 |
| /Expenses/Review | ReviewExpenseViewModel input | [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs):45 |
| /FinancialCorrections/Reverse | ReverseFinancialViewModel input | [Controllers/FinancialCorrectionsController.cs](../../Controllers/FinancialCorrectionsController.cs):16 |
| /Inventory/Opening | CreateOpeningInventoryViewModel input | [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs):20 |
| /Inventory/ReverseOpening | int id, string reason | [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs):40 |
| /Items/Edit | EditItemViewModel input | [Controllers/ItemsController.cs](../../Controllers/ItemsController.cs):41 |
| /Payments/Pay | RecordPaymentViewModel f | [Controllers/PaymentsController.cs](../../Controllers/PaymentsController.cs):18 |
| /Payments/CancelPayment | int id, int partyId, string reason | [Controllers/PaymentsController.cs](../../Controllers/PaymentsController.cs):28 |
| /Payroll/Create | CreatePayrollViewModel input | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):18 |
| /Payroll/FinalizePayroll | int id | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):33 |
| /Payroll/MarkPaid | int id | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):40 |
| /Payroll/Adjust | int id, int payrollId, decimal amount, string reason | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):47 |
| /Production/Create | CreateProductionViewModel input | [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs):31 |
| /Production/Cancel | int id, string reason | [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs):52 |
| /ProductionStages/Edit | EditProductionStageViewModel input | [Controllers/ProductionStagesController.cs](../../Controllers/ProductionStagesController.cs):36 |
| /Purchases/Create | CreatePurchaseViewModel input | [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs):23 |
| /Purchases/Cancel | int id, string reason | [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs):43 |
| /Sales/Create | CreateSaleViewModel input | [Controllers/SalesController.cs](../../Controllers/SalesController.cs):25 |
| /Sales/Cancel | int id, string reason | [Controllers/SalesController.cs](../../Controllers/SalesController.cs):51 |
| /Sorting/Create | CreateSortingViewModel input | [Controllers/SortingController.cs](../../Controllers/SortingController.cs):30 |
| /Sorting/Cancel | int id, string reason | [Controllers/SortingController.cs](../../Controllers/SortingController.cs):51 |
| /Suppliers/CreateInline | CreatePartyInlineViewModel input | [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs):11 |
| /Suppliers/Edit | EditSupplierViewModel input | [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs):52 |
| /WorkerAdvances/Create | CreateAdvanceViewModel input | [Controllers/WorkerAdvancesController.cs](../../Controllers/WorkerAdvancesController.cs):22 |
| /Workers/Edit | EditWorkerViewModel input | [Controllers/WorkersController.cs](../../Controllers/WorkersController.cs):58 |

## Model/DTO annotations

Property existence alone does not prove a UI field; use controls/service evidence above. Includes unused RequestKey/Notes properties.

### ViewModels/Account/LoginViewModel.cs

```csharp
[Required(ErrorMessage = "أدخل البريد الإلكتروني")]
public string Email { get; set; } = "";
[Required(ErrorMessage = "أدخل كلمة المرور"), DataType(DataType.Password)]
public string Password { get; set; } = "";
```

### ViewModels/Associations/AssociationOverviewViewModel.cs

```csharp
public DateOnly Month { get; set; }
public DateOnly Today { get; set; }
public List<AssociationInstallment> MonthInstallments { get; set; } = [];
public List<SavingAssociation> Associations { get; set; } = [];
public decimal OverdueAmount { get; set; }
public AssociationInstallment? NextDue { get; set; }
public int Page { get; set; }
public int TotalAssociations { get; set; }
public string? Query { get; set; }
public int? FocusId { get; set; }
public decimal MonthTotal => MonthInstallments.Sum(x => x.Amount);
public decimal MonthPaid => MonthInstallments.Sum(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount));
public decimal MonthRemaining => MonthTotal - MonthPaid;
public int MonthCount => MonthInstallments.Select(x => x.SavingAssociationId).Distinct().Count();
public int UnpaidCount => MonthInstallments.Count(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) < x.Amount);
```

### ViewModels/Associations/AssociationTrashViewModel.cs

```csharp
public List<SavingAssociation> Associations { get; set; } = [];
public List<AssociationInstallment> Installments { get; set; } = [];
```

### ViewModels/Associations/CreateAssociationViewModel.cs

```csharp
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public string Name { get; set; } = "";
public decimal Amount { get; set; }
public int Months { get; set; } = 12;
public int PayoutTurn { get; set; } = 1;
public int PaymentDay { get; set; } = 10;
```

### ViewModels/Associations/DeleteAssociationViewModel.cs

```csharp
public int Id { get; set; }
public int AssociationId { get; set; }
public bool IsInstallment { get; set; }
public string Version { get; set; } = "";
public string Name { get; set; } = "";
public decimal Amount { get; set; }
public decimal Paid { get; set; }
public bool Confirmed { get; set; }
```

### ViewModels/Associations/EditAssociationInstallmentViewModel.cs

```csharp
public int Id { get; set; }
public string Version { get; set; } = "";
public decimal Amount { get; set; }
public DateOnly DueDate { get; set; }
public string AssociationName { get; set; } = "";
public int AssociationId { get; set; }
public int Period { get; set; }
public decimal Paid { get; set; }
```

### ViewModels/Associations/EditAssociationViewModel.cs

```csharp
public int Id { get; set; }
public string Version { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public decimal MonthlyAmount { get; set; }
public DateOnly Start { get; set; }
public int Months { get; set; }
public int PayoutTurn { get; set; }
public int PaymentDay { get; set; }
public bool ApplyToUnpaid { get; set; }
```

### ViewModels/Catalog/EditItemViewModel.cs

```csharp
public int Id { get; set; }
[StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string OriginalRowVersion { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Code { get; set; } = "";
public string Category { get; set; } = "";
public MaterialStage Stage { get; set; }
```

### ViewModels/Catalog/EditProductionStageViewModel.cs

```csharp
public int Id { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
```

### ViewModels/Dashboard/DailyDashboardViewModel.cs

```csharp
public DateOnly From { get; set; }
public DateOnly To { get; set; }
public Dictionary<string, decimal> Metrics { get; set; } = [];
public List<RecentActivityViewModel> Recent { get; set; } = [];
public List<StockSummaryViewModel> Stock { get; set; } = [];
public List<PartyBalanceViewModel> Debts { get; set; } = [];
public List<Cheque> Cheques { get; set; } = [];
public List<AssociationInstallment> Installments { get; set; } = [];
```

### ViewModels/Dashboard/RecentActivityViewModel.cs

```csharp
public string Title { get; set; } = "";
public string Detail { get; set; } = "";
public string Url { get; set; } = "";
public string Icon { get; set; } = "";
public DateOnly Date { get; set; }
public DateTime CreatedAt { get; set; }
public decimal Amount { get; set; }
```

### ViewModels/Dashboard/StockSummaryViewModel.cs

```csharp
public int ItemId { get; set; }
public string Name { get; set; } = "";
public decimal Quantity { get; set; }
```

### ViewModels/Finance/AccountsViewModel.cs

```csharp
public decimal Receivables { get; set; }
public decimal Payables { get; set; }
public decimal MonthExpenses { get; set; }
public List<PartyBalanceViewModel> Parties { get; set; } = [];
public List<Cheque> Cheques { get; set; } = [];
public string Tab { get; set; } = "customers";
public string? Query { get; set; }
public int Page { get; set; } = 1;
```

### ViewModels/Finance/CreateChequeViewModel.cs

```csharp
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int PartyId { get; set; }
public decimal Amount { get; set; }
public DateOnly DueDate { get; set; } = BusinessClock.Today;
public string Reference { get; set; } = "";
public string Bank { get; set; } = "";
```

### ViewModels/Finance/CreateExpenseViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
[StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Notes { get; set; } = "";
public int CategoryId { get; set; }
public int? DocumentId { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Name { get; set; } = "";
public decimal Amount { get; set; }
public PaymentMethod Method { get; set; }
[StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reference { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب")] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
public int? InventoryBatchId { get; set; }
public bool ConfirmIncludedInOperationCost { get; set; }
```

### ViewModels/Finance/EditExpenseCategoryViewModel.cs

```csharp
public int Id { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
```

### ViewModels/Finance/PartyBalanceViewModel.cs

```csharp
public int Id { get; set; }
public string Name { get; set; } = "";
public PartyKind Kind { get; set; }
public decimal Balance { get; set; }
```

### ViewModels/Finance/RecordPaymentViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public int PartyId { get; set; }
public int? DocumentId { get; set; }
public DateOnly Date { get; set; } = BusinessClock.Today;
[Range(0.01, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
public decimal Amount { get; set; }
public PaymentMethod Method { get; set; }
public string Reference { get; set; } = "";
public string Notes { get; set; } = "";
```

### ViewModels/Finance/ReverseFinancialViewModel.cs

```csharp
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public FinancialCorrectionKind Kind { get; set; }
public int Id { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب")]
public string Version { get; set; } = "";
public DateOnly Date { get; set; } = BusinessClock.Today;
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Reason { get; set; } = "";
[BindNever]
public string Description { get; set; } = "";
[BindNever]
public decimal Amount { get; set; }
[BindNever]
public DateOnly OriginalDate { get; set; }
[BindNever]
public FinancialCorrection? Correction { get; set; }
[BindNever]
public string? BlockReason { get; set; }
```

### ViewModels/Finance/ReviewExpenseViewModel.cs

```csharp
[BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
public int Id { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب")] public string Version { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب")] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
public int? DocumentId { get; set; }
public int? InventoryBatchId { get; set; }
public string Reference { get; set; } = "";
public bool ConfirmIncludedInOperationCost { get; set; }
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reason { get; set; } = "";
[BindNever] public Expense? Expense { get; set; }
```

### ViewModels/Inventory/BatchTraceabilityViewModel.cs

```csharp
public required InventoryBatch Batch { get; init; }
public List<BatchLineage> Parents { get; init; } = [];
public List<BatchLineage> Children { get; init; } = [];
public List<BatchOrigin> Origins { get; init; } = [];
public List<BatchOrigin> Descendants { get; init; } = [];
public List<SalesBatchAllocation> Sales { get; init; } = [];
public List<InventoryTransaction> Movements { get; init; } = [];
```

### ViewModels/Inventory/CreateOpeningInventoryViewModel.cs

```csharp
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[BindRequired, Range(1, int.MaxValue)]
public int ItemId { get; set; }
[BindRequired, EnumDataType(typeof(MaterialStage))]
public MaterialStage Stage { get; set; }
[BindRequired, Range(typeof(decimal), "0.001", "999999999")]
public decimal Quantity { get; set; }
[BindRequired, Range(typeof(decimal), "0", "999999999")]
public decimal HistoricalCost { get; set; }
[BindRequired]
public DateOnly Date { get; set; } = BusinessClock.Today;
[StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Notes { get; set; } = "";
```

### ViewModels/Parties/CreatePartyInlineViewModel.cs

```csharp
[Required(ErrorMessage = "اكتب الاسم"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
[StringLength(50, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Phone { get; set; } = "";
```

### ViewModels/Parties/EditCustomerViewModel.cs

```csharp
public int Id { get; set; }
[StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string OriginalRowVersion { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public string Address { get; set; } = "";
public decimal OpeningBalance { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
```

### ViewModels/Parties/EditSupplierViewModel.cs

```csharp
public int Id { get; set; }
[StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string OriginalRowVersion { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public string Address { get; set; } = "";
public decimal OpeningBalance { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
```

### ViewModels/Production/BatchWorkbenchViewModel.cs

```csharp
public List<InventoryBatch> Batches { get; set; } = [];
public InventoryBatch? Selected { get; set; }
public List<BatchOrigin> Origins { get; set; } = [];
public List<BatchLineage> Children { get; set; } = [];
public int? SuggestedStageId { get; set; }
public string? Query { get; set; }
public int Page { get; set; } = 1;
```

### ViewModels/Production/CreateProductionViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public decimal WasteKg { get; set; }
public string WasteReason { get; set; } = "";
public decimal CostPerKg { get; set; }
public decimal OtherDirectCost { get; set; }
public List<ProductionInputViewModel> Inputs { get; set; } = [new()];
public List<ProductionOutputViewModel> Lines { get; set; } = [new()];
public int? ProductionStageId { get; set; }
```

### ViewModels/Production/ProductionInputViewModel.cs

```csharp
public int BatchId { get; set; }
public decimal Quantity { get; set; }
```

### ViewModels/Production/ProductionOutputViewModel.cs

```csharp
public int ItemId { get; set; }
public decimal Quantity { get; set; }
```

### ViewModels/Production/TransformationCostViewModel.cs

```csharp
public MaterialDocument Document { get; init; } = null!;
public List<InventoryBatch> Outputs { get; init; } = [];
public decimal InputCost => Document.Inputs.Sum(x => x.Cost);
public decimal NewlyAddedCost => Document.DirectCost;
public decimal TotalCarriedCost => InputCost + NewlyAddedCost;
public decimal AllocatedOutputCost => Outputs.Sum(x => x.OriginalCost);
public decimal Difference => TotalCarriedCost - AllocatedOutputCost;
public decimal DocumentRounding => Document.Total - TotalCarriedCost;
public decimal DocumentLineDifference => Document.Total - Document.Lines.Sum(x => x.Total);
```

### ViewModels/Purchases/CreatePurchaseViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int? SupplierId { get; set; }
[Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
public decimal Paid { get; set; }
public PaymentMethod PaymentMethod { get; set; }
public List<PurchaseLineViewModel> Lines { get; set; } = [new()];
```

### ViewModels/Purchases/PurchaseLineViewModel.cs

```csharp
public int ItemId { get; set; }
public decimal Quantity { get; set; }
public decimal UnitPrice { get; set; }
```

### ViewModels/Reports/ProfitabilityReportViewModel.cs

```csharp
public string Section { get; set; } = "Material";
public DateOnly? From { get; set; }
public DateOnly? To { get; set; }
public int? ItemId { get; set; }
public MaterialStage? Stage { get; set; }
public int? SupplierId { get; set; }
public int? CustomerId { get; set; }
public int? BatchId { get; set; }
public int Page { get; set; } = 1;
public ProfitabilityFilter Filter { get; set; } = new();
public string Title { get; set; } = "";
public List<string> Notices { get; set; } = [];
public string[] Columns { get; set; } = [];
public List<string[]> Rows { get; set; } = [];
public List<ReportMetric> Totals { get; set; } = [];
public int RowCount { get; set; }
public List<Item> Items { get; set; } = [];
public List<Party> Suppliers { get; set; } = [];
public List<Party> Customers { get; set; } = [];
public List<InventoryBatch> SourceBatches { get; set; } = [];
```

### ViewModels/Reports/ReportPageViewModel.cs

```csharp
public string Title { get; set; } = "";
public string[] Columns { get; set; } = [];
public List<string[]> Rows { get; set; } = [];
public Dictionary<int, string> ActionLinks { get; set; } = [];
public string ActionLabel { get; set; } = "عرض / عكس";
public int Page { get; set; } = 1;
public string Type { get; set; } = "";
public SaleCostSummaryViewModel? SalesSummary { get; set; }
public List<string> Notices { get; set; } = [];
```

### ViewModels/Sales/BatchAllocationViewModel.cs

```csharp
public int BatchId { get; set; }
public decimal Quantity { get; set; }
```

### ViewModels/Sales/CreateSaleViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int? CustomerId { get; set; }
[Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
public decimal Paid { get; set; }
public PaymentMethod PaymentMethod { get; set; }
public List<SaleLineViewModel> Lines { get; set; } = [new()];
```

### ViewModels/Sales/SaleCostSummaryViewModel.cs

```csharp
public decimal Revenue { get; init; }
public decimal CostOfGoodsSold { get; init; }
public decimal GrossProfit => Revenue - CostOfGoodsSold;
public decimal? GrossMarginPercentage => Revenue == 0 ? null : GrossProfit / Revenue * 100;
```

### ViewModels/Sales/SaleLineViewModel.cs

```csharp
public int ItemId { get; set; }
public decimal Quantity { get; set; }
public decimal UnitPrice { get; set; }
public List<BatchAllocationViewModel> Allocations { get; set; } = [];
```

### ViewModels/Sales/SaleSourceViewModel.cs

```csharp
public int SourceBatchId { get; init; }
public string BatchNumber { get; init; } = "";
public string PurchaseNumber { get; init; } = "";
public DocumentKind OriginKind { get; init; }
public string SupplierName { get; init; } = "";
public decimal SoldKg { get; init; }
```

### ViewModels/Sorting/CreateSortingViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public decimal WasteKg { get; set; }
public string WasteReason { get; set; } = "";
public decimal CostPerKg { get; set; }
public decimal OtherDirectCost { get; set; }
public List<ProductionInputViewModel> Inputs { get; set; } = [new()];
public List<ProductionOutputViewModel> Lines { get; set; } = [new()];
```

### ViewModels/Workers/CreateAdvanceViewModel.cs

```csharp
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int WorkerId { get; set; }
public decimal Amount { get; set; }
```

### ViewModels/Workers/CreatePayrollViewModel.cs

```csharp
public DateOnly Date { get; set; } = BusinessClock.Today;
public DateOnly EndDate { get; set; } = BusinessClock.Today;
[Range(6, 6, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
public int WorkingDays { get; set; } = 6;
```

### ViewModels/Workers/DailyAttendanceRowViewModel.cs

```csharp
public int WorkerId { get; set; }
public string Name { get; set; } = "";
[Required(ErrorMessage = "حدد حالة كل عامل قبل الحفظ")]
public AttendanceStatus? Status { get; set; }
public decimal OvertimeHours { get; set; }
public decimal DayFraction { get; set; } = .5m;
public string Notes { get; set; } = "";
```

### ViewModels/Workers/DailyAttendanceViewModel.cs

```csharp
public DateOnly Date { get; set; } = BusinessClock.Today;
public List<DailyAttendanceRowViewModel> Rows { get; set; } = [];
```

### ViewModels/Workers/EditAttendanceViewModel.cs

```csharp
public int Id { get; set; }
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string OriginalRowVersion { get; set; } = "";
public AttendanceStatus Status { get; set; }
public decimal DayFraction { get; set; }
public decimal OvertimeHours { get; set; }
public string Notes { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Reason { get; set; } = "";
```

### ViewModels/Workers/EditWorkerViewModel.cs

```csharp
public int Id { get; set; }
[StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string OriginalRowVersion { get; set; } = "";
[Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public decimal WeeklyWage { get; set; }
public decimal OvertimeRate { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
```

### ViewModels/Workers/RecordAttendanceViewModel.cs

```csharp
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int WorkerId { get; set; }
public AttendanceStatus AttendanceStatus { get; set; }
public decimal DayFraction { get; set; } = 1;
public decimal OvertimeHours { get; set; }
```

### ViewModels/Workers/WorkerAccountViewModel.cs

```csharp
public Worker Worker { get; set; } = null!;
public decimal AdvanceBalance { get; set; }
public List<Attendance> Attendance { get; set; } = [];
public List<WorkerAdvance> Advances { get; set; } = [];
public List<PayrollLine> Payroll { get; set; } = [];
```

### ViewModels/Workers/WorkerSummaryViewModel.cs

```csharp
public Worker Worker { get; set; } = null!;
public AttendanceStatus? TodayStatus { get; set; }
public decimal AdvanceBalance { get; set; }
```

## Unrouted/unused sources

Home/Privacy.cshtml English placeholder has no action. _AssociationManagement is unreferenced legacy UI, not an active fourth modal. Scoped layout CSS is not linked.

## Report modes: effective filters, columns and row actions

General route /Reports/Index?type=… ; 50/page. All filter controls appear even when ignored. Date defaults unbounded. Operational documents require current Finalized status. Wrappers Attendance/Expenses/WorkerAdvances/Cheques reuse ReportService with fewer on-page controls.

| Type | Applied filters/date meaning | Columns | Row action |
|---|---|---|---|
| Inventory | itemId,q material name; dates ignored; grouping Item.Name | material,current KG,positive batch count,weighted cost/KG | None; global trace link |
| Purchase | from/to document date,partyId,q number,itemId any line | document,date,party/stage,input/output/discarded KG,total,direct cost,good yield | None; purchase list Details |
| Sale | from/to document date,partyId,q number,itemId selects lines | document,date,customer,sold KG,revenue,COGS,gross profit,margin | Sale Details; totals whole filtered set |
| Sorting | same document filters as Purchase | same operational columns | None; sorting history Details |
| Production | same document filters as Purchase | same operational columns | None; production history Details |
| Waste | operation from/to,partyId,q; itemId ignored; waste-sale revenue only dates | document,date,input,good,sellable waste,discarded,total waste %; revenue row appended | None; revenue scope differs from operation rows |
| Expense | original/correction event dates,categoryId,q description | date,category,description,signed amount,reference,notes,event,reason,user,UTC,treatment,allocation status,operation,batch | Expense Details/review/reverse |
| Balances | to cutoff,partyId,q party name; from ignored | party,kind,signed balance | None |
| Payroll | from/to period Start; worker/status/q ignored | payroll,start,end,state,net | None |
| Cheque | from/to DueDate,partyId; status AFTER Skip/Take; q ignored | number,bank,party,direction,due,amount,state | None; management has transitions |
| Association | from/to DueDate; other fields ignored; active only | name,period,due,amount,uncorrected paid,state | None |
| Prices | to cutoff,itemId; from includes overlapping calendar month | material,month,buy KG/weighted price,sell KG/weighted price,spread,buy/sell % changes | Previous OBSERVED month comparison |
| Attendance | from/to date,workerId; q ignored | worker,date,status,fraction,overtime | Edit/history |
| Advance | from/to ORIGINAL date,workerId; q ignored | worker,date,original amount,deducted,remaining,state,reversal date/reason/user/UTC | Reverse WorkerAdvance |

ReportService columns are authoritative; generic _ReportTable displays strings, and ActionLinks determine whether actions exist. Waste summary row is mixed into data rows. Inventory does not expose an as-of date computation. Balances includes signed credits, while Accounts headline positive amounts and dashboard net sums have different meanings.

### Six profitability sections

/Reports/Profitability?section=…; default dates month start/today except Valuation unbounded. Validate section, range, IDs, enum stage, page>0<=100000; Valuation rejects customer, Expenses rejects nondate slices. Missing allocation/origin evidence raises errors. Totals full filtered set, 50/page with RowCount. Pagination retains all filters; section buttons retain dates only.

| Section | Columns/features | Scope and filters |
|---|---|---|
| Material | item/ID,stage,sold KG,revenue,average selling price,COGS,average sold cost,gross profit,margin | sale dates,item/stage,supplier of source,customer,source batch |
| Source | root batch,origin/material,supplier,original KG/cost,current consumed,current descendant remainder,period sold KG/revenue/COGS/profit,current attributed value,state | date/customer sales-only; original metrics lifetime; item/stage outputs; source links Inventory Details |
| Monthly | month,revenue,historical COGS,gross profit,known factory period expense,unknown signed expense,operating result,customer/supplier cutoff receivables,net collections | slices sales only; unsupported slice/customer operating result suppressed; per-month and aggregate completeness gates; max100 years |
| Prices | item/ID,stage,month,buy KG/weighted price,sell KG/weighted price,average COGS,gross profit/KG,buy/sell/cost changes | same material/stage; previous CALENDAR month; partial first month compares full previous; supplier buy/source sales, customer sales only; opening excluded from buying |
| Valuation | inventory group,stage,item/ID,current KG,current historical value | receipt dates cohort, current remainder; item/stage/source; customer hidden/rejected; not historical closing |
| Expenses | date,expense ID,category,description,operation,event,signed amount,treatment/status | dates only; original/reversal-date events; classification unknown/overhead/cancelled direct evidence gates; not allocated to item/source/customer |

Null totals render unavailable, zero revenue margin dash, estimated-source notices retained. Known expenses do not prove complete incurred costs or finalized factory net profit.

## Modal and feedback lifecycle

Supplier/customer #new-party: Name required <=160, Phone optional <=50, explicit antiforgery; site.js POST FormData to /Suppliers/CreateInline or /Customers/CreateInline. Success JSON {id,name}, append/select option, dispatch options-updated for search cache, hide modal/reset/focus selector; invoice rows preserved. HTTP400 errors JSON; button disabled during request; inline role=alert error. Auth-expired/non-JSON error handling needs runtime verification.

Association #association-payment: shared by next due/month schedule/rounds. requestKey,id,month,page hidden; amount positive two decimals/default full remaining/max, date. associations.js opens Bootstrap/focuses amount; disables submit when valid and reenables pageshow. Server error redirects with TempData; entered amount/date not retained. One request key per rendered modal is regenerated on redirected page.

site.js data-confirm invokes native browser confirm (payment cancel), not bespoke application dialog. Cancellation checkboxes without names enforce browser confirmation only. Association Confirmed is named and checked server-side. All state-dependent operations revalidate server-side.

## POST response destinations

Create invoice/transformation/opening → Details/OpeningDetails new ID. Create payroll → Details. Master edit → Index. Create cheque/association/advance → Index. Expense create → Details. Attendance Create → Index; Day → same selected date; Edit → same correction target. Payments Pay/CancelPayment → supplier/customer account. Payroll adjust/finalize/pay → Details. Material cancel → Details; opening reverse → OpeningDetails. Association edit/round edit/payment/restore → Index focusId; delete → Index; failed restore → Trash; payment retains month/page but drops q. Expense review → Details; FinancialCorrections Reverse → same preview showing correction. Login → Home; Logout → Login. Inline create remains invoice via JSON.
