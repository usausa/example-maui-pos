namespace Pos.Server.Accessors;

using Pos.Server.Models.Entity;
using Pos.Server.Models.Views;

[DataAccessor]
[ExecuteConfig(typeof(DataProfile))]
public sealed partial class ShiftAccessor
{
    //--------------------------------------------------------------------------------
    // Shift
    //--------------------------------------------------------------------------------

    // 端末の開設中シフト (なければ null)
    [QueryFirstOrDefault]
    public partial ValueTask<ShiftEntity?> QueryCurrentAsync(Guid terminalId, CancellationToken cancellationToken);

    [ExecuteScalar]
    public partial ValueTask<int> CountAsync(Guid? storeId, Guid? terminalId, ShiftStatus? status, DateOnly? from, DateOnly? to, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<ShiftEntity>> QueryListAsync(Guid? storeId, Guid? terminalId, ShiftStatus? status, DateOnly? from, DateOnly? to, ShiftSort sort, bool desc, int limit, int offset, CancellationToken cancellationToken);

    [QueryFirstOrDefault]
    [SelectSingle(typeof(ShiftEntity))]
    public partial ValueTask<ShiftEntity?> QueryAsync(Guid id, CancellationToken cancellationToken);

    // 開設。端末に Open のシフトがあれば部分ユニークインデックスで重複エラーになる
    [Execute]
    [Insert(typeof(ShiftEntity))]
    public partial ValueTask<int> InsertAsync(ShiftEntity entity, CancellationToken cancellationToken);

    // 集計を確定して Closed にする。戻り値 null = 既に精算済み
    [QueryFirstOrDefault]
    public partial ValueTask<ShiftEntity?> UpdateClosedAsync(
        DbTransaction tx,
        Guid id,
        DateTime closedAt,
        Guid closedByStaffId,
        decimal actualCash,
        decimal expectedCash,
        decimal difference,
        decimal cashSales,
        decimal cashReturns,
        decimal paidIn,
        decimal paidOut,
        decimal depositCashIn,
        decimal depositCashOut,
        int salesCount,
        int returnCount,
        int voidCount,
        decimal salesTotal,
        decimal returnsTotal,
        string? note,
        DateTime updatedAt,
        CancellationToken cancellationToken);

    [Execute]
    [Insert(typeof(ShiftDenominationEntity))]
    public partial ValueTask<int> InsertDenominationAsync(DbTransaction tx, ShiftDenominationEntity entity, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<ShiftDenominationEntity>> QueryDenominationListAsync(Guid shiftId, CancellationToken cancellationToken);

    //--------------------------------------------------------------------------------
    // CashEvent
    //--------------------------------------------------------------------------------

    [Execute]
    [Insert(typeof(CashEventEntity))]
    public partial ValueTask<int> InsertCashEventAsync(CashEventEntity entity, CancellationToken cancellationToken);

    [QueryFirstOrDefault]
    [SelectSingle(typeof(CashEventEntity))]
    public partial ValueTask<CashEventEntity?> QueryCashEventAsync(Guid id, CancellationToken cancellationToken);

    [ExecuteScalar]
    public partial ValueTask<int> CountCashEventsAsync(Guid shiftId, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<CashEventEntity>> QueryCashEventListAsync(Guid shiftId, int limit, int offset, CancellationToken cancellationToken);

    //--------------------------------------------------------------------------------
    // Summary
    //--------------------------------------------------------------------------------

    [QueryFirstOrDefault]
    public partial ValueTask<ShiftTotalsView?> QuerySummaryAsync(Guid shiftId, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<PaymentMethodTotalView>> QueryPaymentMethodSummaryAsync(Guid shiftId, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<TaxRateTotalView>> QueryTaxRateSummaryAsync(Guid shiftId, CancellationToken cancellationToken);

    [Query]
    public partial ValueTask<List<CategoryTotalView>> QueryCategorySummaryAsync(Guid shiftId, CancellationToken cancellationToken);

    [QueryFirstOrDefault]
    public partial ValueTask<PointTotalsView?> QueryPointSummaryAsync(Guid shiftId, CancellationToken cancellationToken);
}
