// TASK-061 expected navigation, mirrored from Helpers/NavigationConfig.cs (Admin/Owner view).
// If a screen is added to the config, add it here too: the suite fails when the hub shows a different list.
module.exports = [
  { key: 'production', label: 'الإنتاج', screens: ['/production/workbench', '/production/sorting', '/production/orders', '/production/stages'] },
  { key: 'inventory', label: 'المخزون', screens: ['/inventory/balances', '/inventory/alerts', '/inventory/counts', '/inventory/adjustments', '/inventory/items', '/inventory/opening'] },
  { key: 'sales', label: 'المبيعات', screens: ['/sales/invoices', '/sales/orders', '/sales/quotations', '/sales/returns', '/sales/customers', '/sales/price-lists'] },
  { key: 'purchases', label: 'المشتريات', screens: ['/purchases/invoices', '/purchases/orders', '/purchases/returns', '/purchases/suppliers'] },
  { key: 'treasury', label: 'الخزينة', screens: ['/treasury/accounts', '/treasury/daily', '/treasury/movements', '/treasury/payments/Pay', '/treasury/transfer', '/treasury/cheques', '/treasury/reconciliations'] },
  { key: 'accounts', label: 'الحسابات', screens: ['/accounts/balances', '/accounts/expenses', '/accounts/aging', '/accounts/general', '/accounts/journal', '/accounts/associations', '/accounts/fiscal'] },
  { key: 'workers', label: 'العمال', screens: ['/workers/staff', '/workers/attendance/Day', '/workers/payroll', '/workers/advances'] },
  { key: 'reports', label: 'التقارير', screens: ['/reports/operations', '/reports/profitability', '/reports/financial/TrialBalance', '/reports/financial/IncomeStatement', '/reports/financial/BalanceSheet'] },
  { key: 'settings', label: 'الإعدادات', screens: ['/settings/company', '/settings/accounting', '/settings/expense-categories', '/settings/commercial-terms', '/settings/all'] },
];

// Old URL → new URL. Every old GET link must land on the new address with its query string intact.
module.exports.redirects = [
  ['/Operations', '/production/workbench'], ['/Sorting/Create', '/production/sorting/Create'], ['/ProductionStages', '/production/stages'],
  ['/StockAlerts', '/inventory/alerts'], ['/StockCounts', '/inventory/counts'], ['/InventoryAdjustments/Create', '/inventory/adjustments/Create'], ['/Items', '/inventory/items'],
  ['/Inventory/Material/1', '/inventory/balances/Material/1'],
  ['/Sales/Create', '/sales/invoices/Create'], ['/Sales/Details/5', '/sales/invoices/Details/5'], ['/SalesOrders', '/sales/orders'], ['/SalesOrders/Shortfall', '/sales/orders/Shortfall'],
  ['/Quotations', '/sales/quotations'], ['/SalesReturns/Report', '/sales/returns/Report'], ['/Customers/Details/2', '/sales/customers/Details/2'], ['/PriceLists', '/sales/price-lists'],
  ['/Purchases/Create', '/purchases/invoices/Create'], ['/PurchaseOrders', '/purchases/orders'], ['/PurchaseReturns', '/purchases/returns'], ['/Suppliers', '/purchases/suppliers'],
  ['/Treasury/Transfers', '/treasury/accounts/Transfers'], ['/Treasury/Statement/1', '/treasury/accounts/Statement/1'],
  ['/Payments/Pay', '/treasury/payments/Pay'], ['/Cheques', '/treasury/cheques'], ['/Reconciliations', '/treasury/reconciliations'],
  ['/Expenses', '/accounts/expenses'], ['/CommercialTerms/Aging', '/accounts/aging'], ['/Accounting', '/accounts/general'], ['/Accounting/Journal', '/accounts/journal'],
  ['/Associations', '/accounts/associations'], ['/Fiscal', '/accounts/fiscal'],
  ['/Attendance/Day', '/workers/attendance/Day'], ['/Payroll', '/workers/payroll'], ['/WorkerAdvances', '/workers/advances'],
  ['/FinancialReports/TrialBalance', '/reports/financial/TrialBalance'],
  ['/CompanySettings', '/settings/company'], ['/Accounting/Settings', '/settings/accounting'], ['/ExpenseCategories', '/settings/expense-categories'], ['/CommercialTerms', '/settings/commercial-terms'], ['/More', '/settings/all'],
  // Old list URLs that are now a module hub: with filters they go to the list, without them to the hub.
  ['/Sales?q=abc&page=2', '/sales/invoices?q=abc&page=2'], ['/Inventory?itemId=1', '/inventory/balances?itemId=1'], ['/Accounts?tab=suppliers', '/accounts/balances?tab=suppliers'], ['/Reports?type=Sales', '/reports/operations?type=Sales'],
];

// Old URLs that need no redirect: they already are the new address (paths are case-insensitive).
module.exports.unchanged = ['/Inventory/Opening', '/Treasury/Daily', '/Treasury/Movements', '/Treasury/Transfer', '/Reports/Profitability', '/Settings/Accounting'];

// Old list URLs that are now a module hub (without a query string).
module.exports.hubs = ['/Production', '/Inventory', '/Sales', '/Purchases', '/Treasury', '/Accounts', '/Workers', '/Reports'];
