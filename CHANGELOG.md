# Changelog

## [Unreleased]

### Added

- 路面の下地に画像を使用できるようにした (色・高さ・Smoothness・AO を個別に指定可能)
  - 画像の継ぎ目を取り除く Seam Blend、明るさのむらを取り除く Flatten、色の画像の明るさから高さを推定する Luminance に対応
- 出力テクスチャの幅と高さを個別に指定できるようにした (`Width (px)` / `Height (px)`)。保存済みのプリセットの Resolution は、幅と高さの両方に引き継がれる
- Weathering に Line Edge Fade Width (mm) を追加し、路面標示の端をなじませる帯の幅を調整できるようにした
- 下地の画像の Image Size V がタイル長を整数等分しない場合の警告と、補正用の Snap image size ボタンを追加
- 生成時とプレビュー時のエラーと警告を、ウィンドウ内に表示するようにした

### Changed

- テクスチャの生成処理を、コマンドラインツール `roadtex` による生成に置き換え。対応する OS は Windows のみ
- 生成されるテクスチャの内容を変更 (同じ設定と Seed でも、以前のバージョンとは異なる画像が生成される)
  - 法線マップの G チャンネルの向きを OpenGL 形式 (Y+) に変更
  - 線の位置と幅を画素単位に丸めず、実寸のとおりに描画
  - ノイズ・斑点・端のなじませの大きさを実寸で定義 (解像度を変えても路面上の大きさが変わらない)
  - Noise Intensity を出力に反映 (以前は値を変更しても出力が変わらなかった)
  - 路面標示の摩耗量を、色・塗装の高さ・Smoothness に同じ割合で反映
- Wear Mask を、元の画像ファイルから直接読み取るよう変更 (テクスチャの Import Settings は反映されない)。対応形式は PNG、JPEG、TGA のみ
- 道路の全幅 × Tile Length が 2000 m² を超える設定は、生成時にエラーになる
- 生成したテクスチャの Wrap Mode を U: Clamp / V: Repeat に、Max Size を出力の長辺以上に変更
- `Asphalt` セクションを `Surface` に改名 (保存済みのプリセットの値は引き継がれる)
- 境界線の `Dash / Phase Offset (m)` を `Dash Offset (m)` に改名
- 4 車線プリセットの中央二重線の間隔を 0.15 m から 0.30 m に変更し、2 本の線の間に隙間を設けた (全幅は 15.90 m から 16.05 m)。作成済みのプリセットアセットは変更されない
- `+ Add Stroke` で追加するストロークの間隔の初期値を 0.15 m から 0.30 m に変更
- 破線の周期がタイル長に合わない場合の警告の基準を、周期を整数回繰り返した長さとタイル長の差が 1 mm を超える場合に変更

### Removed

- 補修パッチ (Repair Patches / Patch Count)
- 減速帯 (Rumble Strips)、減速ドットライン (Speed Reduction Dot Line)、減速マーク (Deceleration Marks)
- 線種 Diamond。Diamond を選択していたストロークは、Type を選び直す必要がある
- 車線の Direction
- Polygon Editor (メニュー `Tools > Road Asset Generator > Polygon Editor`) と Polygon Shape アセット
- 路面標示や図形を追加するための拡張用 API (`RoadTextureBaker`、`IMarkingShape`、`IShapePrimitive` など) と、開発者向けドキュメント

## [1.2.0] - 2026-06-01

### Added

- Weathering に Line Edge Fade を追加し、路面標示の U/V 端のなじませ量を調整できるようにした

### Changed

- 路面標示の端処理を見直し、左右端だけでなく V 軸方向の端にも Line Edge Fade を適用
- 既定の端処理をシャープ寄りに調整

## [1.1.0] - 2026-05-07

### Added

- 減速マーク (山形マーク / V字シェブロン) を追加
- 車線の並び替え機能 (▲▼ ボタン) を追加
- タイヤ跡摩耗のレーン別調整 (Wear Boost) を追加
- タイヤ跡上の路面標示への摩耗反映を追加
- VRChat Creator Companion 経由のインストール方法をドキュメントに追加

### Changed

- 路面標示・区画線の既定値を政令準拠かつタイル整合に調整
- Rumble Strips の日本語表記を実態に即して「減速帯」に変更
- UI tooltip の日本語表記を統一
- パッケージを Editor 専用に統合 (Runtime/ アセンブリを廃止)
- 内部アーキテクチャを再構成 (Shape システム 3 層化 + Baker 4 層化)

### Fixed

- 境界線太さ変更時にタイヤ跡が車線位置に正しく追従しない問題を修正

## [1.0.0] - 2026-05-01

### Added

- 初回リリース
