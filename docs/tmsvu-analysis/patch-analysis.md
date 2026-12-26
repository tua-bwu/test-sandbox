# Existing M4A compatibility patch

## 対象

- Original: `vis_tmsVU.dll`
- Patched: `vis_tmsVU_mp4Patch_ver.0.0.00001.dll`
- 両ファイルのサイズ: 233,472 bytes
- Git blob SHA (original): `33986b64a5620cb6ff991f2357db10cf8e808de8`
- Git blob SHA (patched): `e83406b98e31306ec254f920bb73317d0486faee`

## 既知のバイナリ差分

比較結果は次の8バイトのみ。

| Offset | Original | Patch |
|---:|---:|---:|
| 0xDB47 | C7 | 83 |
| 0xDB48 | 44 | F8 |
| 0xDB49 | 24 | 08 |
| 0xDB4A | 10 | 75 |
| 0xDB4B | 00 | 01 |
| 0xDB4C | 00 | 48 |
| 0xDB4D | 00 | 90 |
| 0xDB4E | 00 | 90 |

## 既知の制御フロー解釈

既知の逆アセンブル確認では、mp3infpの `mp3infp_GetType` 戻り値を正規化した後、8分岐の種別処理へ送るコードに関係する。

パッチは、元の戻り値が9となるケースを既存の分岐番号7として扱うための補正を行う。従って、パッチ自体がMP4/ALACのatom解析機能を新規実装したわけではなく、mp3infp側が返す種別コードをtmsVU側が受け入れるための互換修正と考えられる。

## 確度と未確認点

- **確認済み**: 既知の比較では8バイト差。両DLLは同サイズ。mp3infp_GetTypeの戻り値を使う分岐処理に関係する。
- **強い推定**: 種別コード9を既存の種別処理へマッピングするためのパッチ。
- **未確認**: 全呼び出し元/呼び出し先、全レジスタ状態、分岐7の後続処理、他の入力形式への副作用、Winamp 5.9.2上での全ケースの動作。

この記録は、既知の差分と前段の逆アセンブル所見に基づく。新たな完全な逆アセンブル結果が得られた場合は更新する。


## 2026-12-27 逆アセンブル再確認による補足

未パッチDLLの該当命令列（file offset/RVA `0xDB42` 付近）を逆アセンブルで確認した。

- `0xDB42`: 関数ポインタ経由で `mp3infp_GetType()` を呼ぶ。
- `0xDB46`: `dec eax`。
- `0xDB47`: 元は `mov dword ptr [esp+10h],0`。
- `0xDB4F`: `cmp eax,7`。
- `0xDB58`: 8エントリのjump tableへ間接ジャンプ。

既知パッチは `0xDB47`～`0xDB4E` を次の命令列に置き換える。

```asm
cmp eax, 8
jne short next
dec eax
nop
nop
```

先行する `dec eax` と合わせると、元の `mp3infp_GetType()` 戻り値9は、jump tableに入る前にindex7へ補正される。戻り値1～8は通常どおり0～7となる。

重要な注意：この置換は元の `[esp+10h]` のゼロ初期化命令も置き換えている。`[esp+10h]` は後続コードで `mp3infp_GetValue` の出力ポインタ格納先として使われているように見えるため、パッチ適用時に初期化が失われても問題ない理由（呼び出し前に必ず書き込まれるか、別の初期化があるか）を別途確認する必要がある。パッチの目的である種別9の補正だけでなく、この副作用の検証も必要。

未パッチDLLのjump tableは8エントリで、index0はMP3分岐、index1はWAV分岐、index3はVQF、index4はWMA、index6はOGG、index7は既存の共通項目取得分岐。index2/index5は共通の範囲外/未対応処理へ流れる。既知の種別定義に照らすとAVI=3のindex2は別途解析が必要。index7が既存形式（APE種別8）とMP4種別9の両方を受け入れる設計であることは、既存パッチと整合するが、index7の全項目対応は引き続き確認対象。
