namespace Pos.Server.Host.Components.Pages;

using Microsoft.AspNetCore.Components;

using Pos.Server.Host.Components.Dialogs;
using Pos.Server.Host.Models.Forms;
using Pos.Server.Models.Entity;
using Pos.Server.Services;

// 仕入先 (削除は論理削除で、登録済みの入荷は名前を引ける)
public sealed partial class SuppliersPage
{
    private List<SupplierEntity> items = [];
    private bool includeDeleted;

    [Inject]
    public required SupplierService SupplierService { get; set; }

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task LoadAsync() =>
        LoadAsync(async () =>
        {
            items = await SupplierService.QueryListAsync(includeDeleted, CancellationToken);
        });

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<SupplierEditDialog, SupplierForm>("仕入先追加", new SupplierForm());
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await SupplierService.InsertAsync(SupplierForm.ToEntity(form), CancellationToken.None), "追加しました"), LoadAsync);
        });

    private Task EditAsync(SupplierEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<SupplierEditDialog, SupplierForm>("仕入先編集", SupplierForm.ToForm(entity));
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await SupplierService.UpdateAsync(SupplierForm.ToEntity(form), CancellationToken.None), "更新しました"), LoadAsync);
        });

    private Task DeleteAsync(SupplierEntity entity) =>
        RunAsync(async () =>
        {
            if (!await ConfirmDeleteAsync(entity.Name))
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await SupplierService.DeleteAsync(entity.Id, CancellationToken.None), "削除しました"), LoadAsync);
        });
}
