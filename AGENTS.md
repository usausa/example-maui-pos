# General Constraints

- **General:** Follow the rules defined in `.editorconfig`.
- **Warnings:** Ensure there are no build warnings.
- **Suppress warnings:** If warning suppression is needed, ask before applying the fix.
- **Line endings:** Preserve existing line endings; use CRLF for newly created text files.
- **Comments:** Do not write comments in the code unless instructed.
- **Documentation:** Keep documentation minimal and concise. Do not write background context or rationale unless explicitly asked.

# プロジェクトの規則

## コーディングスタイル

- XAML は `.format-xaml.json`、SQL は `.format-sql.json` の規則に従う。`.editorconfig`、`.format-xaml.json`、`.format-sql.json` は変更しない
- クラスの DI は従来型のコンストラクタで受ける (プライマリコンストラクタは使わない)
- Blazor の部品は `[Inject]`、端末の画面間の状態は `[Scope]`、エンドポイントはハンドラの引数で受ける
- コンストラクタの引数とフィールドは、基盤 (`ILogger<T>` / `ILoggerFactory`、`TimeProvider`、`IDbProvider`、`IDialect` の順) を先、固有のサービスを後に並べる (基底クラスに渡す引数は基底の順。端末の ViewModel は terminal.md の順、端末の共通の部品はテンプレートの順。既存のクラスは触ったときに揃える)

## 検証

- 作業の単位ごとに `/verify` を通し、すべて OK にする
- テストは `dotnet run --project` で実行する。`dotnet test` は使わない
- UI の変更は、端末は `/emulator`、管理画面はブラウザ (ヘッドレスなら readme-images の `capture_server.mjs`) で動作を確認する
- 画面や帳票の表示を変えたら、README の画像 (`docs/images/`) を `/readme-images` で撮り直す

## 進め方

- 設計を変えたら `docs/decisions.md` の方針を今の形に直し (新しい方針は足し)、該当する設計文書も現状に直してから作業を閉じる
- レビューの指摘は「どうあるべきか」の形で該当する規則ファイルに足す
- コミットとプッシュは指示があったときだけ行う
- コミットのメッセージは日本語で、要約 1 行 (「。」を付けない) と変更点の箇条書きにする
- パッケージの追加・更新は事前に確認する
- パッケージのバージョンは csproj に直接書いて固定する (CPM や浮動バージョンは使わない。すべてのプロジェクトに入れる分析器だけは `Directory.Build.props` に書く)
- NuGet の脆弱性警告 (NU1902、NU1903) は `NoWarn` で消さず、推移的依存を直接ピンし、引いている元と GHSA 番号をコメントに書く (`推移的な依存のピン (直接の依存 → 古いバージョンを引く依存 が バージョン を引く): GHSA 番号`)
