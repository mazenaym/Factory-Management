using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-056: quotations, sales orders and purchase orders. These documents never touch stock, ledger, cash or the GL.
// Every write runs inside PostingService.Atomic (serializable transaction + the same FactoryPosting applock the invoices use),
// so an order change, a close or a cancel can never interleave with an invoice that is being posted against it.
public class OrderService(ApplicationDbContext db, PostingService posting, CommercialService commercial)
{
    // Allowed moves per kind (user actions and system refreshes); anything else is rejected server-side.
    private static readonly Dictionary<OrderKind, Dictionary<OrderStatus, OrderStatus[]>> Machine = new()
    {
        [OrderKind.Quotation] = new()
        {
            [OrderStatus.Draft] = [OrderStatus.Sent],
            [OrderStatus.Sent] = [OrderStatus.Accepted, OrderStatus.Rejected, OrderStatus.Expired],
            [OrderStatus.Accepted] = [OrderStatus.Converted]
        },
        [OrderKind.SalesOrder] = OrderMachine(),
        [OrderKind.PurchaseOrder] = OrderMachine()
    };

    private static Dictionary<OrderStatus, OrderStatus[]> OrderMachine() => new()
    {
        [OrderStatus.Draft] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.PartiallyFulfilled, OrderStatus.Fulfilled, OrderStatus.Cancelled, OrderStatus.Closed],
        [OrderStatus.PartiallyFulfilled] = [OrderStatus.Confirmed, OrderStatus.Fulfilled, OrderStatus.Closed],
        [OrderStatus.Fulfilled] = [OrderStatus.PartiallyFulfilled, OrderStatus.Confirmed, OrderStatus.Closed]
    };

    public static bool CanMove(OrderKind kind, OrderStatus from, OrderStatus to) => Machine[kind].TryGetValue(from, out var next) && next.Contains(to);

    private static void Move(OrderKind kind, OrderHeader o, OrderStatus to)
    {
        Rules.Require(CanMove(kind, o.Status, to), $"لا يمكن نقل {Labels.OrderOne(kind)} من حالة «{Labels.Order(o.Status)}» إلى «{Labels.Order(to)}»");
        o.Status = to;
    }

    public static OrderKind KindOf(OrderHeader o) => o switch { Quotation => OrderKind.Quotation, SalesOrder => OrderKind.SalesOrder, _ => OrderKind.PurchaseOrder };
    // Largest quantity one line may reach with the over-delivery tolerance (3 places, toward zero).
    public static decimal Allowed(decimal ordered, decimal tolerancePercent) => decimal.Round(ordered * (100 + tolerancePercent) / 100, 3, MidpointRounding.ToZero);

    public async Task<OrderSettings> Settings() => await db.Set<OrderSettings>().AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync() ?? new OrderSettings();

    public Task SaveTolerance(decimal percent) => posting.Atomic(async () =>
    {
        Rules.Require(percent >= 0 && percent <= 100 && decimal.Round(percent, 2) == percent, "نسبة السماح بين 0 و100 بحد أقصى منزلتين عشريتين");
        var row = await db.Set<OrderSettings>().OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (row == null) db.Add(row = new OrderSettings());
        row.OverDeliveryTolerancePercent = percent;
        return 0;
    });

    private async Task<OrderHeader> Load(OrderKind kind, int id)
    {
        var o = await db.Set<OrderHeader>().Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id);
        Rules.Require(o != null && KindOf(o) == kind, $"{Labels.OrderOne(kind)} غير موجود");
        return o!;
    }

    private void Log(OrderHeader o, string action, string field = "", string oldValue = "", string newValue = "", string reason = "", OrderLine? line = null) =>
        db.Add(new OrderChangeLog { Order = o, OrderLine = line, Action = action, Field = field, OldValue = oldValue, NewValue = newValue, Reason = reason.Trim() });

    // ---------------------------------------------------------------------------------------------------- create / edit (Draft)
    public Task<int> Save(OrderKind kind, OrderFormViewModel f) => f.Id == null
        ? posting.Idempotent(f.RequestKey, kind.ToString(), new { f.Date, f.PartyId, f.ExpectedDate, f.ValidUntil, f.PaymentTermId, f.PriceListId, f.Notes, f.DocumentDiscountAmount, f.Lines }, () => Create(kind, f))
        : posting.Atomic(() => Update(kind, f));

    private sealed record Pricing(CommercialService.Priced Priced, List<decimal> Prices, int? PriceListId, int TermId);

    private async Task<Pricing> Price(OrderKind kind, OrderFormViewModel f)
    {
        var supplier = kind == OrderKind.PurchaseOrder;
        Rules.Require(f.PartyId.HasValue && await db.Parties.AnyAsync(x => x.Id == f.PartyId && x.Kind == (supplier ? PartyKind.Supplier : PartyKind.Customer) && x.IsActive), supplier ? "اختر مورداً نشطاً" : "اختر عميلاً نشطاً");
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل بنود المستند (حتى 100 بند)");
        if (kind == OrderKind.Quotation)
            Rules.Require(f.ValidUntil.HasValue && f.ValidUntil >= f.Date, "تاريخ صلاحية العرض مطلوب ولا يسبق تاريخ العرض");
        else
            Rules.Require(f.ExpectedDate == null || f.ExpectedDate >= f.Date, "تاريخ التسليم المتوقع لا يسبق تاريخ الأمر");
        var listKind = supplier ? PriceListKind.Purchase : PriceListKind.Sales;
        var listId = f.PriceListId;
        Rules.Require(listId == null || await db.Set<PriceList>().AnyAsync(x => x.Id == listId && x.Kind == listKind && x.IsActive), "قائمة الأسعار غير صالحة لهذا المستند");
        var prices = new List<decimal>();
        foreach (var l in f.Lines)
        {
            var price = l.UnitPrice;
            if (price == null)
            {
                Rules.Require(l.OrderedKg > 0, "الكمية يجب أن تكون موجبة");
                var quote = await commercial.PriceFor(listKind, f.PartyId, l.ItemId, l.OrderedKg, f.Date);
                Rules.Require(quote != null, "لا يوجد سعر في قائمة الأسعار لإحدى المواد؛ أدخل السعر يدوياً");
                price = quote!.PricePerKg;
                listId ??= quote.PriceListId;
            }
            await MaterialValidation.Line(db, l.ItemId, l.OrderedKg, price.Value);
            prices.Add(price.Value);
        }
        var settings = await commercial.Settings();
        var priced = CommercialService.Calculate(f.Lines.Select((l, i) => new CommercialService.LineInput(l.OrderedKg, prices[i], l.DiscountPercent, l.DiscountAmount)).ToList(),
            f.DocumentDiscountAmount, settings.MaxLineDiscountPercent, settings.MaxDocumentDiscountPercent);
        var term = await commercial.TermFor(f.PaymentTermId, f.PartyId!.Value);
        return new Pricing(priced, prices, listId, term.Id);
    }

    private static void Fill(OrderKind kind, OrderHeader o, OrderFormViewModel f, Pricing p)
    {
        o.Date = f.Date;
        o.PartyId = f.PartyId!.Value;
        o.ExpectedDate = kind == OrderKind.Quotation ? null : f.ExpectedDate;
        o.ValidUntil = kind == OrderKind.Quotation ? f.ValidUntil : null;
        o.PaymentTermId = p.TermId;
        o.PriceListId = p.PriceListId;
        o.Notes = (f.Notes ?? "").Trim();
        o.GrossTotal = p.Priced.Gross;
        o.LineDiscountTotal = p.Priced.LineDiscount;
        o.DocumentDiscountAmount = p.Priced.DocumentDiscount;
        o.Total = p.Priced.Net;
    }

    private static void FillLine(OrderLine line, OrderLineInput l, decimal price, CommercialService.PricedLine priced)
    {
        line.ItemId = l.ItemId;
        line.OrderedKg = l.OrderedKg;
        line.UnitPrice = price;
        line.DiscountPercent = priced.DiscountPercent;
        line.DiscountAmount = priced.Discount;
        line.DocumentDiscountShare = priced.Share;
        line.Total = priced.Net;
    }

    private async Task<int> Create(OrderKind kind, OrderFormViewModel f)
    {
        Rules.Require(f.Id == null, "المستند موجود بالفعل");
        var p = await Price(kind, f);
        OrderHeader o = kind switch { OrderKind.Quotation => new Quotation(), OrderKind.SalesOrder => new SalesOrder(), _ => new PurchaseOrder() };
        o.Number = await posting.Number(kind switch { OrderKind.Quotation => "QTN", OrderKind.SalesOrder => "SO", _ => "PO" }, f.Date);
        o.RequestKey = f.RequestKey;
        Fill(kind, o, f, p);
        for (var i = 0; i < f.Lines.Count; i++)
        {
            var line = new OrderLine { Order = o };
            FillLine(line, f.Lines[i], p.Prices[i], p.Priced.Lines[i]);
            o.Lines.Add(line);
        }
        db.Add(o);
        Log(o, "Create");
        await db.SaveChangesAsync();
        return o.Id;
    }

    private async Task<int> Update(OrderKind kind, OrderFormViewModel f)
    {
        var o = await Load(kind, f.Id!.Value);
        RowVersionGuard.Apply(db, o, f.Version);
        Rules.Require(o.Status == OrderStatus.Draft, "التعديل الحر متاح للمسودة فقط؛ بعد التأكيد استخدم «تعديل أمر مؤكد» مع ذكر السبب");
        var p = await Price(kind, f);
        Fill(kind, o, f, p);
        var keep = f.Lines.Where(x => x.Id != null).Select(x => x.Id!.Value).ToList();
        Rules.Require(keep.Distinct().Count() == keep.Count && keep.All(id => o.Lines.Any(x => x.Id == id)), "بند غير موجود في المستند");
        foreach (var gone in o.Lines.Where(x => !keep.Contains(x.Id)).ToList())
        {
            o.Lines.Remove(gone);
            db.Remove(gone);
        }
        for (var i = 0; i < f.Lines.Count; i++)
        {
            var line = f.Lines[i].Id == null ? new OrderLine { Order = o } : o.Lines.Single(x => x.Id == f.Lines[i].Id);
            FillLine(line, f.Lines[i], p.Prices[i], p.Priced.Lines[i]);
            if (f.Lines[i].Id == null) o.Lines.Add(line);
        }
        Log(o, "Edit");
        await db.SaveChangesAsync();
        return o.Id;
    }

    // ---------------------------------------------------------------------------------------------------- status actions
    public async Task Act(OrderKind kind, int id, OrderAction action, string? version, string? reason)
    {
        if (kind == OrderKind.Quotation) await ExpireDue();
        await posting.Atomic(async () =>
        {
            var o = await Load(kind, id);
            RowVersionGuard.Apply(db, o, version);
            reason = (reason ?? "").Trim();
            Rules.Require(reason.Length <= 1000, "السبب حتى 1000 حرف");
            var from = o.Status;
            switch (action)
            {
                case OrderAction.Send when kind == OrderKind.Quotation:
                    Rules.Require(o.Lines.Count > 0, "أدخل بنود العرض");
                    Rules.Require(o.ValidUntil >= BusinessClock.Today, "انتهت صلاحية العرض؛ عدّل تاريخ الصلاحية قبل الإرسال");
                    Move(kind, o, OrderStatus.Sent);
                    break;
                case OrderAction.Accept when kind == OrderKind.Quotation:
                    Move(kind, o, OrderStatus.Accepted);
                    break;
                case OrderAction.Reject when kind == OrderKind.Quotation:
                    Rules.Require(reason.Length > 0, "سبب الرفض مطلوب");
                    Move(kind, o, OrderStatus.Rejected);
                    o.CloseReason = reason;
                    break;
                case OrderAction.Confirm when kind != OrderKind.Quotation:
                    Rules.Require(o.Lines.Count > 0, "أدخل بنود الأمر");
                    Rules.Require(await db.Parties.AnyAsync(x => x.Id == o.PartyId && x.IsActive), "الطرف غير نشط");
                    Move(kind, o, OrderStatus.Confirmed);
                    break;
                case OrderAction.Cancel when kind != OrderKind.Quotation:
                    Rules.Require(reason.Length > 0, "سبب الإلغاء مطلوب");
                    Rules.Require(o.Status is OrderStatus.Draft or OrderStatus.Confirmed, "لا يمكن إلغاء أمر نُفّذ جزء منه؛ استخدم «إغلاق الأمر»");
                    var done = await Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind);
                    Rules.Require(done.Values.Sum() == 0, "لا يمكن إلغاء أمر له كمية منفذة؛ استخدم «إغلاق الأمر»");
                    Move(kind, o, OrderStatus.Cancelled);
                    o.CloseReason = reason;
                    break;
                case OrderAction.Close when kind != OrderKind.Quotation:
                    var delivered = await Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind);
                    var remaining = o.Lines.Sum(x => Math.Max(0, x.OrderedKg - delivered.GetValueOrDefault(x.Id)));
                    Rules.Require(remaining == 0 || reason.Length > 0, "إغلاق أمر بكمية متبقية يحتاج سبباً");
                    Move(kind, o, OrderStatus.Closed);
                    o.CloseReason = reason;
                    break;
                default:
                    throw new BusinessException("الإجراء غير متاح لهذا المستند");
            }
            Log(o, action.ToString(), "Status", Labels.Order(from), Labels.Order(o.Status), reason);
            return id;
        });
    }

    // Quotation -> sales order. The new order is a Draft (set the delivery date, then confirm); the quotation is locked as Converted.
    public Task<int> ConvertQuotation(int id, Guid requestKey, string? version) => posting.Idempotent(requestKey, "QuotationToOrder", new { id, version }, async () =>
    {
        var q = (Quotation)await Load(OrderKind.Quotation, id);
        RowVersionGuard.Apply(db, q, version);
        Rules.Require(q.Status == OrderStatus.Accepted, "يتحول إلى أمر بيع العرض المقبول فقط");
        Rules.Require(q.ConvertedSalesOrderId == null && !await db.Set<SalesOrder>().AnyAsync(x => x.QuotationId == id), "تم تحويل هذا العرض من قبل");
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == q.PartyId && x.IsActive), "العميل غير نشط");
        var today = BusinessClock.Today;
        var so = new SalesOrder
        {
            Number = await posting.Number("SO", today), RequestKey = requestKey, Date = today, PartyId = q.PartyId, PaymentTermId = q.PaymentTermId, PriceListId = q.PriceListId,
            Notes = q.Notes, GrossTotal = q.GrossTotal, LineDiscountTotal = q.LineDiscountTotal, DocumentDiscountAmount = q.DocumentDiscountAmount, Total = q.Total, Quotation = q
        };
        foreach (var l in q.Lines)
            so.Lines.Add(new OrderLine { Order = so, ItemId = l.ItemId, OrderedKg = l.OrderedKg, UnitPrice = l.UnitPrice, DiscountPercent = l.DiscountPercent, DiscountAmount = l.DiscountAmount, DocumentDiscountShare = l.DocumentDiscountShare, Total = l.Total });
        db.Add(so);
        Move(OrderKind.Quotation, q, OrderStatus.Converted);
        q.ConvertedSalesOrder = so;
        Log(q, "Convert", "Status", Labels.Order(OrderStatus.Accepted), Labels.Order(OrderStatus.Converted), so.Number);
        Log(so, "Create", "Quotation", "", q.Number);
        await db.SaveChangesAsync();
        return so.Id;
    });

    // Auto-expire: a Sent quotation whose ValidUntil is before today becomes Expired (runs on every read of the quotation screens).
    public async Task ExpireDue()
    {
        var today = BusinessClock.Today;
        if (!await db.Set<Quotation>().AsNoTracking().AnyAsync(x => x.Status == OrderStatus.Sent && x.ValidUntil < today)) return;
        await posting.Atomic(async () =>
        {
            var due = await db.Set<Quotation>().Where(x => x.Status == OrderStatus.Sent && x.ValidUntil < today).ToListAsync();
            foreach (var q in due)
            {
                Move(OrderKind.Quotation, q, OrderStatus.Expired);
                Log(q, "AutoExpire", "Status", Labels.Order(OrderStatus.Sent), Labels.Order(OrderStatus.Expired), "انتهت الصلاحية في " + q.ValidUntil);
            }
            return due.Count;
        });
    }

    // ---------------------------------------------------------------------------------------------------- edits after confirmation
    public Task Amend(OrderKind kind, int id, AmendOrderViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(kind != OrderKind.Quotation, "تعديل العرض يتم في المسودة فقط");
        var o = await Load(kind, id);
        RowVersionGuard.Apply(db, o, f.Version);
        Rules.Require(o.Status is OrderStatus.Confirmed or OrderStatus.PartiallyFulfilled, "التعديل بعد التأكيد متاح للأوامر المؤكدة أو المنفذة جزئياً فقط");
        var reason = (f.Reason ?? "").Trim();
        Rules.Require(reason.Length > 0 && reason.Length <= 1000, "سبب التعديل مطلوب (حتى 1000 حرف)");
        Rules.Require(f.Lines.Select(x => x.LineId).Distinct().Count() == f.Lines.Count && f.Lines.All(x => o.Lines.Any(l => l.Id == x.LineId)), "بند غير موجود في الأمر");
        var done = await Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind);
        var changes = 0;
        var inputs = new List<OrderLineInput>();
        var prices = new List<decimal>();
        foreach (var line in o.Lines)
        {
            var input = f.Lines.SingleOrDefault(x => x.LineId == line.Id);
            var kg = input?.OrderedKg ?? line.OrderedKg;
            var price = input?.UnitPrice ?? line.UnitPrice;
            var fulfilled = done.GetValueOrDefault(line.Id);
            Rules.Weight(kg);
            Rules.Require(kg <= line.OrderedKg, "لا يمكن زيادة الكمية بعد التأكيد؛ أنشئ أمراً جديداً للزيادة");
            Rules.Require(kg >= fulfilled, $"لا يمكن خفض الكمية إلى {kg.ToDisplayNumber()} كجم لأن المنفذ فعلاً {fulfilled.ToDisplayNumber()} كجم");
            Rules.Require(price >= 0 && price <= 999999 && decimal.Round(price, 4) == price, "سعر الوحدة غير صحيح");
            Rules.Require(price == line.UnitPrice || fulfilled == 0, "لا يمكن تغيير سعر بند نُفّذ جزء منه");
            if (kg != line.OrderedKg) { Log(o, "Amend", "OrderedKg", line.OrderedKg.ToDisplayNumber(), kg.ToDisplayNumber(), reason, line); changes++; }
            if (price != line.UnitPrice) { Log(o, "Amend", "UnitPrice", line.UnitPrice.ToDisplayNumber(), price.ToDisplayNumber(), reason, line); changes++; }
            // A fixed-amount discount follows the quantity; a percent discount is kept as is.
            var amount = line.DiscountPercent == null && kg != line.OrderedKg ? Rules.Money(line.DiscountAmount * kg / line.OrderedKg) : line.DiscountAmount;
            inputs.Add(new OrderLineInput { Id = line.Id, ItemId = line.ItemId, OrderedKg = kg, UnitPrice = price, DiscountPercent = line.DiscountPercent, DiscountAmount = line.DiscountPercent == null ? amount : 0 });
            prices.Add(price);
        }
        if (f.ExpectedDate != o.ExpectedDate && f.ExpectedDate != null)
        {
            Rules.Require(f.ExpectedDate >= o.Date, "تاريخ التسليم المتوقع لا يسبق تاريخ الأمر");
            Log(o, "Amend", "ExpectedDate", o.ExpectedDate?.ToString("yyyy-MM-dd") ?? "", f.ExpectedDate.Value.ToString("yyyy-MM-dd"), reason);
            o.ExpectedDate = f.ExpectedDate;
            changes++;
        }
        Rules.Require(changes > 0, "لا توجد تغييرات للحفظ");
        var settings = await commercial.Settings();
        var priced = CommercialService.Calculate(inputs.Select((l, i) => new CommercialService.LineInput(l.OrderedKg, prices[i], l.DiscountPercent, l.DiscountAmount)).ToList(),
            o.DocumentDiscountAmount, settings.MaxLineDiscountPercent, settings.MaxDocumentDiscountPercent);
        var list = o.Lines.ToList();
        for (var i = 0; i < list.Count; i++) FillLine(list[i], inputs[i], prices[i], priced.Lines[i]);
        o.GrossTotal = priced.Gross;
        o.LineDiscountTotal = priced.LineDiscount;
        o.Total = priced.Net;
        await db.SaveChangesAsync();
        await Refresh(o.Id);
        return id;
    });

    // ---------------------------------------------------------------------------------------------------- fulfilment
    // Fulfilled KG per order line = SUM of the non-cancelled posted invoice / receipt lines linked to it.
    public async Task<Dictionary<int, decimal>> Fulfilled(List<int> lineIds, OrderKind kind)
    {
        if (lineIds.Count == 0 || kind == OrderKind.Quotation) return [];
        var links = db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.DocumentLine.Document.Status == DocumentStatus.Finalized);
        return kind == OrderKind.PurchaseOrder
            ? await links.Where(x => x.PurchaseOrderLineId != null && lineIds.Contains(x.PurchaseOrderLineId.Value)).GroupBy(x => x.PurchaseOrderLineId!.Value)
                .Select(g => new { g.Key, Kg = g.Sum(x => x.DocumentLine.Quantity) }).ToDictionaryAsync(x => x.Key, x => x.Kg)
            : await links.Where(x => x.SalesOrderLineId != null && lineIds.Contains(x.SalesOrderLineId.Value)).GroupBy(x => x.SalesOrderLineId!.Value)
                .Select(g => new { g.Key, Kg = g.Sum(x => x.DocumentLine.Quantity) }).ToDictionaryAsync(x => x.Key, x => x.Kg);
    }

    public sealed record InvoiceLine(int? OrderLineId, int ItemId, decimal Kg);

    // Called inside the invoice / receipt posting transaction (applock held): checks that every linked line belongs to one open order of the
    // same party and item, and that no line exceeds ordered + tolerance counting everything already posted. Returns the order id (or null).
    public async Task<int?> ValidateInvoice(OrderKind kind, int partyId, IReadOnlyList<InvoiceLine> lines)
    {
        var linked = lines.Where(x => x.OrderLineId.HasValue).ToList();
        if (linked.Count == 0) return null;
        var ids = linked.Select(x => x.OrderLineId!.Value).Distinct().ToList();
        var found = await db.Set<OrderLine>().AsNoTracking().Include(x => x.Order).Include(x => x.Item).Where(x => ids.Contains(x.Id)).ToListAsync();
        Rules.Require(found.Count == ids.Count, "بند الأمر المرتبط غير موجود");
        Rules.Require(found.Select(x => x.OrderId).Distinct().Count() == 1, "بنود الفاتورة يجب أن تتبع أمراً واحداً");
        var order = found[0].Order;
        Rules.Require(KindOf(order) == kind, kind == OrderKind.SalesOrder ? "البند المرتبط ليس من أمر بيع" : "البند المرتبط ليس من أمر شراء");
        Rules.Require(order.PartyId == partyId, $"طرف الفاتورة يختلف عن طرف الأمر {order.Number}");
        Rules.Require(order.Status is OrderStatus.Confirmed or OrderStatus.PartiallyFulfilled,
            $"الأمر {order.Number} ({Labels.Order(order.Status)}) غير مفتوح للتنفيذ؛ لا تُنشأ فواتير إلا على أمر مؤكد أو منفذ جزئياً");
        var tolerance = (await Settings()).OverDeliveryTolerancePercent;
        var done = await Fulfilled(ids, kind);
        foreach (var group in linked.GroupBy(x => x.OrderLineId!.Value))
        {
            var line = found.Single(x => x.Id == group.Key);
            Rules.Require(group.All(x => x.ItemId == line.ItemId), $"مادة البند لا تطابق مادة الأمر {order.Number} ({line.Item.Name})");
            var fulfilled = done.GetValueOrDefault(line.Id);
            var requested = group.Sum(x => x.Kg);
            var allowed = Allowed(line.OrderedKg, tolerance);
            Rules.Require(fulfilled + requested <= allowed,
                $"كمية {line.Item.Name} ({requested.ToDisplayNumber()} كجم) تتجاوز المتبقي في الأمر {order.Number}: المطلوب {line.OrderedKg.ToDisplayNumber()} كجم، المنفذ {fulfilled.ToDisplayNumber()} كجم، المتبقي المسموح {Math.Max(0, allowed - fulfilled).ToDisplayNumber()} كجم"
                + (tolerance > 0 ? $" (بنسبة سماح {tolerance:0.##}%)" : ""));
        }
        return order.Id;
    }

    // Recomputes the status of an open order from its posted lines. Closed / Cancelled orders never move.
    public async Task Refresh(int orderId)
    {
        var o = await db.Set<OrderHeader>().Include(x => x.Lines).SingleAsync(x => x.Id == orderId);
        await db.Entry(o).ReloadAsync();
        if (o.Status is not (OrderStatus.Confirmed or OrderStatus.PartiallyFulfilled or OrderStatus.Fulfilled)) return;
        var kind = KindOf(o);
        var done = await Fulfilled(o.Lines.Select(x => x.Id).ToList(), kind);
        var status = o.Lines.All(x => done.GetValueOrDefault(x.Id) >= x.OrderedKg) ? OrderStatus.Fulfilled
            : o.Lines.Any(x => done.GetValueOrDefault(x.Id) > 0) ? OrderStatus.PartiallyFulfilled : OrderStatus.Confirmed;
        if (status == o.Status) return;
        Log(o, "Fulfilment", "Status", Labels.Order(o.Status), Labels.Order(status));
        o.Status = status;
    }

    // After an invoice / receipt is cancelled its open quantity returns to the order.
    public async Task RefreshForDocument(int documentId)
    {
        var lineIds = await db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.DocumentLine.DocumentId == documentId).Select(x => x.SalesOrderLineId ?? x.PurchaseOrderLineId).ToListAsync();
        if (lineIds.Count == 0) return;
        var orderIds = await db.Set<OrderLine>().AsNoTracking().Where(x => lineIds.Contains(x.Id)).Select(x => x.OrderId).Distinct().ToListAsync();
        foreach (var orderId in orderIds) await Refresh(orderId);
    }
}
