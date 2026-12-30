using System.IO;
using UnityEditor;
using UnityEngine;

namespace MrX.StageCreator
{
    public class StageDatabasePage
    {
        public SerializedObject StageDatabaseSerializedObject { get; protected set; }

        protected SerializedProperty stagesProperty;
        protected SerializedProperty StagesProperty
        {
            get
            {
                if (stagesProperty == null)
                {
                    if (StageDatabaseSerializedObject == null) return null;
                    stagesProperty = StageDatabaseSerializedObject.FindProperty("stages");
                    ValidateStages();
                }
                return stagesProperty;
            }
        }

        protected ReorderableListView<StageListItem> stagesListView;
        protected ReorderableListView<StageListItem> StagesListView
        {
            get
            {
                if (stagesListView == null)
                {
                    stagesListView = new ReorderableListView<StageListItem>(StageCreatorWindow.Instance, StagesProperty);
                    stagesListView.onItemDoubleClicked += OnStageDoubleClicked;

                    StagesListView.Select(0);
                }
                return stagesListView;
            }
        }

        protected StageUnlockConditionsList UnlockConditionsList { get; set; }

        public SerializedObject GetStageObject(int index)
        {
            if (index == -1 && StageDatabaseSerializedObject.targetObject is StageDatabase database && database.TowerStage != null)
                return new SerializedObject(database.TowerStage);
            return StagesListView[index].StageObject;
        }

        protected Vector2 scrollPosition = Vector2.zero;

        public SerializedObject DoubleClickedStageObject { get; protected set; }
        public int DoubleClickedStageIndex { get; protected set; }

        protected GUIStyle stageTextStyle;
        protected GUIStyle openButtonStyle;
        private StageDifficulty playtestDifficulty;
        private Vector2 detailsScroll;

        public StageDatabasePage(SerializedObject stageDatabaseSerializedObject)
        {
            StageDatabaseSerializedObject = stageDatabaseSerializedObject;
        }

        protected virtual void OnStageDoubleClicked(StageListItem stageObject)
        {
            DoubleClickedStageObject = stageObject.StageObject;
            DoubleClickedStageIndex = stageObject.Index;
            StageCreatorWindow.Instance.OpenPage(StageCreatorWindow.PageType.Stage);
        }

        protected virtual void ValidateStages()
        {
            var changed = false;
            for (int i = 0; i < stagesProperty.arraySize; i++)
            {
                var stageProperty = stagesProperty.GetArrayElementAtIndex(i);

                if (stageProperty.objectReferenceValue == null)
                {
                    stagesProperty.DeleteArrayElementAtIndex(i);
                    i--;
                    changed = true;
                }
            }

            if (changed)
            {
                stagesProperty.serializedObject.ApplyModifiedProperties();
            }
        }

        public virtual void Open()
        {
            StagesListView.Select(0);
        }

        public void Draw()
        {
            EditorGUILayout.BeginHorizontal();

            DrawStagesHierarchyGUI();

            if (StagesListView.SelectedItem != null)
            {
                detailsScroll = EditorGUILayout.BeginScrollView(detailsScroll);

                if (StagesListView.SelectedItem != null)
                {
                    DrawStageData(StagesListView.SelectedItem);
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.EndHorizontal();
        }

        protected virtual void DrawStageData(StageListItem selectedStage)
        {
            if (stageTextStyle == null) stageTextStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 20 };
            if (openButtonStyle == null) openButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fixedHeight = 50, fixedWidth = 100 };

            var stageSerializedObject = selectedStage.StageObject;

            var stageNameProperty = stageSerializedObject.FindProperty("stageName");
            var stageImageProperty = stageSerializedObject.FindProperty("stageImage");
            var showStageObjectiveProperty = stageSerializedObject.FindProperty("showStageObjective");
            var stageObjectiveProperty = stageSerializedObject.FindProperty("stageObjective");
            var musicProperty = stageSerializedObject.FindProperty("stageMusic");
            var showAbilitySelectorProperty = stageSerializedObject.FindProperty("showAbilitySelector");
            var abilityRerollPriceProperty = stageSerializedObject.FindProperty("abilityRerollPrice");
            var nextAbilityRerollMultiplierProperty = stageSerializedObject.FindProperty("nextAbilityRerollMultiplier");

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Edit", openButtonStyle))
            {
                OnStageDoubleClicked(StagesListView.SelectedItem);
            }

            GUILayout.Space(10f);

            EditorGUILayout.LabelField($"Stage {StagesListView.SelectedItem.Index + 1} - {stageNameProperty.stringValue}", stageTextStyle, GUILayout.Height(50));

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10f);

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();

            EditorGUILayout.BeginHorizontal();
            var nameLabel = new GUIContent("Stage Name");
            GUILayout.Label(nameLabel, GUILayout.Width(100));
            EditorGUILayout.PropertyField(stageNameProperty, new GUIContent(), GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(stageSerializedObject.FindProperty("energyCost"), new GUIContent("Run Energy Cost"));

            EditorGUILayout.BeginHorizontal();
            var useObjectiveLabel = new GUIContent("Show Objective");
            GUILayout.Label(useObjectiveLabel, GUILayout.Width(100));
            EditorGUILayout.PropertyField(showStageObjectiveProperty, new GUIContent(), GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            var objectiveLabel = new GUIContent("Stage Objective");
            GUILayout.Label(objectiveLabel, GUILayout.Width(100));
            stageObjectiveProperty.stringValue = GUILayout.TextArea(stageObjectiveProperty.stringValue, GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            var imageLabel = new GUIContent("Stage Image");
            GUILayout.Label(imageLabel, GUILayout.Width(100));
            EditorGUILayout.PropertyField(stageImageProperty, new GUIContent(), GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            var musicLabel = new GUIContent("Stage Music");
            GUILayout.Label(musicLabel, GUILayout.Width(100));
            EditorGUILayout.PropertyField(musicProperty, new GUIContent(), GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            var abilitiesLabel = new GUIContent("Use Start Ability");
            GUILayout.Label(abilitiesLabel, GUILayout.Width(100));
            EditorGUILayout.PropertyField(showAbilitySelectorProperty, new GUIContent(), GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10f);

            DrawMultipliers(stageSerializedObject);
            DrawEnemyCombatStats(stageSerializedObject);
            DrawEnemyAppearance(stageSerializedObject);
            DrawDifficultyPlaytest(stageSerializedObject, selectedStage.Index);

            GUILayout.Space(10f);

            DrawAbilitiesRerollSettings(stageSerializedObject);

            GUILayout.Space(10f);

            if (UnlockConditionsList == null || UnlockConditionsList.SerializedObject.targetObject != stageSerializedObject.targetObject)
            {
                UnlockConditionsList = new StageUnlockConditionsList(stageSerializedObject);
            }

            UnlockConditionsList.Draw();

            stageSerializedObject.ApplyModifiedProperties();
        }

        private void DrawDifficultyPlaytest(SerializedObject stageObject, int stageIndex)
        {
            EditorGUILayout.Space();
            var enabled = stageObject.FindProperty("enableDifficulties");
            EditorGUILayout.PropertyField(enabled, new GUIContent("Enable Difficulties"));
            if (!enabled.boolValue) return;

            if (stageObject.targetObject is StageData campaign && campaign.CampaignNumber > 0)
            {
                EditorGUILayout.LabelField(
                    $"{campaign.GetCampaignCode(StageDifficulty.Basic)} Cơ bản  ·  " +
                    $"{campaign.GetCampaignCode(StageDifficulty.Intermediate)} Trung  ·  " +
                    $"{campaign.GetCampaignCode(StageDifficulty.Hard)} Khó  ·  " +
                    $"{campaign.GetCampaignCode(StageDifficulty.Nightmare)} Ác mộng");
            }

            EditorGUILayout.LabelField("Basic", "Damage ×1   HP ×1");
            EditorGUILayout.PropertyField(stageObject.FindProperty("intermediateDamageFactor"), new GUIContent("Intermediate Damage"));
            EditorGUILayout.PropertyField(stageObject.FindProperty("intermediateHpFactor"), new GUIContent("Intermediate HP"));
            EditorGUILayout.PropertyField(stageObject.FindProperty("hardDamageFactor"), new GUIContent("Hard Damage"));
            EditorGUILayout.PropertyField(stageObject.FindProperty("hardHpFactor"), new GUIContent("Hard HP"));

            if (stageObject.targetObject is StageData { CampaignNumber: > 0 })
            {
                EditorGUILayout.PropertyField(stageObject.FindProperty("expectedAttackPower"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("basicTuning"), true);
                EditorGUILayout.PropertyField(stageObject.FindProperty("intermediateTuning"), true);
                EditorGUILayout.PropertyField(stageObject.FindProperty("hardTuning"), true);
            }

            DrawNightmareSettings(stageObject);

            bool isChallenge = StageCreatorWindow.Instance.IsChallengeAuthoring;
            if (isChallenge || stageObject.targetObject is StageData { CampaignNumber: > 0 })
            {
                EditorGUILayout.PropertyField(stageObject.FindProperty("bossHpFactor"), new GUIContent("Boss HP"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("bossDamageFactor"), new GUIContent("Boss Damage"));
            }

            if (isChallenge)
            {
                EditorGUILayout.PropertyField(stageObject.FindProperty("waveRecoveryFactor"), new GUIContent("Wave Recovery"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("evilChestCurrentHpCost"), new GUIContent("Evil Chest HP Cost"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("useChallengeBossPatterns"), new GUIContent("Challenge Boss Patterns"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("showLowHealthWarning"), new GUIContent("Low Health Warning"));
            }

            if (stageObject.FindProperty("hardDamageFactor").floatValue < stageObject.FindProperty("intermediateDamageFactor").floatValue ||
                stageObject.FindProperty("hardHpFactor").floatValue < stageObject.FindProperty("intermediateHpFactor").floatValue)
                EditorGUILayout.HelpBox("Hard uses at least the Intermediate multiplier for each stat.", MessageType.Warning);

            playtestDifficulty = (StageDifficulty)EditorGUILayout.EnumPopup("Start at Difficulty", playtestDifficulty);
            if (stageIndex > 0 || playtestDifficulty != StageDifficulty.Basic)
                EditorGUILayout.HelpBox("The isolated profile pre-fills the selected stage and difficulty prerequisites so you can test combat immediately.", MessageType.Info);
            if (!StageDifficultyPlaytest.CanStart)
                EditorGUILayout.HelpBox("Keep Main Menu loaded alongside Game to launch the difficulty playtest.", MessageType.Info);

            using (new EditorGUI.DisabledScope(!StageDifficultyPlaytest.CanStart))
            {
                if (!GUILayout.Button("Play Difficulty Trial")) return;
                stageObject.ApplyModifiedProperties();
                var database = (StageDatabase)StageDatabaseSerializedObject.targetObject;
                var challengeDatabase = AssetDatabase.GetAssetPath(database) == StageDifficultyTrial.ChallengeDatabasePath
                    ? database : null;
                StageDifficultyPlaytest.Start((StageData)stageObject.targetObject, playtestDifficulty, challengeDatabase);
            }
        }

        internal static void DrawNightmareSettings(SerializedObject stageObject)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Nightmare", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareEndless"), new GUIContent("Endless",
                "Repeat this stage after its last room in Nightmare."));
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareCycleHpStep"), new GUIContent("Enemy HP Step",
                "Added at Nightmare start and after each full cycle. 0.15 adds 15% of Hard HP per step, up to 2.5× Hard HP."));
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareCycleDamageStep"), new GUIContent("Enemy Damage Step",
                "Added at Nightmare start and after each full cycle. 0.08 adds 8% of Hard damage per step, up to 1.5× Hard damage."));
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareBossHpFactor"), new GUIContent("Nightmare Boss HP",
                "Overrides the Boss HP multiplier. Use 0 to share the same multiplier as other difficulties."));
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareBossDamageFactor"), new GUIContent("Nightmare Boss Damage",
                "Overrides the Boss Damage multiplier. Use 0 to share the same multiplier as other difficulties."));
            EditorGUILayout.PropertyField(stageObject.FindProperty("nightmareBossStoneReward"), true);
        }

        protected virtual void DrawAbilitiesRerollSettings(SerializedObject serializedObject)
        {
            var abilityRerollPriceProperty = serializedObject.FindProperty("abilityRerollPrice");
            var nextAbilityRerollMultiplierProperty = serializedObject.FindProperty("nextAbilityRerollMultiplier");

            GUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Abilities Reroll Price", GUILayout.Width(120));
            EditorGUILayout.PropertyField(abilityRerollPriceProperty, GUIContent.none, GUILayout.Width(120));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Next Reroll Multiplier", GUILayout.Width(120));
            EditorGUILayout.PropertyField(nextAbilityRerollMultiplierProperty, GUIContent.none, GUILayout.Width(120));
            GUILayout.EndHorizontal();
        }

        protected virtual void DrawMultipliers(SerializedObject stageSerializedObject)
        {
            var enemyDamageMultiplier = stageSerializedObject.FindProperty("enemyDamageMulitplier");
            var enemyDamageMultiplierRoomStep = stageSerializedObject.FindProperty("enemyDamageMultiplierRoomStep");
            var enemyDamageMultiplierWaveStep = stageSerializedObject.FindProperty("enemyDamageMultiplierWaveStep");

            if (enemyDamageMultiplier.floatValue < 0f) enemyDamageMultiplier.floatValue = 0f;
            if (enemyDamageMultiplierRoomStep.floatValue < 0f) enemyDamageMultiplierRoomStep.floatValue = 0f;
            if (enemyDamageMultiplierWaveStep.floatValue < 0f) enemyDamageMultiplierWaveStep.floatValue = 0f;

            var enemyHPMultiplier = stageSerializedObject.FindProperty("enemyHPMulitplier");
            var enemyHPMultiplierRoomStep = stageSerializedObject.FindProperty("enemyHPMultiplierRoomStep");
            var enemyHPMultiplierWaveStep = stageSerializedObject.FindProperty("enemyHPMultiplierWaveStep");

            if (enemyHPMultiplier.floatValue < 0f) enemyHPMultiplier.floatValue = 0f;
            if (enemyHPMultiplierRoomStep.floatValue < 0f) enemyHPMultiplierRoomStep.floatValue = 0f;
            if (enemyHPMultiplierWaveStep.floatValue < 0f) enemyHPMultiplierWaveStep.floatValue = 0f;

            EditorGUILayout.BeginHorizontal(GUI.skin.box);

            EditorGUILayout.BeginVertical();

            EditorGUILayout.LabelField("Enemy Damage Multiplier", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(enemyDamageMultiplier, new GUIContent("Stage Multiplier"));
            EditorGUILayout.PropertyField(enemyDamageMultiplierRoomStep, new GUIContent("Multiplier Room Step"));
            EditorGUILayout.PropertyField(enemyDamageMultiplierWaveStep, new GUIContent("Multiplier Wave Step"));

            EditorGUILayout.EndVertical();

            GUILayout.Space(10f);

            EditorGUILayout.BeginVertical();

            EditorGUILayout.LabelField("Enemy HP Multiplier", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(enemyHPMultiplier, new GUIContent("Stage Multiplier"));
            EditorGUILayout.PropertyField(enemyHPMultiplierRoomStep, new GUIContent("Multiplier Room Step"));
            EditorGUILayout.PropertyField(enemyHPMultiplierWaveStep, new GUIContent("Multiplier Wave Step"));

            EditorGUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            EditorGUILayout.EndHorizontal();
        }

        private static void DrawEnemyCombatStats(SerializedObject stageObject)
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Chỉ số quái và boss", EditorStyles.boldLabel);
                var scaleToPlayerLevel = stageObject.FindProperty("scaleEnemiesToPlayerLevel");
                var level = stageObject.FindProperty("enemyPcLevel");
                var healthBonus = stageObject.FindProperty("enemyHealthBonus");
                var attackBonus = stageObject.FindProperty("enemyAttackBonus");
                var accuracy = stageObject.FindProperty("enemyAccuracyBonus");
                var defence = stageObject.FindProperty("enemyDefenceBonus");

                EditorGUILayout.PropertyField(scaleToPlayerLevel,
                    new GUIContent("Theo cấp tài khoản", scaleToPlayerLevel.tooltip));
                if (scaleToPlayerLevel.boolValue)
                {
                    if (stageObject.targetObject is StageData { CampaignNumber: > 0 })
                        EditorGUILayout.PropertyField(level, new GUIContent("Mốc cấp quái Kiếm Thế", level.tooltip));
                    EditorGUILayout.PropertyField(healthBonus, new GUIContent("Sinh lực cộng thêm", healthBonus.tooltip));
                    EditorGUILayout.PropertyField(attackBonus, new GUIContent("ATK cộng thêm", attackBonus.tooltip));
                    EditorGUILayout.LabelField("HP và ATK của từng điểm sinh cũng được cộng sau khi áp dụng các hệ số.",
                        EditorStyles.wordWrappedMiniLabel);
                }
                else
                {
                    EditorGUILayout.PropertyField(level, new GUIContent("Cấp cố định theo bảng PC", level.tooltip));
                }

                EditorGUILayout.PropertyField(accuracy, new GUIContent("Điểm đánh trúng cộng thêm", accuracy.tooltip));
                EditorGUILayout.PropertyField(defence, new GUIContent("Điểm phòng thủ cộng thêm", defence.tooltip));
            }
        }

        private static void DrawEnemyAppearance(SerializedObject stageObject)
        {
            using (new EditorGUILayout.VerticalScope(GUI.skin.box))
            {
                EditorGUILayout.LabelField("Ánh sáng quái và boss", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(stageObject.FindProperty("enemyBodyBrightnessPercent"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("enemySpecularBrightnessPercent"));
                EditorGUILayout.PropertyField(stageObject.FindProperty("enemyBodyLightTint"));
            }
        }

        protected void DrawStagesHierarchyGUI()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(300));

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUI.skin.box, GUILayout.Width(300), GUILayout.Height(StagesListView.GetListHeight()));
            scrollPosition.x = 0;

            StagesListView.Draw();

            EditorGUILayout.EndScrollView();

            StageDatabaseSerializedObject.ApplyModifiedProperties();

            var buttonsRect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));

            var buttonWidth = (300 - 20) / 3f;

            var createButtonRect = new Rect(buttonsRect);
            createButtonRect.x += 5f;
            createButtonRect.width = buttonWidth;

            var cloneButtonRect = new Rect(createButtonRect);
            cloneButtonRect.x += buttonWidth + 5f;

            var deleteButtonRect = new Rect(cloneButtonRect);
            deleteButtonRect.x += buttonWidth + 5f;

            if (GUI.Button(createButtonRect, "Create"))
            {
                CreateStage();
            }

            GUI.enabled = StagesListView.SelectedItem != null;
            if (GUI.Button(cloneButtonRect, "Duplicate"))
            {
                DuplicateStageAsset(StagesListView.SelectedItem.StageObject);
            }

            if (GUI.Button(deleteButtonRect, "Delete"))
            {
                DeleteStageAsset(StagesListView.SelectedItem.StageObject);
            }
            GUI.enabled = true;

            DrawTower();
            EditorGUILayout.EndVertical();
        }

        private void DrawTower()
        {
            GUILayout.Space(12f);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Thiên Tầng Tháp", EditorStyles.boldLabel);
                var property = StageDatabaseSerializedObject.FindProperty("towerStage");
                EditorGUILayout.PropertyField(property, new GUIContent("Màn sinh tồn"));
                StageDatabaseSerializedObject.ApplyModifiedProperties();
                var stage = property.objectReferenceValue as StageData;
                if (stage == null) return;

                bool valid = StageDatabase.IsValidTowerLayout(stage);
                EditorGUILayout.HelpBox(valid
                    ? $"{stage.GetRoom(0).Waves.Length} wave boss · 1 lượt/ngày · đặt lại 00:00 UTC."
                    : "Cần một phòng. Mỗi wave cần một boss khác nhau, nhóm 0 và không có rương.", valid ? MessageType.Info : MessageType.Warning);
                if (GUILayout.Button("Sửa phòng và wave"))
                {
                    DoubleClickedStageObject = new SerializedObject(stage);
                    DoubleClickedStageIndex = -1;
                    StageCreatorWindow.Instance.OpenPage(StageCreatorWindow.PageType.Stage);
                    return;
                }
                using (new EditorGUI.DisabledScope(!valid || !StageDifficultyPlaytest.CanStart))
                    if (GUILayout.Button("Chơi thử với hồ sơ riêng")) StageDifficultyPlaytest.StartTower();
            }
        }

        public void DuplicateStageAsset(SerializedObject copyFrom)
        {
            var newStageData = CreateStageAsset(); ;
            StagesProperty.arraySize++;
            StagesProperty.GetArrayElementAtIndex(StagesProperty.arraySize - 1).objectReferenceValue = newStageData;

            StageDatabaseSerializedObject.ApplyModifiedProperties();
            StageDatabaseSerializedObject.Update();

            var copyTo = new SerializedObject(newStageData);

            copyTo.CopyFromSerializedObject(copyFrom);

            copyTo.ApplyModifiedProperties();

            StagesListView.RefreshList();
            StagesListView.SelectLast();
        }

        public void DeleteStageAsset(SerializedObject stageObject)
        {
            if (StagesListView.Count <= 1)
            {
                Debug.LogWarning("Cannot delete the last stage asset.");
                return;
            }

            var stageAsset = stageObject.targetObject;

            var path = AssetDatabase.GetAssetPath(stageAsset);

            for (int i = 0; i < StagesProperty.arraySize; i++)
            {
                if (StagesProperty.GetArrayElementAtIndex(i).objectReferenceValue == stageAsset)
                {
                    StagesProperty.DeleteArrayElementAtIndex(i);
                    break;
                }
            }

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();

            StagesListView.Deselect();

            StageDatabaseSerializedObject.ApplyModifiedProperties();

            StagesListView.RefreshList();
        }

        public void CreateStage()
        {
            StagesProperty.arraySize++;
            StagesProperty.GetArrayElementAtIndex(StagesProperty.arraySize - 1).objectReferenceValue = CreateStageAsset();

            StageDatabaseSerializedObject.ApplyModifiedProperties();
            StageDatabaseSerializedObject.Update();

            StagesListView.RefreshList();
            StagesListView.SelectLast();
        }

        protected virtual StageData CreateStageAsset()
        {
            var baseFileName = "Stage Data";
            var folderPath = "Assets/The Archer/Scriptables/Stages";
            var extension = ".asset";

            var stageFileName = GetAvailableAssetName(folderPath, baseFileName, extension);

            // Create instance
            var asset = ScriptableObject.CreateInstance<StageData>();

            // Save to disk
            var fullPath = Path.Combine(folderPath, stageFileName + extension);
            AssetDatabase.CreateAsset(asset, fullPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return asset;
        }

        public string GetAvailableAssetName(string folderPath, string baseName, string extension)
        {
            var index = 1;
            string formattedName;
            string fullPath;
            do
            {
                formattedName = $"{baseName} {index:000}"; // e.g. Name 001
                fullPath = Path.Combine(folderPath, formattedName + extension);
                index++;
            } while (File.Exists(fullPath));

            return formattedName;
        }

        public virtual void OnSceneGUI(SceneView sceneView)
        {

        }
    }
}
