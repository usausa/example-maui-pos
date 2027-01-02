---
paths:
  - "server/src/**"
  - "server/tools/**"
---
# サーバ (ASP.NET Core)

## Core

### 構成

- Endpoints と Blazor ページは `Services/` の `XxxService` を呼び、Service が Accessor と `Pos.Domain` を使う
- サーバの Core は Service だけにし、Usecase 層を置かない (件数 + ページ取得の合成も Service のメソッドにする)
- Service は個別に DI 登録しない (`AddCoreServices()` が自動で登録する)
- 基盤のうち Core の機能が使うもの (データ、画像の形式、パスワード) は Core の `Infrastructure/` に置く
- 業務で使う現在時刻 (`TimeProvider`) を読むのは Service と帳票だけにし、ページとエンドポイントは時計を持たない (計測の経過時間は除く)
- 「今日」「既定の期間」「通信中とみなす条件」「登録時刻」は業務の規則なので Service が持つ (`ReportService.Today`、`ResolvePeriod`、`TerminalService.IsOnline`、省略された `OccurredAt` の補完)
- LIKE のパターンは Service で作る (`ServiceHelper.ToLikePattern`)
- 初期データは SQL ファイルに書き (C# で組み立てない)、設定から作るもの (初期の管理者) だけ Service の `InitializeAsync` で作る

### メソッド名

Service の取得のメソッド名は次を基本にする。

| 取得 | 名前 |
| --- | --- |
| 1 件 | `QueryAsync` |
| 明細付きの 1 件 | `QueryDetailAsync` |
| ページングする一覧 | `QueryPageAsync` |
| 明細なしの一覧もあるときの、明細付きのページングする一覧 | `QueryDetailPageAsync` |
| ページングしない一覧 | `QueryListAsync` |
| ページングする一覧の全件 | `QueryAllAsync` |
| 集計 | `QuerySummaryAsync` |
| 帳票 | `QueryReportAsync` |

- 取得の対象や条件を名前に入れるとき (`QueryCashEventPageAsync`、`QueryByCodeAsync`) と、内容を名前にするとき (`QueryReceiptAsync`、`QueryProductSalesAsync`) は、その形にする

Service の書き込みのメソッド名は次にする。

| 書き込み | 名前 |
| --- | --- |
| マスタ | `InsertAsync`、`UpdateAsync`、`DeleteAsync` |
| 業務の登録 | `CreateAsync` (取引は `RegisterAsync`) |
| 業務の操作と状態の遷移 | 業務の動詞 (`OpenAsync`、`DepositAsync`、`CancelAsync`、`CloseAsync`、`VoidAsync`) |

- マスタの一部の列の更新は、`UpdatePinAsync` のように対象を名前に入れる

### モデル

- テーブルの行は `Models/Entity` の `XxxEntity` にする
- 結合・集計の結果と、Service が組み立てる複合 (明細付き、帳票) は `Models/Views` の `XxxView` にする
- Service への入力は `Models/Parameters` に置く
- 並び順を選べる一覧は、`PagedParameter<TSort>` を基底にした `XxxQueryParameter` (`Sort` はリソースごとの列挙型) にする
- 並び順のない一覧は、絞り込みがあれば `Page` と `Size` を持つ `XxxQueryParameter` にし、親の ID とページだけなら引数で受ける
- ページングする一覧は、件数を数えた後に `Page > total / Size` なら DB を引かずに空の一覧を返す (`Page * Size` を件数以下のときだけ計算し、int に収める)
- Service が使う列挙型 (並び順、集計の軸、変更の通知の種類など) は `Views` や `Parameters` に混ぜず `Models/Enums` に置く (結果の状態の `XxxResultStatus` と `DataWriteStatus` は除く)
- 1 つの Service だけが返す結果型 (`XxxResult`) とその状態 (`XxxResultStatus`) は、その Service のファイルの先頭で定義する
- 複数の Service で使う型 (`DataWriteStatus`、`DataWriteResult<T>`) は独自のファイルにする

### 書き込み

- 重複 (`IDialect.IsDuplicate`)、楽観ロック (`RETURNING` で行が返らない)、使用中 (件数クエリ) は Service の中で判定し、「読んでから更新」で判定しない
- 重複、楽観ロック、使用中の判定の結果は、マスタは `DataWriteStatus` / `DataWriteResult<T>`、ほかは `XxxResult` で返す
- `IDialect.IsDuplicate` は一意・主キーの違反だけを重複にする (外部キーの違反を `DUPLICATE_CODE` にしない)
- 冪等な登録は、書く前に同じ `Id` を読んで再送の結果 (`Existing`、`DuplicateMismatch`) を返す (再送の判定なので「読んでから更新」にあたらない)
- 同時に届いた再送で起きる一意の違反は、`IsDuplicate` で受けて同じ `Id` を再取得し、行がなければほかの一意の制約の違反 (レシート番号、開設中のシフト) を返し、どれでもなければ例外のままにする
- 条件付きの登録 (前受金) が 0 件のときも、改めて検証する前に同じ `Id` を再取得する (先に登録された再送で条件が変わるため)
- 複数の文にまたがる書き込みは、Service の中で `IDbProvider.UsingTxAsync` を使う
- ほかのリクエストが変える記録 (締め) を検証のときに読んだ結果で、同じトランザクションの書き込みを分けない
- 締めのフラグ (`HasLateTransactions`) の更新は、締めていなければ 0 件になる形で毎回行い、検証のあとに先に通った締めにも立てる
- マスタの登録は、Service が `Id` (`Guid.CreateVersion7()`)、`CreatedAt`、`UpdatedAt`、`Version = 1` を補って `ServiceHelper.InsertAsync` で行う
- マスタの更新は `ServiceHelper.UpdateAsync` を使う (1 行の会社設定の更新は手で書く)
- ダッシュボードが再読み込みする業務の記録 (取引、シフト、在庫、受注、日次締め) を書いた Service は、成功後に `ChangeNotificationService.Notify(DataChangeKind.Xxx)` を呼ぶ (在庫には、在庫の動かない移動の依頼とキャンセルも含める)

### 参照先の確認

- 書き込みが指す参照先は Service が書く前に確認し、なければ 422 にする (マスタは `Invalid`、ほかは `RuleError`)
- 参照先がないことを外部キーの違反 (500) に任せない (端末の未送信が要確認にならずに再送し続けるため)
- 管理の入力 (マスタ、発注、入荷、移動、出荷、ポイントの調整) の参照先は、削除済みもないものとする
- 端末の記録 (取引、シフト、入出金、受注、在庫の変動、受領) の参照先は、行があればよい (記録した後の無効・削除で拒否しない)
- 例外として、取引と前受金の担当・承認者は、業務ルール (`StaffLogic`) で店舗の有効なスタッフかを確認する
- 担当・承認者の行がないときは `StaffNotFound` / `ApproverNotFound` (見つかりません) にし、有効なスタッフでないとき (`StaffNotAllowed` / `ApproverNotAllowed`) と文言を分ける

### 状態の遷移

- 状態の遷移は `UpdateXxxedAsync` で行い、行が返らなければ再取得して NotFound か業務ルール違反 (`XxxLogic.ValidateXxx`) を返す
- 条件付きの加減算が 0 件のときも、再取得して NotFound か業務ルール違反を返す
- 再取得して違反がなければ、既定の違反かバージョンの不一致 (409) を返し、例外にしない
- キーで 1 行を指す状態の遷移の `[Execute]` は戻り値 (更新した件数) を判定し、0 件 (先に別のリクエストが状態を変えた) なら続きの書き込みをしない
- 状態の遷移の参照先 (担当) が見つからなくても、対象がないこと (NotFound) と状態の違反を先に返す

### アカウントと資格情報

- アカウントの役割・有効・パスワードを変える更新は `Version` を進める (バージョンが変わるとログイン中のセッションが切れる)
- 最終ログインのような付随列の更新は、バージョンを進めない
- パスワード、PIN、端末のトークンは平文で持たず (`IPasswordProvider`、`PinHasher`、SHA-256)、レスポンスにも出さない
- 例外として、端末の同期のレスポンスは `PinHash` を含め、ペアリングのレスポンスはトークンを 1 回だけ返す

## Host

`Application/` はアプリ固有の構成と部品、`Infrastructure/` は画面や業務に依存しない基盤を置く (基盤からも `Application/Log.cs` のログと `Application/Telemetry` の計測は使う)。

| 種類 | 置き場所 |
| --- | --- |
| ページ (`XxxPage`) | `Components/Pages/` |
| レイアウト | `Components/Layout/` |
| ページ・コンポーネントの基底 (`AppPageBase`、`AppComponentBase`) | `Components/` 直下 |
| 画面の部品 (`StatusChip` など) | `Components/Controls/` |
| ダイアログ (編集の `XxxEditDialog`、詳細や操作の `XxxDialog`)、その基底 (`EditDialogBase<TForm>`) と `IDialogService` の拡張 | `Components/Dialogs/` |
| razor 表示用の加工 (`ViewHelper` = 部品の文言と色、`ViewExtensions` = 書式の拡張メソッド) | `Application/` |
| 認証・認可 (`AuthClaims`、`Policies`、`TerminalAccess`、認証ハンドラ、`AuthenticationStateProvider`) | `Application/Authentication/` |
| 名称の辞書 (`NameLookup`) | `Application/Lookup/` |
| 共有する絞り込み (`StoreFilterState`) | `Application/State/` |
| 計測 (`ApplicationInstrument`) | `Application/Telemetry/` |
| ダウンロード URL (`ExportUrls`) | `Application/Urls/` |
| 設定 (`XxxSetting`) | `Settings/` |
| 帳票 (`XxxReportBuilder`) | `Reports/` (Endpoints と同階層) |
| API の文言・既定値・ルート・Problem Details (`ApiRuleText`、`ApiDefaults`、`ApiRoutes`、`ApiProblems`) | `Endpoints/` |
| リクエストの解析 (`EnumHelper`、`RequestHelper`) | `Helpers/` |
| Host だけが使う基盤 (CSV の入出力、例外処理、フィルタ、JSON の日時、ログ、帳票のフォント) | `Infrastructure/` の `Csv`、`ExceptionHandling`、`Filters`、`Json`、`Logging`、`Reports` |
| API のクエリ (`[AsParameters]`) | `Models/Queries/` |
| CSV の行 (`XxxExportRow` とヘッダの `XxxCsvHeader`、`XxxImportRow`) | `Models/Export/`、`Models/Import/` |
| ダイアログと受け渡すフォーム (`XxxForm` と `XxxFormValidator`) | `Models/Forms/` |
| ページの中で完結するフォームと検証 | そのページの内部クラス |

### 基盤

- `Program.cs` は拡張メソッドの呼び出しの列挙だけにし、実体は `Application/ApplicationExtensions.cs` に機能ごとの節で書く (節は `ConfigureXxx` の順、`UseXxx` は同じ機能の節)
- ミドルウェアの順序は ForwardedHeaders → W3CLog → ErrorHandler → UseRouting → Compression → HttpLog → Authentication → Authorization → RateLimiter → Antiforgery → Endpoints にする (W3C ログは未処理例外の 500 を記録するため例外ハンドラの外、例外ハンドラは標準どおり圧縮の外、HTTP ログは展開後の内容をダンプするため圧縮の内)
- `UseRouting()` は明示する (`UseWhen` 内の `UseExceptionHandler("/error")` の再実行が暗黙のルーティングに乗らないため)
- アプリの部品 (`TimeProvider`、`IDbProvider` と `IDialect` と Accessor、Core の Service、パスワード、`TerminalAccess`、帳票、設定) は `ConfigureComponents` に Singleton で登録する
- `ConfigureComponents` の登録は System → Data → Service → Report → Setting の順に並べ、区切りコメントを付ける
- フレームワークの機能に付く登録と回線ごとの状態 (Scoped) は、その機能の `ConfigureXxx` に書く (Blazor の認証状態は `ConfigureBlazor` で `AddRazorComponents` の後)
- 設定は `Settings/XxxSetting` (DataAnnotations で制約) を `AddOptions<T>().BindConfiguration().ValidateDataAnnotations().ValidateOnStart()` で登録し、値を Singleton で再登録する
- 業務コードに `IOptions<T>` を渡さない
- 入れ子の設定クラスのプロパティには `[ValidateObjectMembers]` を付ける (付けないと中の DataAnnotations が起動時に検証されない)
- 構成の段階で要る設定 (ログ、認証、Prometheus) は、登録の前に `GetSection().Get<T>()` で読む
- ログは `Application/Log.cs` の `[LoggerMessage]` に集約する (Info~、Warn~、Error~ の命名、`key=[{value}]` の書式)
- 文字列補間でログを書かない
- リクエストごとのコンテキスト (接続元アドレス) は `IHttpContextAccessor` からログ出力時に読み、`CallbackEnricher` で全ログ行に付ける (専用のミドルウェアは置かない)
- 計測は BCL の `Meter` と `ActivitySource` (`Application/Telemetry/ApplicationInstrument`) で行い、エクスポータは `ConfigureTelemetry` にだけ書く
- ヘルスチェックは生存確認 (`self`) だけにし、DB などの依存先のチェックは足さない

### 認証と認可

- 管理画面はログイン (Cookie)、端末はペアリングで受け取ったトークン (Bearer、`TerminalAuthenticationHandler`) で認証する
- 端末のトークンはリクエストごとに DB で照合する (登録の解除がすぐ効く)
- ポリシーは `ConfigureAuthentication` の `BuildPolicy` で作る (認証を無効にすると素通しになる)
- 管理画面と端末は、スキームではなく要件 (アカウントの役割、端末のクレーム) で区別する (ポリシーを重ねるとスキームが合算されるため)
- API は既定の `Policies.Api` (ログインか端末) を基本にする
- 用途が管理だけの API (シフト一覧や商品別売上などの参照、CSV、PDF、日次締め、発注、仕入先、入荷の登録とキャンセル、移動の登録・出荷・キャンセル、受注の変更、会員の削除とポイントの調整など) は `Policies.Admin` を付ける
- マスタ・会社設定・端末登録の書き込みと締めの解除は `Policies.Administrator` を付ける
- 端末自身の通信とマスタ同期は `Policies.Terminal` を付ける
- マスタの読み取りは、管理だけの仕入先と端末だけのマスタ同期を除いて `Policies.Api` にそろえる
- リソースのすべての API が管理だけのとき (日次締め、発注、仕入先) は、グループに `RequireAuthorization(Policies.Admin)` を付ける
- 端末も呼ぶ書き込みの API は `TerminalAccess` と `ClaimsPrincipal` を受け、本文や対象の店舗・端末がトークンと合わなければ `ApiProblems.TerminalMismatch()` を返す
- 端末も呼ぶ既存のリソースへの書き込みは、リソースを読んでから店舗・端末を照合し、ないときは Service の NotFound に任せる
- 読み取りと管理画面のリクエストには端末の照合を適用しない (端末を指定して読む現在のシフト `shifts/current` は照合する)
- 利用者と端末は `AuthClaims.AccountOf` と `TerminalOf` で読み、クレームを直接読まない
- 記録する名前などは null を許す (認証を無効にすると、利用者と端末が null になる)
- 匿名で受ける認証のエンドポイント (ログイン、ペアリング) は、`AllowAnonymous()` と `RequireRateLimiting(RateLimits.Auth)` を対にする
- ログインは静的 SSR のフォーム、ログアウトは `MainLayout` のフォーム (どちらも `<AntiforgeryToken />` 付き) から `AuthEndpoints` (`/auth`。API ではない) に POST し、結果はリダイレクトで返す
- ログアウトは未ログインでも受けてログイン画面に移し (別のタブでログアウトした後の送信を、ログイン後の戻り先にしない)、Cookie はログインしているときだけ消す

### エンドポイント

- API は `XxxEndpoints` (static。変換を持つときは partial) に書き、`MapXxxEndpoints` を `MapEndpoints` に足す
- ルートは `ApiRoutes` の定数にする
- 区切りは `// Mapping`、`// Mapper`、`// Handler` にする
- ハンドラが多いときは、`// Handler` の代わりに機能ごとの区切り (`// Create`、`// Image` など) にしてよい
- API のグループは `MapApiGroup` で作る (計測と既定の認可 `Policies.Api` が付き、401 と 500 のレスポンスを宣言する)
- API は `/api` の下に置く (例外処理、HTTP ログ、未認証のレスポンス、レート制限の拒否が `/api` かどうかで分かれる)
- エンドポイントには `WithName` で操作名を付け、通信データと同じ機能名 + 操作名 (`XxxEndpoints` の `Xxx` + `HandleXxxAsync` の `Xxx`。`CategoryList`) にする
- ハンドラはリクエストの確認 (`TerminalAccess`、`RequestHelper`) → Request の変換 (`[Mapper]`) → Service → Response の変換だけを持つ (複数の Service の合成は Service に置く)
- 静的なユーティリティ (`TryParse` など) はエンドポイントのクラスに書かず、`Helpers/` に置く
- 更新のレスポンスは `DataWriteResult<T>` の行から作る
- エンドポイントは返すレスポンスだけをすべて宣言する (本文は `Produces<T>(ステータスコード, コンテンツタイプ)`、本文なしは `Produces(ステータスコード)`、Problem Details は `ProducesProblem(ステータスコード)`)
- 同じステータスコードは 1 回だけ宣言する (OpenAPI の文書には最後の宣言だけが載る)
- 入力を検証するエンドポイント (DataAnnotations、`IValidatableObject`) は、400 を `ProducesValidationProblem()` で宣言する
- `ApiProblems.BadRequest` の 400 は `ProducesProblem(400)` で宣言する
- 両方の 400 を返すエンドポイント (レポート) は、`errors` を省ける `ProducesValidationProblem()` だけを宣言する
- 引数のバインドと JSON の読み取りの失敗は、個別に宣言しない
- 403 は、ポリシーで拒否するもの (エンドポイントとグループの `RequireAuthorization`) を本文なしで、`TerminalMismatch` を Problem Details で宣言する (両方で拒否するときは Problem Details だけにする)
- レート制限する API のエンドポイントは 429 も宣言する (画面のフォームを受ける `/auth` の拒否は、ログイン画面へのリダイレクトで返す)

### 変換

- Host の変換は、使うクラスの中に `[Mapper] private static partial` で書く (Core の Service は手で書く)
- 他のクラスも使う変換は、元のクラス (`XxxEndpoints`、`XxxForm`、`XxxImportRow`) で `internal` / `public` にし、変換だけのクラスと `Mappers` フォルダは作らない
- 同じ名前のプロパティをコピーするだけの変換は `[Mapper]` にする
- `[Mapper]` の中で、一覧のプロパティは要素の `[Mapper]` を `[MapCollection]` に渡し、null の補いと型の変換は `[MapUsing]` に渡す
- 手で書くのは、複数の入力を組み合わせる変換と、条件で値が変わる変換だけにする (既存の手書きは触ったときに揃える)
- Response への変換は、返す型の名前から機能名を除いた名前に `To` を付ける (`ToListResponseItem`、`ToCashEventListResponseItem`、`ToSummaryResponsePaymentMethod`)
- 同じ型を返す手書きの変換が中で呼ぶ `[Mapper]` は、その名前に `Core` を付ける (`ToListResponseItem` が呼ぶ `ToListResponseItemCore`)
- 同じ型への別の変換は、用途の名前にする (`ToSyncResponse`)
- Response 以外への変換は、Entity へは `ToEntity` のオーバーロード、Service の入力へは `ToParameter`、明細付きの複合へは `ToDetail`、CSV の行へは `ToExportRow` にする
- `XxxResult` から `IResult` への変換は `ToResult` にする (同じ結果を用途で違うレスポンスにするときは `ToDepositResult` のように用途を入れる)
- 取引の検証から Problem Details への変換は `ToProblem` にする

### Problem Details

- 失敗は `ApiProblems` で Problem Details にする (`errorCode` は `ErrorCode`)
- `DataWriteStatus` は `FromStatus`、`RuleError` は `FromViolation`、取引の検証は `FromValidation` で Problem Details に変換する
- 認証の失敗 (401) は Problem Details にせず、本文のない `TypedResults.Unauthorized()` にする (グループの宣言と同じ)
- 新しい失敗は `ErrorCode` と `ApiProblems` のメソッドを足し、ハンドラで `ErrorCode` から Problem Details を組まない
- 業務ルール違反の文言は、API・管理画面とも `ApiRuleText` から引く
- 業務ルール違反以外の Problem Details の title は、`ApiProblems` の既定値かハンドラに書く
- Problem Details の title は日本語にし、フレームワークが付ける英語の title (入力検証とリクエストの読み取りの 400、500) は置き換える (端末は title をそのまま出す)

### 登録と一覧の API

- 端末が `Id` を決めて送る登録は冪等にする (同じ `Id` の再送は 200 で既存、内容が違えば 409 `DUPLICATE_ID_MISMATCH`、新規は 201 で Location は `ApiRoutes` から)
- 一括の登録 (在庫の変動) は、件ごとの結果 (`Created`、`Duplicate`) を 200 で返す
- 一括の登録で参照先が見つからない要素があれば、どれも書かずに 422 にする
- 一覧の API は `page` (0 始まり) と `size` (`[Range(1, ApiDefaults.MaxPageSize)]`、既定は `ApiDefaults.PageSize`) を受け、`ListResponse` の形 (`total`、`page`、`size`、`items`) で返す
- 件数の少ないマスタ (税率、値引、支払方法、理由、仕入先) の一覧は、ページングせずに全件を返す (`page` は 0、`size` は件数)
- 部門の一覧は、`size` の既定を `ApiDefaults.MaxPageSize` にする

### 入力

- API の入力検証は DataAnnotations で統一する (FluentValidation は管理画面のフォームだけに使う)
- クエリの項目をまたぐ検証 (`from` ≤ `to`、「どちらか必須」) は、`[AsParameters]` のクエリ型の `IValidatableObject` で行い、ハンドラの中の `if` にしない
- 項目をまたぐ検証のないクエリは、ハンドラの引数で受ける
- `[AsParameters]` のクエリ型の引数は `[FromQuery(Name = "camelCase の名前")]` で名前を付ける (付けないと OpenAPI の引数名がプロパティ名になる)
- 必須の文字列のクエリは `[Required]` を付ける (空の値はバインドを通ってハンドラに届く)
- 一覧の `sort` は文字列で受けて列挙型に解析し、不正な値は既定の列にする
- レポートの `sort` と `groupBy` の不正な値は、ハンドラで 400 (`ApiProblems.BadRequest`) にする
- 本文をそのまま受ける API (画像、CSV) は、`RequestHelper.IsMediaType` と `ReadBodyAsync` で形式と上限を検証し、415 と 413 を返す
- 取込の行は文字列で受け、Service が行ごとに検証する

## ツール

- `tools/Pos.Server.SampleData` は API (`Pos.Contract`) と計算 (`Pos.Domain`) だけを参照し、Core を参照しない
- ツールは管理画面のフォームでログインする
