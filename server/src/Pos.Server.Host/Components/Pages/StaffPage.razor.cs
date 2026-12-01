namespace Pos.Server.Host.Components.Pages;

using Microsoft.AspNetCore.Components;

using Pos.Server.Host.Components.Dialogs;
using Pos.Server.Host.Models.Forms;
using Pos.Server.Models.Entity;
using Pos.Server.Services;

// スタッフ。追加・編集・削除と PIN の設定は管理者だけ
public sealed partial class StaffPage
{
    private List<StaffEntity> items = [];
    private Dictionary<Guid, string> stores = [];
    private bool includeDeleted;

    [Inject]
    public required StaffService StaffService { get; set; }

    [Inject]
    public required StoreService StoreService { get; set; }

    protected override Task OnInitializedAsync() => LoadAsync();

    // 本部 (StoreId なし) は全店舗
    private string StoreName(Guid? storeId) => storeId is null ? "全店舗" : stores.GetValueOrDefault(storeId.Value, "-");

    private Task LoadAsync() =>
        LoadAsync(async () =>
        {
            stores = (await StoreService.QueryAllAsync(true, CancellationToken)).ToDictionary(static x => x.Id, static x => x.Name);
            items = await StaffService.QueryAllAsync(includeDeleted, CancellationToken);
        });

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<StaffEditDialog, StaffForm>("スタッフ追加", new StaffForm());
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StaffService.InsertAsync(StaffForm.ToEntity(form), CancellationToken.None), "追加しました", invalid: "店舗が見つかりません"), LoadAsync);
        });

    private Task EditAsync(StaffEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<StaffEditDialog, StaffForm>("スタッフ編集", StaffForm.ToForm(entity));
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StaffService.UpdateAsync(StaffForm.ToEntity(form), CancellationToken.None), "更新しました", invalid: "店舗が見つかりません"), LoadAsync);
        });

    // PIN がないスタッフは端末で担当に選べない
    private Task SetPinAsync(StaffEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<StaffPinDialog, StaffPinForm>("PIN 設定", new StaffPinForm { Id = entity.Id, Name = entity.Name, Version = entity.Version }, Styles.SmallDialog);
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StaffService.UpdatePinAsync(form.Id, form.Pin, form.Version, CancellationToken.None), "PIN を設定しました"), LoadAsync);
        });

    private Task DeleteAsync(StaffEntity entity) =>
        RunAsync(async () =>
        {
            if (!await ConfirmDeleteAsync(entity.Name))
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await StaffService.DeleteAsync(entity.Id, CancellationToken.None), "削除しました"), LoadAsync);
        });
}
