# PE static inspection

解析対象はブランチ `feature/mp3infp-compat-m4a` の6 DLL。GitHubからBase64で取得し、PEヘッダー、セクション、インポート/エクスポート、ASCII文字列を静的に抽出した。

## 共通事項

- Machine: `0x014c` = I386
- Optional Header: PE32（32bit）
- Sections: `.text`, `.rdata`, `.data`, `.rsrc`, `.reloc`
- すべて32bit DLLである。

## `gen_tmsVU.dll`

- Export: `winampGetGeneralPurposePlugin`
- Imports: KERNEL32, USER32, GDI32, WINSPOOL.DRV, ADVAPI32, COMCTL32
- Strings: `gen_tms.dll`, `vis_tmsVU.dll`, `plugins\\vis_tmsVU.dll`, `winampVisGetHeader`, `winamp.ini`
- 解釈: Winamp General Purpose Pluginとして登録され、可視化プラグイン `vis_tmsVU.dll` をロードするラッパー/起動役と整合する。

## `vis_tmsVU.dll`

- Export: `winampVisGetHeader`
- Imports: KERNEL32, USER32, GDI32, comdlg32, WINSPOOL.DRV, ADVAPI32, SHELL32, COMCTL32
- Strings: `mp3infp_Load`, `mp3infp_GetValue`, `mp3infp_GetType`, `mp3infp_GetVer`, `mp3infp_mp3_GetTagType`, `.\plugins\vis_tmsVU_mp3infp.dll`, `AFMT`, `TIME`, `INAM`, `IART`, `IPRD`
- mp3infp DLLは通常のPE import tableには現れず、`LoadLibraryA` 等を通じた動的ロード方式と整合する。

## `vis_tmsVU_mp3infp.dll`

- Exports: `mp3infp_GetType`, `mp3infp_GetValue`, `mp3infp_GetVer`, `mp3infp_Load`, `mp3infp_Save`, `mp3infp_SetConf`, `mp3infp_SetValue`, `mp3infp_ViewProp`, `mp3infp_ViewPropEx`, MP3 tag create/delete API群。
- Imports: KERNEL32, USER32, GDI32, WINSPOOL.DRV, ADVAPI32, SHELL32, COMCTL32, ole32, OLEAUT32, WINMM, WS2_32, VERSION, MSACM32, MSVFW32.
- Strings: `mp3infp Ver.2.54`, `TENC`, `AFMT`, `TIME`, `.mp4`, `.m4v`, `.m4a`, `.3gp`, `.3g2`, `mp4_ColumnEnable`, `mp4_InfotipFormat`, `mp4_InfotipEnable`, `mp4_PropEnable`, `mp4a`, `mp4v`, `moov`関連エラー/プロパティ文字列、AAC profile名称。
- 形式表示テンプレート: `MPEG%s Layer%ld %ldKb/s %ldHz %s %dframes` およびVBR版。
- mp4/m4a処理の実装はあるが、抽出したASCII文字列に `alac` は見つからない。文字列不在は処理不在の証明ではない。

## `vis_tmsVU_mp4Patch_ver.0.0.00001.dll`

- Export: `winampVisGetHeader`
- Imports/主要文字列はオリジナル `vis_tmsVU.dll` と同系統。
- 本体とのバイナリ差分は [patch-analysis.md](patch-analysis.md) を参照。

## `in_mp3.dll`

- Exports: `winampGetExtendedFileInfoW`, `winampSetExtendedFileInfoW`, `winampWriteExtendedFileInfo`, extended read API群、Unified File Info API群。
- Imports: SHLWAPI, KERNEL32, USER32, GDI32, SHELL32, jnetlib, MSVC runtime。
- Strings: `formatinformation`, `encoder`, `TENC`, `TIME`, `MPEG-1/2 Audio Raw Reader`。
- MP3側の拡張ファイル情報APIとencoder関連項目を持つ。

## `in_mp4.dll`

- Exports: `winampGetExtendedFileInfoW`, `winampSetExtendedFileInfoW`, `winampWriteExtendedFileInfo`, extended read API群、Unified File Info API群。
- Imports: SHLWAPI, KERNEL32, USER32, `libmp4v2.dll`, MSVC runtime。
- Strings: `formatinformation`, `alac`, `MP4PrintAudioInfo`, `MP4GetTrackAudioMpeg4Type`, `MP4GetTrackESConfiguration`、MP4 metadata API群。
- MP4 metadata APIにはName/Artist/Writer/Comment/Tool/Year/Album/Track/Disk/Genre/Grouping/Tempo/AlbumArtist/FreeForm等がある。
- ALAC識別文字列があることは確認できるが、`formatinformation` がサンプルALACに返す具体的な値は未確認。

## ここから導けること・導けないこと

導けること:
- tmsVUはWinamp可視化プラグインであり、mp3infp DLLを動的ロードする。
- mp3infp DLLはMP4/M4A関連処理を含む。
- Winamp in_mp4.dllはALAC識別文字列とMP4情報APIを含む。
- in_mp3/in_mp4はともにWinamp拡張ファイル情報APIを提供する。

まだ導けないこと:
- tmsVUがin_mp4.dllのAPIを直接または間接的に使うか。
- 画面上の `alac` がどのDLL/関数から来たか。
- `formatinformation` の具体的な戻り値。
- MP4/ALACの表示修正をどのDLLで行うべきか。

これらは逆アセンブルの関数追跡または実行時トレースが必要。


## バージョン文字列の食い違い

- tmsVU本体 `vis_tmsVU.dll` の文字列には `mp3infp v2.27` がある。
- 同梱 `vis_tmsVU_mp3infp.dll` 自身の文字列には `mp3infp Ver.2.54` および `This file was made by mp3infp Ver.2.54` がある。

両者の表記は一致しない。tmsVU側の文字列が古い固定表示なのか、同梱DLLとの互換性表記なのか、実際のAPIバージョンなのかは未確認。DLL自身の表示文字列を根拠に実装バージョンを確定するのも避ける。APIの `mp3infp_GetVer` の戻り値を確認する必要がある。
