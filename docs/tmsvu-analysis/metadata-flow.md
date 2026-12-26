# Metadata and format-information flow

## 現時点で確認できた構造

### tmsVU本体 → mp3infp

`vis_tmsVU.dll` 内に、次の文字列・参照が確認されている。

- `mp3infp_Load`
- `mp3infp_GetValue`
- `mp3infp_GetType`
- `mp3infp_mp3_GetTagType`
- `.\plugins\vis_tmsVU_mp3infp.dll`（plugins配下の動的ロード先）

説明書の2005年追記とも整合し、タグ情報取得の主要経路は、tmsVU本体が同梱mp3infp DLLを必要時にロードしてAPIを呼ぶ構成と考えられる。

### mp3infpのMP4/M4A関連

`vis_tmsVU_mp3infp.dll` 内には次のようなMP4関連文字列が確認されている。

- 拡張子: `.mp4`, `.m4a`, `.m4v`, `.3gp`, `.3g2`
- atom/box識別子: `moov`, `mdat`, `mvhd`, `mdhd`
- サンプルエントリー等: `mp4a`
- MP4関連設定名: `mp4_ColumnEnable`, `mp4_InfotipFormat`, `mp4_PropEnable`

このため、mp3infp DLL自体にMP4系ファイルを扱う実装が含まれることは確認できる。

## 既存パッチの種別分岐

既知の逆アセンブル確認では、tmsVU本体が `mp3infp_GetType` の戻り値を受け取り、戻り値を基に8分岐の処理へ振り分けている。

既存パッチは戻り値を正規化する処理を追加し、元の戻り値が9の場合も既存の分岐番号7へ流す。分岐7の周辺には `AFMT`, `TIME`, `INAM`, `IART`, `IPRD` 等の項目名が見える。

これにより、mp3infp側に存在する追加種別コード9を、tmsVU既存の情報取得経路に接続する意図が読み取れる。ただし、分岐7の全処理、項目ごとの戻り値、表示整形の最後の場所は未確認。

## Winamp入力プラグイン側

`in_mp4.dll` には以下が確認されている。

- エクスポート `winampGetExtendedFileInfoW`
- 情報キー `formatinformation`
- `libmp4v2.dll` に関連する実装・依存文字列

一方、tmsVU本体に `winampGetExtendedFileInfoW` または `formatinformation` の参照が確認されていない。現時点で、tmsVUがこのWinamp拡張情報APIを直接利用しているとは判断できない。

`in_mp3.dll` については、同じAPI・キーの対応関係をまだ詳細比較していない。

## 現時点の仮説図

```text
Winamp
  ├─ in_mp3.dll / in_mp4.dll
  │    └─ Winamp再生・拡張ファイル情報API
  │
  └─ vis_tmsVU.dll
       └─ 動的ロード: plugins/vis_tmsVU_mp3infp.dll
            └─ mp3infp API
                 └─ MP3 / MP4(M4A) 等のタグ・形式情報
```

この図は静的な証拠に基づく現時点のモデルであり、全ての実行時呼び出しをトレースした確定コールグラフではない。

## ALACの `alac` 表示について

MP4内の音声サンプルエントリー識別子として `alac` が使われる。画面上の小文字表記は、このFourCCがそのまま表示に使われている可能性が高い。

ただし、次の点は未特定。

1. `alac` を読み出すDLL・関数・バッファ。
2. mp3infpが値を返し、tmsVUがそのまま表示するのか。
3. tmsVUが別の場所でFourCCを取得しているのか。
4. 表示直前に文字列を加工している箇所があるか。

従って、現段階でmp3infp DLLの改変が必要とは断定できない。文字列の生成元と表示箇所を追跡してから修正層を決める。

## 概念を混同しないこと

- **Container**: M4A/MP4。音声・タグ等を格納する入れ物。
- **Codec**: ALAC。音声の符号化方式。
- **Sample entry / FourCC**: `alac`。MP4内で音声形式を識別するコード。
- **Codec configuration version**: ALAC構成情報内のversionフィールド。サンプルファイルでは値0。
- **Encoder identification**: エンコードに使ったソフト等を示すメタデータ。MP4の `©too` やMP3の `TENC` など。規格/コーデックのバージョンとは別物。
- **MPEG version**: MP3フレームヘッダーにある MPEG 1 / 2 / 2.5 の区別。MP3画面の `MPEG1.0 Layer 3` はこの種の規格情報。

ALAC設定内のversion=0を、iTunesの版やALACエンコーダーの版として表示してはならない。


## 追加PE調査による訂正・補足

PE静的情報を取得し直した結果、次を確認した。

- `vis_tmsVU_mp3infp.dll` は `mp3infp_GetType` / `mp3infp_GetValue` 等をエクスポートする。MP4/M4A関連拡張子、`mp4_InfotipFormat` 等の文字列があり、MP4系処理の存在は確認できる。
- ただし、抽出したASCII文字列中に `alac` は見つかっていない。
- `in_mp4.dll` は `alac` と `formatinformation` を含み、`libmp4v2.dll` をインポートする。
- `in_mp3.dll` にも `formatinformation` と `encoder`、`TENC` がある。

したがって、画面の小文字 `alac` がmp3infp由来だという先の仮説は未証明であり、証拠上はin_mp4側も候補になる。ただし、tmsVU本体の静的文字列・インポート表からは `winampGetExtendedFileInfoW` / `formatinformation` の直接利用は確認されていない。動的ロード、Winamp経由の共有情報、別DLL経由の取得可能性を含め、関数レベルで確認する必要がある。


## タグ種別の詳細表示に関する調査（2026-12-27）

### mp3infp 2.54a ソースで確認した事実

対象ソースはユーザー提供の `mp3infp254a_src.cab` を展開したもの。今回の対象はmp3infp DLLのExport APIとタグ解析処理に限定し、Shell Extension / Column Provider等は対象外とする。

`mp3infp_ExportFunc.h` に以下のAPI宣言と関数ポインタ型がある。

- `DWORD __stdcall mp3infp_mp3_GetTagType()`
- `typedef DWORD (WINAPI *LPMP3INFP_MP3_GETTAGTYPE)()`

同ヘッダーのコメントでは、`mp3infp_Load()` の後に呼び出し、MP3が保持するタグ種別をDWORDのORビットマスクで返すAPIと説明されている。

`mp3infp_ExportFunc.cpp` の実装は次のとおり。

- ID3v1が有効なら `MP3INFP_HAS_MP3_ID3V1 (0x00000001)`
- ID3v1のトラック番号が存在すれば `MP3INFP_HAS_MP3_ID3V1_1 (0x00000010)`、なければ `MP3INFP_HAS_MP3_ID3V1_0 (0x00000008)`
- ID3v2が有効なら `MP3INFP_HAS_MP3_ID3V2 (0x00000002)`
- ID3v2の `GetVer()` が `0x0200` なら `MP3INFP_HAS_MP3_ID3V2_2 (0x00000020)`
- `0x0300` なら `MP3INFP_HAS_MP3_ID3V2_3 (0x00000040)`
- `0x0400` なら `MP3INFP_HAS_MP3_ID3V2_4 (0x00000080)`
- APEv1/2とRIFF SIFも別ビットで返す。

`mp3infp.def` に `mp3infp_mp3_GetTagType` のエクスポート定義が存在する。従って、これはソース内だけの関数ではなく、DLLの外部APIとして公開する設計である。

### ここから言えること

mp3infp 2.54aは、MP3のタグ有無だけでなく、ID3v1.0 / ID3v1.1 / ID3v2.2 / ID3v2.3 / ID3v2.4 / APEv1 / APEv2 / RIFF SIFを個別に識別できる。したがってID3v2.4判定機能をmp3infpに新規追加する必要はない。

ただし、`mp3infp_mp3_GetTagType` は名前・コメント・実装ともMP3専用APIである。MP4/M4Aや将来追加する他形式に対して、この関数を汎用タグ識別APIとして使ってはならない。

### tmsVU側の改修に必要な処置（まだ逆アセンブル未完了）

1. `vis_tmsVU.dll` が `mp3infp_mp3_GetTagType` を `GetProcAddress` 等で解決しているか、また実際に呼び出しているかを確認する。バイナリ内にAPI名文字列があることだけでは呼び出しの証明にならない。
2. 呼び出し前に `mp3infp_Load` が成功していること、呼び出し時点で現在ファイルのMP3タグ状態が保持されていることを確認する。
3. 戻り値DWORDを受け取るレジスタ/ローカル変数と、その後のビット判定を追跡する。
4. 現行の `ID3v1` / `ID3v2` 表示文字列を生成する分岐、文字列バッファ、表示行の幅・描画関数を特定する。
5. 現行表示を壊さない最小変更として、MP3の場合のみ詳細フラグを判定し、存在するタグをバージョン付き文字列にする。複数タグが共存する場合はすべて表示する。ID3v2の総合フラグと各バージョンフラグは同時に立つため、総合フラグを個別バージョンとして重複表示しない。
6. 古い/異なるmp3infp DLLで関数が解決できない場合に備え、関数ポインタがNULLなら従来の `ID3v1` / `ID3v2` 表示へフォールバックする。tmsVU同梱DLLの想定版とAPIの実戻り値も確認する。

### 将来の他形式対応を考慮した設計

- `mp3infp_mp3_GetTagType` はMP3固有のタグ情報として扱い、全形式共通のタグAPIとみなさない。
- tmsVU側の表示組み立ては、ファイル形式ごとの取得処理と表示処理を分離する。各形式の取得結果を「タグ方式名」「バージョン/リビジョン」「存在状態」の共通内部表現に変換してから描画する構成が望ましい。
- mp3infp側を将来拡張できる場合は、既存MP3専用APIの意味を変えず、形式識別子を受け取る汎用タグ情報APIを追加する案を検討する。戻り値はビットマスク固定ではなく、タグ方式・バージョン・有無を明示する構造体または項目取得方式が拡張しやすい。
- MP4/M4AはID3v2のような単一のタグバージョンを持つとは限らない。MP4 metadata atom、iTunes metadata、Freeform metadata等を区別して表示し、存在しない「タグバージョン」を捏造しない。
- 新形式を追加する際は、形式判定番号の追加だけで済むと仮定せず、解析クラス、タグ情報API、tmsVUの形式別ディスパッチ、表示ラベルの4層を個別に確認する。

### 未確認事項・次の解析項目

- [ ] `vis_tmsVU.dll` 内で `mp3infp_mp3_GetTagType` を実際に解決・呼び出しているか。
- [ ] 戻り値を現在どのように判定しているか。v2.4フラグを無視しているのか、判定済みだが表示を簡略化しているのか。
- [ ] 現行タグ文字列の生成箇所、バッファ長、描画行の制約。
- [ ] `mp3infp_GetVer` の実戻り値と、tmsVU側が要求するAPI互換性。
- [ ] MP3以外の形式に対するタグ種別・バージョン情報の提供手段。
- [ ] ID3v2.4サンプルを使った実行時戻り値の確認。

この時点ではソース上のmp3infp機能は確認済みだが、tmsVU本体の呼び出し箇所・分岐・表示箇所は未確認であり、バイナリ改変位置はまだ確定していない。


## vis_tmsVU.dll タグ取得・表示処理の逆アセンブル確認（2026-12-27）

### 対象バイナリ

- ファイル: `vis_tmsVU.dll`
- PE: PE32 / x86
- ImageBase: `0x10000000`
- .text: RVA `0x1000`、Raw offset `0x1000`
- 解析対象コード: RVA/file offset `0xDA90`～`0xDBA3`（mp3infp API解決とタグ表示）、`0xDB42`～（種別分岐）
- 対象はリポジトリの `feature/mp3infp-compat-m4a` にある未パッチ版 `vis_tmsVU.dll`。別途パッチ版との差分は既存 `patch-analysis.md` を参照。

### mp3infp DLLのロードとAPI解決

逆アセンブルで以下を確認した。

1. `LoadLibraryA` の関数ポインタを使い、`.\plugins\vis_tmsVU_mp3infp.dll` をロードする。
2. ロード失敗時は `mp3infp.dll` を代替名としてロードする。
3. `GetProcAddress` で `mp3infp_GetVer` を取得し、戻り値を `0x227` と比較する。これより小さい場合は通常のAPI解決経路を続行しない。これは少なくともバージョン2.27相当を要求するチェックである。
4. `mp3infp_Load`、`mp3infp_GetType`、`mp3infp_GetValue`、`mp3infp_mp3_GetTagType` を `GetProcAddress` で解決する。
5. `mp3infp_mp3_GetTagType` は関数ポインタ経由で実際に呼び出される。従って、API名文字列の存在だけでなく、実呼び出しを確認済み。

### MP3タグ表示の実処理

種別ディスパッチのMP3分岐（jump-table index 0、RVA `0xDB5F`）内で、保存済み関数ポインタを介して `mp3infp_mp3_GetTagType()` を呼び出す。

戻り値の扱いは次のとおり。

- `AND 0x04` により `RiffSIF` フラグを判定。
- `AND 0x02` によりID3v2総合フラグを判定。
- `TEST AL, 0x01` によりID3v1総合フラグを判定。
- それぞれの真偽に応じて文字列 `RiffSIF`、`ID3v2 `、`ID3v1 ` または空文字を選択。
- `wsprintfA` 相当の書式文字列 `%s%s%s` で連結し、タグ表示用文字列を作る。

この分岐では、次の詳細ビットを判定していない。

- `0x08`: ID3v1.0
- `0x10`: ID3v1.1
- `0x20`: ID3v2.2
- `0x40`: ID3v2.3
- `0x80`: ID3v2.4

従って、現行表示が `ID3v1` / `ID3v2` の粒度に留まる直接の理由は、tmsVU側のMP3表示分岐が総合フラグ（0x01/0x02）しか見ていないことにある。mp3infp 2.54a側は詳細フラグを返せるため、MP3のバージョン判定機能をmp3infpに追加する必要はない。

### 改修上の注意

- `0x01` と `0x02` は詳細バージョンビットと同時に立つ総合フラグなので、詳細表示では総合フラグを別ラベルとして追加しない。
- 複数の詳細フラグが立つ場合はすべて表示する。単一バージョンだと仮定しない。
- `0x04` のRiffSIFはID3とは別方式なので、独立したラベルとして維持する。
- `mp3infp_mp3_GetTagType` はMP3固有API。M4Aや将来の他形式のタグバージョン表示に流用しない。
- 表示文字列を長くするため、現在の文字列バッファ容量、フォント幅、行の描画幅、切り詰め処理を確認してからバイナリ改変する。
- APIポインタがNULLの場合や古いmp3infp DLLの場合の既存エラー/フォールバック経路を壊さない。
- この確認は未パッチDLLの静的逆アセンブルに基づく。実行時の表示更新タイミングとバッファの最大長はまだ実測していない。

### ファイル形式ディスパッチと将来拡張

未パッチDLLの `mp3infp_GetType()` 戻り値は、まず1減算され、0～7の8エントリのjump tableへ送られる。現行の既知形式定義とjump tableの対応は、MP3=1→index0、WAV=2→index1、VQF=4→index3、WMA=5→index4、OGG=7→index6、APE=8→index7。AVI=3→index2は別経路/未処理分岐の詳細を継続確認する。index7は共通項目 `AFMT`、`TIME`、`INAM`、`IART`、`IPRD` 等を取得する分岐であり、既存MP4パッチが種別9をこの分岐に接続する設計と整合する。

種別9をindex7へ接続する既存パッチは、MP4専用の新規表示分岐を追加せず、既存の共通項目取得分岐を再利用するものと解釈できる。ただし、index7内の全取得項目とMP4の各メタデータ項目の完全な対応表は引き続き確認対象。

### 現時点の結論

- MP3のID3詳細バージョン表示は、tmsVUのMP3タグ表示分岐を修正する課題として特定できた。
- mp3infpの既存APIが詳細フラグを返しており、tmsVUはそのうち総合フラグだけを使っている。
- M4Aのタグ方式はID3バージョンとは別概念。将来拡張では形式固有のタグ識別を共通表示モデルへ変換する設計を維持する。
- 実際のバイナリパッチ作成前に、表示バッファと描画幅、関数ポインタ未解決時の挙動を確認する。
