using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Achievements;
using MrX.Armory;
using MrX.Enemy;
using UnityEditor;
using UnityEngine;
using static MrX.EditorTools.ProgressionBalanceModel;

namespace MrX.EditorTools
{
    public sealed class ProgressionBalanceWindow : EditorWindow
    {
        private const string MenuPath = "Tools/MrX Studio/Progression Balance";
        [SerializeField] private double minutesPerDay = 30;
        [SerializeField] private string telemetryFolder;
        [SerializeField] private int stageIndex, cycle;
        [SerializeField] private StageDifficulty difficulty;
        [SerializeField] private bool includeTrialBosses = true;
        [SerializeField] private bool matchEquipment;
        [SerializeField] private bool includeLosses;
        [SerializeField] private string[] selectedIds;
        [SerializeField] private int[] levels;
        private AchievementsDatabase database;
        private AbstractEnemiesDatabase enemies;
        private List<BalanceTelemetryReader.Run> runs;
        private List<BalanceTelemetryReader.Boss> samples;
        private RunEconomyStats economy;
        private Vector2 scroll;
        private int skippedRows;
        private string runReadError, bossReadError;

        [MenuItem(MenuPath)]
        private static void OpenFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Open);
        private static void Open()
        {
            var window = GetWindow<ProgressionBalanceWindow>();
            window.titleContent = new GUIContent("Cân bằng tiến trình");
            window.minSize = new Vector2(550, 460);
        }

        private void OnEnable()
        {
            database = Resources.Load<AchievementsDatabase>(AchievementsDatabase.ResourcePath);
            enemies = AssetDatabase.LoadAssetAtPath<AbstractEnemiesDatabase>("Assets/The Archer/Scriptables/Enemies Database.asset");
            int count = Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>().Count(slot => slot != EquipmentSlot.SecondRing);
            Array.Resize(ref selectedIds, count);
            Array.Resize(ref levels, count);
            if (string.IsNullOrEmpty(telemetryFolder)) telemetryFolder = BalanceTelemetryReader.DefaultDirectory;
            LoadSamples();
            EditorApplication.playModeStateChanged += ReloadAfterPlay;
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= ReloadAfterPlay;

        private void OnFocus() => LoadSamples();

        private void ReloadAfterPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            LoadSamples();
            Repaint();
        }

        private void LoadSamples()
        {
            if (string.IsNullOrWhiteSpace(telemetryFolder)) return;
            BalanceTelemetryReader.TryReadRuns(telemetryFolder, out runs, out int ignoredRuns, out runReadError);
            BalanceTelemetryReader.TryReadBosses(telemetryFolder, out samples, out int ignoredBosses, out bossReadError);
            skippedRows = ignoredRuns + ignoredBosses;
        }

        private StageData SelectedStage => database.stages.GetStageData(stageIndex);

        private void OnGUI()
        {
            if (!database || !database.armory || !database.stages || database.stages.StagesAmount == 0)
            {
                EditorGUILayout.HelpBox("Thiếu Armory hoặc Stage Database.", MessageType.Error);
                return;
            }
            using var view = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = view.scrollPosition;
            DrawInputs();
            DrawMilestones(DrawLoadout());
            DrawBosses();
        }

        private void DrawInputs()
        {
            EditorGUILayout.LabelField("Dữ liệu đầu vào", EditorStyles.boldLabel);
            stageIndex = Mathf.Clamp(stageIndex, 0, database.stages.StagesAmount - 1);
            stageIndex = EditorGUILayout.Popup("Ải đối chiếu", stageIndex,
                database.stages.Stages.Select(stage => stage ? stage.StageName : "Thiếu ải").ToArray());
            difficulty = SelectedStage && SelectedStage.UsesDifficulties
                ? (StageDifficulty)EditorGUILayout.EnumPopup("Độ khó", difficulty) : StageDifficulty.Basic;
            using (new EditorGUILayout.HorizontalScope())
            {
                string folder = EditorGUILayout.DelayedTextField("Thư mục CSV", telemetryFolder);
                if (GUILayout.Button("Chọn…", GUILayout.Width(65)))
                {
                    string chosen = EditorUtility.OpenFolderPanel("Chọn thư mục Run Telemetry", telemetryFolder, "");
                    if (!string.IsNullOrEmpty(chosen)) folder = chosen;
                }
                bool reload = GUILayout.Button("Đọc lại", GUILayout.Width(70));
                if (folder != telemetryFolder || reload)
                {
                    telemetryFolder = string.IsNullOrWhiteSpace(folder) ? BalanceTelemetryReader.DefaultDirectory : folder;
                    LoadSamples();
                }
            }
            if (!string.IsNullOrEmpty(runReadError)) EditorGUILayout.HelpBox(runReadError, MessageType.Warning);
            if (skippedRows > 0) EditorGUILayout.LabelField($"Bỏ qua {skippedRows} dòng tiếp tục, trùng, dang dở hoặc sai định dạng.");
            includeLosses = EditorGUILayout.Toggle("Tính cả lượt thua", includeLosses);
            economy = new RunEconomyStats(runs, SelectedStage ? SelectedStage.StageId : null, difficulty, includeLosses);
            EditorGUILayout.LabelField($"Telemetry · {economy.MatchingCount:N0} lượt, {economy.Wins:N0} thắng");
            if (economy.SampleCount > 0)
            {
                EditorGUILayout.LabelField($"Trung bình · {economy.SampleCount:N0} mẫu", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Vàng / Ngọc ròng mỗi lượt", $"{economy.Gold:N1} / {economy.Gems:N1}");
                EditorGUILayout.LabelField("XP tài khoản mỗi lượt", $"{economy.Xp:N1}");
                EditorGUILayout.LabelField("Phút gameplay mỗi lượt", $"{economy.Minutes:0.00}");
                EditorGUILayout.LabelField("Tỷ lệ thắng đo được", (economy.Wins / (double)economy.MatchingCount).ToString("P0"));
            }
            else
            {
                string message = SelectedStage && SelectedStage.IsEndless(difficulty) && !includeLosses
                    ? "Nightmare vô hạn. Bật Tính cả lượt thua để xem các lượt đã chốt thưởng."
                    : $"Chưa có {(includeLosses ? "lượt đã chốt thưởng" : "lượt clear")} từ đầu ở đúng ải và độ khó này. Bảng sẽ tính khi có telemetry phù hợp.";
                EditorGUILayout.HelpBox(message, MessageType.Info);
            }
            minutesPerDay = Input("Phút chơi / ngày", minutesPerDay);
            EditorGUILayout.Space();
        }

        private static double Input(string label, double value)
        {
            value = EditorGUILayout.DoubleField(label, value);
            return double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, value);
        }

        private Budget DrawLoadout()
        {
            EditorGUILayout.LabelField("Bộ trang bị đang cân bằng", EditorStyles.boldLabel);
            var budget = new Budget();
            int slotIndex = 0;
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                if (slot == EquipmentSlot.SecondRing) continue;
                int row = slotIndex++;
                var choices = database.armory.Items.Where(item => item && item.RuneTargetSlot == slot).Distinct().ToArray();
                if (choices.Length == 0)
                {
                    budget.Unknown.Add("Thiếu nhóm " + slot);
                    continue;
                }
                int index = Array.FindIndex(choices, item => item.Id == selectedIds[row]);
                if (index < 0) index = Array.FindIndex(choices, item => item.IsDefaultItem || item.IsUnlockedByDefault);
                using (new EditorGUILayout.HorizontalScope())
                {
                    index = EditorGUILayout.Popup(slot.ToString(), Math.Max(0, index),
                        choices.Select(item => item.ItemName + " · " + item.GetItemLevel(0)?.ItemRarity).ToArray());
                    var item = choices[index];
                    if (selectedIds[row] != item.Id) levels[row] = 1;
                    selectedIds[row] = item.Id;
                    GUILayout.Label("Lv.", GUILayout.Width(22));
                    levels[row] = Mathf.Clamp(EditorGUILayout.IntField(levels[row], GUILayout.Width(40)), 1, Math.Max(1, item.ItemLevelCount));
                    var price = ItemBudget(item, levels[row]);
                    budget.Add(price);
                    GUILayout.Label(price.Format(), EditorStyles.wordWrappedMiniLabel, GUILayout.Width(115));
                }
            }
            EditorGUILayout.HelpBox("Giá tính từ cấp đã nhập. Mốc cả kho lấy cấp 1 cho từng món và giả định nâng bằng tiền.", MessageType.None);
            EditorGUILayout.Space();
            return budget;
        }

        private void DrawMilestones(Budget set)
        {
            EditorGUILayout.LabelField("Mốc tiến trình", EditorStyles.boldLabel);
            var all = new Budget();
            var items = database.armory.Items.Where(item => item).Distinct().ToList();
            foreach (var item in items) all.Add(ItemBudget(item, 1));
            var permanent = PermanentBudget(database);
            BudgetRow("Max bộ đã chọn", set);
            BudgetRow($"Max cả kho ({items.Count} món)", all);
            BudgetRow("Max nâng cấp vĩnh viễn", permanent);
            all.Add(permanent);
            BudgetRow("Cả kho + nâng cấp vĩnh viễn", all);

            var accountGates = AccountGates(out long maxXp);
            foreach (var gate in accountGates)
                Milestone("Mở " + gate.Page, $"{gate.Xp:N0} XP", Attempts(gate.Xp, economy.Xp));
            if (maxXp >= 0) Milestone("Cấp tài khoản tối đa", $"{maxXp:N0} XP", Attempts(maxXp, economy.Xp));

            if (database.featureUnlocks != null)
                foreach (var gate in database.featureUnlocks)
                {
                    var requirement = database.achievements.Find(row => row != null && row.id == gate.achievementId);
                    if (requirement == null) continue;
                    var attempts = requirement.metric == AchievementMetric.StagesCleared
                        ? Attempts(requirement.target, economy.ClearsPerSample) : null;
                    Milestone("Mở " + gate.featureId, requirement.title, attempts);
                }
            for (int i = 1; i < database.stages.StagesAmount; i++)
            {
                var stage = database.stages.GetStageData(i);
                var gate = stage ? stage.GetDifficultyUnlock(i) : null;
                if (gate != null) DrawStageGate(stage, i, gate);
            }
            foreach (var hero in database.armory.Heroes.Where(hero => hero))
            {
                var price = HeroBudget(hero);
                int shardsRequired = HeroShardBudget(hero);
                double? rate = economy.ShardsPerSample(hero.Id);
                string details = shardsRequired <= 0 ? "" : rate.HasValue
                    ? $" · {rate.Value:N2} thẻ/lượt" : " · Chưa có log đo thẻ hero";
                double? currencyAttempts = price.Attempts(economy.Gold, economy.Gems);
                double? shardAttempts = Attempts(shardsRequired, rate ?? 0);
                double? attempts = currencyAttempts.HasValue && shardAttempts.HasValue
                    ? Math.Max(currencyAttempts.Value, shardAttempts.Value) : null;
                Milestone("Max hero " + hero.Name, $"{price.Format()} + {shardsRequired:N0} thẻ hero{details}", attempts);
            }

            var blockers = ImpossibleAchievements(database).ToArray();
            if (blockers.Length > 0)
                EditorGUILayout.HelpBox("Hoàn thành mọi thành tựu đang bị chặn" + Environment.NewLine +
                    string.Join(Environment.NewLine, blockers), MessageType.Warning);
            EditorGUILayout.HelpBox("Dự báo nâng cấp chưa gồm thời gian chờ rơi đồ, bảo hiểm rương và Rune. Mốc mở ải dùng số liệu riêng cho từng độ khó trên đường mở khóa.", MessageType.None);
            EditorGUILayout.Space();
        }

        private void DrawStageGate(StageData stage, int index, ClearStageThroughDifficultyCondition gate)
        {
            double seconds = 0;
            double attempts = 0;
            int minimumClears = 0;
            string missing = null;
            var required = gate.GetRequiredStage(database.stages, index);
            while (required)
            {
                for (int tier = 0; tier <= (int)gate.RequiredDifficulty; tier++)
                {
                    minimumClears++;
                    var tierDifficulty = (StageDifficulty)tier;
                    var group = runs.Where(run => !run.Trial && run.StageId == required.StageId && run.Difficulty == tierDifficulty).ToList();
                    int wins = group.Count(run => run.Won);
                    if (wins == 0)
                    {
                        missing ??= required.StageName + " " + tierDifficulty;
                        continue;
                    }
                    seconds += group.Sum(run => run.Seconds) / wins;
                    attempts += (double)group.Count / wins;
                }
                index = Array.IndexOf(database.stages.Stages, required);
                gate = required.GetDifficultyUnlock(index);
                if (gate == null) break;
                required = gate.GetRequiredStage(database.stages, index);
            }
            EditorGUILayout.LabelField("Mở " + stage.StageName, EditorStyles.boldLabel);
            string estimate = minimumClears == 0 ? "Chưa xác định được ải tiên quyết" :
                missing == null ? FormatTime(attempts, seconds / 60) :
                $"Tối thiểu {minimumClears} clear · Chưa có lượt thắng đo được ở {missing}";
            EditorGUILayout.LabelField(estimate, EditorStyles.wordWrappedLabel);
        }

        private void DrawBosses()
        {
            EditorGUILayout.LabelField("Boss · cấu hình và playtest", EditorStyles.boldLabel);
            if (!string.IsNullOrEmpty(bossReadError)) EditorGUILayout.HelpBox(bossReadError, MessageType.Warning);
            includeTrialBosses = EditorGUILayout.Toggle("Gồm mẫu Stage Trial", includeTrialBosses);
            matchEquipment = EditorGUILayout.Toggle("Khớp món và cấp đã chọn", matchEquipment);
            string key = string.Join("|", selectedIds.Select((id, index) => $"{id}:{levels[index]}"));
            if (difficulty == StageDifficulty.Nightmare)
                cycle = Math.Max(0, EditorGUILayout.IntField("Vòng Nightmare (0 = đầu)", cycle));
            int selectedCycle = difficulty == StageDifficulty.Nightmare ? cycle : 0;
            if (!enemies || !SelectedStage)
            {
                EditorGUILayout.HelpBox("Thiếu ải hoặc Enemies Database.", MessageType.Warning);
                return;
            }
            foreach (var boss in Bosses(SelectedStage, enemies, difficulty, selectedCycle))
            {
                EditorGUILayout.LabelField($"Phòng {boss.Room} · Wave {boss.Wave} · {boss.Types}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Boss HP ×{boss.HpFactor:0.###} · Sát thương ×{boss.DamageFactor:0.###}");
                var matching = samples.Where(sample => sample.StageId == SelectedStage.StageId && sample.Difficulty == difficulty &&
                    sample.Cycle == selectedCycle && sample.Types == boss.Types && sample.Room == boss.Room && sample.Wave == boss.Wave &&
                    (includeTrialBosses || !sample.Trial) && (!matchEquipment || sample.Equipment == key) &&
                    Math.Abs(sample.HpFactor - boss.HpFactor) < 0.001 &&
                    Math.Abs(sample.DamageFactor - boss.DamageFactor) < 0.001).ToList();
                if (matching.Count == 0) { EditorGUILayout.LabelField("Chưa có mẫu khớp hệ số boss."); continue; }
                int clears = matching.Count(sample => sample.Cleared);
                var health = matching.Where(sample => sample.MaxHp > 0).ToList();
                string damage = health.Count == 0 ? "—" : $"{health.Average(sample => 100d * sample.Damage / sample.MaxHp):0.#}% HP tối đa";
                string time = clears == 0 ? "—" : $"{matching.Where(sample => sample.Cleared).Average(sample => sample.Seconds):0.#} giây";
                EditorGUILayout.LabelField($"{clears}/{matching.Count} clear · TB clear {time} · TB chịu {damage}");
            }
            EditorGUILayout.HelpBox("Thời gian và sát thương thuộc cả wave boss, gồm quái đi kèm nếu có.", MessageType.None);
        }

        private static double? Attempts(long units, double rate) => units <= 0 ? 0 : rate > 0 ? Math.Ceiling(units / rate) : null;

        private void BudgetRow(string label, Budget budget) => Milestone(label, budget.Format(), budget.Attempts(economy.Gold, economy.Gems));

        private void Milestone(string name, string requirement, double? attempts)
        {
            EditorGUILayout.LabelField(name, EditorStyles.boldLabel);
            string estimate = economy.SampleCount == 0 ? "Chưa có lượt đo phù hợp" : "Thiếu dữ liệu để tính thời gian";
            if (attempts.HasValue && economy.SampleCount > 0)
                estimate = FormatTime(attempts.Value, attempts.Value * economy.Minutes);
            EditorGUILayout.LabelField($"{requirement}   |   {estimate}", EditorStyles.wordWrappedLabel);
        }

        private string FormatTime(double attempts, double totalMinutes)
        {
            string time = $"{attempts:N1} lượt · {totalMinutes / 60:N1} giờ";
            if (minutesPerDay > 0) time += $" · {Math.Ceiling(totalMinutes / minutesPerDay):N0} ngày";
            return time;
        }
    }

    internal sealed class RunEconomyStats
    {
        private readonly BalanceTelemetryReader.Run[] used;

        internal int MatchingCount { get; }
        internal int Wins { get; }
        internal int SampleCount => used.Length;
        internal double Gold { get; }
        internal double Gems { get; }
        internal double Xp { get; }
        internal double Minutes { get; }
        internal double ClearsPerSample => SampleCount == 0 ? 0 : Wins / (double)SampleCount;

        internal RunEconomyStats(IEnumerable<BalanceTelemetryReader.Run> runs, string stageId, StageDifficulty difficulty, bool includeLosses)
        {
            var matching = runs.Where(run => !run.Trial && run.StageId == stageId && run.Difficulty == difficulty).ToArray();
            var wins = matching.Where(run => run.Won).ToArray();
            MatchingCount = matching.Length;
            Wins = wins.Length;
            used = includeLosses ? matching : wins;
            if (SampleCount == 0) return;

            Gold = used.Average(run => run.Gold);
            Gems = used.Average(run => run.Gems);
            Xp = used.Average(run => run.Xp);
            Minutes = used.Average(run => run.Seconds) / 60;
        }

        internal double? ShardsPerSample(string heroId)
        {
            var measured = used.Where(run => run.HeroShards != null).ToArray();
            if (measured.Length == 0) return null;
            return measured.Average(run => run.HeroShards.TryGetValue(heroId, out int amount) ? amount : 0);
        }
    }
}
