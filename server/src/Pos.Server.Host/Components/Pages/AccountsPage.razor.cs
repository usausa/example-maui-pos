namespace Pos.Server.Host.Components.Pages;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Pos.Server.Host.Components.Dialogs;
using Pos.Server.Host.Models.Forms;
using Pos.Server.Models.Entity;
using Pos.Server.Services;

// ユーザー (管理画面のアカウント)。管理者だけが開ける
public sealed partial class AccountsPage
{
    private List<AccountEntity> items = [];

    // ログイン中のアカウント (認証を無効にしてログインしていなければ null)
    private Guid? currentId;

    [CascadingParameter]
    public required Task<AuthenticationState> AuthenticationState { get; set; }

    [Inject]
    public required AccountService AccountService { get; set; }

    protected override async Task OnInitializedAsync()
    {
        currentId = AuthClaims.AccountOf((await AuthenticationState).User)?.Id;
        await LoadAsync();
    }

    private bool IsSelf(AccountEntity entity) => entity.Id == currentId;

    private Task LoadAsync() =>
        LoadAsync(async () => items = await AccountService.QueryListAsync(CancellationToken));

    private Task AddAsync() =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<AccountEditDialog, AccountForm>("ユーザー追加", new AccountForm());
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await AccountService.InsertAsync(form.Name.Trim(), form.Password, form.Role, CancellationToken.None), "追加しました", duplicate: "ID が重複しています"), LoadAsync);
        });

    private Task EditAsync(AccountEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<AccountEditDialog, AccountForm>("ユーザー編集", AccountForm.ToForm(entity));
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await AccountService.UpdateAsync(form.Id, form.Role, form.IsActive, form.Version, currentId ?? Guid.Empty, CancellationToken.None), "更新しました", invalid: "自分自身は変更できません"), LoadAsync);
        });

    private Task ChangePasswordAsync(AccountEntity entity) =>
        RunAsync(async () =>
        {
            var form = await ShowEditDialogAsync<AccountPasswordDialog, AccountPasswordForm>("パスワード変更", new AccountPasswordForm { Id = entity.Id, Name = entity.Name, Version = entity.Version }, Styles.SmallDialog);
            if (form is null)
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await AccountService.UpdatePasswordAsync(form.Id, form.Password, form.Version, CancellationToken.None), "パスワードを変更しました"), LoadAsync);
        });

    private Task DeleteAsync(AccountEntity entity) =>
        RunAsync(async () =>
        {
            if (!await ConfirmDeleteAsync(entity.Name))
            {
                return;
            }

            await WriteAsync(async () => NotifyResult(await AccountService.DeleteAsync(entity.Id, currentId ?? Guid.Empty, CancellationToken.None), "削除しました", invalid: "自分自身は削除できません"), LoadAsync);
        });
}
