# Binary inventory

対象ブランチ: `feature/mp3infp-compat-m4a`

以下のSHA-1はGit blob SHA（GitHub tree APIで確認）です。ファイル内容の暗号学的チェックサムとしてのSHA-256とは異なります。

| ファイル | サイズ | Git blob SHA | 調査上の位置づけ |
|---|---:|---|---|
| `gen_tmsVU.dll` | 131,072 bytes | `5d43163e9ec62c1489870232f065f6d5478440cb` | tmsVU関連DLL。機能・依存関係の詳細解析は未完了 |
| `vis_tmsVU.dll` | 233,472 bytes | `33986b64a5620cb6ff991f2357db10cf8e808de8` | 可視化プラグイン本体。mp3infp連携とパッチ対象 |
| `vis_tmsVU_mp3infp.dll` | 839,680 bytes | `543743b102f83e6aca2c2a0ba0afd7826052724e` | tmsVUが動的ロードするタグ情報ヘルパー |
| `vis_tmsVU_mp4Patch_ver.0.0.00001.dll` | 233,472 bytes | `e83406b98e31306ec254f920bb73317d0486faee` | 本体に対する既存バイナリパッチ |
| `in_mp3.dll` | 204,584 bytes | `8c3df671e578a8adefe8da1c2d862e5b19d45867` | Winamp MP3入力プラグイン。比較・参照対象 |
| `in_mp4.dll` | 71,464 bytes | `2c647027d55352652332a1d4ea0bd77aea396b72` | Winamp MP4入力プラグイン。比較・参照対象 |

関連資料:

- `vis_tmsVU.txt`: 12,423 bytes、Git blob SHA `67bdbe6eb707ce541ee67a4e11913cf205579587`
- `vis_tmsVU_rc.lzh`: 575 bytes、Git blob SHA `1f49e5fad5bbea924a063f3961790e6e5cca237e`

## 説明書から確認できる履歴

`vis_tmsVU.txt` のヘッダーは Ver.0.46i (2007/06/04)。

説明書の履歴・追記には、以下が記載されている。

- Ver.0.40 (2002/03/29): タグ表示に mp3infp を利用する方式へ変更。MP3 ID3v2対応、およびMP3以外の WAV/WMA/OggVorbis/VQF への対応が記載されている。
- Ver.0.42 (2003/01/18): Monkey's Audio (.ape) 対応、mp3infp.dll同梱について記載。
- 2005/11/22追記: `vis_tmsVU_mp3infp.dll` はtmsVUにAPIを提供する目的でpluginsフォルダへコピーされ、tmsVUが必要時にロードする。同梱によりmp3infp未インストール環境でも動作する意図が記載されている。
- 2005/11/23追記: ファイル名を `vis_tmsVU_mp3infp.dll` に変更した旨が記載されている。

## 解析範囲のステータス

| DLL | 現時点で確認したこと | 未完了 |
|---|---|---|
| `vis_tmsVU.dll` | mp3infp API名、動的ロード先、既存パッチとの差分 | 関数単位の完全な制御フロー、全表示項目の出所 |
| `vis_tmsVU_mp3infp.dll` | MP4/M4A関連文字列、種別コード9の存在を示す解析 | コード9の全処理、各タグ/形式値の生成箇所 |
| `vis_tmsVU_mp4Patch...` | 本体との差分8 bytes | パッチ適用後の全分岐・副作用 |
| `gen_tmsVU.dll` | ファイルの存在・サイズ・blob SHA | PE構造、インポート、エクスポート、文字列、役割 |
| `in_mp3.dll` | ファイルの存在・サイズ・blob SHA | MP3形式情報取得APIの詳細比較 |
| `in_mp4.dll` | `winampGetExtendedFileInfoW`、`formatinformation` の存在 | ALAC実ファイルに対する返却文字列、tmsVUからの呼び出し有無 |

**注意:** 「DLL一式の完全解析」はまだ完了していない。この表は作業の進捗を明示するためのもの。
