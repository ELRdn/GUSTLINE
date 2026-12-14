# 技術選定と開発手順

## 決定した構成

| 項目 | 選択と理由 |
|---|---|
| ゲーム本体 | Unity 6.5（6000.5.6f1）と C#。PC用プレイヤーまで同じ環境で作れ、技の数値を変えた反復検証がしやすい。C++ と Unreal Engine、Godot と C# も候補にした。既存の開発環境と制作速度を優先した。 |
| 描画 | URP 17.5。奥行きを使った背景、平行投影カメラ、立体の選手を組み合わせる。 |
| 3D制作 | Blender 5.1.1、Blender MCP、Python の bpy。FBXをメートル単位で取り込み、7つの可動部を試合状態から動かす。 |
| 入力・UI | Input System 1.20、uGUI 2.5。Windowsのシステムフォントを起動時に使用する。日本語の表示にはメイリオ、游ゴシック、MS ゴシックのいずれかを推奨。 |
| シミュレーション | 毎秒60回。足元のX・Y、速度、攻撃状態をC#で更新。描画フレーム数に依存しない。連続した長い処理落ちでは1フレームの追い付き処理を0.1秒までに制限する。 |
| バージョン管理 | Git でソース、Unity 設定、実行用素材を管理する。キャッシュ、ビルド結果、再生成できる Blender ファイルは除外する。 |

## ファイルをたどる

- `Assets/Port07.unity` は起動シーン。`Assets/Editor/GustBuild.cs` がシーン、シェーダー参照、ビルド対象を設定する。ステージとUIは実行時に生成する。
- `Assets/Gust/Session.cs` が入力を読み、メニューと試合を切り替える。1/60秒に満たない描画フレームでも短いボタン押下を保持する。
- `Assets/Gust/Core/Match.cs` が移動・時間・勝敗、`Combat.cs` が技と命中、`Computer.cs` がCPU判断を担当する。入力と状態を同じ順に渡すことで巻き戻し用の複製を検証できる。浮動小数点を使うので、異なる機種間での完全な一致は未確認。
- `World.cs` がモデル、ライティング、カメラ、関節を制御する。`Display.cs` と `Band.cs` が表示、`Feedback.cs` が演出、`Sound/Score.cs` が音源生成を担当する。
- `Art/fighters.py`、`Art/skyport.py`、`Art/garden.py` が制作元。`Assets/Resources/Models` の4個のFBXと `Assets/Resources/Caldera/Cataracts.png` が実行用素材。試合中にBlenderやネットワーク接続は不要。[ステージの編集方法](port07/README.md)

## Unityで開く

Unity Hubでこのリポジトリの直下を追加し、Unity 6000.5.6f1 で開く。初回はインポートを待つ。`Assets/Port07.unity` を開いて再生する。ビルドには Windows Standalone の Mono が必要。メニューの **Gustline → Build Windows** は起動シーンを作り直すので、手作業のシーン変更は別の名前で保存する。

アップデート前のURPテンプレートに含まれるInput System 1.12では廃止済みのエディターAPIでコンパイルに失敗する。対象エディター同梱の1.20を使用している。解決したパッケージは `Packages/packages-lock.json` に記録される。

## モデルの再生成

Blender MCP 経由で次のPythonを実行する。出力先にある同名FBXを上書きする。作業フォルダを移した場合は root を変更する。

```python
import runpy
root = "D:/Projects/GUSTLINE"  # クローン先に合わせて変更
out = root + "/Assets/Resources/Models"
runpy.run_path(root + "/Art/fighters.py")["export_fighters"](out)
runpy.run_path(root + "/Art/skyport.py")["export_port"](out)
```

ゲーム内ではマテリアル名末尾の6桁を色として読む。ピボット名を変更するときは World.cs も更新する。ステージの見た目と足場判定は独立しているため、長さや高さの変更時は Match.cs と対戦テストを合わせて見直す。
