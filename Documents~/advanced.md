# 上級者向けトピック

応用的な使い方、トラブルシューティング、FAQ を説明します。

## 目次

- [タイルスナップ](#タイルスナップ)
- [複数ストロークの境界線](#複数ストロークの境界線)
- [画像を路面の下地に使う](#画像を路面の下地に使う)
- [トラブルシューティング](#トラブルシューティング)
- [FAQ](#faq)

---

## タイルスナップ

破線 (Dashed) の周期と、下地の画像の `Image Size V (m)` がタイル長を整数等分していないと、タイル境界で模様が途切れます。

整合していない状態では、該当する項目の下に黄色の HelpBox と補正用のボタンが表示されます。整数回繰り返した長さとタイル長の差が 1 mm 以下であれば、整合しているものとして扱われます。

| 対象 | ボタン | 補正の内容 |
|---|---|---|
| Boundary Lines > LineStyle (Dashed) | **Snap & center pattern** | 周期 (Dash Length + Dash Gap) がタイル長を整数等分するよう Dash Gap を補正し、Dash Offset を Dash Gap の半分に設定 |
| Surface > Image Layout | **Snap image size** | Image Size V を、タイル長を整数等分する最も近い値に補正。画像の縦横比を保つため、Image Size U も同じ比率で補正 |

Wear Mask の `Mask Tile Length (m)` には、補正用のボタンがありません。タイル長を整数等分しない値の場合は、プレビューまたは生成の実行時に警告が表示されます。

---

## 複数ストロークの境界線

各 Boundary Line は複数のストローク (個別の線) で構成可能です。中央二重線などはこの方式で作成します。

操作手順:

1. 対象の境界線 Foldout を展開
2. **+ Add Stroke** ボタンで追加
3. 追加されたストロークの `Type`、`Color`、`Width (m)` などを編集
4. 隣接ストローク間の **Spacing (m)** (中心-中心間隔) を調整

Spacing は線の中心間の距離です。線と線の隙間は、Spacing から 2 本の線の幅の平均を引いた値になります。追加直後の Spacing は 0.30 m です。

代表的な構成例:

| 構成                     | ストローク                        | Spacing   |
| ------------------------ | --------------------------------- | --------- |
| 通常の単線               | 1 本                              | —         |
| 中央二重線 (黄実線 × 2)  | 2 本 (両方 Solid Yellow)          | 約 0.30 m |
| 二重線 (白実線 + 黄実線) | 2 本 (Solid White + Solid Yellow) | 約 0.30 m |

いずれも線の幅が 0.15 m の場合の値で、線と線の隙間は 0.15 m になります。

---

## 画像を路面の下地に使う

写真などの画像を、路面の色・高さ・Smoothness・AO に使用できます。アスファルトや土のような、不規則な模様の路面を写した画像を想定しています。

### 画像の準備

- 対応形式は PNG、JPEG、TGA です。画像はプロジェクト内 (`Assets/` 配下など) に取り込みます。
- 元の画像ファイルが直接読み込まれます。Unity の Import Settings (Max Size、sRGB、圧縮など) は生成結果に影響しません。
- 画像は全体が使用されます。一部の範囲だけを使う場合は、事前にペイントツールなどで切り抜いてください。
- 色・高さ・Smoothness・AO に別々の画像を指定する場合は、同じ範囲を写した画像を使用します。

### 設定手順

1. **Surface > Color** の `Source` を `Image` に変更し、`Image` に色の画像を指定します
2. **Surface > Height** の `Source` を選択し、`Range (mm)` で凹凸の高低差を調整します
   - `Luminance`: 色の画像の明るさから高さを推定します
   - `Image`: 高さの画像 (Height map) を指定します
3. Smoothness や AO の画像がある場合は、それぞれの `Source` を `Image` に変更して画像を指定します。Roughness の画像は、Smoothness に指定して `Invert` を ON にします
4. **Image Layout** の `Image Size U (m)` と `Image Size V (m)` に、画像 1 枚が路面上で占める実寸を入力します
5. `Image Size V (m)` の下に警告が表示された場合は、**Snap image size** を押下します
6. **Refresh Preview** で結果を確認し、**Generate Textures + Material** で生成します

Color の `Source` を `Image` に変更しても、Height の `Source` は自動では変わりません。`Noise` のままの場合、法線マップの凹凸は画像の模様と対応しません。

### 継ぎ目の除去 (Seam Blend)

`Seam Blend U` / `Seam Blend V` が ON の場合、画像の端の帯を反対側の端へ重ねて、繰り返したときの継ぎ目を取り除きます。

- 加工後の画像は、重ねた帯の分だけ短くなります。`Image Size` には加工後の寸法を入力します。たとえば、2.0 m 四方を写した画像を `Seam Overlap` 0.15 で使用する場合、`Image Size` は 2.0 × (1 − 0.15) = 1.7 m です。
- 継ぎ目のない (タイリング可能な) 画像では、`Seam Blend U` と `Seam Blend V` を OFF にします。
- 画像を道路の全幅に 1 回だけ割り当てる場合は、`Seam Blend U` を OFF にし、`Image Size U (m)` に道路の全幅 (ウィンドウ上部の `Total width`) を入力します。この設定で **Snap image size** を押下すると、`Image Size U (m)` も変更されます。全幅に合わせた値を保つ場合は、ボタンを使用せず、`Image Size V (m)` にタイル長を整数等分する値を入力してください。

### 明るさのむらの補正 (Flatten)

写真の照明の偏りで、片側だけが明るいなどの緩やかな明暗差が画像にあると、繰り返したときに周期的な模様として目立ちます。`Flatten Strength` を上げると、この明暗差が取り除かれます。`Flatten Radius` は取り除く明暗差の大きさで、値を小さくするほど細かい明暗差まで取り除かれます。

---

## トラブルシューティング

### Q. Generate ボタンを押下しても出力されない

`Output Folder` が空の場合、出力先は `Assets` 直下となります。想定した場所に出力されていない場合は、`Output Folder` と `Name Prefix` の設定を確認してください。保存済みのプリセットを `Preset Asset` に指定していない場合 (`(Unsaved Preset)` と表示されている場合) でも、一時設定で生成可能です。設定を保存する場合は **Save Current as New Preset** を使用してください。

「Generation failed.」と表示された場合は、Generate ボタンの下に表示されるエラーを確認してください。主なエラーは [エラーと警告のメッセージ](#エラーと警告のメッセージ) にまとめています。

### Q. 「Output folder must be inside the project」と表示される

`Output Folder` がプロジェクト外を指しています。`Assets/...` または `Packages/...` で始まるパスに変更してください。

### Q. 上書き確認ダイアログが毎回出る

同じ `Output Folder` × `Name Prefix` の組み合わせで再生成すると、毎回確認ダイアログが表示されます。バリエーションを生成する場合は、`Name Prefix` を変更するか、`Output Folder` を分けてください。

### Q. 生成された Material のテクスチャが Pink (マゼンタ) になる

レンダーパイプラインと Material のシェーダが一致していません。`Output > Pipeline` を `AutoDetect` または手動で正しいパイプラインに設定し、再生成してください。

### Q. 破線がタイル境界で切れている

該当するストロークの **Snap & center pattern** ボタンを押下してください。または、`Tile Length` を周期 (Dash Length + Dash Gap) の整数倍に手動で調整してください。

### Q. 下地の画像がタイル境界で切れている

**Surface > Image Layout** の **Snap image size** ボタンを押下してください。または、`Image Size V (m)` をタイル長を整数等分する値に手動で調整してください。

### Q. 下地の画像の継ぎ目が見える

`Seam Blend U` / `Seam Blend V` が OFF の場合は ON にしてください。画像の明るさの偏りが繰り返しの模様として見える場合は、`Flatten Strength` を上げてください。

### Q. プレビュー画像が更新されない

フッターの **Refresh Preview** ボタンを押下してください。

### エラーと警告のメッセージ

Generate ボタンの下に表示される主なメッセージと対処です。設定の項目に関するメッセージの先頭には、対象の項目の場所が付きます (例: `lines[1].strokes[0]`)。

| メッセージ | 原因と対処 |
|---|---|
| `roadtex is provided only for the Windows editor` | Windows 以外の Unity Editor で実行しています。テクスチャの生成は Windows 版の Unity Editor でのみ可能です |
| `no image is selected` | `Source` が `Image` の項目に画像が指定されていません。画像を指定するか、`Source` を変更してください |
| `texture "..." is not saved as a file` | プロジェクト内にファイルとして保存されていないテクスチャが指定されています。PNG、JPEG、TGA のファイルを指定してください |
| `... unsupported image format ...` | 対応していない形式の画像です。PNG、JPEG、TGA (カラーマップ形式を除く) に変換してください |
| `the road area (road width x tile length) must be at most 2000 square meters ...` | 道路の全幅 × Tile Length が 2000 m² を超えています。`Tile Length` を短くしてください |
| `"luminance" requires color.source to be "image"` | Height の `Source` が `Luminance` で、Color の `Source` が `Image` ではありません。Color の `Source` を `Image` にするか、Height の `Source` を変更してください |
| `line type ... is not available; select another type` | 以前のバージョンで Diamond を選択していたストロークです。`Type` を選び直してください |
| `dash period ... does not divide the tile length ...` (警告) | 破線の周期がタイル長を整数等分していません。**Snap & center pattern** を押下してください |
| `image length ... does not divide the tile length ...` (警告) | `Image Size V (m)` がタイル長を整数等分していません。**Snap image size** を押下してください |
| `wear mask length ... does not divide the tile length ...` (警告) | Wear Mask の `Mask Tile Length (m)` がタイル長を整数等分していません。値を調整してください |
| `stroke width ... is ... px, less than 2 px` (警告) | 線の幅が出力の 2 画素に満たない状態です。`Width (px)` を上げるか、線の幅を広げてください |
| `gap of ... is ... px, less than 2 px` (警告) | 隣り合うストロークの隙間が出力の 2 画素に満たない状態です。`Width (px)` を上げるか、Spacing を広げてください |

---

## FAQ

### Q. URP / Built-in 以外のレンダーパイプラインに対応していますか?

現時点では Built-in と URP のみサポートしています。HDRP は未対応です (テクスチャ自体は標準 PNG なので、HDRP 用 Material を手動で構成すれば利用は可能)。

### Q. Windows 以外の Unity Editor で使えますか?

現時点では Windows 版の Unity Editor のみサポートしています。テクスチャの生成に使用するコマンドラインツール `roadtex` が、Windows 版のみのためです。

### Q. 同じ設定から確実に同じテクスチャを生成したい

`Output > Seed` を固定してください。同じシードなら決定的に同じテクスチャが生成されます。

### Q. 生成サイズはどこまで上げられますか?

`Width (px)` と `Height (px)` で、それぞれ 4096 まで指定可能です。

### Q. 既存の `RoadConfigAsset` から派生プリセットを作りたい

元の Preset Asset を読み込んだ状態で **Save Current as New Preset** を選択すると、現在のパラメータが新しいアセットとして保存されます。

### Q. テクスチャはタイリング可能ですか?

V 軸方向 (進行方向) にシームレスにタイリング可能です。U 軸方向は道路の全幅に対応するため、繰り返しません。
