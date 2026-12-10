using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-056: read side of quotations and orders (lists, details with fulfilment, prefill for invoices, dashboard cards, shortfall report).
public class OrderReadService(ApplicationDbContext db, OrderService orders)
{
    private static readonly OrderStatus[] Open = [OrderStatus.Confirmed, OrderStatus.PartiallyFulfilled];

    private IQueryable<OrderHeader> Set(OrderKind kind) => kind switch
    {
        OrderKind.Quotation => db.Set<Quotation>(),
        OrderKind.SalesOrder => db.Set<SalesOrder>(),
        _ => db.Set<PurchaseOrder>()
    };

    // view: open (confirmed or partially fulfilled), late (open and past the expected date), expiring (sent quotations ending within 7 days).
    public async Task<OrderListViewModel> List(OrderKind kind, OrderStatus? status, string? q, DateOnly? from, DateOnly? to, string? view, int page)
    {
        if (kind == OrderKind.Quotation) await orders.ExpireDue();
        var today = BusinessClock.Today;
        var query = Set(kind).AsNoTracking();
        if (status.HasValue) query = query.Where(x => x.Status == status);
        if (from.HasValue) query = query.Where(x => x.Date >= from);
        if (to.HasValue) query = query.Where(x => x.Date <= to);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Number.Contains(q) || x.Party.Name.Contains(q));
        if (view == "open") query = query.Where(x => x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled);
        else if (view == "late") query = query.Where(x => (x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled) && x.ExpectedDate < today);
        else if (view == "expiring") query = query.Where(x => x.Status == OrderStatus.Sent && x.ValidUntil >= today && x.ValidUntil <= today.AddDays(7));
        page = Math.Max(1, page);
        var rows = await query.OrderByDescending(x => x.Id).Skip((page - 1) * 50).Take(51)
            .Select(x => new { x.Id, x.Number, x.Date, Party = x.Party.Name, x.ExpectedDate, x.ValidUntil, x.Status, x.Total, Kg = x.Lines.Sum(l => l.OrderedKg) }).ToListAsync();
        var ids = rows.Take(50).Select(x => x.Id).ToList();
        var lineOwners = await db.Set<OrderLine>().AsNoTracking().Where(l => ids.Contains(l.OrderId)).Select(l => new { l.Id, l.OrderId }).ToListAsync();
        var done = await orders.Fulfilled(lineOwners.Select(x => x.Id).ToList(), kind);
        var byOrder = lineOwners.GroupBy(x => x.OrderId).ToDictionary(g => g.Key, g => g.Sum(x => done.GetValueOrDefault(x.Id)));
        return new OrderListViewModel
        {
            Kind = kind, Status = status, HasNext = rows.Count > 50,
            Rows = rows.Take(50).Select(x => new OrderRow
            {
                Id = x.Id, Number = x.Number, Date = x.Date, PartyName = x.Party, ExpectedDate = x.ExpectedDate, ValidUntil = x.ValidUntil, Status = x.Status, Total = x.Total,
                OrderedKg = x.Kg, FulfilledKg = byOrder.GetValueOrDefault(x.Id), IsLate = Open.Contains(x.Status) && x.ExpectedDate < today
            }).ToList()
        };
    }

    public async Task<OrderDetailsViewModel?> Details(OrderKind kind, int id)
    {
        if (kind == OrderKind.Quotation) await orders.ExpireDue();
        var o = await db.Set<OrderHeader>().AsNoTracking().AsSplitQuery().Include(x => x.Party).Include(x => x.PaymentTerm).Include(x => x.PriceList)
            .Include(x => x.Lines).ThenInclude(x => x.Item).SingleOrDefaultAsync(x => x.Id == id);
        if (o == null || OrderService.KindOf(o) != kind) return null;
        var lines = o.Lines.OrderBy(x => x.Id).ToList();
        var lineIds = lines.Select(x => x.Id).ToList();
        var done = await orders.Fulfilled(lineIds, kind);
        Dictionary<int, decimal>? committed = null, available = null;
        if (kind == OrderKind.SalesOrder && o.Status is not (OrderStatus.Cancelled or OrderStatus.Closed or OrderStatus.Fulfilled))
        {
            var itemIds = lines.Select(x => x.ItemId).Distinct().ToList();
            committed = (await OpenLines(OrderKind.SalesOrder, itemIds)).GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Sum(x => x.RemainingKg));
            available = await MaterialStockQuery.Balances(db).Where(x => itemIds.Contains(x.ItemId)).ToDictionaryAsync(x => x.ItemId, x => x.Quantity);
        }
        var documents = new List<OrderLinkedDocument>();
        if (kind != OrderKind.Quotation)
        {
            var links = db.Set<DocumentLineOrderLink>().AsNoTracking();
            var rows = await (kind == OrderKind.SalesOrder ? links.Where(x => x.SalesOrderLineId != null && lineIds.Contains(x.SalesOrderLineId.Value)) : links.Where(x => x.PurchaseOrderLineId != null && lineIds.Contains(x.PurchaseOrderLineId.Value)))
                .Select(x => new { x.DocumentLine.DocumentId, x.DocumentLine.Document.Number, x.DocumentLine.Document.Date, x.DocumentLine.Document.Kind, x.DocumentLine.Document.Status, x.DocumentLine.Quantity, x.DocumentLine.Total }).ToListAsync();
            documents = rows.GroupBy(x => x.DocumentId).Select(g => new OrderLinkedDocument
            {
                Id = g.Key, Number = g.First().Number, Date = g.First().Date, Kind = g.First().Kind, Status = g.First().Status, Kg = g.Sum(x => x.Quantity), Total = g.Sum(x => x.Total)
            }).OrderBy(x => x.Date).ThenBy(x => x.Id).ToList();
        }
        var changes = await db.Set<OrderChangeLog>().AsNoTracking().Where(x => x.OrderId == id).OrderByDescending(x => x.Id)
            .Select(x => new OrderChangeView { At = x.CreatedAt, By = x.CreatedBy, Action = x.Action, Field = x.Field, ItemName = x.OrderLine == null ? "" : x.OrderLine.Item.Name, OldValue = x.OldValue, NewValue = x.NewValue, Reason = x.Reason }).ToListAsync();
        string linkedNumber = "", quotationNumber = "";
        int? linkedId = null, quotationId = null;
        if (o is Quotation q && q.ConvertedSalesOrderId is { } soId)
        {
            linkedId = soId;
            linkedNumber = await db.Set<SalesOrder>().Where(x => x.Id == soId).Select(x => x.Number).SingleAsync();
        }
        if (o is SalesOrder so && so.QuotationId is { } qid)
        {
            quotationId = qid;
            quotationNumber = await db.Set<Quotation>().Where(x => x.Id == qid).Select(x => x.Number).SingleAsync();
        }
        return new OrderDetailsViewModel
        {
            Kind = kind, Order = o, Documents = documents, Changes = changes, TolerancePercent = (await orders.Settings()).OverDeliveryTolerancePercent,
            LinkedOrderId = linkedId, LinkedOrderNumber = linkedNumber, QuotationId = quotationId, QuotationNumber = quotationNumber,
            Lines = lines.Select(l => new OrderLineView
            {
                Id = l.Id, ItemId = l.ItemId, ItemName = l.Item.Name, OrderedKg = l.OrderedKg, UnitPrice = l.UnitPrice, DiscountPercent = l.DiscountPercent, DiscountAmount = l.DiscountAmount,
                Total = l.Total, FulfilledKg = done.GetValueOrDefault(l.Id),
                CommittedKg = committed?.GetValueOrDefault(l.ItemId), AvailableKg = available?.GetValueOrDefault(l.ItemId)
            }).ToList()
        };
    }

    public async Task<OrderFormViewModel?> Form(OrderKind kind, int id)
    {
        var o = await db.Set<OrderHeader>().AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id);
        if (o == null || OrderService.KindOf(o) != kind) return null;
        return new OrderFormViewModel
        {
            Id = o.Id, Version = Convert.ToBase64String(o.Version), Date = o.Date, PartyId = o.PartyId, ExpectedDate = o.ExpectedDate, ValidUntil = o.ValidUntil, PaymentTermId = o.PaymentTermId,
            PriceListId = o.PriceListId, Notes = o.Notes, DocumentDiscountAmount = o.DocumentDiscountAmount,
            Lines = o.Lines.OrderBy(x => x.Id).Select(l => new OrderLineInput { Id = l.Id, ItemId = l.ItemId, OrderedKg = l.OrderedKg, UnitPrice = l.UnitPrice, DiscountPercent = l.DiscountPercent, DiscountAmount = l.DiscountPercent == null ? l.DiscountAmount : 0 }).ToList()
        };
    }

    // ---------------------------------------------------------------------------------------------------- invoice / receipt prefill
    public async Task<OrderPrefill> Prefill(OrderKind kind, int orderId)
    {
        var o = await db.Set<OrderHeader>().AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Item).SingleOrDefaultAsync(x => x.Id == orderId);
        Rules.Require(o != null && OrderService.KindOf(o) == kind && kind != OrderKind.Quotation, "الأمر غير موجود");
        Rules.Require(o!.Status is OrderStatus.Confirmed or OrderStatus.PartiallyFulfilled, $"الأمر {o.Number} ({Labels.Order(o.Status)}) غير مفتوح للتنفيذ");
        var done = await orders.Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind);
        var lines = new List<OrderPrefillLine>();
        decimal orderNet = 0, prefillNet = 0;
        foreach (var l in o.Lines.OrderBy(x => x.Id))
        {
            orderNet += Rules.Money(l.OrderedKg * l.UnitPrice) - l.DiscountAmount;
            var remaining = Math.Max(0, l.OrderedKg - done.GetValueOrDefault(l.Id));
            if (remaining == 0) continue;
            var discount = l.DiscountPercent == null ? Rules.Money(l.DiscountAmount * remaining / l.OrderedKg) : Rules.Money(Rules.Money(remaining * l.UnitPrice) * l.DiscountPercent.Value / 100);
            prefillNet += Rules.Money(remaining * l.UnitPrice) - discount;
            lines.Add(new OrderPrefillLine { OrderLineId = l.Id, ItemId = l.ItemId, Quantity = remaining, UnitPrice = l.UnitPrice, DiscountPercent = l.DiscountPercent, DiscountAmount = l.DiscountPercent == null ? discount : 0 });
        }
        Rules.Require(lines.Count > 0, "لا توجد كمية متبقية في هذا الأمر");
        return new OrderPrefill
        {
            OrderId = o.Id, Kind = kind, Number = o.Number, PartyId = o.PartyId, PaymentTermId = o.PaymentTermId, Lines = lines,
            DocumentDiscountAmount = orderNet > 0 ? Rules.Money(o.DocumentDiscountAmount * prefillNet / orderNet) : 0,
            Banner = await Banner(o, done)
        };
    }

    private async Task<OrderBannerViewModel> Banner(OrderHeader o, Dictionary<int, decimal> done) => new()
    {
        OrderId = o.Id, Kind = OrderService.KindOf(o), Number = o.Number, TolerancePercent = (await orders.Settings()).OverDeliveryTolerancePercent,
        Lines = o.Lines.OrderBy(x => x.Id).Select(l => new OrderBannerLine { ItemName = l.Item.Name, OrderedKg = l.OrderedKg, FulfilledKg = done.GetValueOrDefault(l.Id) }).ToList()
    };

    // Banner for the form re-displayed after a failed save (the linked line ids come back with the posted form).
    public async Task<OrderBannerViewModel?> BannerForLine(OrderKind kind, int? orderLineId)
    {
        if (orderLineId == null) return null;
        var orderId = await db.Set<OrderLine>().AsNoTracking().Where(x => x.Id == orderLineId).Select(x => (int?)x.OrderId).SingleOrDefaultAsync();
        if (orderId == null) return null;
        var o = await db.Set<OrderHeader>().AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Item).SingleAsync(x => x.Id == orderId);
        if (OrderService.KindOf(o) != kind) return null;
        return await Banner(o, await orders.Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind));
    }

    // Order a posted invoice / receipt fulfils (shown on its details page).
    public async Task<(OrderKind Kind, int Id, string Number)?> LinkOf(int documentId)
    {
        var lineId = await db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.DocumentLine.DocumentId == documentId).Select(x => x.SalesOrderLineId ?? x.PurchaseOrderLineId).FirstOrDefaultAsync();
        if (lineId == null) return null;
        var o = await db.Set<OrderLine>().AsNoTracking().Where(x => x.Id == lineId).Select(x => x.Order).SingleAsync();
        return (OrderService.KindOf(o), o.Id, o.Number);
    }

    // ---------------------------------------------------------------------------------------------------- committed vs available, dashboard, shortfall
    private sealed record OpenLine(int OrderId, string Number, string Party, DateOnly Date, DateOnly? ExpectedDate, int LineId, int ItemId, string ItemName, decimal RemainingKg);

    private async Task<List<OpenLine>> OpenLines(OrderKind kind, List<int>? itemIds = null)
    {
        var orderSet = Set(kind).AsNoTracking().Where(x => x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled);
        var query = from o in orderSet join l in db.Set<OrderLine>().AsNoTracking() on o.Id equals l.OrderId
                    select new { o.Id, o.Number, Party = o.Party.Name, o.Date, o.ExpectedDate, LineId = l.Id, l.ItemId, ItemName = l.Item.Name, l.OrderedKg };
        if (itemIds != null) query = query.Where(x => itemIds.Contains(x.ItemId));
        var rows = await query.ToListAsync();
        var done = await orders.Fulfilled(rows.Select(x => x.LineId).ToList(), kind);
        return rows.Select(x => new OpenLine(x.Id, x.Number, x.Party, x.Date, x.ExpectedDate, x.LineId, x.ItemId, x.ItemName, Math.Max(0, x.OrderedKg - done.GetValueOrDefault(x.LineId)))).Where(x => x.RemainingKg > 0).ToList();
    }

    public async Task<OrderDashboardViewModel> Dashboard()
    {
        await orders.ExpireDue();
        var today = BusinessClock.Today;
        var sales = await OpenLines(OrderKind.SalesOrder);
        var purchases = await OpenLines(OrderKind.PurchaseOrder);
        return new OrderDashboardViewModel
        {
            OpenSalesOrders = await db.Set<SalesOrder>().CountAsync(x => x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled), OpenSalesOrderKg = sales.Sum(x => x.RemainingKg),
            LateDeliveries = await db.Set<SalesOrder>().CountAsync(x => (x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled) && x.ExpectedDate < today),
            OpenPurchaseOrders = await db.Set<PurchaseOrder>().CountAsync(x => x.Status == OrderStatus.Confirmed || x.Status == OrderStatus.PartiallyFulfilled), OpenPurchaseOrderKg = purchases.Sum(x => x.RemainingKg),
            ExpiringQuotations = await db.Set<Quotation>().CountAsync(x => x.Status == OrderStatus.Sent && x.ValidUntil >= today && x.ValidUntil <= today.AddDays(7))
        };
    }

    // "العجز عن تلبية الأوامر": open sales orders vs the stock available now. No reservation: stock is walked in expected-date order,
    // so the earliest promised orders are covered first and the later ones show the shortage.
    public async Task<OrderShortfallViewModel> Shortfall()
    {
        var open = await OpenLines(OrderKind.SalesOrder);
        var itemIds = open.Select(x => x.ItemId).Distinct().ToList();
        var stock = await MaterialStockQuery.Balances(db).Where(x => itemIds.Contains(x.ItemId)).ToDictionaryAsync(x => x.ItemId, x => x.Quantity);
        var items = new List<OrderShortfallItem>();
        var rows = new List<OrderShortfallRow>();
        foreach (var group in open.GroupBy(x => x.ItemId).OrderBy(x => x.First().ItemName))
        {
            var left = Math.Max(0, stock.GetValueOrDefault(group.Key));
            items.Add(new OrderShortfallItem { ItemId = group.Key, ItemName = group.First().ItemName, CommittedKg = group.Sum(x => x.RemainingKg), AvailableKg = left, Orders = group.Select(x => x.OrderId).Distinct().Count() });
            foreach (var l in group.OrderBy(x => x.ExpectedDate ?? DateOnly.MaxValue).ThenBy(x => x.Date).ThenBy(x => x.OrderId).ThenBy(x => x.LineId))
            {
                var covered = Math.Min(l.RemainingKg, left);
                left -= covered;
                if (covered < l.RemainingKg)
                    rows.Add(new OrderShortfallRow { OrderId = l.OrderId, OrderNumber = l.Number, PartyName = l.Party, ExpectedDate = l.ExpectedDate, ItemId = l.ItemId, ItemName = l.ItemName, RemainingKg = l.RemainingKg, CoveredKg = covered });
            }
        }
        return new OrderShortfallViewModel { Items = items.OrderByDescending(x => x.ShortKg).ThenBy(x => x.ItemName).ToList(), Rows = rows.OrderBy(x => x.ExpectedDate ?? DateOnly.MaxValue).ThenBy(x => x.OrderNumber).ToList() };
    }
}
