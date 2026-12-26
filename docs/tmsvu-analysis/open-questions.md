# Open questions and next analysis plan

## 未解決の質問

### A. DLL一式の静的解析

- [ ] `gen_tmsVU.dll`: PEヘッダー、32/64bit、インポート/エクスポート、リソース、文字列、役割を特定。
- [ ] `vis_tmsVU.dll`: 全インポート/エクスポート、動的ロード、関連関数、表示文字列の参照箇所を追跡。
- [ ] `vis_tmsVU_mp3infp.dll`: PE構造、エクスポート、MP4/M4A種別判定、タグ値生成、形式情報生成を追跡。
- [ ] `in_mp3.dll` と `in_mp4.dll`: 拡張ファイル情報APIのキー一覧・戻り値・形式情報の生成方法を比較。
- [ ] オリジナルとパッチ版の差分を命令単位で再確認し、全ての影響範囲を記録。

### B. 表示文字列 `alac` の出所

- [ ] mp3infp APIが `AFMT` 等に返す値を実行時に採取。
- [ ] tmsVU本体のフォーマット表示関数を特定。
- [ ] `alac` の参照元がmp3infp、Winamp API、またはtmsVU内処理のどれか確定。
- [ ] 大文字化を行う場合の最小・安全な修正位置を判断。

### C. 規格バージョンとエンコーダー情報

- [ ] MP3フレームヘッダーのMPEG version/Layer情報の取得元を特定。
- [ ] MP3 ID3 `TENC` とM4A `©too` 等のエンコーダー識別情報を別項目として整理。
- [ ] ALAC構成情報のversionフィールドと、エンコーダー製品バージョンを混同しない。
- [ ] ALAC構成情報から表示可能な情報と、実装・製品依存の情報を区別。

## 実ファイル比較

会話内でMP3とALAC M4Aのサンプルを受領し、以下の概略を確認した。プライバシーのため音楽ファイル自体や個人タグはこの公開リポジトリに保存しない。

- MP3: MPEG Layer III、44.1 kHz、Joint Stereo、80 kbps。ID3v2.3とID3v1。
- M4A: MP4/M4Aコンテナ、ALAC sample entry `alac`、16-bit、2ch、44.1 kHz。ALAC構成versionフィールドは0。
- MP3にはID3 `TENC`、M4AにはiTunes系の `©too` に相当するエンコーダー情報が存在する。これはフォーマット規格のversionとは異なる。

正確なサンプル固有タグ値や曲名等は記録しない。

## 次の作業順

1. バイナリを解析可能な環境に展開し、全DLLのPE情報・imports/exports・セクション・文字列を機械的に採取。
2. `gen_tmsVU.dll` の役割を特定。
3. tmsVU本体からmp3infpへのAPI呼び出しと、表示関数までの制御フローを追う。
4. mp3infp側で種別9と `AFMT`/各メタデータキーの生成箇所を追う。
5. in_mp3/in_mp4の拡張情報APIと比較。
6. 必要に応じてWinamp上で実行時トレースし、MP3/M4Aサンプルに対する戻り値を比較。
7. 事実が揃ってから修正層と変更内容を決める。解析中は元DLLを変更しない。

## 更新ルール

各調査結果には、対象ファイル、Git blob SHA、調査方法、観測結果、解釈、確度、未確認点を付ける。推定を確認済みの事実として書き換えない。


## 追加の静的調査結果（2026-12-27）

- [x] 6 DLLのPEヘッダーを取得。すべてI386 / PE32。
- [x] `gen_tmsVU.dll` のエクスポートは `winampGetGeneralPurposePlugin`。文字列参照から `vis_tmsVU.dll` をロードするラッパー役と判断できる。
- [x] `vis_tmsVU.dll` のエクスポートは `winampVisGetHeader`。mp3infp APIを動的ロードする文字列を確認。
- [x] `vis_tmsVU_mp3infp.dll` のエクスポート一覧を取得。
- [x] `in_mp3.dll` と `in_mp4.dll` のWinamp拡張ファイル情報APIエクスポートを取得。
- [ ] `alac` 表示元の確定。mp3infp DLLの抽出ASCII文字列では見つからず、in_mp4.dllでは見つかった。これだけでは実行時の呼び出し元は確定しない。
- [ ] mp3infpのMP4 parserがALACサンプルエントリーをどう扱うか、関数内のコードを追跡。
- [ ] tmsVU本体で `AFMT` が取得・表示される箇所と、フォーマット表示文字列の生成箇所を逆アセンブルで特定。
