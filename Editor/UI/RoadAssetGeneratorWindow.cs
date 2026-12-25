#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MitarashiDango.RoadAssetGenerator
{
    /// <summary>
    /// <see cref="RoadConfig"/> の編集とテクスチャ・マテリアル生成を行うメインのエディタウィンドウ。
    /// UI Toolkit アセット (<c>RoadAssetGeneratorWindow.uxml</c>) と、レーンや境界線を動的に組み立てる
    /// セクションで構成される。
    /// </summary>
    public class RoadAssetGeneratorWindow : EditorWindow
    {
        // 現在バインドされているプリセットアセット。ユーザーが選択していない場合は永続化されない
        // 一時アセット (HideFlags.DontSave) を指す。
        [SerializeField] private RoadConfigAsset currentAsset;
        private RoadConfigAsset tempAsset;
        private SerializedObject serializedObject;

        // CreateGUI で解決した UI 参照を保持する。
        private ObjectField presetField;
        private VisualElement lanesContainer;
        private VisualElement linesContainer;
        private IMGUIContainer previewContainer;
        private Label infoLabel;
        private Image albedoPreview;
        private Texture2D previewTex;
        private VisualElement roadtexMessages;
        private Label roadtexVersionLabel;

        [MenuItem("Tools/Road Asset Generator/Open Window")]
        public static void Open()
        {
            var w = GetWindow<RoadAssetGeneratorWindow>("Road Asset Gen");
            w.minSize = new Vector2(420, 600);
        }

        // -----------------------------------------------------------------
        // CreateGUI: UI Toolkit のメインエントリポイント
        // -----------------------------------------------------------------
        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();

            var uxml = LoadUxml();
            if (uxml == null)
            {
                root.Add(new Label("Could not locate RoadAssetGeneratorWindow.uxml. Ensure the UI folder is intact."));
                return;
            }
            uxml.CloneTree(root);

            presetField     = root.Q<ObjectField>("preset-field");
            lanesContainer  = root.Q<VisualElement>("lanes-container");
            linesContainer  = root.Q<VisualElement>("lines-container");
            previewContainer = root.Q<IMGUIContainer>("preview-container");
            infoLabel       = root.Q<Label>("info-label");
            albedoPreview   = root.Q<Image>("albedo-preview");
            roadtexMessages = root.Q<VisualElement>("roadtex-messages");
            roadtexVersionLabel = root.Q<Label>("roadtex-version-label");

            presetField.objectType = typeof(RoadConfigAsset);

            EnsureCurrentAsset();
            BindToAsset(currentAsset);

            presetField.RegisterValueChangedCallback(evt =>
            {
                var asset = evt.newValue as RoadConfigAsset;
                if (asset != null)
                {
                    currentAsset = asset;
                }
                else
                {
                    currentAsset = null;
                    EnsureCurrentAsset();
                }
                BindToAsset(currentAsset);
            });

            WireButtons(root);

            previewContainer.onGUIHandler = DrawCrossSectionIMGUI;

            ShowRoadtexVersion();
        }

        private void WireButtons(VisualElement root)
        {
            root.Q<Button>("save-as-preset-button").clicked += SaveCurrentAsNewPreset;
            root.Q<Button>("create-defaults-button").clicked += () => RoadPresetMenu.CreateBuiltInPresets();

            root.Q<Button>("preset-no-overtaking").clicked += () => ApplyPreset(RoadConfig.PresetMountainRoad_NoOvertaking());
            root.Q<Button>("preset-passing-ok").clicked    += () => ApplyPreset(RoadConfig.PresetMountainRoad_PassingOK());
            root.Q<Button>("preset-four-lane").clicked     += () => ApplyPreset(RoadConfig.PresetFourLane());
            root.Q<Button>("preset-narrow").clicked        += () => ApplyPreset(RoadConfig.PresetNarrowLane15());
            root.Q<Button>("preset-single-lane").clicked   += () => ApplyPreset(RoadConfig.PresetSingleLane());
            root.Q<Button>("preset-no-markings").clicked   += () => ApplyPreset(RoadConfig.PresetNoLaneMarkings());

            root.Q<Button>("output-folder-browse").clicked += BrowseOutputFolder;
            root.Q<Button>("add-lane-button").clicked += AddLane;

            var resetBtn = root.Q<Button>("reset-button");
            if (resetBtn != null)
            {
                resetBtn.clicked += ResetCurrentToDefault;
            }

            root.Q<Button>("refresh-preview-button").clicked += RefreshAlbedoPreview;
            root.Q<Button>("generate-button").clicked += OnGenerate;
        }

        // -----------------------------------------------------------------
        // アセットバインディング
        // -----------------------------------------------------------------
        private bool IsUsingTempAsset => currentAsset != null && currentAsset == tempAsset;

        private void EnsureCurrentAsset()
        {
            if (currentAsset != null)
            {
                return;
            }

            if (tempAsset == null)
            {
                tempAsset = ScriptableObject.CreateInstance<RoadConfigAsset>();
                tempAsset.name = "(Unsaved Preset)";
                // DontSave で永続化を抑制しつつ、SerializedObject 経由の通常編集を可能にする。
                tempAsset.hideFlags = HideFlags.DontSave;
                tempAsset.config = RoadConfig.PresetMountainRoad_NoOvertaking();
            }
            currentAsset = tempAsset;
        }

        private void BindToAsset(RoadConfigAsset asset)
        {
            rootVisualElement.Unbind();
            lanesContainer?.Clear();
            linesContainer?.Clear();

            if (asset == null)
            {
                EnsureCurrentAsset();
                asset = currentAsset;
            }

            currentAsset = asset;
            currentAsset.config.EnsureLineCount();
            serializedObject = new SerializedObject(currentAsset);

            // 子フィールドが無効状態に見えないよう、ObjectField には常に実バインド先を表示する
            // (一時アセットの場合も含む)。
            if (presetField != null && !ReferenceEquals(presetField.value, asset))
            {
                presetField.SetValueWithoutNotify(asset);
            }

            UpdateTempAssetIndicator();

            rootVisualElement.Bind(serializedObject);
            RebuildLanesSection();
            RebuildLinesSection();
            UpdateInfoLabel();

            var lanesProp = serializedObject.FindProperty("config.lanes");
            rootVisualElement.TrackPropertyValue(lanesProp, _ =>
            {
                if (currentAsset == null)
                {
                    return;
                }
                currentAsset.config.EnsureLineCount();
                serializedObject.Update();
                RebuildLinesSection();
                UpdateInfoLabel();
            });

            rootVisualElement.TrackSerializedObjectValue(serializedObject, _ => UpdateInfoLabel());
        }

        private void UpdateTempAssetIndicator()
        {
            var indicator = rootVisualElement.Q<Label>("temp-asset-indicator");
            if (indicator != null)
            {
                indicator.style.display = IsUsingTempAsset ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void UpdateInfoLabel()
        {
            if (infoLabel == null || currentAsset == null)
            {
                return;
            }
            var c = currentAsset.config;
            infoLabel.text = $"Total width: {c.TotalWidthMeters:F2}m   |   Tile length: {c.output.textureLengthMeters:F1}m   |   Lanes: {c.lanes.Count}";
        }

        // -----------------------------------------------------------------
        // 車線セクション (手動再構築)
        // -----------------------------------------------------------------
        private void RebuildLanesSection()
        {
            lanesContainer.Clear();
            serializedObject.Update();
            var lanesProp = serializedObject.FindProperty("config.lanes");

            for (var i = 0; i < lanesProp.arraySize; i++)
            {
                var idx = i;
                var laneProp = lanesProp.GetArrayElementAtIndex(idx);
                lanesContainer.Add(BuildLaneRow(idx, laneProp));
            }
        }

        private VisualElement BuildLaneRow(int idx, SerializedProperty laneProp)
        {
            var wrapper = new VisualElement();
            wrapper.AddToClassList("lane-foldout-wrapper");

            var header = new VisualElement();
            header.AddToClassList("lane-foldout-header");

            var foldout = new Foldout
            {
                text = FormatLaneFoldoutTitle(idx, laneProp),
                value = false,
            };
            foldout.AddToClassList("lane-foldout");
            foldout.style.flexGrow = 1;

            var totalLanes = serializedObject.FindProperty("config.lanes").arraySize;
            var upBtn = new Button(() => MoveLane(idx, -1)) { text = "▲", tooltip = "上へ移動" };
            upBtn.AddToClassList("reorder-button");
            upBtn.SetEnabled(idx > 0);

            var downBtn = new Button(() => MoveLane(idx, +1)) { text = "▼", tooltip = "下へ移動" };
            downBtn.AddToClassList("reorder-button");
            downBtn.SetEnabled(idx < totalLanes - 1);

            var removeBtn = new Button(() => RemoveLane(idx)) { text = "×" };
            removeBtn.AddToClassList("remove-button");

            header.Add(foldout);
            header.Add(upBtn);
            header.Add(downBtn);
            header.Add(removeBtn);
            wrapper.Add(header);

            // ラベル / 幅などの基本フィールドはヘッダーではなく Foldout 本体に置くことで、ヘッダー行が
            // 横方向に膨張するのを防ぐ。内部ラベルを持たせて、サブセクションのフィールドと見た目を
            // 揃える。
            var labelField = new TextField("Label");
            labelField.BindProperty(laneProp.FindPropertyRelative("label"));
            labelField.RegisterValueChangedCallback(_ => foldout.text = FormatLaneFoldoutTitle(idx, laneProp));
            foldout.Add(labelField);

            var widthField = new FloatField("Width (m)");
            widthField.BindProperty(laneProp.FindPropertyRelative("widthMeters"));
            widthField.RegisterValueChangedCallback(_ => foldout.text = FormatLaneFoldoutTitle(idx, laneProp));
            foldout.Add(widthField);

            var directionField = new EnumField("Direction");
            directionField.tooltip = "V 軸方向の進行方向。Forward = V+ (奥)、Backward = V- (対向)。Diamond マーカーや減速マークの斜行は Backward レーンで自動反転され、シェブロンが進行方向を指す。";
            directionField.BindProperty(laneProp.FindPropertyRelative("direction"));
            directionField.RegisterValueChangedCallback(_ => foldout.text = FormatLaneFoldoutTitle(idx, laneProp));
            foldout.Add(directionField);

            BuildLaneTireTrackWearSection(foldout, laneProp);
            BuildLaneTintSection(foldout, laneProp);
            BuildLaneRumbleSection(foldout, laneProp);
            BuildLaneSpeedReductionDotLineSection(foldout, laneProp);
            BuildLaneDecelerationMarkSection(foldout, laneProp);

            return wrapper;
        }

        private void BuildLaneTireTrackWearSection(Foldout parent, SerializedProperty laneProp)
        {
            var section = NewLaneSubSection("Tire Track Wear (タイヤ跡摩耗)");

            var boostField = new Slider("Wear Boost", 0f, 1f) { showInputField = true };
            boostField.tooltip = "全体設定 (Weathering > Tire Track Wear) に加算されるレーン固有の追加摩耗強度。0 で全体値のみ、1 で全体値 +1 (clamp 1.0 で最大摩耗)。";
            boostField.BindProperty(laneProp.FindPropertyRelative("tireTrackWearBoost"));
            section.Add(boostField);

            var overrideToggle = new Toggle("Override Appearance");
            overrideToggle.tooltip = "ON にすると、このレーンだけタイヤ跡の幅・左右間隔・色・濃さを Weathering の既定値から上書きします。";
            overrideToggle.BindProperty(laneProp.FindPropertyRelative("tireTrackOverride"));
            section.Add(overrideToggle);

            var detailGroup = new VisualElement();
            AddBoundFloat(detailGroup, laneProp, "tireTrackWidthMeters", "Track Width (m)",
                "タイヤ跡 1 本の見た目上のおおよその幅。内部ではこの値の 1/6 をガウシアン sigma として扱います。");
            AddBoundFloat(detailGroup, laneProp, "tireTrackSpacingMeters", "Track Spacing (m)",
                "左右タイヤ跡の中心間距離。現在の既定値は 1.70m です。");
            AddBoundColor(detailGroup, laneProp, "tireTrackColor", "Track Color");
            var opacityField = new Slider("Track Opacity", 0f, 1f) { showInputField = true };
            opacityField.tooltip = "タイヤ跡色へのブレンド強度。摩耗強度と掛け合わせて適用されます。";
            opacityField.BindProperty(laneProp.FindPropertyRelative("tireTrackOpacity"));
            detailGroup.Add(opacityField);
            section.Add(detailGroup);

            void UpdateVisibility()
            {
                var on = laneProp.FindPropertyRelative("tireTrackOverride").boolValue;
                detailGroup.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            UpdateVisibility();
            overrideToggle.RegisterValueChangedCallback(_ => UpdateVisibility());

            parent.Add(section);
        }

        private static string FormatLaneFoldoutTitle(int idx, SerializedProperty laneProp)
        {
            var labelStr = laneProp.FindPropertyRelative("label").stringValue;
            var widthVal = laneProp.FindPropertyRelative("widthMeters").floatValue;
            var dirIdx = laneProp.FindPropertyRelative("direction").enumValueIndex;
            var arrow = (LaneDirection)dirIdx == LaneDirection.Forward ? " ↑" : " ↓";
            return $"[{idx}] {labelStr} ({widthVal:F2}m){arrow}";
        }

        private void BuildLaneTintSection(Foldout parent, SerializedProperty laneProp)
        {
            var section = NewLaneSubSection("Surface Tint (路面色)");

            var enableToggle = new Toggle("Enable");
            enableToggle.BindProperty(laneProp.FindPropertyRelative("surfaceTint"));
            section.Add(enableToggle);

            var colorField = new ColorField("Tint Color");
            colorField.BindProperty(laneProp.FindPropertyRelative("surfaceTintColor"));
            section.Add(colorField);

            var strengthField = new Slider("Tint Strength", 0f, 1f) { showInputField = true };
            strengthField.BindProperty(laneProp.FindPropertyRelative("surfaceTintStrength"));
            section.Add(strengthField);

            void UpdateVisibility()
            {
                var on = laneProp.FindPropertyRelative("surfaceTint").boolValue;
                colorField.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                strengthField.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            UpdateVisibility();
            enableToggle.RegisterValueChangedCallback(_ => UpdateVisibility());

            parent.Add(section);
        }

        private void BuildLaneRumbleSection(Foldout parent, SerializedProperty laneProp)
        {
            var section = NewLaneSubSection("Rumble Strips (減速帯)");

            var enableToggle = new Toggle("Enable");
            enableToggle.BindProperty(laneProp.FindPropertyRelative("rumbleStrip"));
            section.Add(enableToggle);

            var detailGroup = new VisualElement();

            var widthField = AddBoundFloat(detailGroup, laneProp, "rumbleStripWidthMeters",  "Stripe Thickness (m)",
                "V軸方向(進行方向)の帯1本の太さ。鋪装に塗られた帯の厚みに相当。");
            var spacingField = AddBoundFloat(detailGroup, laneProp, "rumbleStripSpacingMeters", "Stripe Spacing (m)",
                "V軸方向(進行方向)の帯と帯の間隔(中心間ではなく gap の長さ)。");
            AddBoundColor(detailGroup, laneProp, "rumbleStripColor", "Stripe Color");
            AddBoundFloat(detailGroup, laneProp, "rumbleStripStartOffsetMeters", "Start Offset (m)",
                "タイル先頭(V=0)から最初の帯の開始位置までのオフセット。spacing/2 に設定するとパターンがタイル内中央配置になる。");
            AddBoundFloat(detailGroup, laneProp, "rumbleStripInsetMeters", "Edge Inset (m)",
                "車線端から帯の U 軸方向の内側終端までの距離。区画線と帯が重ならないようにスペースを作る。");
            AddBoundFloat(detailGroup, laneProp, "rumbleStripPaintHeightFactor", "Paint Height Factor",
                "減速帯塗装の法線マップへの寄与倍率 (既定 1.5 — 細い区画線より厚塗り)。Weathering.PaintHeightStrength と Line Edge Wear で全体スケールが調整される。");

            var (tileWarn, snapBtn) = AddTileWarnAndSnap(detailGroup,
                "Snap & center pattern",
                "帯の周期がタイル長を整数等分するように spacing を補正し、タイル境界に均等配置されるよう start offset を再センタリング。",
                () => SnapRumbleToTile(laneProp));

            section.Add(detailGroup);

            void UpdateTileWarning() => UpdateRumbleStyleTileWarning(laneProp, tileWarn, snapBtn);
            void UpdateVisibility()
            {
                var on = laneProp.FindPropertyRelative("rumbleStrip").boolValue;
                detailGroup.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                UpdateTileWarning();
            }

            UpdateVisibility();
            enableToggle.RegisterValueChangedCallback(_ => UpdateVisibility());
            widthField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            spacingField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            snapBtn.clicked += UpdateTileWarning;

            TrackTileLengthChange(section, laneProp.serializedObject, UpdateTileWarning);

            parent.Add(section);
        }

        private void BuildLaneSpeedReductionDotLineSection(Foldout parent, SerializedProperty laneProp)
        {
            var section = NewLaneSubSection("Speed Reduction Dot Line (減速ドットライン)");

            var enableToggle = new Toggle("Enable");
            enableToggle.BindProperty(laneProp.FindPropertyRelative("speedReductionDotLine"));
            section.Add(enableToggle);

            var detailGroup = new VisualElement();

            AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineWidthMeters",  "Dot Width (m)");
            var heightField = AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineHeightMeters", "Dot Height (m)");
            var spacingField = AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineSpacingMeters", "Dot Spacing (m)");
            AddBoundColor(detailGroup, laneProp, "speedReductionDotLineColor", "Dot Color");
            AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineSlantMeters", "Slant (m)",
                "ドット 2 列間の V 軸オフセット。正値: 車線内側が進行方向に向かって傾く (進行方向にドットがリーン)。負値: 逆方向。0: 矩形。Side=Both のとき右側ストロークは自動ミラー、Backward レーンは斜行が自動反転されるため、両側を持つ 2 車線道路でも単一の正値で正しい見た目になる。");
            AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineInsetMeters", "Edge Inset (m)",
                "選択した車線端からドットの最も近い縁までの距離。区画線・路側帯との間隔を確保するために使用する。");
            AddBoundEnum(detailGroup, laneProp, "speedReductionDotLineSide", "Side",
                "ドットラインを配置する車線端。'Both' で両端に同じ斜行のドット列を 2 本配置。");
            AddBoundFloat(detailGroup, laneProp, "speedReductionDotLineStartOffsetMeters", "Start Offset (m)",
                "タイル内の V 軸方向位相オフセット (1 周期内)。");
            AddBoundFloat(detailGroup, laneProp, "speedReductionDotLinePaintHeightFactor", "Paint Height Factor",
                "減速ドットライン塗装の法線マップへの寄与倍率。Weathering.PaintHeightStrength と Line Edge Wear で全体スケールが調整される。");

            var (tileWarn, snapBtn) = AddTileWarnAndSnap(detailGroup,
                "Snap & center pattern",
                "ドット周期がタイル長を整数等分するように spacing を補正し、タイル境界に均等配置されるよう start offset を再センタリング。",
                () => SnapLaneSpeedReductionDotLineToTile(laneProp));

            section.Add(detailGroup);

            void UpdateTileWarning() => UpdateSpeedReductionDotLineTileWarning(laneProp, tileWarn, snapBtn);
            void UpdateVisibility()
            {
                var on = laneProp.FindPropertyRelative("speedReductionDotLine").boolValue;
                detailGroup.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                UpdateTileWarning();
            }

            UpdateVisibility();
            enableToggle.RegisterValueChangedCallback(_ => UpdateVisibility());
            heightField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            spacingField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            snapBtn.clicked += UpdateTileWarning;

            TrackTileLengthChange(section, laneProp.serializedObject, UpdateTileWarning);

            parent.Add(section);
        }

        private void BuildLaneDecelerationMarkSection(Foldout parent, SerializedProperty laneProp)
        {
            var section = NewLaneSubSection("Deceleration Marks (減速マーク / 山形マーク)");

            var enableToggle = new Toggle("Enable");
            enableToggle.tooltip = "急カーブや追突事故多発区間など、減速を要する区間およびその手前に設置される塗装路面標示。レーン中央に進行方向を指す V 字型のマークを周期的に配置する。";
            enableToggle.BindProperty(laneProp.FindPropertyRelative("decelerationMark"));
            section.Add(enableToggle);

            var detailGroup = new VisualElement();

            AddBoundColor(detailGroup, laneProp, "decelerationMarkColor", "Mark Color");
            AddBoundFloat(detailGroup, laneProp, "decelerationMarkWidthMeters", "Mark Width (m)",
                "U 軸方向の V 字の開口幅。レーン幅 - 2*Edge Inset を超える場合は自動でクリップされる。");
            var heightField = AddBoundFloat(detailGroup, laneProp, "decelerationMarkHeightMeters", "Mark Height (m)",
                "V 軸方向の V 字 1 つ分の高さ (深さ)。");
            var spacingField = AddBoundFloat(detailGroup, laneProp, "decelerationMarkSpacingMeters", "Mark Spacing (m)",
                "V 字マーク間の V 軸方向ギャップ。");
            AddBoundFloat(detailGroup, laneProp, "decelerationMarkThicknessMeters", "Line Thickness (m)",
                "V 字を構成する線の太さ (足元の垂直エッジの V 軸方向長さ)。Mark Height に対する比率として正規化される。");
            AddBoundFloat(detailGroup, laneProp, "decelerationMarkInsetMeters", "Edge Inset (m)",
                "レーン端から V 字の最も外側までの距離。区画線と重ならないようにするためのマージン。");
            AddBoundFloat(detailGroup, laneProp, "decelerationMarkStartOffsetMeters", "Start Offset (m)",
                "V 軸方向の位相オフセット (1 周期内)。");
            AddBoundFloat(detailGroup, laneProp, "decelerationMarkPaintHeightFactor", "Paint Height Factor",
                "減速マーク塗装の法線マップへの寄与倍率。Weathering.PaintHeightStrength と Line Edge Wear で全体スケールが調整される。");

            var (tileWarn, snapBtn) = AddTileWarnAndSnap(detailGroup,
                "Snap & center pattern",
                "マーク周期がタイル長を整数等分するように spacing を補正し、タイル境界に均等配置されるよう start offset を再センタリング。",
                () => SnapDecelerationMarkToTile(laneProp));

            section.Add(detailGroup);

            void UpdateTileWarning() => UpdateDecelerationMarkTileWarning(laneProp, tileWarn, snapBtn);
            void UpdateVisibility()
            {
                var on = laneProp.FindPropertyRelative("decelerationMark").boolValue;
                detailGroup.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                UpdateTileWarning();
            }

            UpdateVisibility();
            enableToggle.RegisterValueChangedCallback(_ => UpdateVisibility());
            heightField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            spacingField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            snapBtn.clicked += UpdateTileWarning;

            TrackTileLengthChange(section, laneProp.serializedObject, UpdateTileWarning);

            parent.Add(section);
        }

        private void AddLane()
        {
            Undo.RecordObject(currentAsset, "Add Lane");
            currentAsset.config.lanes.Add(new LaneConfig
            {
                label = $"Lane {currentAsset.config.lanes.Count + 1}",
                widthMeters = 3.0f,
            });
            currentAsset.config.EnsureLineCount();
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLanesSection();
            RebuildLinesSection();
            UpdateInfoLabel();
        }

        private void MoveLane(int index, int direction)
        {
            if (currentAsset == null)
            {
                return;
            }
            var lanes = currentAsset.config.lanes;
            var newIndex = index + direction;
            if (newIndex < 0 || newIndex >= lanes.Count)
            {
                return;
            }
            Undo.RecordObject(currentAsset, "Reorder Lane");
            (lanes[index], lanes[newIndex]) = (lanes[newIndex], lanes[index]);
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLanesSection();
        }

        private void RemoveLane(int index)
        {
            if (currentAsset.config.lanes.Count <= 1)
            {
                EditorUtility.DisplayDialog("Road Asset Generator", "At least one lane is required.", "OK");
                return;
            }
            Undo.RecordObject(currentAsset, "Remove Lane");
            currentAsset.config.lanes.RemoveAt(index);
            currentAsset.config.EnsureLineCount();
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLanesSection();
            RebuildLinesSection();
            UpdateInfoLabel();
        }

        // -----------------------------------------------------------------
        // 境界線セクション (Foldout として手動再構築)
        // -----------------------------------------------------------------
        private void RebuildLinesSection()
        {
            linesContainer.Clear();
            serializedObject.Update();
            var linesProp = serializedObject.FindProperty("config.lines");

            for (var i = 0; i < linesProp.arraySize; i++)
            {
                var lineProp = linesProp.GetArrayElementAtIndex(i);
                linesContainer.Add(BuildLineRow(i, lineProp));
            }
        }

        // 各境界線の Foldout には、並べ替え/削除ボタン付きのストローク一覧と「Add Stroke」ボタンを表示する。
        private VisualElement BuildLineRow(int index, SerializedProperty lineProp)
        {
            var labelStr = lineProp.FindPropertyRelative("label").stringValue;

            var wrapper = new VisualElement();
            wrapper.AddToClassList("line-foldout-wrapper");

            var header = new VisualElement();
            header.AddToClassList("line-foldout-header");

            var foldout = new Foldout
            {
                text = $"[{index}] {labelStr}",
                value = index == 0 || index == 1,
            };
            foldout.AddToClassList("line-foldout");
            foldout.style.flexGrow = 1;

            var totalLines = serializedObject.FindProperty("config.lines").arraySize;
            var upBtn = new Button(() => MoveLine(index, -1)) { text = "▲", tooltip = "上へ移動" };
            upBtn.AddToClassList("reorder-button");
            upBtn.SetEnabled(index > 0);

            var downBtn = new Button(() => MoveLine(index, +1)) { text = "▼", tooltip = "下へ移動" };
            downBtn.AddToClassList("reorder-button");
            downBtn.SetEnabled(index < totalLines - 1);

            header.Add(foldout);
            header.Add(upBtn);
            header.Add(downBtn);
            wrapper.Add(header);

            var labelField = new TextField("Label");
            labelField.BindProperty(lineProp.FindPropertyRelative("label"));
            labelField.RegisterValueChangedCallback(evt => foldout.text = $"[{index}] {evt.newValue}");
            foldout.Add(labelField);

            var strokesContainer = new VisualElement();
            strokesContainer.AddToClassList("strokes-container");
            foldout.Add(strokesContainer);
            BuildStrokesList(strokesContainer, index, lineProp);

            var addStrokeBtn = new Button(() => AddStroke(index)) { text = "+ Add Stroke" };
            addStrokeBtn.AddToClassList("add-stroke-button");
            foldout.Add(addStrokeBtn);

            return wrapper;
        }

        private void BuildStrokesList(VisualElement container, int lineIndex, SerializedProperty lineProp)
        {
            container.Clear();
            var strokesProp = lineProp.FindPropertyRelative("strokes");
            var spacingsProp = lineProp.FindPropertyRelative("spacingsMeters");
            if (strokesProp == null)
            {
                return;
            }

            var n = strokesProp.arraySize;
            for (var i = 0; i < n; i++)
            {
                var sIdx = i;
                var styleProp = strokesProp.GetArrayElementAtIndex(sIdx);

                container.Add(BuildStrokeWrapper(lineIndex, sIdx, n, styleProp));

                if (sIdx < n - 1 && spacingsProp != null && sIdx < spacingsProp.arraySize)
                {
                    container.Add(BuildSpacingRow(spacingsProp.GetArrayElementAtIndex(sIdx)));
                }
            }
        }

        private VisualElement BuildStrokeWrapper(int lineIndex, int strokeIdx, int totalStrokes, SerializedProperty styleProp)
        {
            var strokeWrap = new VisualElement();
            strokeWrap.AddToClassList("stroke-wrapper");

            var sHeader = new VisualElement();
            sHeader.AddToClassList("stroke-header");

            var sType = (LineType)styleProp.FindPropertyRelative("type").enumValueIndex;
            var sFoldout = new Foldout
            {
                text = $"Stroke {strokeIdx + 1}: {sType}",
                value = strokeIdx == 0,
            };
            sFoldout.style.flexGrow = 1;

            var sUp = new Button(() => MoveStroke(lineIndex, strokeIdx, -1)) { text = "▲", tooltip = "ストロークを上へ移動" };
            sUp.AddToClassList("reorder-button");
            sUp.SetEnabled(strokeIdx > 0);

            var sDown = new Button(() => MoveStroke(lineIndex, strokeIdx, +1)) { text = "▼", tooltip = "ストロークを下へ移動" };
            sDown.AddToClassList("reorder-button");
            sDown.SetEnabled(strokeIdx < totalStrokes - 1);

            var sRemove = new Button(() => RemoveStroke(lineIndex, strokeIdx)) { text = "✕", tooltip = "ストロークを削除" };
            sRemove.AddToClassList("remove-button");
            sRemove.SetEnabled(totalStrokes > 1);

            sHeader.Add(sFoldout);
            sHeader.Add(sUp);
            sHeader.Add(sDown);
            sHeader.Add(sRemove);
            strokeWrap.Add(sHeader);

            sFoldout.Add(BuildLineStyleSection($"Stroke {strokeIdx + 1}", styleProp));

            var typeProp = styleProp.FindPropertyRelative("type");
            sFoldout.TrackPropertyValue(typeProp, _ =>
                sFoldout.text = $"Stroke {strokeIdx + 1}: {(LineType)typeProp.enumValueIndex}");

            return strokeWrap;
        }

        private static VisualElement BuildSpacingRow(SerializedProperty spacingProp)
        {
            var gapRow = new VisualElement();
            gapRow.AddToClassList("stroke-gap-row");
            gapRow.Add(new Label("↕ Spacing (m)"));
            var f = new FloatField();
            f.style.flexGrow = 1;
            f.BindProperty(spacingProp);
            gapRow.Add(f);
            return gapRow;
        }

        private void MoveLine(int index, int direction)
        {
            if (currentAsset == null)
            {
                return;
            }
            var lines = currentAsset.config.lines;
            var newIndex = index + direction;
            if (newIndex < 0 || newIndex >= lines.Count)
            {
                return;
            }
            Undo.RecordObject(currentAsset, "Reorder Boundary Line");
            (lines[index], lines[newIndex]) = (lines[newIndex], lines[index]);
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLinesSection();
        }

        private void AddStroke(int lineIdx)
        {
            if (currentAsset == null)
            {
                return;
            }
            var line = currentAsset.config.lines[lineIdx];
            line.strokes ??= new List<LineStyle>();
            line.spacingsMeters ??= new List<float>();
            Undo.RecordObject(currentAsset, "Add Line Stroke");
            var newStyle = line.strokes.Count > 0
                ? line.strokes[line.strokes.Count - 1].Clone()
                : new LineStyle();
            if (line.strokes.Count > 0)
            {
                line.spacingsMeters.Add(0.15f);
            }
            line.strokes.Add(newStyle);
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLinesSection();
        }

        private void RemoveStroke(int lineIdx, int strokeIdx)
        {
            if (currentAsset == null)
            {
                return;
            }
            var line = currentAsset.config.lines[lineIdx];
            if (line.strokes == null || line.strokes.Count <= 1)
            {
                return;
            }
            Undo.RecordObject(currentAsset, "Remove Line Stroke");
            line.strokes.RemoveAt(strokeIdx);
            // spacingsMeters は Count - 1 個。削除したストロークを挟んでいた間隔を 1 つ取り除く。
            if (line.spacingsMeters != null && line.spacingsMeters.Count > 0)
            {
                var spacingToRemove = Mathf.Min(strokeIdx, line.spacingsMeters.Count - 1);
                line.spacingsMeters.RemoveAt(spacingToRemove);
            }
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLinesSection();
        }

        private void MoveStroke(int lineIdx, int strokeIdx, int dir)
        {
            if (currentAsset == null)
            {
                return;
            }
            var line = currentAsset.config.lines[lineIdx];
            if (line.strokes == null)
            {
                return;
            }
            var newIdx = strokeIdx + dir;
            if (newIdx < 0 || newIdx >= line.strokes.Count)
            {
                return;
            }
            Undo.RecordObject(currentAsset, "Reorder Line Stroke");
            (line.strokes[strokeIdx], line.strokes[newIdx]) = (line.strokes[newIdx], line.strokes[strokeIdx]);
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLinesSection();
        }

        // -----------------------------------------------------------------
        // タイル長スナップヘルパー
        // -----------------------------------------------------------------

        // (size + spacing) が tileLength を許容差内で割り切るかを判定する。
        private static bool TileLengthMatches(float size, float spacing, float tileLength, float tolerance = 0.02f)
        {
            var period = size + spacing;
            if (period < 0.001f || tileLength <= 0f)
            {
                return true;
            }
            var ratio = tileLength / period;
            return Mathf.Abs(ratio - Mathf.Round(ratio)) <= tolerance;
        }

        // (size + newSpacing) が tileLength を割り切るような新しい spacing を返す。
        // 元の値からの差が最小になる値を選択し、minSpacing 以上を確保する。
        // 条件を満たす値がない場合 (size が既に tileLength を超えている等) は float.NaN を返す。
        private static float SnapSpacingToTile(float size, float currentSpacing, float tileLength, float minSpacing)
        {
            if (tileLength <= 0f || size <= 0f)
            {
                return float.NaN;
            }
            var curSpacing = Mathf.Max(0f, currentSpacing);
            var curPeriod = size + curSpacing;
            if (curPeriod < 0.001f)
            {
                return float.NaN;
            }

            // (tileLength / currentPeriod) に最も近い整数 N を選んで newSpacing = (tileLength / N) - size
            // を導出する。minSpacing を下回る場合は N を 1 ずつ減らして (= 周期を長く / spacing を大きく)
            // 条件を満たす値を探索する。
            var n = Mathf.Max(1, Mathf.RoundToInt(tileLength / curPeriod));
            while (n > 1)
            {
                var newSpacing = tileLength / n - size;
                if (newSpacing >= minSpacing)
                {
                    return newSpacing;
                }
                n--;
            }
            // n == 1: タイルあたりマーク 1 個。それでも収まらなければ NaN。
            var fallback = tileLength - size;
            return fallback >= minSpacing ? fallback : float.NaN;
        }

        // spacing をスナップして同時に offset を中央へ寄せ、パターンがタイル内で対称になるようにする。
        // 「Snap & center」ボタン (Dashed / Diamond の LineStyle、減速帯、減速ドットライン、減速マーク) から
        // 共有される。
        private static void SnapAndCenter(SerializedProperty sizeProp, SerializedProperty spacingProp, SerializedProperty offsetProp, float tileLength, float minSpacing)
        {
            var newSpacing = SnapSpacingToTile(sizeProp.floatValue, spacingProp.floatValue, tileLength, minSpacing);
            if (float.IsNaN(newSpacing))
            {
                return;
            }
            var so = sizeProp.serializedObject;
            so.Update();
            spacingProp.floatValue = newSpacing;
            offsetProp.floatValue = newSpacing * 0.5f;
            so.ApplyModifiedProperties();
        }

        private static SerializedProperty GetTileLengthProp(SerializedObject so)
        {
            return so.FindProperty("config.output.textureLengthMeters");
        }

        private void SnapLineStyleToTile(SerializedProperty styleProp)
        {
            var lt = (LineType)styleProp.FindPropertyRelative("type").enumValueIndex;
            if (lt != LineType.Dashed && lt != LineType.Diamond)
            {
                return;
            }
            var tileProp = GetTileLengthProp(styleProp.serializedObject);
            if (tileProp == null)
            {
                return;
            }

            var (sizeName, spacingName) = lt == LineType.Dashed
                ? ("dashLengthMeters", "dashGapMeters")
                : ("diamondSizeMeters", "diamondSpacingMeters");
            SnapAndCenter(
                styleProp.FindPropertyRelative(sizeName),
                styleProp.FindPropertyRelative(spacingName),
                styleProp.FindPropertyRelative("dashOffsetMeters"),
                tileProp.floatValue,
                minSpacing: 0.05f);
        }

        private void SnapRumbleToTile(SerializedProperty laneProp)
        {
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                return;
            }
            // rumbleStripSpacingMeters は RoadConfig.cs 側で [Min(0.1f)]。
            SnapAndCenter(
                laneProp.FindPropertyRelative("rumbleStripWidthMeters"),
                laneProp.FindPropertyRelative("rumbleStripSpacingMeters"),
                laneProp.FindPropertyRelative("rumbleStripStartOffsetMeters"),
                tileProp.floatValue,
                minSpacing: 0.1f);
        }

        private void SnapLaneSpeedReductionDotLineToTile(SerializedProperty laneProp)
        {
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                return;
            }
            // speedReductionDotLineSpacingMeters は RoadConfig.cs 側で [Min(0.1f)]。
            SnapAndCenter(
                laneProp.FindPropertyRelative("speedReductionDotLineHeightMeters"),
                laneProp.FindPropertyRelative("speedReductionDotLineSpacingMeters"),
                laneProp.FindPropertyRelative("speedReductionDotLineStartOffsetMeters"),
                tileProp.floatValue,
                minSpacing: 0.1f);
        }

        private void SnapDecelerationMarkToTile(SerializedProperty laneProp)
        {
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                return;
            }
            // decelerationMarkSpacingMeters は RoadConfig.cs 側で [Min(0.5f)]。
            SnapAndCenter(
                laneProp.FindPropertyRelative("decelerationMarkHeightMeters"),
                laneProp.FindPropertyRelative("decelerationMarkSpacingMeters"),
                laneProp.FindPropertyRelative("decelerationMarkStartOffsetMeters"),
                tileProp.floatValue,
                minSpacing: 0.5f);
        }

        private VisualElement BuildLineStyleSection(string label, SerializedProperty styleProp)
        {
            var section = new VisualElement();
            section.AddToClassList("line-foldout-style-section");

            var heading = new Label(label);
            heading.AddToClassList("bold");
            section.Add(heading);

            var typeField = new EnumField("Type");
            typeField.BindProperty(styleProp.FindPropertyRelative("type"));
            section.Add(typeField);

            var colorField = AddBoundColor(section, styleProp, "color", "Color");
            var widthField = AddBoundFloat(section, styleProp, "widthMeters", "Width (m)");

            var dashLengthField = AddBoundFloat(section, styleProp, "dashLengthMeters", "Dash Length (m)");
            var dashGapField    = AddBoundFloat(section, styleProp, "dashGapMeters",    "Dash Gap (m)");
            // dashOffsetMeters は Diamond の位相オフセットも兼ねる。
            var dashOffsetField = AddBoundFloat(section, styleProp, "dashOffsetMeters", "Dash / Phase Offset (m)");

            var diamondSizeField    = AddBoundFloat(section, styleProp, "diamondSizeMeters",    "Diamond Size (m)");
            var diamondSpacingField = AddBoundFloat(section, styleProp, "diamondSpacingMeters", "Diamond Spacing (m)");
            AddBoundFloat(section, styleProp, "diamondSlantMeters", "Diamond Slant (m)",
                "平行四辺形の上下端の U 軸方向オフセット。正値で右へ傾き、負値で左へ傾く。0 で太い長方形。");
            AddBoundFloat(section, styleProp, "paintHeightFactor", "Paint Height Factor",
                "このストロークの法線マップへの塗装高さ寄与倍率。0 = 平坦、1 = 標準、>1 = より厚塗り。Weathering.PaintHeightStrength と Line Edge Wear で全体スケールが調整される。");

            var weatheringOverrideProp = styleProp.FindPropertyRelative("lineWeatheringOverride");
            var maskProp = styleProp.FindPropertyRelative("wearMask");
            var wearFoldout = new Foldout { text = "Wear (劣化)", value = weatheringOverrideProp.boolValue || maskProp.objectReferenceValue != null };
            var overrideToggle = new Toggle("Override Weathering");
            overrideToggle.tooltip = "ON にすると、このストロークだけ Weathering の Line Edge Wear / Line Fade を上書きします。";
            overrideToggle.BindProperty(weatheringOverrideProp);
            wearFoldout.Add(overrideToggle);

            var wearDetailGroup = new VisualElement();
            var wearSlider = new Slider("Line Edge Wear", 0f, 1f) { showInputField = true };
            wearSlider.tooltip = "このストロークの摩耗量。Albedo、Normal、Metallic/Smoothness に反映されます。";
            wearSlider.BindProperty(styleProp.FindPropertyRelative("wearOverrideValue"));
            wearDetailGroup.Add(wearSlider);

            var fadeSlider = new Slider("Line Fade", 0f, 1f) { showInputField = true };
            fadeSlider.tooltip = "このストロークの色フェード量。";
            fadeSlider.BindProperty(styleProp.FindPropertyRelative("fadeOverrideValue"));
            wearDetailGroup.Add(fadeSlider);
            wearFoldout.Add(wearDetailGroup);

            var maskField = new ObjectField("Wear Mask")
            {
                objectType = typeof(Texture2D),
                allowSceneObjects = false,
                tooltip = "白い部分ほど、このストロークの塗装摩耗が強くなります。"
            };
            maskField.BindProperty(maskProp);
            wearFoldout.Add(maskField);

            var maskDetailGroup = new VisualElement();
            var maskStrengthSlider = new Slider("Mask Strength", 0f, 1f) { showInputField = true };
            maskStrengthSlider.BindProperty(styleProp.FindPropertyRelative("wearMaskStrength"));
            maskDetailGroup.Add(maskStrengthSlider);

            var maskTilingField = AddBoundEnum(maskDetailGroup, styleProp, "wearMaskTiling", "Mask Tiling");
            var maskTileLengthField = AddBoundFloat(maskDetailGroup, styleProp, "wearMaskTileLengthMeters", "Mask Tile Length (m)");
            wearFoldout.Add(maskDetailGroup);

            var maskWarning = new HelpBox(
                "Override Weathering が OFF のため、Wear Mask は Weathering の Line Edge Wear をベースの摩耗量として使用します。マスクのみで摩耗させる場合は ON にし、このストロークの Line Edge Wear を 0 にしてください。",
                HelpBoxMessageType.Info);
            wearFoldout.Add(maskWarning);
            section.Add(wearFoldout);

            var (tileWarn, snapBtn) = AddTileWarnAndSnap(section,
                "Snap & center pattern",
                "ストローク周期がタイル長を整数等分するように spacing を補正し、タイル境界に均等配置されるよう phase offset を再センタリング。",
                () => SnapLineStyleToTile(styleProp));

            void UpdateTileWarning() => UpdateLineStyleTileWarning(styleProp, tileWarn, snapBtn);
            void UpdateWearVisibility()
            {
                var overrideOn = weatheringOverrideProp.boolValue;
                var hasMask = maskField.value != null || maskProp.objectReferenceValue != null;
                var repeatMask = (WearMaskTiling)styleProp.FindPropertyRelative("wearMaskTiling").enumValueIndex == WearMaskTiling.RepeatAlongV;
                wearDetailGroup.style.display = overrideOn ? DisplayStyle.Flex : DisplayStyle.None;
                maskDetailGroup.style.display = hasMask ? DisplayStyle.Flex : DisplayStyle.None;
                maskTileLengthField.style.display = hasMask && repeatMask ? DisplayStyle.Flex : DisplayStyle.None;
                maskWarning.style.display = hasMask && !overrideOn ? DisplayStyle.Flex : DisplayStyle.None;
            }
            void UpdateVisibility()
            {
                var typeIdx = styleProp.FindPropertyRelative("type").enumValueIndex;
                var typeIsNone    = (LineType)typeIdx == LineType.None;
                var typeIsDashed  = (LineType)typeIdx == LineType.Dashed;
                var typeIsDiamond = (LineType)typeIdx == LineType.Diamond;
                colorField.style.display = typeIsNone ? DisplayStyle.None : DisplayStyle.Flex;
                widthField.style.display = typeIsNone ? DisplayStyle.None : DisplayStyle.Flex;
                dashLengthField.style.display = typeIsDashed ? DisplayStyle.Flex : DisplayStyle.None;
                dashGapField.style.display    = typeIsDashed ? DisplayStyle.Flex : DisplayStyle.None;
                dashOffsetField.style.display = (typeIsDashed || typeIsDiamond) ? DisplayStyle.Flex : DisplayStyle.None;
                diamondSizeField.style.display    = typeIsDiamond ? DisplayStyle.Flex : DisplayStyle.None;
                diamondSpacingField.style.display = typeIsDiamond ? DisplayStyle.Flex : DisplayStyle.None;
                wearFoldout.style.display = typeIsNone ? DisplayStyle.None : DisplayStyle.Flex;
                UpdateWearVisibility();
                UpdateTileWarning();
            }

            UpdateVisibility();
            typeField.RegisterValueChangedCallback(_ => UpdateVisibility());
            overrideToggle.RegisterValueChangedCallback(_ => UpdateWearVisibility());
            maskField.RegisterValueChangedCallback(_ => UpdateWearVisibility());
            maskTilingField.RegisterValueChangedCallback(_ => UpdateWearVisibility());
            dashLengthField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            dashGapField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            diamondSizeField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            diamondSpacingField.RegisterValueChangedCallback(_ => UpdateTileWarning());
            snapBtn.clicked += UpdateTileWarning;

            TrackTileLengthChange(section, styleProp.serializedObject, UpdateTileWarning);

            return section;
        }

        // -----------------------------------------------------------------
        // タイル長警告ヘルパー(line / rumble / diamond セクションで共有)
        // -----------------------------------------------------------------
        private static (HelpBox warn, Button snap) AddTileWarnAndSnap(VisualElement parent, string buttonText, string buttonTooltip, System.Action onClick)
        {
            var tileWarn = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            parent.Add(tileWarn);

            var snapBtn = new Button(onClick) { text = buttonText, tooltip = buttonTooltip };
            snapBtn.AddToClassList("snap-fix-button");
            parent.Add(snapBtn);

            return (tileWarn, snapBtn);
        }

        private static void TrackTileLengthChange(VisualElement holder, SerializedObject so, System.Action update)
        {
            var tileLenProp = GetTileLengthProp(so);
            if (tileLenProp != null)
            {
                holder.TrackPropertyValue(tileLenProp, _ => update());
            }
        }

        private static void ApplyTileWarning(HelpBox tileWarn, Button snapBtn, bool show, string message)
        {
            if (show)
            {
                tileWarn.text = message;
                tileWarn.style.display = DisplayStyle.Flex;
                snapBtn.style.display = DisplayStyle.Flex;
            }
            else
            {
                tileWarn.style.display = DisplayStyle.None;
                snapBtn.style.display = DisplayStyle.None;
            }
        }

        private static void UpdateLineStyleTileWarning(SerializedProperty styleProp, HelpBox tileWarn, Button snapBtn)
        {
            var lt = (LineType)styleProp.FindPropertyRelative("type").enumValueIndex;
            if (lt != LineType.Dashed && lt != LineType.Diamond)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tileProp = GetTileLengthProp(styleProp.serializedObject);
            if (tileProp == null)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tile = tileProp.floatValue;
            var (size, spacing, kind) = lt == LineType.Dashed
                ? (styleProp.FindPropertyRelative("dashLengthMeters").floatValue,
                   styleProp.FindPropertyRelative("dashGapMeters").floatValue,
                   "dash")
                : (styleProp.FindPropertyRelative("diamondSizeMeters").floatValue,
                   styleProp.FindPropertyRelative("diamondSpacingMeters").floatValue,
                   "diamond");
            if (TileLengthMatches(size, spacing, tile))
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
            }
            else
            {
                var period = size + spacing;
                ApplyTileWarning(tileWarn, snapBtn, true,
                    $"Tile length ({tile:F1}m) is not an integer multiple of {kind} period ({period:F2}m). Pattern will tear when tiled.");
            }
        }

        private static void UpdateRumbleStyleTileWarning(SerializedProperty laneProp, HelpBox tileWarn, Button snapBtn)
        {
            if (!laneProp.FindPropertyRelative("rumbleStrip").boolValue)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tile = tileProp.floatValue;
            var w = laneProp.FindPropertyRelative("rumbleStripWidthMeters").floatValue;
            var sp = laneProp.FindPropertyRelative("rumbleStripSpacingMeters").floatValue;
            if (TileLengthMatches(w, sp, tile))
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
            }
            else
            {
                var period = w + sp;
                ApplyTileWarning(tileWarn, snapBtn, true,
                    $"Tile length ({tile:F1}m) is not an integer multiple of rumble period ({period:F2}m). Spacing will be uneven at tile seams.");
            }
        }

        private static void UpdateSpeedReductionDotLineTileWarning(SerializedProperty laneProp, HelpBox tileWarn, Button snapBtn)
        {
            if (!laneProp.FindPropertyRelative("speedReductionDotLine").boolValue)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tile = tileProp.floatValue;
            var h = laneProp.FindPropertyRelative("speedReductionDotLineHeightMeters").floatValue;
            var sp = laneProp.FindPropertyRelative("speedReductionDotLineSpacingMeters").floatValue;
            if (TileLengthMatches(h, sp, tile))
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
            }
            else
            {
                var period = h + sp;
                ApplyTileWarning(tileWarn, snapBtn, true,
                    $"Tile length ({tile:F1}m) is not an integer multiple of dot period ({period:F2}m). Pattern will tear when tiled.");
            }
        }

        private static void UpdateDecelerationMarkTileWarning(SerializedProperty laneProp, HelpBox tileWarn, Button snapBtn)
        {
            if (!laneProp.FindPropertyRelative("decelerationMark").boolValue)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tileProp = GetTileLengthProp(laneProp.serializedObject);
            if (tileProp == null)
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
                return;
            }
            var tile = tileProp.floatValue;
            var h = laneProp.FindPropertyRelative("decelerationMarkHeightMeters").floatValue;
            var sp = laneProp.FindPropertyRelative("decelerationMarkSpacingMeters").floatValue;
            if (TileLengthMatches(h, sp, tile))
            {
                ApplyTileWarning(tileWarn, snapBtn, false, null);
            }
            else
            {
                var period = h + sp;
                ApplyTileWarning(tileWarn, snapBtn, true,
                    $"Tile length ({tile:F1}m) is not an integer multiple of mark period ({period:F2}m). Pattern will tear when tiled.");
            }
        }

        // -----------------------------------------------------------------
        // 既定値リセット / プリセット適用 / 新規プリセット保存
        // -----------------------------------------------------------------
        private void ResetCurrentToDefault()
        {
            if (currentAsset == null)
            {
                EnsureCurrentAsset();
            }
            var targetName = IsUsingTempAsset ? "the unsaved settings" : $"\"{currentAsset.name}\"";
            var ok = EditorUtility.DisplayDialog(
                "Reset Settings",
                $"Reset {targetName} to default values?\n\nThis will overwrite all current configuration. (Undo is supported.)",
                "Reset",
                "Cancel");
            if (!ok)
            {
                return;
            }

            Undo.RecordObject(currentAsset, "Reset Road Configuration");
            currentAsset.config = RoadConfig.PresetMountainRoad_NoOvertaking();
            currentAsset.config.EnsureLineCount();
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLanesSection();
            RebuildLinesSection();
            UpdateInfoLabel();
        }

        private void ApplyPreset(RoadConfig preset)
        {
            if (currentAsset == null)
            {
                EnsureCurrentAsset();
            }
            if (!IsUsingTempAsset)
            {
                var ok = EditorUtility.DisplayDialog(
                    "Apply Preset",
                    $"This will overwrite the loaded preset asset \"{currentAsset.name}\". Continue?",
                    "Overwrite",
                    "Cancel");
                if (!ok)
                {
                    return;
                }
            }
            Undo.RecordObject(currentAsset, "Apply Preset");
            currentAsset.config = preset;
            currentAsset.config.EnsureLineCount();
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
            RebuildLanesSection();
            RebuildLinesSection();
            UpdateInfoLabel();
        }

        private void SaveCurrentAsNewPreset()
        {
            const string defaultName = "RoadPreset";
            var path = EditorUtility.SaveFilePanelInProject(
                "Save Road Preset",
                defaultName,
                "asset",
                "Choose where to save the preset asset.",
                "Assets");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var newAsset = ScriptableObject.CreateInstance<RoadConfigAsset>();
            newAsset.config = JsonClone(currentAsset.config);
            AssetDatabase.CreateAsset(newAsset, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            currentAsset = newAsset;
            BindToAsset(currentAsset);
            EditorGUIUtility.PingObject(newAsset);
        }

        // -----------------------------------------------------------------
        // 断面プレビュー(IMGUI で毎フレーム描画)
        // -----------------------------------------------------------------
        private void DrawCrossSectionIMGUI()
        {
            if (currentAsset == null)
            {
                return;
            }
            var c = currentAsset.config;
            if (c.TotalWidthMeters <= 0f)
            {
                return;
            }

            var rect = previewContainer.contentRect;
            if (rect.width <= 0f)
            {
                return;
            }

            // 背景はアスファルト色。境界線スロットには色を塗らないため、レーン塗りの「すき間」として
            // アスファルト色が見え、境界線が U 軸方向に占有している領域を可視化する。
            var asphaltCol  = new Color(0.18f, 0.18f, 0.20f);
            var shoulderCol = new Color(0.32f, 0.31f, 0.28f);
            EditorGUI.DrawRect(rect, asphaltCol);

            var pxPerM = rect.width / c.TotalWidthMeters;
            c.EnsureLineCount();

            // パス 1: 路側帯とレーンを描画 (境界線スロット部分は塗らず、アスファルト色を見せる)。
            var xCursor = rect.x;
            var lsW = c.leftShoulder.widthMeters * pxPerM;
            EditorGUI.DrawRect(new Rect(xCursor, rect.y, lsW, rect.height), shoulderCol);
            xCursor += lsW;

            for (var b = 0; b <= c.lanes.Count; b++)
            {
                c.lines[b].ComputeSlotInfo(out _, out _, out var slotW);
                xCursor += slotW * pxPerM;
                if (b < c.lanes.Count)
                {
                    var lw = c.lanes[b].widthMeters * pxPerM;
                    var laneCol = (b % 2 == 0) ? new Color(0.28f, 0.27f, 0.25f) : new Color(0.30f, 0.29f, 0.27f);
                    EditorGUI.DrawRect(new Rect(xCursor, rect.y, lw, rect.height), laneCol);
                    xCursor += lw;
                }
            }

            var rsW = c.rightShoulder.widthMeters * pxPerM;
            EditorGUI.DrawRect(new Rect(xCursor, rect.y, rsW, rect.height), shoulderCol);

            // パス 2: 各境界線を配置軸 (slot_left + leftHalf) に描画する。
            xCursor = rect.x + lsW;
            for (var b = 0; b <= c.lanes.Count; b++)
            {
                c.lines[b].ComputeSlotInfo(out var lh, out _, out var slotW);
                var boundaryX = xCursor + lh * pxPerM;
                DrawPreviewLine(boundaryX, rect, pxPerM, c.lines[b]);
                xCursor += slotW * pxPerM;
                if (b < c.lanes.Count)
                {
                    xCursor += c.lanes[b].widthMeters * pxPerM;
                }
            }
        }

        private static void DrawPreviewLine(float x, Rect rect, float pxPerM, LineConfig line)
        {
            if (line.strokes == null || line.strokes.Count == 0)
            {
                return;
            }

            var gaps = line.spacingsMeters;
            var gapCount = Mathf.Min(line.strokes.Count - 1, gaps?.Count ?? 0);
            var total = 0f;
            for (var i = 0; i < gapCount; i++)
            {
                total += Mathf.Max(0f, gaps[i]);
            }

            var cursor = -total * 0.5f;
            for (var i = 0; i < line.strokes.Count; i++)
            {
                DrawSinglePreviewStroke(x + cursor * pxPerM, rect, pxPerM, line.strokes[i]);
                if (i < gapCount)
                {
                    cursor += Mathf.Max(0f, gaps[i]);
                }
            }
        }

        private static void DrawSinglePreviewStroke(float xc, Rect rect, float pxPerM, LineStyle s)
        {
            if (s.type == LineType.None)
            {
                return;
            }
            var halfW = Mathf.Max(1f, s.widthMeters * pxPerM * 0.5f);
            if (s.type == LineType.Solid)
            {
                EditorGUI.DrawRect(new Rect(xc - halfW, rect.y, halfW * 2f, rect.height), s.color);
                return;
            }

            // Dashed と Diamond は簡易的な破線表示を共有する。正確な見た目は生成テクスチャ側を優先する。
            const int dashes = 6;
            var dashH = rect.height / (dashes * 2);
            for (var i = 0; i < dashes; i++)
            {
                EditorGUI.DrawRect(new Rect(xc - halfW, rect.y + i * dashH * 2 + dashH * 0.5f, halfW * 2f, dashH), s.color);
            }
        }

        // -----------------------------------------------------------------
        // アルベドプレビューサムネイル
        // -----------------------------------------------------------------
        private void RefreshAlbedoPreview()
        {
            if (currentAsset == null)
            {
                return;
            }

            roadtexMessages.Clear();
            if (previewTex != null)
            {
                DestroyImmediate(previewTex);
            }
            var outcome = RoadtexPreview.RenderAlbedo(currentAsset.config, out previewTex);
            albedoPreview.image = previewTex;
            ShowRoadtexOutcome(outcome);
        }

        // -----------------------------------------------------------------
        // roadtex のバージョン、エラー、警告の表示
        // -----------------------------------------------------------------
        private void ShowRoadtexVersion()
        {
            if (RoadtexCli.TryReadVersion(out var version, out var problems))
            {
                roadtexVersionLabel.text = $"roadtex {version.version}";
                return;
            }
            roadtexVersionLabel.text = string.Empty;
            ShowRoadtexProblems(problems);
        }

        private void ShowRoadtexOutcome(RoadtexGenerateOutcome outcome)
        {
            ShowRoadtexProblems(outcome.Problems);
            if (!outcome.Succeeded)
            {
                return;
            }
            foreach (var warning in outcome.Result.warnings)
            {
                roadtexMessages.Add(new HelpBox($"{warning.path}: {warning.message}", HelpBoxMessageType.Warning));
            }
        }

        private void ShowRoadtexProblems(IReadOnlyList<RoadtexProblem> problems)
        {
            foreach (var problem in problems)
            {
                roadtexMessages.Add(new HelpBox(problem.ToString(), HelpBoxMessageType.Error));
            }
        }

        // -----------------------------------------------------------------
        // 出力フォルダーの参照 (OS のフォルダ選択ダイアログ、結果はプロジェクト相対に変換)
        // -----------------------------------------------------------------
        private void BrowseOutputFolder()
        {
            if (currentAsset == null)
            {
                return;
            }

            var current = currentAsset.config.output.outputFolder;
            if (string.IsNullOrEmpty(current))
            {
                current = "Assets";
            }

            // プロジェクトルート = Application.dataPath の親ディレクトリ (= Assets/ の上の階層)。
            var projectRoot = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
            var absStart = Path.IsPathRooted(current)
                ? current
                : Path.Combine(projectRoot, current);

            var selected = EditorUtility.OpenFolderPanel("Select Output Folder", absStart, string.Empty);
            if (string.IsNullOrEmpty(selected))
            {
                return;
            }

            var selectedNorm = selected.Replace('\\', '/');
            var projectNorm  = projectRoot.Replace('\\', '/');
            if (!selectedNorm.StartsWith(projectNorm))
            {
                EditorUtility.DisplayDialog(
                    "Road Asset Generator",
                    "Output folder must be inside the project (Assets/ or Packages/).",
                    "OK");
                return;
            }

            var relative = selectedNorm.Substring(projectNorm.Length).TrimStart('/');
            if (!relative.StartsWith("Assets") && !relative.StartsWith("Packages"))
            {
                EditorUtility.DisplayDialog(
                    "Road Asset Generator",
                    "Output folder must be inside Assets/ or Packages/.",
                    "OK");
                return;
            }

            Undo.RecordObject(currentAsset, "Set Output Folder");
            currentAsset.config.output.outputFolder = relative;
            EditorUtility.SetDirty(currentAsset);
            serializedObject.Update();
        }

        // -----------------------------------------------------------------
        // 生成
        // -----------------------------------------------------------------
        private void OnGenerate()
        {
            if (currentAsset == null)
            {
                return;
            }

            var paths = RoadAssetPaths.FromOutputConfig(currentAsset.config.output);
            var folder = paths.Folder;
            var prefix = paths.NamePrefix;

            if (!folder.StartsWith("Assets") && !folder.StartsWith("Packages"))
            {
                EditorUtility.DisplayDialog(
                    "Road Asset Generator",
                    $"Output folder must be inside the project (Assets/ or Packages/).\nCurrent: \"{folder}\"",
                    "OK");
                return;
            }

            var existing = RoadAssetGeneration.ExistingAssets(paths);
            if (existing.Count > 0 && !ConfirmOverwrite(existing))
            {
                return;
            }

            roadtexMessages.Clear();
            try
            {
                EditorUtility.DisplayProgressBar("Road Asset Generator", "Generating textures...", 0.5f);
                var outcome = RoadAssetGeneration.Run(currentAsset.config, existing.Count > 0);
                EditorUtility.ClearProgressBar();

                ShowRoadtexOutcome(outcome);
                if (!outcome.Succeeded)
                {
                    EditorUtility.DisplayDialog(
                        "Road Asset Generator",
                        $"Generation failed.\n\nErrors: {outcome.Problems.Count} (shown below the Generate button)",
                        "OK");
                    return;
                }
                var warnings = outcome.Result.warnings;

                Debug.Log($"[RoadAssetGenerator] Generated assets in {folder}");

                if (paths.Material != null)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(paths.Material);
                    if (mat != null)
                    {
                        Selection.activeObject = mat;
                        EditorGUIUtility.PingObject(mat);
                    }
                }
                EditorUtility.DisplayDialog(
                    "Road Asset Generator",
                    $"Successfully generated.\n\nFolder: {folder}\nName Prefix: {prefix}\n\n" +
                    $"Road dimensions: width {currentAsset.config.TotalWidthMeters:F2} m × tile length {currentAsset.config.output.textureLengthMeters:F1} m.\n" +
                    "Set the target mesh's UV tiling so the texture is mapped at 1 m = 1 unit." +
                    (warnings.Count > 0 ? $"\n\nWarnings: {warnings.Count} (shown below the Generate button)" : string.Empty),
                    "OK");
            }
            catch (System.Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Road Asset Generator", $"Error: {e.Message}", "OK");
            }
        }

        private static bool ConfirmOverwrite(IReadOnlyList<string> existing)
        {
            return EditorUtility.DisplayDialog(
                "Overwrite existing assets?",
                "The following files already exist and will be overwritten:\n\n" + string.Join("\n", existing),
                "Overwrite",
                "Cancel");
        }

        // -----------------------------------------------------------------
        // バインド済みフィールドの生成ヘルパー (セクション構築処理が上から下に読めるよう小さく保つ)
        // -----------------------------------------------------------------
        private static FloatField AddBoundFloat(VisualElement parent, SerializedProperty owner, string relativeName, string label, string tooltip = null)
        {
            var f = new FloatField(label);
            if (!string.IsNullOrEmpty(tooltip))
            {
                f.tooltip = tooltip;
            }
            f.BindProperty(owner.FindPropertyRelative(relativeName));
            parent.Add(f);
            return f;
        }

        private static ColorField AddBoundColor(VisualElement parent, SerializedProperty owner, string relativeName, string label)
        {
            var f = new ColorField(label);
            f.BindProperty(owner.FindPropertyRelative(relativeName));
            parent.Add(f);
            return f;
        }

        private static EnumField AddBoundEnum(VisualElement parent, SerializedProperty owner, string relativeName, string label, string tooltip = null)
        {
            var f = new EnumField(label);
            if (!string.IsNullOrEmpty(tooltip))
            {
                f.tooltip = tooltip;
            }
            f.BindProperty(owner.FindPropertyRelative(relativeName));
            parent.Add(f);
            return f;
        }

        private static VisualElement NewLaneSubSection(string heading)
        {
            var section = new VisualElement();
            section.AddToClassList("lane-sub-section");
            section.Add(new Label(heading) { style = { unityFontStyleAndWeight = FontStyle.Bold } });
            return section;
        }

        // -----------------------------------------------------------------
        // その他のヘルパー
        // -----------------------------------------------------------------
        private static VisualTreeAsset LoadUxml()
        {
            var guids = AssetDatabase.FindAssets("RoadAssetGeneratorWindow t:VisualTreeAsset");
            foreach (var g in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".uxml"))
                {
                    return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(p);
                }
            }
            return null;
        }

        private static RoadConfig JsonClone(RoadConfig c)
        {
            var clone = new RoadConfig();
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(c), clone);
            return clone;
        }

        private void OnDisable()
        {
            if (previewTex != null)
            {
                DestroyImmediate(previewTex);
            }
            if (tempAsset != null)
            {
                DestroyImmediate(tempAsset);
            }
        }
    }
}
#endif
