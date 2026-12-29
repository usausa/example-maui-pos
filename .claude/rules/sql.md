---
paths:
  - "**/*.sql"
  - "server/src/Pos.Server.Core/Accessors/SqlHelper.cs"
---
# SQL の書き方

## ファイル

- 2-way SQL は `Sql/{Accessor}.{Method}.sql` にし、ファイル名をメソッド名に合わせる (`CustomerAccessor.QueryListAsync.sql`)
- スキーマはサーバが `Host/Assets/Data/Schema.sql`、端末が `Resources/Raw/Schema.sql`、初期データは `Host/Assets/Data/InitialData.sql` に置く

## 2-way SQL

### 書式

- 空白と改行は `.format-sql.json` の規則に従う
- 句 (`SELECT`、`FROM`、`WHERE`、`GROUP BY`、`ORDER BY`、`UPDATE`、`SET`、`DELETE FROM`、`RETURNING`、`UNION`) は行頭に置き、テーブル名・列・条件・値は次の行に 4 桁字下げする
- `AND`、`OR` は字下げした位置の行頭に置く
- `JOIN` は `FROM` と同じ位置の行頭に置く
- `ON` は `JOIN` の行末に置き、条件は 1 つでも次の行に字下げして、1 つずつ並べる
- `LIMIT` と `OFFSET` は行頭に置き、値は次の行に 4 桁字下げする
- `ON CONFLICT (キー) DO UPDATE SET` は 1 行にし、`列 = excluded.列` を次の行から字下げして並べる
- 値が 1 件の `INSERT` は、列も値も 1 行に 1 つずつ縦に並べ、間は `) VALUES (` とつなげる。短くても 2 行に分けた形にはしない
- `INSERT ... SELECT` は、列を同じように縦に並べ、`)` の次の行の行頭から `SELECT` を書く
- 値が 2 件以上の `INSERT` は、`INSERT INTO テーブル` の次の行に 4 桁字下げして `(列)` を 1 行に書き、`VALUES` の次の行から 4 桁字下げして 1 行に 1 件ずつ書く (列と値の行は桁数の目安を超えてよい)
- 1 行に収まる短い条件 (`AND (StoreId = /*@ storeId */'' OR StoreId IS NULL)`) は 1 行で書いてよい
- `AND (` でまとめる条件は、短ければ 1 行に書いてよい。160 桁に収まらないものと、改行して書くものは、1 行に 1 条件にし、2 つ目からの `AND` / `OR` を `(` のすぐ後の桁にそろえ、`)` は最後の条件に続ける
- サブクエリは、短ければ 1 行に書いてよい。160 桁に収まらないものと、改行して書くものは、括弧の中で同じ書き方 (句を字下げした位置の行頭に置く) にする
- 派生テーブルの括弧は `FROM (` のように句と同じ行に置き、閉じる `)` は括弧の中の句と同じ位置に置く
- `CASE` は、短ければ 1 行に書いてよい。160 桁に収まらないものと、改行して書くものは、`WHEN` と `ELSE` ごとに 1 行に書く
- 複数のテーブルの件数・合計を 1 行にまとめるときは、長いスカラーサブクエリを列に並べるより、テーブルごとの派生テーブルを `CROSS JOIN` する
- 内部結合は `JOIN` と書き、`INNER` を付けない
- 2-way SQL にはコメントを書かず、意図や制約はメソッドのコメントに書く

### パラメータと条件

- パラメータは `/*@ name */` (メソッドの引数名。entity を受けるメソッドはプロパティ名の `/*@ Prop */`) で書く
- パラメータの後ろの仮の値は、SQL を単体で実行できるように型に合わせる

| パラメータ | 仮の値 |
| --- | --- |
| 文字列、列挙型 | `''` |
| 数値 | `0` |
| 真偽 | `1` |
| `LIMIT` | 件数の目安 (`20` など) |
| IN の一覧 | `IN /*@ ids */('')` |
| 端末の日時 | `0` |
| BLOB | `NULL` |

- 条件の有無は `/*% if (IsNotNull(x)) { */` … `/*% } */` で切り替える
- 空文字も条件なしにする文字列の条件は `/*% if (IsNotEmpty(x)) { */` で切り替える
- null なら替えない SET の列は、`COALESCE(/*@ x */NULL, 列)` にせず `/*% if (IsNotNull(x)) { */` で切り替え、行末のカンマまで分岐の中に書いて、必ず書く列より前に置く
- `/*% */` の行は字下げせず行頭に置く
- 条件がすべて任意のときは `WHERE` に `1 = 1` を置く
- 句のキーワード (`WHERE`、`ORDER BY`) は `/*% */` の分岐の外に置き、分岐の中には条件と列だけを書く (サブクエリを含む条件は分岐の中でよい)
- LIKE には `ESCAPE '\'` を付ける (パターンは呼び出し側でエスケープ済み)
- decimal の引数を集計やサブクエリの式と比べるときは `CAST(/*@ x */0 AS NUMERIC)` にする (Microsoft.Data.Sqlite は decimal を TEXT でバインドし、列の親和性がない比較では数値にならない)

### 並びとページング

- 並び替えの列は、列挙名 = 列名の列挙型を `/*# sort */` で展開する
- ページングする一覧は、`/*# sort */` の後に一意の列 (コードか番号、なければ `Id`) を同じ向きで足す (同じ値の行の順が決まらないと、ページの境目で重なったり抜けたりする)
- 列名と一致しない軸 (売上集計の GROUP BY、商品別売上の並び) は、サーバの `SqlHelper` を `/*!helper */` で取り込み、関数を `/*# GroupKey(groupBy) */` のように展開する
- `/*# */` の生 SQL は次の 1 トークンだけを置き換える
- `DESC` や差分同期の `UpdatedAt, Id` のような固定の並びは `/*% if (desc) { */` … `/*% } else { */` … `/*% } */` の分岐で書き、文字列を組み立てて渡さない
- サーバのページングする一覧は、件数と一覧の 2 つの SQL の対にする (名前は accessor.md)
- 件数と一覧の対のうち、一覧の SQL は `LIMIT` の `/*@ limit */20` と `OFFSET` の `/*@ offset */0` でページを取る

### 更新

- サーバの編集の更新は、`UPDATE ... RETURNING *` で更新後の行を返す
- サーバの編集の更新は、`Version = Version + 1` と `AND Version = /*@ version */0` (entity を受けるときは `/*@ Version */0`) で楽観ロックする
- サーバの編集の更新は、論理削除のあるテーブルでは `AND IsDeleted = 0` を付ける
- サーバの状態を変える更新は、遷移元の状態を `AND Status = '...'` で条件にする
- サーバの状態を変える更新は、業務ルールで確認した、ほかのリクエストが変える記録 (取消の返品・精算・締め、受注の前受金の残り) も条件に入れる (検証のあとに先に通ったリクエストを破らない)
- 担当・承認者は、サーバの状態を変える更新の条件に入れない
- サーバの記録への加減算も、業務ルールで確認した、ほかのリクエストが変える事実を条件に入れる (元の明細に返品済みの数量を足すのは、元の取引が完了のときだけ)
- 論理削除は `SET IsDeleted = 1, UpdatedAt = …, Version = Version + 1` と `AND IsDeleted = 0` で行い、件数で NotFound を判定する
- 店舗ごとの連番は 1 文の `INSERT ... SELECT COALESCE(MAX(Seq), 0) + 1 ... RETURNING *` で採番し、(親, Seq) の一意インデックスで守る
- 例:

  ```sql
  UPDATE
      Customers
  SET
      Code = /*@ Code */'',
      Name = /*@ Name */'',
      UpdatedAt = /*@ UpdatedAt */'',
      Version = Version + 1
  WHERE
      Id = /*@ Id */''
      AND Version = /*@ Version */0
      AND IsDeleted = 0
  RETURNING
      *
  ```

## スキーマと初期データ

- スキーマは `CREATE TABLE IF NOT EXISTS` で書き、列名・型・NOT NULL を桁揃えする
- 主キー・一意・外部キーは、テーブルの末尾に制約として書く
- インデックスはテーブルの直後に空行なしで `CREATE INDEX IF NOT EXISTS IX_テーブル_列` (一意は `CREATE UNIQUE INDEX IF NOT EXISTS UX_テーブル_列`) と書く
- 160 桁を超えるインデックスは、`ON` と `WHERE` を次の行に字下げして書く
- インデックスの名前には、インデックスの列をすべて入れる
- 入力されるキー (コード、名前、端末番号、レシート番号、取引の中の明細番号) の一意は、テーブルの制約 (`UNIQUE (...)`) にする
- 条件付きの一意 (NULL を除く、状態で絞る)、採番した番号 (店舗ごとの連番と番号)、業務ルールで重なりを防ぐ組 (店舗 × 営業日の締め) は、一意インデックスにする
- インデックスの名前を変えたら、新しい名前で作り、スキーマの末尾で古い名前を `DROP INDEX IF EXISTS` で消す (前のバージョンの DB に残る)
- 端末に差分同期するサーバのテーブルは、`IsDeleted`、`CreatedAt`、`UpdatedAt`、`Version` と `IX_テーブル_UpdatedAt` を持つ (在庫の `InventoryLevels` は店舗ごとの `UpdatedAt` だけ、1 行の `Settings` は `UpdatedAt` だけで同期する)
- 初期データの日時は `@now` にする
- 初期データの ID は、テーブルの番号を入れた固定値 (`00000000-0000-0000-0001-…`) にする (1 行の `Settings` は `1`)
