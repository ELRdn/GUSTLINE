# PORT 07「天環の水門」｜GUSTLINE 0.1.1

2026年12月12日。石の競技場を、真鍮の動力環を抱えた水門として作り直した。床下は石板、梁、取り付け金具、岩盤と結晶を重ねている。上段も同じ材質と縁取りに揃えた。走路の端が埋もれないように植生は手前と背面に分けた。

## 画面とファイル

| 見たいもの | ファイル |
|---|---|
| ゲームの対戦カメラ | [ステージ単体](stage.png) ／ [両選手と表示込み](match.png) ／ [命中時](hit.png) ／ [タイトル](home.png) |
| Blender Cycles | 下記のコマンドで正面と斜め上からの画像を生成 |
| 編集用モデル | 同じコマンドで `Art/Port07.blend` を生成 |
| 実行 | [Unity で開く・Windows 版をビルドする](../architecture.md) |

![Unityの対戦カメラから見た天環の水門](stage.png)

## 編集するとき

[skyport.py](../../Art/skyport.py) と [garden.py](../../Art/garden.py) は Blender 5.1.1 で使用。Blender MCP で書き出し、別のバックグラウンドプロセスで編集用ファイルとレンダーを作成した。保存済みの .blend はゲーム用メッシュ11グループ、33マテリアル、85,866三角形。背景板はこの集計に含まない。

- 主床は Paving、岩盤は Keel、支柱は Gantry、動力環は Orrery。Chains と Garden は独立している。
- 上段は Balcony_L と Balcony_R。タイトルで非表示にする処理はこの名前を使う。主床の幅14、上段の中心X座標は±3.7、幅3.2、判定の高さ3.1。10度のカメラで見た上面の高さを補正し、ジャンプ中の体を隠さないようモデルを奥へずらした。移動、ジャンプ、当たり判定は初版と同じ。
- 奥の WestRuin、EastSpring、Pennants の3グループは Horizon.fbx に出力する。それ以外の8グループは Port.fbx に出力する。背景板、カメラ、照明はFBXには含めない。
- [Caldera.shader](../../Assets/Gust/Caldera.shader) はマテリアル名の接頭辞で石、金属、葉、結晶、発光部、旗を区別する。色は名前末尾の6桁のRGBで指定する。旗の揺れ、発光の変化、表面の風化はUnityで描画する。[ContactShadow.shader](../../Assets/Gust/ContactShadow.shader) は足元の影を描く。
- 滝、峡谷、遠くの島は [背景画](../../Assets/Resources/Caldera/Cataracts.png)。組み込みの image_gen で生成し、.blend に同じ画像を埋め込んだ。Unityではカメラに合わせて背景板を移動する。遠景には独立した立体形状や流水シミュレーションはない。
- 制作元のコードを修正して下記を実行すると、同名FBXと .blend とレンダーが再生成される。手作業で変更した .blend は別名で保存してから再生成する。

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.1/blender.exe' --background --factory-startup --python-exit-code 1 --python Art/skyport.py -- --render-stage
```

## 検証

- Blenderで保存後に再読込し、メッシュ数、背景画像の埋め込みとカメラへの追従を確認した。Windows用サムネイルのキャッシュ作成に警告が出た。制作ファイルと両方のレンダーは出力済み。
- Unity 6000.5.6f1、URP、Windows x64。1920×1080で検証プレイヤーを実行し、操作表、移動、命中、ポーズ、決着、再戦、仮想パッド、CPU戦が合格した。画像は検証プレイヤーのカメラをRenderTextureに描画したもの。単体画像の撮影時は選手と画面表示を隠した。
- 通常版のビルド終了コード0、ビルドエラー0。自動検査用の起動メソッドは通常版に含めていない。ZIPは43,948,711バイト。読み戻した179ファイルすべてが収録元と一致した。実機パッドでの対戦と低性能GPUのフレームレートは未評価。
- ZIPのSHA-256は `31056e4b56c4abbc8c08c7a9b1c0b1df01ce0c659e6c4d980946481e60502984`。

## 遠景の生成プロンプト

Generate one original, exceptionally polished wide 16:9 3D fantasy game ENVIRONMENT matte painting. This is only a distant panoramic skybox background, empty of all gameplay objects, for an arena to be composited separately. Full bleed edge-to-edge. Extremely wide level shot looking horizontally out OVER THE ABYSS, a little downward, within a vast circular blue canyon. Midday turquoise sky spilling light into a gigantic chasm surrounded by terraced horseshoe waterfalls pouring into brilliant silvery mist miles below, monumental dark desaturated blue slate cliffs crowned with vivid grassy terraces, one or two graceful old white stone viaducts leading to slender elegant ruined classical watchtowers, mountains faint in atmospheric haze. A tiny distant levitating tapered island with sunlit ivory towers on it at the far upper left, and two very small very distant pieces of levitating land far to the right. Against rich blue sky at the top, soft sculpted cumulus banks with golden sunlit edges on both sides. The horizon running through around 46% image height. Sun offscreen high left, warm light, sparkly silvery water, deep cyan reflected shadows and atmospheric perspective. The CENTER 55 percent of frame, where the action will be, must be airy, soft, empty sky and pale blue distant hazy mountains/water, visually very quiet. All the detailed architecture and islands are TINY or distant and off to far sides. Cascade sheets of falling water at the bottom and outer margins. Richly art directed, sophisticated stylized realism like a high-end Japanese action RPG pre-rendered environment plate, refined, beautiful colors, layered depth, intricate delicate architectural detail. Naturalistic textures and spectacular lighting. Absolutely NO foreground, NO central island, NO land in center, NO fighting stage or platform, NO foreground rocks or trees or floor at bottom, no characters, no HUD, no text or letters, no logos, no framing borders or black bars. The very bottom is exclusively far-off milky blue abyss, waterfall mist. Landscape, widescreen 16:9.
