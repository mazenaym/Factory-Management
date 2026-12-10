using PlasticFactoryManagement.Helpers;
using PlasticFactoryManagement.Data.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(o => { o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true; o.ModelMetadataDetailsProviders.Add(new PlasticFactoryManagement.Helpers.FormStringMetadata()); o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()); });
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(_ => "أدخل رقماً صحيحاً.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "أدخل رقماً صحيحاً.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "القيمة المدخلة غير صحيحة. راجع صيغة الرقم أو التاريخ.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "القيمة المدخلة غير صحيحة. راجع صيغة الرقم أو التاريخ.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "القيمة المدخلة غير صحيحة.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "القيمة المدخلة غير صحيحة.");
    messages.SetValueMustNotBeNullAccessor(_ => "هذا الحقل مطلوب.");
    messages.SetMissingBindRequiredValueAccessor(_ => "بيانات النموذج غير مكتملة. افتح الصفحة من جديد ثم حاول الحفظ.");
    messages.SetMissingKeyOrValueAccessor(() => "هناك بيانات مطلوبة ناقصة.");
});
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Factory") ?? throw new InvalidOperationException("Configure ConnectionStrings:Factory")));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o => { o.Password.RequiredLength = 10; o.Lockout.MaxFailedAccessAttempts = 5; }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o => { o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/Denied"; });
builder.Services.AddAuthorization(o => { o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(); o.AddPolicy("Finance", p => p.RequireRole("Admin", "Owner")); });
builder.Services.AddScoped<AssociationService>();
builder.Services.AddScoped<AssociationReadService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<CancellationService>();
builder.Services.AddScoped<ChequeService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<DocumentReadService>();
builder.Services.AddScoped<ExpenseCategoryService>();
builder.Services.AddScoped<ExpenseService>();
builder.Services.AddScoped<ExpenseClassificationService>();
builder.Services.AddScoped<FinancialCorrectionService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<OpeningInventoryService>();
builder.Services.AddScoped<ItemService>();
builder.Services.AddScoped<LedgerService>();
builder.Services.AddScoped<MaterialTransformationService>();
builder.Services.AddScoped<PayrollService>();
builder.Services.AddScoped<PostingService>();
builder.Services.AddScoped<ProductionService>();
builder.Services.AddScoped<ProductionStageService>();
builder.Services.AddScoped<PurchaseService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<ProfitabilityReportService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<WorkbenchReadService>();
builder.Services.AddScoped<SalesService>();
builder.Services.AddScoped<SalesTraceabilityService>();
builder.Services.AddScoped<SortingService>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<WorkerAdvanceService>();
builder.Services.AddScoped<WorkerService>();
builder.Services.AddScoped<TreasuryService>();
builder.Services.AddScoped<TreasuryReportService>();
builder.Services.AddScoped<JournalPostingService>();
builder.Services.AddScoped<AccountingService>();
builder.Services.AddScoped<PeriodGuard>();
builder.Services.AddScoped<FiscalService>();
builder.Services.AddScoped<FinancialReportService>();
builder.Services.AddScoped<BankReconciliationService>();
builder.Services.AddScoped<StockCountService>();
builder.Services.AddScoped<InventoryAdjustmentService>();
builder.Services.AddScoped<AgingService>(); // TASK-054
builder.Services.AddScoped<CommercialService>();
builder.Services.AddScoped<PriceListService>();
builder.Services.AddScoped<StockAlertService>();
builder.Services.AddScoped<SalesReturnService>(); // TASK-055
builder.Services.AddScoped<PurchaseReturnService>();
builder.Services.AddScoped<ReturnReadService>();
builder.Services.AddScoped<OrderService>(); // TASK-056
builder.Services.AddScoped<OrderReadService>();
builder.Services.AddScoped<ExportService>(); // TASK-058
builder.Services.AddScoped<ExportQueryService>();
builder.Services.AddScoped<CompanySettingsService>();
builder.Services.AddScoped<DocumentPrintService>();
builder.Services.AddScoped<PrintableDocumentService>();
builder.Services.AddScoped<DocumentPdfService>();
var app = builder.Build();
if (args.Contains("--pdf-sample")) { PlasticFactoryManagement.Tests.Export.PdfSample.Run(args[Array.IndexOf(args, "--pdf-sample") + 1]); return; }
if (args.Contains("--self-test-export")) { await PlasticFactoryManagement.Tests.Export.ExportTests.RunStandalone(app.Services); return; }
if (args.Contains("--self-test-orders")) { await PlasticFactoryManagement.Tests.Orders.OrderTests.RunStandalone(app.Services); return; }
if (args.Contains("--self-test")) { await PlasticFactoryManagement.Tests.Integration.FactoryFlowTests.Run(app.Services); return; }
if (args.Contains("--create-user")) { await UserSetup.Create(app.Services, app.Configuration); return; }
if (args.Contains("--seed-master")) { await MasterDataSeed.Run(app.Services); return; }
if (args.Contains("--seed")) { if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Seed is Development-only"); await Seed.Run(app.Services); return; }
await AdminSeed.Run(app.Services);
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); app.UseHttpsRedirection(); }
app.UseStatusCodePagesWithReExecute("/Home/NotFoundPage", "?code={0}");
app.UseRouting();
app.UseLegacyNavigationRedirects(); // TASK-061: old /{controller}/... GET URLs → /{module}/{screen}/...
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapNavigationRoutes(); // TASK-061: module hubs + module URLs from NavigationConfig, then the legacy default route
app.Run();



