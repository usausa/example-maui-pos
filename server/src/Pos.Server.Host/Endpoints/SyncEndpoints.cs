namespace Pos.Server.Host.Endpoints;

using Pos.Contract.Sync;
using Pos.Server.Services;

// 端末のマスタ同期: since 以降に更新されたマスタをまとめて返す
public static class SyncEndpoints
{
    //--------------------------------------------------------------------------------
    // Mapping
    //--------------------------------------------------------------------------------

    public static void MapSyncEndpoints(this WebApplication app)
    {
        var group = app.MapApiGroup(ApiRoutes.Sync);
        group.MapGet("/masters", HandleMastersAsync)
            .RequireAuthorization(Policies.Terminal)
            .WithName("SyncMasters")
            .Produces<SyncMastersResponse>()
            .Produces(StatusCodes.Status403Forbidden);
    }

    //--------------------------------------------------------------------------------
    // Handler
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleMastersAsync(
        SyncService service,
        DateTime? since,
        CancellationToken cancellationToken)
    {
        var data = await service.QueryMastersAsync(since, cancellationToken);
        return TypedResults.Ok(new SyncMastersResponse
        {
            ServerTime = data.ServerTime,
            Settings = data.Settings is null ? null : SettingsEndpoints.ToResponse(data.Settings),
            Stores = data.Stores.Select(StoreEndpoints.ToListResponseItem).ToList(),
            Terminals = data.Terminals.Select(TerminalEndpoints.ToListResponseItem).ToList(),
            Staff = data.Staff.Select(StaffEndpoints.ToSyncResponse).ToList(),
            Categories = data.Categories.Select(CategoryEndpoints.ToListResponseItem).ToList(),
            TaxRates = data.TaxRates.Select(TaxRateEndpoints.ToListResponseItem).ToList(),
            Products = data.Products.Select(ProductEndpoints.ToListResponseItem).ToList(),
            Discounts = data.Discounts.Select(DiscountEndpoints.ToListResponseItem).ToList(),
            PaymentMethods = data.PaymentMethods.Select(PaymentMethodEndpoints.ToListResponseItem).ToList(),
            AdjustmentReasons = data.AdjustmentReasons.Select(AdjustmentReasonEndpoints.ToListResponseItem).ToList(),
            ProductsTruncated = false
        });
    }
}
