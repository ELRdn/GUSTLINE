# M1 検証記録（0.1.0）

以下は初版の記録。ステージ更新後の確認結果は [0.1.1 天環の水門](port07/README.md) を参照。

2026年12月12日。Windows x64、Unity 6000.5.6f1、URP 17.5、Blender 5.1.1。検証プレイヤーは Direct3D 11、Radeon RX 9070 XT で実行した。

## 結果

| 検査 | 結果 |
|---|---|
| 対戦処理 | 15組中15組合格。時間切れ、相打ち、場外からの復帰、入力猶予、状態複製後900フレームの一致を含む |
| CPU同士の固定入力試験 | 最終版で3,149ティック（約52.5秒）、命中43回、KITEが残機1で勝利。勝率の推定には使えない |
| BlenderからUnityへの取り込み | KITE、MICA、Port、Horizon の4つのFBXを読み込み。キャラクターの高さは耳込みで約2.20と2.48、各7個の可動部。主床の幅14 |
| Windows上の入力試験 | 仮想キーボードによる操作表、2人対戦、停止中のティック不変、再開、移動、命中、勝敗、再戦、タイトル復帰、CPU戦での選手交代を確認 |
| ゲームパッド | Input Systemの仮想パッドを1台追加し、対人戦で2Pだけがジャンプすることを確認 |
| 画面 | 検証版で1280×720と1600×900を確認。最終検査は1280×720。非表示の検査ではカメラからRenderTextureへ直接描画し、空の画像を失敗にする |
| サウンド | 14種×2種類の効果音と1曲を生成。検証版でリスナーと再生用ソースを確認。実際の音量バランスは未評価 |
| 通常版 | エディターの終了コード0、BuildReport のエラー数0。実行ファイル667,648バイト。通常版DLLに自動検証の起動メソッドが含まれないことを確認 |
| ZIP | 41,645,132バイト。遊び方を含む179ファイルを読み戻し、収録元とバイト単位で一致。Unityが生成した配布不要のデバッグ情報を除外 |

ZIPのSHA-256は `d2da0ab948597463a5cf71028839a7be1705ae6a3310fd598f31a75663fa4e77`。

## 確認した画面

[タイトル](screens/home.png) ／ [操作表](screens/help.png) ／ [対戦開始](screens/match.png) ／ [命中](screens/hit.png) ／ [ポーズ](screens/pause.png) ／ [決着](screens/win.png) ／ [CPU戦](screens/cpu.png)

最初の画面では上の足場が耳を隠し、密着時は2人の頭が重なった。上段を高さ2.4から3.1へ移動し、地上での距離を確保した。両者のジャンプとMICAの強攻撃が上段に届くことも確認した。結果表示には濃色の帯を加えた。

画面の自己評価は5段階。初回から修正後の順に、配色4→4、統一感3→4、照明3→3、輪郭2→4、UI 3→4、命中表現3→4。プレイヤーによる満足度を表す数値ではない。

## 再検証

対戦処理は [Tests/Simulation](../Tests/Simulation/README.md) に手順とフレーム表がある。PCの標準パスに.NET SDKがない場合は、Unity同梱のSDKでも実行できる。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.5.6f1\Editor'
& "$editor\Data\DotNetSdk\dotnet.exe" run --project Tests/Simulation/Simulation.csproj -c Release
```

プレイヤー検査は、Unityでこのプロジェクトを閉じてからプロジェクト直下で実行する。起動シーンを生成し直し、検査専用ファイルは Build/QA 以下に書き出す。

```powershell
$root = (Get-Location).Path
$build = Start-Process -FilePath "$editor\Unity.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList "-batchmode -force-d3d11 -quit -projectPath `"$root`" -executeMethod GustBuild.TestPlayer -logFile `"$root\Logs\qa.log`""
if ($build.ExitCode -ne 0) { throw 'QA build failed' }
$player = Start-Process -FilePath "$root\Build\QA\Gustline.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList "-batchmode -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$root\Logs\play.log`""
if ($player.ExitCode -ne 0 -or !(Select-String -Path Logs/play.log -Pattern 'GUST_QA PASS' -Quiet)) { throw 'QA failed' }
```

通常版は [開発手順](architecture.md) を参照。初回はライセンス切れで停止し、Unity Hubでの更新後に成功した。通常版のログには認証クライアントへの最初の接続とトークン更新の警告が残る。ライセンス権利の照合とビルドは成功した。

## 残る確認

自動試験は検証用Windowsプレイヤーで実施。場外による決着までは試験内で対戦処理を早送りした。通常版での人間同士の通しプレイ、物理パッド、キーボード同時押し制限、体感遅延、再戦意欲は未確認。オンライン対戦、公開、アカウント連携は今回の範囲外。
