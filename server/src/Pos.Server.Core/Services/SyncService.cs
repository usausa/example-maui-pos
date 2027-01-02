namespace Pos.Server.Services;

using Pos.Server.Accessors;
using Pos.Server.Models.Views;

// 端末のマスタ同期: since 以降に更新されたマスタをまとめて返す
public sealed class SyncService
{
    // UpdatedAt は書く前の時刻なので、その間に読んだ同期から漏れた行も次の差分に入るように、返す時刻を書き込みの待ち時間 (30 秒) より前にする
    private static readonly TimeSpan SyncMargin = TimeSpan.FromMinutes(1);

    private readonly TimeProvider timeProvider;
    private readonly MasterAccessor masterAccessor;
    private readonly ProductAccessor productAccessor;

    public SyncService(
        TimeProvider timeProvider,
        MasterAccessor masterAccessor,
        ProductAccessor productAccessor)
    {
        this.timeProvider = timeProvider;
        this.masterAccessor = masterAccessor;
        this.productAccessor = productAccessor;
    }

    public async ValueTask<SyncMasterDataView> QueryMastersAsync(DateTime? since, CancellationToken cancellationToken)
    {
        var serverTime = timeProvider.GetUtcNow().UtcDateTime - SyncMargin;
        var settings = await masterAccessor.QuerySettingsAsync(cancellationToken);
        return new SyncMasterDataView
        {
            ServerTime = serverTime,
            Settings = (settings is not null) && ((since is null) || (settings.UpdatedAt > since.Value)) ? settings : null,
            Stores = await masterAccessor.QueryStoreListAsync(since, true, StoreSort.Code, false, Int32.MaxValue, 0, cancellationToken),
            Terminals = await masterAccessor.QueryTerminalListAsync(null, since, true, TerminalSort.TerminalNo, false, Int32.MaxValue, 0, cancellationToken),
            Staff = await masterAccessor.QueryStaffListAsync(null, since, true, StaffSort.Code, false, Int32.MaxValue, 0, cancellationToken),
            Categories = await masterAccessor.QueryCategoryListAsync(since, true, CategorySort.SortOrder, false, Int32.MaxValue, 0, cancellationToken),
            TaxRates = await masterAccessor.QueryTaxRateListAsync(since, true, cancellationToken),
            Products = await productAccessor.QueryListAsync(null, null, null, since, true, ProductSort.Code, false, Int32.MaxValue, 0, cancellationToken),
            Discounts = await masterAccessor.QueryDiscountListAsync(since, true, cancellationToken),
            PaymentMethods = await masterAccessor.QueryPaymentMethodListAsync(since, true, cancellationToken),
            AdjustmentReasons = await masterAccessor.QueryAdjustmentReasonListAsync(since, true, cancellationToken)
        };
    }
}
