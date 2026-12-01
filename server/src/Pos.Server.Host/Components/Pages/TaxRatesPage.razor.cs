namespace Pos.Server.Host.Components.Pages;

using Microsoft.AspNetCore.Components;

using Pos.Server.Host.Components.Dialogs;
using Pos.Server.Host.Models.Forms;
using Pos.Server.Models.Entity;
using Pos.Server.Services;

// 税率 (既定は 1 件だけ)
public sealed partial class TaxRatesPage
{
    private List<TaxRateEntity> items = [];
    private bool includeDeleted;

    [Inject]
    public required TaxRateService TaxRateService { get; set; }

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task LoadAsync() =>
        LoadAsync(async () =>
        {
            items = await TaxRateService.QueryListAsync(null, includeDeleted, CancellationToken);
        });

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<TaxRateEditDialog, TaxRateForm>("税率追加", new TaxRateForm());
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await TaxRateService.InsertAsync(TaxRateForm.ToEntity(form), CancellationToken.None), "追加しました"), LoadAsync);
        });

    private Task EditAsync(TaxRateEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<TaxRateEditDialog, TaxRateForm>("税率編集", TaxRateForm.ToForm(entity));
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await TaxRateService.UpdateAsync(TaxRateForm.ToEntity(form), CancellationToken.None), "更新しました"), LoadAsync);
        });

    private Task DeleteAsync(TaxRateEntity entity) =>
        RunAsync(async () =>
        {
            if (!await ConfirmDeleteAsync(entity.Name))
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await TaxRateService.DeleteAsync(entity.Id, CancellationToken.None), "削除しました", inUse: "使用中の商品がある税率は削除できません"), LoadAsync);
        });
}
