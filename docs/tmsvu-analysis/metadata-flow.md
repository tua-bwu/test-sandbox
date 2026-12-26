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
