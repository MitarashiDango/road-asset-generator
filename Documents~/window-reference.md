# ウィンドウリファレンス

Road Asset Generator のエディタウィンドウに表示される全パラメータを、UI の構成順に解説します。

## 目次

- [Output](#output)
- [Shoulders (路側帯)](#shoulders-路側帯)
- [Lanes](#lanes)
  - [Tire Track Wear (タイヤ跡摩耗)](#tire-track-wear-タイヤ跡摩耗)
  - [Surface Tint (路面色)](#surface-tint-路面色)
- [Boundary Lines](#boundary-lines)
- [Surface (路面)](#surface-路面)
- [Weathering](#weathering)
- [フッター操作](#フッター操作)

各パラメータは「UI ラベル」「型・範囲・デフォルト」「概要」の順に記載します。

---

## Output

生成されるテクスチャ・マテリアルの出力設定です。

### Width (px) / Height (px)

- enum (512 / 1024 / 2048 / 4096) × 2, default 1024
- 出力テクスチャの幅と高さの画素数。幅は U 軸方向 (道路の全幅)、高さは V 軸方向 (タイル長) に対応します。
- 幅と高さには異なる値を指定できます (例: 全幅 16 m、タイル長 10 m の道路に 2048 × 1024)。

### Tile Length (m)

- float, ≥1.0, default 10.0
- V 軸方向に 1 タイルがカバーするメートル数。
- 道路の全幅 × Tile Length は 2000 m² 以下にします。超える場合は、生成時にエラーになります。

### Output Folder

- string, default `Assets/RoadTextures`
- 生成ファイルの出力先フォルダ。`Assets/` または `Packages/` 配下のみ選択可。右の `...` ボタンで OS のフォルダ選択ダイアログを開けます。

### Name Prefix

- string, default `road`
- 出力ファイル名のプレフィックス (例: `road_albedo.png`)。

### Seed

- int, default 42
- ノイズ生成の乱数シード。同じシードなら同じテクスチャが生成されます。

### Pipeline

- enum (AutoDetect / BuiltIn / URP), default AutoDetect
- マテリアル生成時のシェーダ選択。AutoDetect は現在のレンダーパイプライン設定から自動判別します。

### 生成トグル (Normal / MetalSmooth / AO / Material)

- bool × 4, default 全 true
- Normal、MetalSmooth、AO、Material の生成有無を切り替えます。Albedo は常に生成されます。

---

## Shoulders (路側帯)

道路両端の路側帯設定です。左右独立に設定可能です。

### Width (m) (Left / Right)

- float, ≥0.0, default 0.75
- 路側帯の幅 (メートル)。

### Color Tint (Left / Right)

- float, -0.3 〜 +0.3, default +0.04
- 路側帯の明度オフセット。正の値で明るく、負の値で暗くなります。

---

## Lanes

走行レーンの設定です。`+ Add Lane` ボタンで車線を追加可能です。境界線数は車線数 + 1 で自動管理されます。

各車線は以下の 3 ブロックに分かれます:

1. 基本設定 (Label / Width)
2. [Tire Track Wear (タイヤ跡摩耗)](#tire-track-wear-タイヤ跡摩耗)
3. [Surface Tint (路面色)](#surface-tint-路面色)

### Label

- string
- 車線の識別ラベル (表示用)。

### Width (m)

- float, ≥0.5, default 3.0
- 車線幅 (メートル)。

---

### Tire Track Wear (タイヤ跡摩耗)

レーンごとのタイヤ跡摩耗の追加調整。Weathering > Tire Track Wear (全体設定) に加算される。

#### Wear Boost

- float, 0.0 〜 1.0, default 0.0
- 全体タイヤ跡摩耗強度に加算されるレーン固有の値。実効強度は `clamp(全体値 + Wear Boost, 0, 1)`。
- 例: 全体 0.2 + レーン 0.3 → 実効 0.5。0.0 のままなら全体値のみ適用。

#### Override Appearance

- bool, default false
- ON の場合、このレーンだけタイヤ跡の見た目設定を Weathering の既定値から上書きする。

#### Track Width (m)

- float, min 0.05, default 1.08
- タイヤ跡 1 本の見た目上のおおよその幅。内部では `width / 6` をガウシアン sigma として扱う。

#### Track Spacing (m)

- float, min 0.0, default 1.70
- 左右タイヤ跡の中心間距離。

#### Track Color

- Color, default dark gray
- タイヤ跡のブレンド先色。

#### Track Opacity

- float (Slider), 0.0 〜 1.0, default 0.30
- タイヤ跡色へのブレンド強度。実際のブレンド量はタイヤ跡摩耗強度と掛け合わせられる。

---

### Surface Tint (路面色)

車線の路面色オーバーレイ (カーブ警戒の赤路面など)。

#### Enable

- bool, default false

#### Tint Color

- Color, default 暗赤色
- 車線にブレンドされる色。

#### Tint Strength

- float (Slider), 0.0 〜 1.0, default 0.7
- ブレンド強度。1.0 で完全に Tint Color に置換、0.0 で無効。

---

## Boundary Lines

車線の左右に配置される境界線。境界線数 = 車線数 + 1 を満たすよう自動管理されます。

### 各境界線の操作

| 操作 | 説明 |
|---|---|
| Foldout を展開 | 各 stroke の詳細を表示 |
| ▲ / ▼ ボタン | 境界線そのものの並べ替え (車線間の順序変更)。境界線数は車線数 + 1 で自動管理されるため削除ボタンはなし |
| `+ Add Stroke` | この境界線にストロークを追加 (中央二重線等) |
| ストロークの並べ替え・削除 | 各ストローク行の ▲ / ▼ / ✕ ボタンで操作 |

### Stroke 間の間隔 (spacingsMeters)

複数ストロークを持つ境界線では、隣接ストローク間の中心-中心間隔を `↕ Spacing (m)` で指定します。

- `+ Add Stroke` で追加したストロークとの間隔は 0.30 m で作成されます。幅 0.15 m の線 2 本の間に、0.15 m の隙間が空く値です。
- 間隔が 2 本の線の幅の平均より小さい場合、線が重なります。

### LineStyle (各ストロークの設定)

#### Type

- enum (None / Solid / Dashed), default Solid
  - **None**: 線を描画しない
  - **Solid**: 連続線
  - **Dashed**: 破線
- 以前のバージョンで Diamond を選択していたストロークは、生成時にエラーになります。Type を選び直してください。

#### Color

- Color, default 白

#### Width (m)

- float, ≥0.0, default 0.15
- 線の太さ (U 軸方向)。

#### Dash Length (m) / Dash Gap (m) (Type=Dashed のみ)

- **Dash Length**: 1 つの dash の長さ (default 5.0)
- **Dash Gap**: dash 間の gap (default 5.0)

#### Dash Offset (m) (Type=Dashed のみ)

- float, default 2.5
- タイル先頭 (V = 0) から dash の開始位置までの距離。

#### Snap & center pattern (Type=Dashed のみ)

- ボタン操作。破線の周期 (Dash Length + Dash Gap) がタイル長を整数等分しない場合に、警告とともに表示されます。
- Dash Gap をタイル長に合う値に補正し、Dash Offset を Dash Gap の半分に設定します。

#### Paint Height Factor

- float, ≥0.0, default 1.0
- 法線マップへの塗装高さ寄与の倍率。

#### Wear (劣化)

- `Override Weathering`: bool, default false。ON の場合、このストロークだけ Weathering の `Line Edge Wear` / `Line Fade` を上書きする。
- `Line Edge Wear`: float (Slider), 0.0 〜 1.0, default 0.15。ストローク単位の摩耗量。アルベド、法線、メタリック/スムースネスに同じ割合で反映される。
- `Line Fade`: float (Slider), 0.0 〜 1.0, default 0.08。ストローク単位の退色量。
- `Wear Mask`: Texture2D。白い部分ほど追加摩耗が強くなる画像。PNG、JPEG、TGA のファイルを指定する。画像の明るさ (輝度) がマスク値として使われる。
- マスク値は元の画像ファイルから直接読み取られる。テクスチャの Import Settings (sRGB、Max Size など) は反映されない。
- マスクの左右端は、ストロークの左右端に合わせて配置される。継ぎ目を取り除く加工は行われないため、V 軸方向に繰り返しても継ぎ目が出ない画像を用意する。
- `Mask Strength`: float (Slider), 0.0 〜 1.0, default 1.0。マスク由来の追加摩耗量。
- `Mask Tiling`: enum (`StretchAlongV` / `RepeatAlongV`), default `StretchAlongV`。V 軸方向に 1 タイルへ伸ばすか、指定長で繰り返すかを選ぶ。
- `Mask Tile Length (m)`: float, min 0.1, default 10.0。`RepeatAlongV` の繰り返し長。タイル長を整数等分する値にする。
- OFF の場合はグローバルな `Weathering > Line Edge Wear` / `Line Fade` が使用される。
- `Wear Mask` 指定時に `Override Weathering` が OFF の場合、グローバルな `Line Edge Wear` / `Line Fade` をベースの摩耗量として使い、その上にマスク摩耗を加算する。

---

## Surface (路面)

路面の下地の設定です。色 (Color)、高さ (Height)、Smoothness、AO のそれぞれについて、手続き生成と画像のどちらを使うかを `Source` で選びます。`Source` の値に対応する項目だけが表示されます。

画像を指定する項目に共通の仕様は次のとおりです。設定の手順は [上級者向けトピック](./advanced.md#画像を路面の下地に使う) を参照してください。

- 対応形式は PNG、JPEG、TGA です。プロジェクト内にファイルとして保存されているテクスチャを指定します。
- 元の画像ファイルが直接読み込まれます。テクスチャの Import Settings (sRGB、Max Size など) は反映されません。
- `Source` が `Image` の項目に画像が指定されていない場合、生成時にエラーになります。

### Color

#### Source

- enum (Procedural / Image), default Procedural
  - **Procedural**: Base Color に、高さに応じた濃淡と斑点を加えた色
  - **Image**: 画像の色

#### Base Color (Source=Procedural のみ)

- Color, default 暗灰色
- 路面のベースカラー。

#### Bright Specks (Source=Procedural のみ)

- float (Slider), 0.0 〜 0.05, default 0.015
- 明るい斑点の発生量。

#### Dark Specks (Source=Procedural のみ)

- float (Slider), 0.0 〜 0.05, default 0.008
- 暗い斑点の発生量。

#### Image (Source=Image のみ)

- Texture2D
- 色の画像。sRGB の色として読み込まれます。アルファチャンネルは使用されません。

#### Flatten Strength (Source=Image のみ)

- float (Slider), 0.0 〜 1.0, default 0.0
- 写真の照明の偏りによる緩やかな明暗差を取り除く強度。0.0 で無効。

#### Flatten Radius (Source=Image のみ)

- float (Slider), 0.01 〜 0.5, default 0.25
- 取り除く明暗差の大きさ。画像の辺に対する比率で指定します。値を小さくするほど、細かい明暗差まで取り除かれます。

### Height

路面の凹凸です。法線マップの元になります。

#### Source

- enum (Noise / Image / Luminance / None), default Noise
  - **Noise**: 手続き生成のノイズ
  - **Image**: 高さの画像
  - **Luminance**: Color の画像の明るさから推定。Color の Source が Image の場合のみ使用できます
  - **None**: 平坦。Color の Source が Procedural の場合、色の濃淡も付きません
- Color の Source を変更しても、Height の Source は自動では変わりません。

#### Noise Style (Source=Noise のみ)

- enum (Smooth / Standard / Aggregate / Coarse / Worn / Concrete), default Standard
- ノイズプロファイルのプリセット。

#### Noise Intensity (Source=Noise のみ)

- float (Slider), 0.0 〜 2.0, default 1.0
- ノイズの全体強度。

#### Image / Channel / Invert (Source=Image のみ)

- **Image**: Texture2D。高さの画像
- **Channel**: enum (Luminance / R / G / B / A), default Luminance。高さとして使用するチャンネル
- **Invert**: bool, default false。ON の場合、値を反転します。黒い部分が高くなります

#### Range (mm) (Source=Image / Luminance)

- float, ≥0.0, default 2.0
- 高低差 (ミリメートル)。Image では画像の黒から白までの高低差、Luminance では最も暗い部分から最も明るい部分までの高低差です。

#### Invert (Source=Luminance のみ)

- bool, default false
- ON の場合、暗い部分が高くなります。

### Smoothness

路面の滑らかさです。0 が粗い面、1 が滑らかな面です。

#### Source

- enum (Procedural / Image), default Procedural
  - **Procedural**: 一定の値に弱いノイズを加えた値
  - **Image**: 画像の値

#### Image / Channel / Invert (Source=Image のみ)

- **Image**: Texture2D。Smoothness の画像
- **Channel**: enum (Luminance / R / G / B / A), default Luminance。使用するチャンネル
- **Invert**: bool, default false。ON の場合、値を反転します。Roughness の画像を使う場合は ON にします

### AO

Ambient Occlusion です。白が遮蔽なし、黒が完全な遮蔽です。

#### Source

- enum (Procedural / Image), default Procedural
  - **Procedural**: 一定の値に弱いノイズを加えた値
  - **Image**: 画像の値

#### Image / Channel / Invert (Source=Image のみ)

- **Image**: Texture2D。AO の画像
- **Channel**: enum (Luminance / R / G / B / A), default Luminance。使用するチャンネル
- **Invert**: bool, default false。ON の場合、値を反転します

### Image Layout

画像の配置の設定です。いずれかの Source が Image の場合に表示されます。設定はすべての画像で共有されます。

#### Image Size U (m) / Image Size V (m)

- float, 0 より大きい値, default 2.0
- 画像 1 枚が路面上で占める実寸。U は幅方向、V は進行方向です。Seam Blend が ON の方向は、継ぎ目を取り除いた後の寸法を指定します。
- 画像は道路の左端とタイル先頭を起点に、実寸を保ったまま U 軸方向と V 軸方向へ並べられます。
- 生成されるテクスチャは U 軸方向に繰り返して使用しないため、Image Size U が道路の全幅を整数等分している必要はありません。整数等分していない場合、道路の右端では画像が途中で切れます。
- Image Size V は、タイル長を整数等分する値にします。整数等分しない場合は、警告と **Snap image size** ボタンが表示されます。

#### Snap image size

- ボタン操作。Image Size V を、タイル長を整数等分する最も近い値に補正します。画像の縦横比を保つため、Image Size U も同じ比率で補正されます。

#### Seam Blend U / Seam Blend V

- bool × 2, default true
- 画像の端の帯を反対側の端へ重ねて、繰り返したときの継ぎ目を取り除きます。U は幅方向、V は進行方向の継ぎ目が対象です。加工後の画像は、重ねた帯の分だけ短くなります。
- 継ぎ目のない画像では、両方を OFF にします。道路全幅に 1 回だけ割り当てる画像では、Seam Blend U を OFF にします。

#### Seam Overlap

- float (Slider), 0.01 〜 0.5, default 0.15
- 重ね合わせる帯の幅。画像の辺に対する比率で指定します。

---

## Weathering

経年劣化・摩耗の表現です。

### Line Edge Wear

- float (Slider), 0.0 〜 1.0, default 0.15
- 路面標示の摩耗量。アルベドでは塗装色を下地色へ寄せ、法線では塗装の高さを弱め、Smoothness は下地の値へ近づけます。1.0 で完全摩耗。

### Line Fade

- float (Slider), 0.0 〜 1.0, default 0.08
- 路面標示全体の退色量。値を上げると、塗装色が少し灰色寄りになります。

### Line Edge Fade

- float (Slider), 0.0 〜 1.0, default 0.08
- 路面標示の端を下地色になじませる強度。0.0 で端までくっきり描画し、値を上げるほど端の色が下地色に近づきます。
- 対象になる端は U 軸方向の左右端と、破線の V 軸方向の先頭/末尾です。実線のように V 軸方向へ連続する標示には、V 端の処理は入りません。

### Line Edge Fade Width (mm)

- float, ≥0.0, default 8.0
- 線の外周から内側へ、下地色になじませる帯の幅 (ミリメートル)。

### Tire Track Wear

- float (Slider), 0.0 〜 1.0, default 0.0
- タイヤ跡による車線中央付近の劣化強度。左右タイヤ跡の幅・間隔・色・濃さは `Default Tire Track` で始まる 4 項目で指定する。
- レーンごとの追加調整は `Lanes > Tire Track Wear > Wear Boost` で行う (両者の値が加算される)。

### Marking Wear from Tire Tracks

- float (Slider), 0.0 〜 1.0, default 0.5
- タイヤ跡の上にある境界線を下地色に寄せて摩耗表現する強度。
- 0.0 = 境界線はタイヤ跡の影響を受けない (鮮明な状態)、1.0 = タイヤ跡上で境界線が完全にフェード。

### Default Tire Track Appearance

- `Default Tire Track Width (m)`: float, min 0.05, default 1.08。タイヤ跡 1 本の見た目上のおおよその幅。
- `Default Tire Track Spacing (m)`: float, min 0.0, default 1.70。左右タイヤ跡の中心間距離。
- `Default Tire Track Color`: Color, default dark gray。タイヤ跡のブレンド先色。
- `Default Tire Track Opacity`: float (Slider), 0.0 〜 1.0, default 0.30。タイヤ跡色へのブレンド強度。
- レーン側の `Override Appearance` が OFF の場合、これらの既定値が使用される。

### Paint Height Strength

- float (Slider), 0.0 〜 3.0, default 1.0
- 法線マップへの塗装高さ寄与の全体倍率。0 で平坦、1 で標準 (塗装の厚み 3.5 mm)。

### Wet Surface

- bool, default false
- 濡れた路面の表現。Smoothness が引き上げられます。Albedo と Normal は変わりません。

---

## フッター操作

### Refresh Preview

- Albedo のプレビュー画像を生成し、ボタンの下に表示します。プレビューは長辺 512 px で生成されます。
- パラメータを変更しても、プレビューは自動では更新されません。

### Generate Textures + Material

- 各種マップとマテリアルを `Output Folder` に生成します。同名ファイルが存在する場合は上書き確認ダイアログが表示されます。

### エラーと警告

- プレビューまたは生成で問題が見つかると、ボタンの下にエラーと警告が表示されます。エラーがある場合、テクスチャは生成されません。
- メッセージは `場所: 内容` の形式です。設定の特定の項目に結び付かないメッセージには、場所が付きません。
- 場所の番号は 0 から数えます。たとえば `lines[1].strokes[0]` は、Boundary Lines の `[1]` の境界線の `Stroke 1` を指します。
- 線の幅、または隣り合う線の隙間が出力の 2 画素に満たない場合の警告は、プレビューでは表示されません。生成時に表示されます。
- 主なメッセージと対処は [上級者向けトピック](./advanced.md#エラーと警告のメッセージ) を参照してください。
