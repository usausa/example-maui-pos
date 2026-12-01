namespace Pos.Server.Host.Components.Pages;

using Microsoft.AspNetCore.Components;

using Pos.Server.Host.Components.Dialogs;
using Pos.Server.Host.Models.Forms;
using Pos.Server.Models.Entity;
using Pos.Server.Services;

// 店舗
public sealed partial class StoresPage
{
    private List<StoreEntity> items = [];
    private bool includeDeleted;

    [Inject]
    public required StoreService StoreService { get; set; }

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task LoadAsync() =>
        LoadAsync(async () =>
        {
            items = await StoreService.QueryAllAsync(includeDeleted, CancellationToken);
        });

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<StoreEditDialog, StoreForm>("店舗追加", new StoreForm());
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StoreService.InsertAsync(StoreForm.ToEntity(form), CancellationToken.None), "追加しました"), LoadAsync);
        });

    private Task EditAsync(StoreEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<StoreEditDialog, StoreForm>("店舗編集", StoreForm.ToForm(entity));
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StoreService.UpdateAsync(StoreForm.ToEntity(form), CancellationToken.None), "更新しました"), LoadAsync);
        });

    private Task DeleteAsync(StoreEntity entity) =>
        RunAsync(async () =>
        {
            if (!await ConfirmDeleteAsync(entity.Name))
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StoreService.DeleteAsync(entity.Id, CancellationToken.None), "削除しました", inUse: "端末または在庫がある店舗は削除できません"), LoadAsync);
        });
}
