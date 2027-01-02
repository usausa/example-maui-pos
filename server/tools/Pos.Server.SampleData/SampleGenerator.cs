namespace Pos.Server.SampleData;

using Pos.Contract.Customers;
using Pos.Contract.DailyClosings;
using Pos.Contract.Discounts;
using Pos.Contract.InventoryReceipts;
using Pos.Contract.PaymentMethods;
using Pos.Contract.Products;
using Pos.Contract.PurchaseOrders;
using Pos.Contract.Settings;
using Pos.Contract.Shifts;
using Pos.Contract.Staff;
using Pos.Contract.Stores;
using Pos.Contract.Suppliers;
using Pos.Contract.TaxRates;
using Pos.Contract.Terminals;
using Pos.Contract.Transactions;
using Pos.Domain.Logic;

// 端末と同じ手順 (Pos.Domain で計算 → TransactionCreateRequest → POST) で、過去 N 日分のシフト・販売・返品・入出金・精算を作り、前日までを日次締めする
internal sealed class SampleGenerator
{
    private static readonly string[] PaidOutReasons = ["両替", "釣銭補充", "経費支払"];

    private static readonly string[] Recipients = ["山田 太郎", "佐藤 花子", "鈴木 一郎"];

    private readonly ApiClient client;

    private readonly SampleDataOptions options;

    private readonly TextWriter output;

    private readonly SampleRandom random;

    private List<StoreListResponseItem> stores = [];

    private List<TerminalListResponseItem> terminals = [];

    private List<StaffListResponseItem> staffs = [];

    private Dictionary<Guid, TaxRateListResponseItem> taxRates = [];

    private List<ProductListResponseItem> products = [];

    private List<CustomerListResponseItem> customers = [];

    private Dictionary<Guid, int> pointBalances = [];

    private List<DiscountListResponseItem> lineDiscounts = [];

    private List<DiscountListResponseItem> transactionDiscounts = [];

    private PaymentMethodListResponseItem cash = default!;

    private PaymentMethodListResponseItem? card;

    private PaymentMethodListResponseItem? points;

    private SupplierListResponseItem supplier = default!;

    private TaxRounding taxRounding;

    private PointBasis pointBasis;

    private int created;

    public SampleGenerator(ApiClient client, SampleDataOptions options, TextWriter output)
    {
        this.client = client;
        this.options = options;
        this.output = output;
        random = new SampleRandom(options.Seed);
    }

    public async Task RunAsync()
    {
        await LoadMastersAsync().ConfigureAwait(false);

        var today = DateOnly.FromDateTime(DateTime.Now);
        foreach (var store in stores)
        {
            var storeTerminals = terminals.Where(x => x.StoreId == store.Id).ToList();
            var staff = staffs.Where(x => (x.StoreId == store.Id) || (x.StoreId is null)).ToList();
            var cashiers = staff.Where(static x => x.Role == StaffRole.Cashier).ToList();
            var managers = staff.Where(static x => x.Role is StaffRole.Manager or StaffRole.Admin).ToList();
            if ((storeTerminals.Count == 0) || (staff.Count == 0))
            {
                await output.WriteLineAsync($"[{store.Name}] 端末またはスタッフがないため省略").ConfigureAwait(false);
                continue;
            }

            await ReceiveStockAsync(store, managers.Count > 0 ? managers[0] : staff[0], today.AddDays(-(options.Days - 1))).ConfigureAwait(false);

            foreach (var terminal in storeTerminals)
            {
                var current = await client.GetOrDefaultAsync<ShiftListResponseItem>($"shifts/current?terminalId={terminal.Id}").ConfigureAwait(false);
                if (current is { Status: ShiftStatus.Open })
                {
                    await output.WriteLineAsync($"[{store.Name} {terminal.Name}] 開設中のシフトがあるため省略").ConfigureAwait(false);
                    continue;
                }

                var latest = await client.GetAsync<TerminalListResponseItem>($"terminals/{terminal.Id}").ConfigureAwait(false);
                var receiptSeq = latest.LastReceiptSeq;
                for (var offset = options.Days - 1; offset >= 0; offset--)
                {
                    var date = today.AddDays(-offset);
                    var cashier = Pick(cashiers.Count > 0 ? cashiers : staff);
                    var manager = managers.Count > 0 ? Pick(managers) : cashier;
                    await GenerateDayAsync(store, terminal, cashier, manager, date, () => $"{store.Code}-{terminal.TerminalNo:00}-{++receiptSeq:000000}").ConfigureAwait(false);
                }
            }

            // 今日は営業中として残す
            for (var offset = options.Days - 1; offset >= 1; offset--)
            {
                await CloseDayAsync(store, today.AddDays(-offset)).ConfigureAwait(false);
            }

            await OrderStockAsync(store, today.AddDays(3)).ConfigureAwait(false);
        }

        await output.WriteLineAsync($"完了: 取引 {created} 件").ConfigureAwait(false);
    }

    private async Task LoadMastersAsync()
    {
        // マスタ同期は端末のトークンだけが使えるので、一覧の API で取得する (削除済みは含まない)
        stores = (await client.GetAsync<StoreListResponse>("stores?size=1000").ConfigureAwait(false)).Items.Where(static x => x.IsActive).ToList();
        terminals = (await client.GetAsync<TerminalListResponse>("terminals?size=1000").ConfigureAwait(false)).Items.Where(static x => x.IsActive).ToList();
        staffs = (await client.GetAsync<StaffListResponse>("staff?size=1000").ConfigureAwait(false)).Items.Where(static x => x.IsActive).ToList();
        taxRates = (await client.GetAsync<TaxRateListResponse>("tax-rates").ConfigureAwait(false)).Items.ToDictionary(static x => x.Id);
        products = (await client.GetAsync<ProductListResponse>("products?size=1000").ConfigureAwait(false)).Items.Where(x => x.IsActive && taxRates.ContainsKey(x.TaxRateId)).ToList();

        var discounts = (await client.GetAsync<DiscountListResponse>("discounts").ConfigureAwait(false)).Items.Where(static x => x.IsActive).ToList();
        lineDiscounts = discounts.Where(static x => x.Scope == DiscountScope.Line).ToList();
        transactionDiscounts = discounts.Where(static x => x.Scope == DiscountScope.Transaction).ToList();

        var methods = (await client.GetAsync<PaymentMethodListResponse>("payment-methods").ConfigureAwait(false)).Items.Where(static x => x.IsActive).ToList();
        cash = methods.FirstOrDefault(static x => x.Kind == PaymentKind.Cash) ?? throw new ApiException("現金の支払方法がありません");
        card = methods.FirstOrDefault(static x => x.Kind == PaymentKind.Card);
        points = methods.FirstOrDefault(static x => x.Kind == PaymentKind.Points);

        var settings = await client.GetAsync<SettingsResponse>("settings").ConfigureAwait(false);
        taxRounding = settings.TaxRounding;
        pointBasis = settings.PointBasis;

        // 入荷の仕入先 (なければサンプル用に登録する)
        var suppliers = await client.GetAsync<SupplierListResponse>("inventory/suppliers").ConfigureAwait(false);
        supplier = suppliers.Items.FirstOrDefault(static x => x.IsActive) ??
            await client.PostAsync<SupplierListResponseItem>("inventory/suppliers", new SupplierCreateRequest { Code = "SAMPLE", Name = "サンプル仕入先" }).ConfigureAwait(false);

        var customerList = await client.GetAsync<CustomerListResponse>("customers?size=100").ConfigureAwait(false);
        customers = customerList.Items.Where(static x => !x.IsDeleted).ToList();
        pointBalances = customers.ToDictionary(static x => x.Id, static x => x.PointBalance);

        if (products.Count == 0)
        {
            throw new ApiException("商品がありません");
        }

        await output.WriteLineAsync($"マスタ: 店舗 {stores.Count} / 端末 {terminals.Count} / 商品 {products.Count} / 会員 {customers.Count}").ConfigureAwait(false);
    }

    // 初日の開店前に在庫を積む (販売で在庫がマイナスになりすぎないように、仕入先へ発注し、発注で作った入荷予定を予定どおり受領する)
    private async Task ReceiveStockAsync(StoreListResponseItem store, StaffListResponseItem staff, DateOnly date)
    {
        var lines = products
            .Where(static x => x.TrackInventory && (x.Kind == ProductKind.Goods))
            .Select(x => new PurchaseOrderCreateRequestLine { ProductId = x.Id, Quantity = 10 + random.Next(21), Cost = x.Cost })
            .ToList();
        if (lines.Count == 0)
        {
            return;
        }

        var order = await PlaceOrderAsync(store, date, lines).ConfigureAwait(false);
        await client.PostAsync<InventoryReceiptListResponseItem>($"inventory/receipts/{order.ReceiptId}/receive", new InventoryReceiptReceiveRequest { StaffId = staff.Id, ReceivedAt = ToUtc(date, 8, 30) }).ConfigureAwait(false);
        await output.WriteLineAsync($"[{store.Name}] 発注 {order.PurchaseOrderNo} を入荷 {lines.Count} 商品 ({supplier.Name})").ConfigureAwait(false);
    }

    // 入荷待ちの発注を 1 件残す (入荷予定は店舗の端末の検品か、管理画面の入荷で受領できる)
    private async Task OrderStockAsync(StoreListResponseItem store, DateOnly expectedDate)
    {
        var lines = products
            .Where(static x => x.TrackInventory && (x.Kind == ProductKind.Goods))
            .OrderBy(_ => random.Next(1000))
            .Take(3)
            .Select(x => new PurchaseOrderCreateRequestLine { ProductId = x.Id, Quantity = 5 + random.Next(6), Cost = x.Cost })
            .ToList();
        if (lines.Count == 0)
        {
            return;
        }

        var order = await PlaceOrderAsync(store, expectedDate, lines).ConfigureAwait(false);
        await output.WriteLineAsync($"[{store.Name}] 発注 {order.PurchaseOrderNo} (入荷待ち)").ConfigureAwait(false);
    }

    // 下書きを作って発注する (発注で入荷予定ができる)
    private async Task<PurchaseOrderListResponseItem> PlaceOrderAsync(StoreListResponseItem store, DateOnly expectedDate, IReadOnlyList<PurchaseOrderCreateRequestLine> lines)
    {
        var draft = await client.PostAsync<PurchaseOrderListResponseItem>("inventory/purchase-orders", new PurchaseOrderCreateRequest
        {
            StoreId = store.Id,
            SupplierId = supplier.Id,
            ExpectedDate = expectedDate,
            Lines = lines
        }).ConfigureAwait(false);
        return await client.PostAsync<PurchaseOrderListResponseItem>($"inventory/purchase-orders/{draft.Id}/order", new { }).ConfigureAwait(false);
    }

    // 1 日分: 開設 → 販売 (返品・取消を混ぜる) → 出金 → 精算
    private async Task GenerateDayAsync(StoreListResponseItem store, TerminalListResponseItem terminal, StaffListResponseItem cashier, StaffListResponseItem manager, DateOnly date, Func<string> nextReceiptNo)
    {
        var openedAt = ToUtc(date, 9, 0);
        var shift = new ShiftOpenRequest
        {
            Id = Guid.CreateVersion7(),
            StoreId = store.Id,
            TerminalId = terminal.Id,
            BusinessDate = date,
            OpenedAt = openedAt,
            OpenedByStaffId = cashier.Id,
            OpeningCash = 30000m
        };
        await client.PostAsync<ShiftListResponseItem>("shifts", shift).ConfigureAwait(false);

        var count = Math.Max(1, options.PerDay + random.Next(-2, 3));
        var sales = new List<TransactionListResponseItem>();
        var cashTotal = 0m;
        for (var i = 0; i < count; i++)
        {
            var at = openedAt.AddMinutes(30 + (i * (600.0 / count)) + random.Next(0, 20));
            var (request, cashDelta) = BuildSale(store, terminal, cashier, manager, shift.Id, date, at, nextReceiptNo());
            var response = await PostTransactionAsync(request).ConfigureAwait(false);
            if (response is null)
            {
                continue;
            }

            sales.Add(response);
            cashTotal += cashDelta;
            Apply(response);

            // 返品 (ときどき、直前までの販売から 1 明細)
            if ((sales.Count > 1) && (random.Next(100) < 25))
            {
                var original = sales[random.Next(sales.Count - 1)];
                var (returnRequest, refund) = BuildReturn(original, store, terminal, cashier, shift.Id, date, at.AddMinutes(10), nextReceiptNo());
                if (returnRequest is not null)
                {
                    var returned = await PostTransactionAsync(returnRequest).ConfigureAwait(false);
                    if (returned is not null)
                    {
                        cashTotal -= refund;
                        Apply(returned);
                        sales.Remove(original);
                    }
                }
            }
        }

        // 取消 (ときどき)
        if ((sales.Count > 2) && (random.Next(100) < 30))
        {
            var target = sales[^1];
            var voided = await PostVoidAsync(target, cashier, manager, openedAt.AddMinutes(700)).ConfigureAwait(false);
            if (voided)
            {
                cashTotal -= target.Payments.Where(static x => x.Kind == PaymentKind.Cash).Sum(static x => x.Amount);
                Apply(target, revert: true);
            }
        }

        // 出金
        var paidOut = 0m;
        if (random.Next(100) < 60)
        {
            paidOut = random.Next(1, 4) * 5000m;
            await client.PostAsync<ShiftCashEventListResponseItem>($"shifts/{shift.Id}/cash-events", new ShiftCashEventRequest
            {
                Id = Guid.CreateVersion7(),
                Type = CashEventType.PaidOut,
                Amount = paidOut,
                Reason = Pick(PaidOutReasons),
                StaffId = cashier.Id,
                OccurredAt = openedAt.AddMinutes(400)
            }).ConfigureAwait(false);
        }

        // 精算 (過不足はときどき)
        var expected = shift.OpeningCash + cashTotal - paidOut;
        var difference = random.Next(100) < 20 ? random.Next(-3, 3) * 50m : 0m;
        await client.PostAsync<ShiftListResponseItem>($"shifts/{shift.Id}/close", new ShiftCloseRequest
        {
            ClosedAt = ToUtc(date, 20, 0),
            ClosedByStaffId = cashier.Id,
            ActualCash = expected + difference
        }).ConfigureAwait(false);

        await output.WriteLineAsync($"{date:yyyy-MM-dd} {store.Name} {terminal.Name}: 販売 {count} 件, 現金 {expected:#,##0}").ConfigureAwait(false);
    }

    //--------------------------------------------------------------------------------
    // Sale
    //--------------------------------------------------------------------------------

    private (TransactionCreateRequest Request, decimal CashDelta) BuildSale(StoreListResponseItem store, TerminalListResponseItem terminal, StaffListResponseItem cashier, StaffListResponseItem manager, Guid shiftId, DateOnly date, DateTime at, string receiptNo)
    {
        var customer = (customers.Count > 0) && (random.Next(100) < 35) ? Pick(customers) : null;
        var lineCount = random.Next(1, 4);
        var lines = new List<SalesInputLine>();
        var lineProducts = new List<ProductListResponseItem>();
        var discounts = new List<TransactionCreateRequestDiscount>();
        var inputDiscounts = new List<SalesInputDiscount>();
        var serials = new Dictionary<Guid, List<string>>();

        for (var i = 0; i < lineCount; i++)
        {
            var product = Pick(products);
            if (lineProducts.Any(x => x.Id == product.Id))
            {
                continue;
            }

            var quantity = product.Kind == ProductKind.Service ? 1m : random.Next(1, 4);
            var lineId = Guid.CreateVersion7();
            lines.Add(new SalesInputLine
            {
                Id = lineId,
                LineNo = lines.Count + 1,
                ProductId = product.Id,
                ListPrice = product.Price,
                UnitPrice = product.Price,
                Quantity = quantity,
                TaxRateId = product.TaxRateId,
                TaxRate = taxRates[product.TaxRateId].Rate,
                TaxIncluded = product.TaxIncluded,
                PointRate = customer is null ? 0m : product.PointRate
            });
            lineProducts.Add(product);

            if (product.RequiresSerial)
            {
                // 1 つの明細の中では番号を重ねない (サーバが受け付けない)
                var first = random.Next(100000, 999999 - (int)quantity);
                serials[lineId] = Enumerable.Range(0, (int)quantity).Select(offset => $"SN-{first + offset}").ToList();
            }

            // 明細値引 (定義済み。承認が必要なものは店長を承認者に)
            if ((lineDiscounts.Count > 0) && (random.Next(100) < 20))
            {
                var definition = Pick(lineDiscounts);
                var id = Guid.CreateVersion7();
                inputDiscounts.Add(new SalesInputDiscount { Id = id, LineId = lineId, Type = definition.Type, Value = definition.Value });
                discounts.Add(new TransactionCreateRequestDiscount
                {
                    Id = id,
                    LineId = lineId,
                    DiscountId = definition.Id,
                    Name = definition.Name,
                    Type = definition.Type,
                    Value = definition.Value,
                    ApprovedByStaffId = definition.RequiresApproval ? manager.Id : null
                });
            }
        }

        // 取引値引 (定義済み or 端数値引)
        if (random.Next(100) < 15)
        {
            var id = Guid.CreateVersion7();
            if ((transactionDiscounts.Count > 0) && (random.Next(2) == 0))
            {
                var definition = Pick(transactionDiscounts);
                inputDiscounts.Add(new SalesInputDiscount { Id = id, Type = definition.Type, Value = definition.Value });
                discounts.Add(new TransactionCreateRequestDiscount { Id = id, DiscountId = definition.Id, Name = definition.Name, Type = definition.Type, Value = definition.Value, ApprovedByStaffId = definition.RequiresApproval ? manager.Id : null });
            }
            else
            {
                inputDiscounts.Add(new SalesInputDiscount { Id = id, Type = DiscountType.Amount, Value = 100m });
                discounts.Add(new TransactionCreateRequestDiscount { Id = id, Name = "端数値引", Type = DiscountType.Amount, Value = 100m, Reason = "端数" });
            }
        }

        // 支払: 金額を決めるため一度計算してから支払を組む
        var provisional = SalesLogic.Calculate(new SalesInput { TaxRounding = taxRounding, PointBasis = pointBasis, Lines = lines, Discounts = inputDiscounts });
        var payments = new List<SalesInputPayment>();
        var requestPayments = new List<TransactionCreateRequestPayment>();
        var remaining = provisional.Total;

        var balance = customer is null ? 0 : pointBalances.GetValueOrDefault(customer.Id);
        if ((points is not null) && (customer is not null) && (balance >= 500) && (random.Next(100) < 50))
        {
            var use = Math.Min(Math.Min(balance, (int)remaining), random.Next(1, 6) * 500);
            if (use > 0)
            {
                AddPayment(payments, requestPayments, points, use, use, null);
                remaining -= use;
            }
        }

        var cashDelta = 0m;
        if (remaining > 0)
        {
            if ((card is not null) && (random.Next(100) < 35))
            {
                AddPayment(payments, requestPayments, card, remaining, remaining, $"{random.Next(1000, 9999)}-{random.Next(1000, 9999)}");
            }
            else
            {
                var tendered = Math.Ceiling(remaining / 1000m) * 1000m;
                AddPayment(payments, requestPayments, cash, remaining, tendered, null);
                cashDelta = remaining;
            }
        }

        var input = new SalesInput { TaxRounding = taxRounding, PointBasis = pointBasis, Lines = lines, Discounts = inputDiscounts, Payments = payments };
        var result = SalesLogic.Calculate(input);

        var request = new TransactionCreateRequest
        {
            Id = Guid.CreateVersion7(),
            Type = TransactionType.Sale,
            Status = TransactionStatus.Completed,
            StoreId = store.Id,
            TerminalId = terminal.Id,
            StaffId = cashier.Id,
            ShiftId = shiftId,
            CustomerId = customer?.Id,
            ReceiptNo = receiptNo,
            BusinessDate = date,
            TransactedAt = at,
            Lines = lines.Select((x, i) => ToRequestLine(x, lineProducts[i], result.Lines[i], serials.GetValueOrDefault(x.Id), null)).ToList(),
            Discounts = discounts.Select(x =>
            {
                x.Amount = result.Discounts.First(d => d.Id == x.Id).Amount;
                return x;
            }).ToList(),
            TaxSummaries = ToTaxSummaries(result),
            Subtotal = result.Subtotal,
            DiscountTotal = result.DiscountTotal,
            NetSubtotal = result.NetSubtotal,
            TaxTotal = result.TaxTotal,
            Total = result.Total,
            Payments = requestPayments,
            TenderedTotal = result.TenderedTotal,
            ChangeAmount = result.ChangeAmount,
            PointsEarned = result.PointsEarned,
            PointsRedeemed = result.PointsRedeemed,
            Delivery = lineProducts.Any(static x => x.Kind == ProductKind.Service) && (random.Next(100) < 50)
                ? new TransactionCreateRequestDelivery { RecipientName = Pick(Recipients), Address = "東京都千代田区千代田 1-1", RequestedDate = date.AddDays(3), TimeSlot = "14-16 時" }
                : null
        };
        return (request, cashDelta);
    }

    //--------------------------------------------------------------------------------
    // Return
    //--------------------------------------------------------------------------------

    private (TransactionCreateRequest? Request, decimal CashRefund) BuildReturn(TransactionListResponseItem original, StoreListResponseItem store, TerminalListResponseItem terminal, StaffListResponseItem cashier, Guid shiftId, DateOnly date, DateTime at, string receiptNo)
    {
        if (original.Status != TransactionStatus.Completed)
        {
            return (null, 0m);
        }

        var line = original.Lines.FirstOrDefault(static x => x.Quantity > x.ReturnedQuantity);
        if (line is null)
        {
            return (null, 0m);
        }

        var input = new ReturnInput
        {
            TaxRounding = taxRounding,
            OriginalLines = original.Lines.Select(static x => new ReturnOriginalLine
            {
                Id = x.Id,
                UnitPrice = x.UnitPrice,
                Quantity = x.Quantity,
                ReturnedQuantity = x.ReturnedQuantity,
                DiscountAmount = x.DiscountAmount,
                AllocatedDiscountAmount = x.AllocatedDiscountAmount,
                PointsEarned = x.PointsEarned,
                PointsRedeemed = x.PointsRedeemed,
                TaxRateId = x.TaxRateId,
                TaxRate = x.TaxRate,
                TaxIncluded = x.TaxIncluded
            }).ToList(),
            Lines = [new ReturnInputLine { Id = Guid.CreateVersion7(), LineNo = 1, OriginalLineId = line.Id, Quantity = 1m }]
        };
        var provisional = ReturnLogic.Calculate(input);
        if (provisional.Total <= 0)
        {
            return (null, 0m);
        }

        // ポイント返還 + 残りは現金
        var payments = new List<SalesInputPayment>();
        var requestPayments = new List<TransactionCreateRequestPayment>();
        var pointsRefund = -provisional.PointsRedeemed;
        if (pointsRefund > 0)
        {
            if (points is null)
            {
                return (null, 0m);
            }

            AddPayment(payments, requestPayments, points, pointsRefund, pointsRefund, null);
        }

        var cashRefund = provisional.Total - pointsRefund;
        if (cashRefund > 0)
        {
            AddPayment(payments, requestPayments, cash, cashRefund, cashRefund, null);
        }

        input = input with { Payments = payments };
        var result = ReturnLogic.Calculate(input);
        var product = products.FirstOrDefault(x => x.Id == line.ProductId);

        var request = new TransactionCreateRequest
        {
            Id = Guid.CreateVersion7(),
            Type = TransactionType.Return,
            Status = TransactionStatus.Completed,
            StoreId = store.Id,
            TerminalId = terminal.Id,
            StaffId = cashier.Id,
            ShiftId = shiftId,
            CustomerId = original.CustomerId,
            ReceiptNo = receiptNo,
            BusinessDate = date,
            TransactedAt = at,
            OriginalTransactionId = original.Id,
            Lines =
            [
                new TransactionCreateRequestLine
                {
                    Id = input.Lines[0].Id,
                    LineNo = 1,
                    ProductId = line.ProductId,
                    ProductCode = line.ProductCode,
                    ProductName = line.ProductName,
                    CategoryId = line.CategoryId,
                    Kind = product?.Kind ?? line.Kind,
                    ListPrice = line.ListPrice,
                    UnitPrice = line.UnitPrice,
                    Quantity = 1m,
                    TaxRateId = line.TaxRateId,
                    TaxRate = line.TaxRate,
                    TaxIncluded = line.TaxIncluded,
                    PointRate = line.PointRate,
                    Amount = result.Lines[0].Amount,
                    DiscountAmount = result.Lines[0].DiscountAmount,
                    AllocatedDiscountAmount = result.Lines[0].AllocatedDiscountAmount,
                    NetAmount = result.Lines[0].NetAmount,
                    PointsRedeemed = result.Lines[0].PointsRedeemed,
                    PointsEarned = result.Lines[0].PointsEarned,
                    OriginalLineId = line.Id
                }
            ],
            TaxSummaries = ToTaxSummaries(result),
            Subtotal = result.Subtotal,
            DiscountTotal = result.DiscountTotal,
            NetSubtotal = result.NetSubtotal,
            TaxTotal = result.TaxTotal,
            Total = result.Total,
            Payments = requestPayments,
            TenderedTotal = result.TenderedTotal,
            ChangeAmount = result.ChangeAmount,
            PointsEarned = result.PointsEarned,
            PointsRedeemed = result.PointsRedeemed,
            Note = "お客様都合"
        };
        return (request, cashRefund);
    }

    //--------------------------------------------------------------------------------
    // Post
    //--------------------------------------------------------------------------------

    private async Task<TransactionListResponseItem?> PostTransactionAsync(TransactionCreateRequest request)
    {
        try
        {
            var response = await client.PostAsync<TransactionListResponseItem>("transactions", request).ConfigureAwait(false);
            created++;
            return response;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
        {
            await output.WriteLineAsync($"  取引を省略: {ex.Message}").ConfigureAwait(false);
            return null;
        }
    }

    // 締め済み (再実行) や未精算のシフトがある日は省略して続ける
    private async Task CloseDayAsync(StoreListResponseItem store, DateOnly date)
    {
        try
        {
            await client.PostAsync<DailyClosingSummaryResponse>("daily-closings", new DailyClosingCloseRequest { StoreId = store.Id, BusinessDate = date }).ConfigureAwait(false);
            await output.WriteLineAsync($"{date:yyyy-MM-dd} {store.Name}: 日次締め").ConfigureAwait(false);
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
        {
            await output.WriteLineAsync($"  日次締めを省略: {ex.Message}").ConfigureAwait(false);
        }
    }

    // レジ係の取消は店長以上の承認者を付ける
    private async Task<bool> PostVoidAsync(TransactionListResponseItem target, StaffListResponseItem cashier, StaffListResponseItem manager, DateTime at)
    {
        try
        {
            var request = new TransactionVoidRequest
            {
                StaffId = cashier.Id,
                ApprovedByStaffId = StaffLogic.RequiresVoidApproval(cashier.Role) ? manager.Id : null,
                Reason = "登録誤り",
                VoidedAt = at
            };
            await client.PostAsync<TransactionListResponseItem>($"transactions/{target.Id}/void", request).ConfigureAwait(false);
            return true;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
        {
            await output.WriteLineAsync($"  取消を省略: {ex.Message}").ConfigureAwait(false);
            return false;
        }
    }

    // 会員のポイント残高を追いかける (次の販売で使える額を決めるため)
    private void Apply(TransactionListResponseItem response, bool revert = false)
    {
        if (response.CustomerId is null)
        {
            return;
        }

        var delta = response.PointsEarned - response.PointsRedeemed;
        pointBalances[response.CustomerId.Value] = pointBalances.GetValueOrDefault(response.CustomerId.Value) + (revert ? -delta : delta);
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static void AddPayment(List<SalesInputPayment> payments, List<TransactionCreateRequestPayment> requestPayments, PaymentMethodListResponseItem method, decimal amount, decimal tendered, string? reference)
    {
        var id = Guid.CreateVersion7();
        payments.Add(new SalesInputPayment { Id = id, Kind = method.Kind, Amount = amount, TenderedAmount = tendered, AllowsChange = method.AllowsChange });
        requestPayments.Add(new TransactionCreateRequestPayment { Id = id, SeqNo = requestPayments.Count + 1, PaymentMethodId = method.Id, Kind = method.Kind, Amount = amount, TenderedAmount = tendered, Reference = reference });
    }

    private static TransactionCreateRequestLine ToRequestLine(SalesInputLine line, ProductListResponseItem product, SalesResultLine calculated, List<string>? serials, Guid? originalLineId) => new()
    {
        Id = line.Id,
        LineNo = line.LineNo,
        ProductId = product.Id,
        ProductCode = product.Code,
        ProductName = product.Name,
        CategoryId = product.CategoryId,
        Kind = product.Kind,
        ListPrice = line.ListPrice,
        UnitPrice = line.UnitPrice,
        Quantity = line.Quantity,
        TaxRateId = line.TaxRateId,
        TaxRate = line.TaxRate,
        TaxIncluded = line.TaxIncluded,
        PointRate = line.PointRate,
        Amount = calculated.Amount,
        DiscountAmount = calculated.DiscountAmount,
        AllocatedDiscountAmount = calculated.AllocatedDiscountAmount,
        NetAmount = calculated.NetAmount,
        PointsRedeemed = calculated.PointsRedeemed,
        PointsEarned = calculated.PointsEarned,
        SerialNumbers = serials ?? [],
        OriginalLineId = originalLineId
    };

    private static List<TransactionCreateRequestTaxSummary> ToTaxSummaries(SalesResult result) =>
        result.TaxSummaries.Select(static x => new TransactionCreateRequestTaxSummary { TaxRateId = x.TaxRateId, Rate = x.Rate, TaxIncluded = x.TaxIncluded, TaxableAmount = x.TaxableAmount, TaxAmount = x.TaxAmount }).ToList();

    // ローカル時刻 (店舗の営業時間) を UTC に
    private static DateTime ToUtc(DateOnly date, int hour, int minute) =>
        new DateTime(date, new TimeOnly(hour, minute), DateTimeKind.Local).ToUniversalTime();

    private T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
}
