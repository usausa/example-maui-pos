namespace Pos.Terminal.Modules.History;

using Pos.Contract.Transactions;
using Pos.Domain.Logic;
using Pos.Terminal.Models.Entity;
using Pos.Terminal.Modules.Dialogs;

// 取引詳細: 明細・支払・ポイント・配送。取消は開設中の同一シフト内の返品のない取引のみ、返品は完了した販売のみ
public sealed partial class TransactionDetailViewModel : AppViewModelBase
{
    private static readonly ReasonItem[] VoidReasons =
    [
        new(null, "打ち間違い"),
        new(null, "お客様都合"),
        new(null, "二重登録")
    ];

    private readonly IDialog dialog;

    private readonly IPopupNavigator popupNavigator;

    private readonly Session session;

    private readonly DataAccessor accessor;

    private readonly PinService pins;

    private readonly TransactionUsecase transactions;

    private Guid transactionId;

    private TransactionListResponseItem? transaction;

    // 種別・送信状態の文言と色は画面側の Converter で付ける
    [ObservableProperty]
    public partial TransactionType Type { get; set; }

    [ObservableProperty]
    public partial bool IsVoided { get; set; }

    [ObservableProperty]
    public partial OutboxStatus SyncStatus { get; set; } = OutboxStatus.Sent;

    [ObservableProperty]
    public partial string ReceiptNo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TotalText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string HeaderDetail { get; set; } = string.Empty;

    public ObservableCollection<SummarySection> Sections { get; } = [];

    [ObservableProperty]
    public partial bool CanVoid { get; set; }

    [ObservableProperty]
    public partial bool CanReturn { get; set; }

    public TransactionDetailViewModel(
        IDialog dialog,
        IPopupNavigator popupNavigator,
        Session session,
        DataAccessor accessor,
        PinService pins,
        TransactionUsecase transactions)
    {
        this.dialog = dialog;
        this.popupNavigator = popupNavigator;
        this.session = session;
        this.accessor = accessor;
        this.pins = pins;
        this.transactions = transactions;
    }

    public override async Task OnNavigatedToAsync(INavigationContext context)
    {
        var id = context.Parameter.GetTransactionId();
        if (id is null)
        {
            await Navigator.PostForwardAsync(ViewId.TransactionList);
            return;
        }

        transactionId = id.Value;
        await Navigator.PostActionAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        transaction = await transactions.FindAsync(transactionId);
        if (transaction is null)
        {
            // 端末になく、サーバからも取れない (他の端末の取引をオフラインで開いた、通信の失敗)
            await dialog.InformationAsync("取引を取得できません");
            await Navigator.ForwardAsync(ViewId.TransactionList);
            return;
        }

        var voided = transaction.Status == TransactionStatus.Voided;
        Type = transaction.Type;
        IsVoided = voided;
        ReceiptNo = transaction.ReceiptNo;
        TotalText = ViewHelper.Yen(transaction.Total);
        SyncStatus = await transactions.QuerySyncStatusAsync(transaction.Id);

        var staff = await accessor.QueryStaffAsync(transaction.StaffId);
        HeaderDetail = $"{ViewHelper.DateTime(transaction.TransactedAt)}  担当 {staff?.Name}  営業日 {ViewHelper.Date(transaction.BusinessDate)}";

        var methods = (await accessor.QueryPaymentMethodListAsync()).ToDictionary(static x => x.Id, static x => x.Name);
        var sections = new List<SummarySection>
        {
            new("🛒 明細", transaction.Lines.Select(static x =>
            {
                var discount = x.DiscountAmount + x.AllocatedDiscountAmount;
                var detail = $"{ViewHelper.Yen(x.UnitPrice)} × {ViewHelper.Quantity(x.Quantity)}{(discount != 0m ? $"  -{ViewHelper.Yen(discount)}" : string.Empty)}{(x.ReturnedQuantity > 0 ? $"  返品済 {ViewHelper.Quantity(x.ReturnedQuantity)}" : string.Empty)}";
                var serial = x.SerialNumbers.Count > 0 ? $"\nS/N {String.Join(", ", x.SerialNumbers)}" : string.Empty;
                return new SummaryRow($"{x.ProductName}\n{detail}{serial}", ViewHelper.Yen(x.NetAmount));
            }).ToList()),
            new("💰 金額",
            [
                new SummaryRow("小計", ViewHelper.Yen(transaction.Subtotal)),
                new SummaryRow("値引", ViewHelper.MinusYen(transaction.DiscountTotal)),
                new SummaryRow("消費税", ViewHelper.Yen(transaction.TaxTotal)),
                new SummaryRow("合計", ViewHelper.Yen(transaction.Total))
            ]),
            new("💳 支払", transaction.Payments.Select(x => new SummaryRow(
                methods.GetValueOrDefault(x.PaymentMethodId, ViewHelper.Name(x.Kind)) + (x.Reference is null ? string.Empty : $" ({x.Reference})"),
                x.TenderedAmount != x.Amount ? $"{ViewHelper.Yen(x.Amount)} (預り {ViewHelper.Yen(x.TenderedAmount)})" : ViewHelper.Yen(x.Amount)))
                .Append(new SummaryRow("お釣り", ViewHelper.Yen(transaction.ChangeAmount))).ToList())
        };
        if (transaction.CustomerId is not null)
        {
            sections.Add(new SummarySection("🎁 ポイント",
            [
                new SummaryRow("付与", transaction.PointsEarned.ToString("#,##0", CultureInfo.InvariantCulture)),
                new SummaryRow("利用", transaction.PointsRedeemed.ToString("#,##0", CultureInfo.InvariantCulture)),
                new SummaryRow("残高", transaction.PointsBalanceAfter?.ToString("#,##0", CultureInfo.InvariantCulture) ?? "-")
            ]));
        }

        if (transaction.Delivery is not null)
        {
            var delivery = transaction.Delivery;
            sections.Add(new SummarySection("🚚 配送先",
            [
                new SummaryRow(delivery.RecipientName, delivery.Phone ?? string.Empty),
                new SummaryRow(delivery.Address, delivery.PostalCode ?? string.Empty),
                new SummaryRow("希望", $"{(delivery.RequestedDate is null ? "指定なし" : ViewHelper.Date(delivery.RequestedDate.Value))} {delivery.TimeSlot}")
            ]));
        }

        if (transaction.OrderNo is not null)
        {
            sections.Add(new SummarySection("📋 受注", [new SummaryRow("受注番号", transaction.OrderNo)]));
        }

        if (transaction.Void is not null)
        {
            var voidStaff = await accessor.QueryStaffAsync(transaction.Void.VoidedByStaffId);
            sections.Add(new SummarySection("🚫 取消",
            [
                new SummaryRow(ViewHelper.DateTime(transaction.Void.VoidedAt), voidStaff?.Name ?? string.Empty),
                new SummaryRow("理由", transaction.Void.Reason)
            ]));
        }

        Sections.Replace(sections);

        // 取消は開設中の同一シフト内の返品のない完了取引、返品は完了した販売
        CanVoid = !voided && session.IsShiftOpen && (session.CurrentShift?.Id == transaction.ShiftId) && !await transactions.HasReturnsAsync(transaction);
        CanReturn = session.IsShiftOpen && transaction.IsReturnable();
    }

    protected override Task OnNotifyBackAsync() => Navigator.ForwardAsync(ViewId.TransactionList);

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();

    protected override Task OnNotifyFunction2() =>
        Navigator.ForwardAsync(ViewId.Receipt, Parameters.Make().WithReturnTo(ViewId.TransactionDetail).WithTransactionId(transactionId));

    protected override async Task OnNotifyFunction3()
    {
        if ((transaction is null) || (session.Staff is null) || !CanVoid)
        {
            return;
        }

        // 他の端末の返品は端末の記録にないので、サーバの最新で確かめる
        if (await transactions.HasServerReturnsAsync(transaction))
        {
            CanVoid = false;
            await dialog.InformationAsync(ViewHelper.Reason(RuleReason.HasReturns));
            return;
        }

        var reason = await popupNavigator.PopupAsync<ReasonSelectParameter, ReasonSelectResult?>(DialogId.ReasonSelect, new ReasonSelectParameter("取消理由", VoidReasons, true));
        if (reason is null)
        {
            return;
        }

        if (!await dialog.AskAsync($"{transaction.ReceiptNo} を取り消しますか？\n在庫とポイントを戻します", "取消", "取消"))
        {
            return;
        }

        // レジ係の取消は店長以上の承認 (PIN) が要る
        StaffListResponseItem? approver = null;
        if (StaffLogic.RequiresVoidApproval(session.Staff.Role))
        {
            approver = await pins.ChooseApproverAsync("取消の承認者");
            if (approver is null)
            {
                return;
            }
        }

        await transactions.VoidAsync(transaction, session.Staff.Id, approver?.Id, reason.Text);
        await dialog.ToastAsync("取り消しました");
        await LoadAsync();
    }

    protected override Task OnNotifyFunction4() =>
        Navigator.ForwardAsync(ViewId.Return, Parameters.Make().WithTransactionId(transactionId));
}
