namespace Pos.Server.Components;

using Bunit;

using Microsoft.AspNetCore.Components.Rendering;

using MudBlazor;

using Pos.Server.Host.Components;
using Pos.Server.Models;

public sealed class AppPageBaseTests : MudBlazorTestBase
{
    // 表の読み込みの失敗はバナーに出して空の表にし、通ったら表が出した失敗だけを消す (ほかの読み込みの失敗は残す)
    [Fact]
    public async Task LoadGridShowsFailureAndClearsOnlyItsOwn()
    {
        // Arrange
        var cut = Render<GridPage>();

        // Act / Assert: 失敗はバナーに出し (ページを描き直す)、空の表を返す
        var failed = await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => throw new InvalidOperationException("表の失敗")));
        Assert.Equal(0, failed.TotalItems);
        Assert.Equal("表の失敗", cut.Markup);

        // Act / Assert: 通れば表の失敗を消す
        var loaded = await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => ValueTask.FromResult(new PagedResult<int>(2, 0, 10, [1, 2]))));
        Assert.Equal(2, loaded.TotalItems);
        Assert.Empty(cut.Markup);

        // Act / Assert: ほかの読み込みの失敗は、表が通っても残す
        await cut.InvokeAsync(() => cut.Instance.Load(static () => throw new InvalidOperationException("読み込みの失敗")));
        await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => ValueTask.FromResult(new PagedResult<int>(0, 0, 10, []))));
        Assert.Equal("読み込みの失敗", cut.Instance.Error);
    }

    // 実行中に重ねた呼び出しは実行せず、終わるまで処理中にする
    [Fact]
    public async Task RunIgnoresCallWhileBusy()
    {
        // Arrange
        var cut = Render<RunPage>();
        var source = new TaskCompletionSource();
        var calls = 0;
        var first = cut.InvokeAsync(() => cut.Instance.Run(() => source.Task));

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));
        var busy = cut.Instance.RunBusy;
        var pageBusy = cut.Instance.PageBusy;
        source.SetResult();
        await first;

        // Assert
        Assert.True(busy);
        Assert.True(pageBusy);
        Assert.Equal(0, calls);
        Assert.False(cut.Instance.RunBusy);
        Assert.False(cut.Instance.PageBusy);
    }

    // 例外で終わっても実行中を解除する
    [Fact]
    public async Task RunResetsBusyWhenActionThrows()
    {
        // Arrange
        var cut = Render<RunPage>();
        var calls = 0;

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.Run(static () => throw new InvalidOperationException())));
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));

        // Assert
        Assert.False(cut.Instance.RunBusy);
        Assert.False(cut.Instance.PageBusy);
        Assert.Equal(1, calls);
    }

    // 終わった直後の呼び出しは実行する
    [Fact]
    public async Task RunRunsAgainRightAfterFinished()
    {
        // Arrange
        var cut = Render<RunPage>();
        var calls = 0;
        Task Action()
        {
            calls++;
            return Task.CompletedTask;
        }

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(Action));
        await cut.InvokeAsync(() => cut.Instance.Run(Action));

        // Assert
        Assert.Equal(2, calls);
    }

    // 基底の読み込みを呼び、バナーの文言だけを描くページ
    public sealed class GridPage : AppPageBase
    {
        public string? Error => ErrorMessage;

        public Task<GridData<int>> LoadGrid(Func<ValueTask<PagedResult<int>>> load) => LoadGridAsync(load);

        public Task Load(Func<Task> load) => LoadAsync(load);

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ErrorMessage);
    }

    public sealed class RunPage : AppPageBase
    {
        public bool RunBusy => Busy;

        public bool PageBusy => IsBusy;

        public Task Run(Func<Task> action) => RunAsync(action);
    }
}
