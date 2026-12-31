using MrX.Audio;
using MrX.Combat;
using MrX.Currency;
using MrX.Rewards;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace MrX
{
    public class StageData : ScriptableObject
    {
        private const int DefaultEnemyPcLevel = 10;

        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [InspectorName("Bảng cân bằng Thiên Tầng Tháp"), Tooltip("Chỉ gắn cho Thiên Tầng Tháp. Các ải chiến dịch để trống.")]
        [SerializeField]
        private HeavenlyTowerBalanceSettings towerBalance;
        internal HeavenlyTowerBalanceSettings TowerBalance => towerBalance;

        [SerializeField, HideInInspector] protected string stageId;
        public string StageId => stageId;

        [SerializeField, HideInInspector] private int layoutRevision;
        [SerializeField, HideInInspector] private StageData previousRunLayout;

        public int LayoutRevision => layoutRevision;

        internal bool TryGetRunLayout(int savedRevision, out StageData layout)
        {
            layout = null;
            if (savedRevision < 0) return false;
            for (var candidate = this; candidate != null; candidate = candidate.previousRunLayout)
            {
                if (candidate.layoutRevision == savedRevision)
                {
                    layout = candidate;
                    return true;
                }
                if (candidate.layoutRevision < savedRevision ||
                    (candidate.previousRunLayout != null &&
                     candidate.previousRunLayout.layoutRevision >= candidate.layoutRevision)) break;
            }
            return false;
        }

        [InspectorName("Ảnh ải")]
        [SerializeField] protected Sprite stageImage;
        public Sprite StageImage => stageImage;

        [Header("Journey Encounter · Cảnh gặp boss ở sảnh")]
        [InspectorName("Tranh bản đồ hành trình"), Tooltip("Tranh dùng cho cảnh gặp boss kế tiếp ở sảnh. Để trống thì ải không có cảnh này.")]
        [SerializeField] private Texture2D journeyMap;
        [InspectorName("Mô hình boss trong cảnh hành trình")]
        [SerializeField] private GameObject journeyBossPrefab;
        [InspectorName("Dời vị trí hero trong cảnh hành trình"), Tooltip("Cộng thêm vào vị trí đứng mặc định của hero. Chỉ ảnh hưởng hình ảnh ở sảnh.")]
        [SerializeField] private Vector3 journeyHeroOffset;
        [InspectorName("Góc xoay hero trong cảnh hành trình (độ)"), Tooltip("Chỉ ảnh hưởng hình ảnh ở sảnh.")]
        [SerializeField] private float journeyHeroYaw;
        public Texture2D JourneyMap => journeyMap;
        public GameObject JourneyBossPrefab => journeyBossPrefab;
        internal Vector3 JourneyHeroOffset => journeyHeroOffset;
        internal float JourneyHeroYaw => journeyHeroYaw;

        [InspectorName("Tên ải"), Tooltip("Tên gốc tiếng Anh. Tên tiếng Việt trong game lấy từ bảng dịch theo tên này.")]
        [SerializeField] protected string stageName;
        public string StageName => stageName;

        [InspectorName("Số thứ tự ải chiến dịch"), Tooltip("Từ 1 đến 10. Đặt 0 cho ải không thuộc chiến dịch.")]
        [SerializeField, Min(0)] private int campaignNumber;
        public int CampaignNumber => campaignNumber;
        public string GetCampaignCode(StageDifficulty difficulty) => $"{campaignNumber}-{(int)difficulty + 1}";

        internal ClearStageThroughDifficultyCondition CampaignUnlockCondition => campaignNumber > 1
            ? GetDifficultyUnlock(campaignNumber - 1)
            : null;

        [Header("Run Energy · Năng lượng vào ải")]
        [InspectorName("Năng lượng mỗi lượt chơi"), Tooltip("Đặt 0 là vào ải miễn phí. Tiếp tục lượt đang dở không trừ thêm.")]
        [SerializeField, Min(0)] protected int energyCost = 5;
        public int EnergyCost => Mathf.Max(0, energyCost);

        [InspectorName("Hiện mục tiêu khi vào ải")]
        [SerializeField] protected bool showStageObjective = true;
        public bool ShowStageObjective => showStageObjective;

        [InspectorName("Nội dung mục tiêu")]
        [SerializeField, TextArea] protected string stageObjective;
        public string StageObjective => stageObjective;

        [InspectorName("Nhạc nền của ải")]
        [SerializeField] protected AudioData stageMusic;
        public AudioData StageMusic => stageMusic;

        [InspectorName("Cho chọn thẻ kỹ năng khi bắt đầu"), Tooltip("Tắt thì lượt mới vào thẳng trận, không mở bảng chọn thẻ đầu lượt.")]
        [SerializeField] protected bool showAbilitySelector;
        public bool ShowAbilitySelector => showAbilitySelector;

        [InspectorName("Hồ sơ chiến đấu thử theo bảng PC"), Tooltip("Dùng công thức và chỉ số nguồn PC để tính trận. Các ải thường để trống.")]
        [SerializeField] private PcPveProfile pcCombatProfile;
        public PcPveProfile PcCombatProfile => pcCombatProfile;

        [InspectorName("Hệ số sát thương gốc (×)"), Tooltip("Sát thương của quái = chỉ số quái × (hệ số này + bước theo phòng × số phòng + bước theo đợt × số đợt).")]
        [Space]
        [SerializeField] protected float enemyDamageMulitplier = 1f;
        [InspectorName("Sát thương tăng thêm mỗi phòng"), Tooltip("Cộng vào hệ số gốc sau mỗi phòng. Ví dụ 0.1 là mỗi phòng tăng 10% so với chỉ số gốc.")]
        [SerializeField] protected float enemyDamageMultiplierRoomStep = 0.1f;
        [InspectorName("Sát thương tăng thêm mỗi đợt"), Tooltip("Cộng vào hệ số gốc sau mỗi đợt quái trong phòng.")]
        [SerializeField] protected float enemyDamageMultiplierWaveStep = 0.02f;

        public float EnemyDamageMultiplier => enemyDamageMulitplier;
        public float EnemyDamageMultiplierRoomStep => enemyDamageMultiplierRoomStep;
        public float EnemyDamageMultiplierWaveStep => enemyDamageMultiplierWaveStep;

        [InspectorName("Hệ số máu gốc (×)"), Tooltip("Máu của quái = chỉ số quái × (hệ số này + bước theo phòng × số phòng + bước theo đợt × số đợt).")]
        [Space]
        [SerializeField] protected float enemyHPMulitplier = 1f;
        [InspectorName("Máu tăng thêm mỗi phòng"), Tooltip("Cộng vào hệ số gốc sau mỗi phòng. Ví dụ 0.1 là mỗi phòng tăng 10% so với chỉ số gốc.")]
        [SerializeField] protected float enemyHPMultiplierRoomStep = 0.1f;
        [InspectorName("Máu tăng thêm mỗi đợt"), Tooltip("Cộng vào hệ số gốc sau mỗi đợt quái trong phòng.")]
        [SerializeField] protected float enemyHPMultiplierWaveStep = 0.02f;

        [Header("Enemy Stats · Chỉ số quái và boss")]
        [SerializeField, InspectorName("Theo cấp tài khoản")]
        [Tooltip("Quái và boss dùng cấp tài khoản đã lưu khi bắt đầu lượt chơi.")]
        private bool scaleEnemiesToPlayerLevel;
        [SerializeField, InspectorName("Sinh lực cộng thêm")]
        [Tooltip("Số điểm HP cộng cho mỗi quái và boss sau các hệ số phòng, đợt và độ khó.")]
        private float enemyHealthBonus;
        [SerializeField, InspectorName("ATK cộng thêm")]
        [Tooltip("Số điểm ATK cộng cho mỗi quái và boss sau các hệ số phòng, đợt và độ khó.")]
        private float enemyAttackBonus;
        [SerializeField, Range(1, 100), InspectorName("Cấp theo bảng PC")]
        [Tooltip("Mốc chỉ số Kiếm Thế của quái trong màn chiến dịch. Khi tắt tự cân theo tài khoản, dùng làm cấp cố định của quái và boss.")]
        private int enemyPcLevel = DefaultEnemyPcLevel;
        [SerializeField, InspectorName("Điểm đánh trúng cộng thêm")]
        [Tooltip("Cộng hoặc trừ điểm đánh trúng của quái thường và boss trong ải.")]
        private int enemyAccuracyBonus;
        [SerializeField, InspectorName("Điểm phòng thủ cộng thêm")]
        [Tooltip("Cộng hoặc trừ điểm phòng thủ dùng khi quái và boss né đòn đánh thường.")]
        private int enemyDefenceBonus;

        public int EnemyPcLevel => enemyPcLevel > 0 ? Mathf.Min(enemyPcLevel, 100) : DefaultEnemyPcLevel;
        public bool ScaleEnemiesToPlayerLevel => scaleEnemiesToPlayerLevel;
        public float EnemyHealthBonus => enemyHealthBonus;
        public float EnemyAttackBonus => enemyAttackBonus;
        public int EnemyAccuracyBonus => enemyAccuracyBonus;
        public int EnemyDefenceBonus => enemyDefenceBonus;

        [Header("Enemy Lighting · Ánh sáng quái và boss")]
        [SerializeField, Range(0, 100), InspectorName("Độ sáng thân (%)")]
        [Tooltip("100% dùng độ sáng gốc. Áp dụng cho model 3D theo map đang chơi.")]
        private int enemyBodyBrightnessPercent = 100;
        [SerializeField, Range(0, 100), InspectorName("Độ sáng điểm bắt sáng (%)")]
        [Tooltip("Giảm phần phản sáng trên model. Viền báo trúng đòn và hiệu ứng trạng thái có độ sáng riêng.")]
        private int enemySpecularBrightnessPercent = 100;
        [SerializeField, ColorUsage(false), InspectorName("Màu ánh sáng trên thân")]
        [Tooltip("Trắng giữ màu gốc. Chọn màu hơi ấm để hợp với map có đèn vàng.")]
        private Color enemyBodyLightTint = Color.white;

        internal Vector3 EnemyBodyLighting => new Vector3(enemyBodyLightTint.r, enemyBodyLightTint.g, enemyBodyLightTint.b)
            * (Mathf.Clamp(enemyBodyBrightnessPercent, 0, 100) / 100f);
        internal float EnemySpecularLighting => Mathf.Clamp(enemySpecularBrightnessPercent, 0, 100) / 100f;

        public static Float ResolveEnemyStatRange(Float scaledBase, Float spawnValue, bool useSpawnValue,
            bool additive, float stageBonus, float minimum)
        {
            if (!additive) return useSpawnValue ? spawnValue : scaledBase;

            float min = Mathf.Max(minimum, scaledBase.Min + stageBonus + (useSpawnValue ? spawnValue.Min : 0f));
            float max = Mathf.Max(minimum, scaledBase.Max + stageBonus + (useSpawnValue ? spawnValue.Max : 0f));
            return min == max ? min : (Mathf.Min(min, max), Mathf.Max(min, max));
        }

        [Header("Difficulty · Độ khó")]
        [InspectorName("Có các mức độ khó"), Tooltip("Bật để ải có Cơ bản, Trung bình, Khó và Ác Mộng.")]
        [SerializeField, FormerlySerializedAs("enableDifficultyTrial")] private bool enableDifficulties;
        [InspectorName("X-2 Trung bình: hệ số sát thương (×)"), Tooltip("Nhân lên sát thương ở mức Cơ bản. Nhỏ hơn 1 vẫn tính là 1.")]
        [SerializeField, Min(1f)] private float intermediateDamageFactor = 1.15f;
        [InspectorName("X-2 Trung bình: hệ số máu (×)"), Tooltip("Nhân lên máu ở mức Cơ bản. Nhỏ hơn 1 vẫn tính là 1.")]
        [SerializeField, Min(1f)] private float intermediateHpFactor = 1.25f;
        [InspectorName("X-3 Khó: hệ số sát thương (×)"), Tooltip("Nhân lên sát thương ở mức Cơ bản. Không thấp hơn hệ số của mức Trung bình.")]
        [SerializeField, Min(1f)] private float hardDamageFactor = 1.3f;
        [InspectorName("X-3 Khó: hệ số máu (×)"), Tooltip("Nhân lên máu ở mức Cơ bản. Không thấp hơn hệ số của mức Trung bình.")]
        [SerializeField, Min(1f)] private float hardHpFactor = 1.5f;
        [InspectorName("Ác Mộng chơi vô hạn"), Tooltip("Bật để Ác Mộng lặp hết vòng này sang vòng khác, không có điểm thắng ải.")]
        [SerializeField] private bool nightmareEndless = true;
        [InspectorName("Ác Mộng: máu tăng mỗi vòng"), Tooltip("Ví dụ 0.15 là mỗi vòng tăng thêm 15%. Tổng phần tăng không quá 150%.")]
        [SerializeField, Min(0f)] private float nightmareCycleHpStep = 0.15f;
        [InspectorName("Ác Mộng: sát thương tăng mỗi vòng"), Tooltip("Ví dụ 0.1 là mỗi vòng tăng thêm 10%, có giới hạn tổng phần tăng.")]
        [SerializeField, Min(0f)] private float nightmareCycleDamageStep = 0.08f;
        [InspectorName("Ác Mộng: hệ số máu boss (×)"), Tooltip("Đặt 0 để dùng ô Boss Hp Factor.")]
        [SerializeField, Min(0f)] private float nightmareBossHpFactor;
        [InspectorName("Ác Mộng: hệ số sát thương boss (×)"), Tooltip("Đặt 0 để dùng ô Boss Damage Factor.")]
        [SerializeField, Min(0f)] private float nightmareBossDamageFactor;
        [SerializeField, InspectorName("Đá cường hoá mỗi boss Ác Mộng")]
        [Tooltip("Dùng cấu hình của ải được chọn để bắt đầu lượt Ác Mộng, kể cả khi gặp boss từ ải khác.")]
        private BossStoneReward nightmareBossStoneReward;
        public BossStoneReward NightmareBossStoneReward => nightmareBossStoneReward;

        [Header("Difficulty Roadmap · Lộ trình độ khó X-1, X-2, X-3")]
        [SerializeField, Min(0f), InspectorName("Sức đánh chuẩn")]
        [Tooltip("Sát thương mỗi giây của người chơi mặc đúng bộ đồ cho màn X-3. Khi mạnh hơn mức này, máu quái và boss mới tăng thêm một phần. Đặt 0 để dùng công thức chung theo số ải.")]
        private float expectedAttackPower;
        [SerializeField, InspectorName("X-1 Cơ bản")] private StageDifficultyTuning basicTuning = new StageDifficultyTuning();
        [SerializeField, InspectorName("X-2 Trung bình")] private StageDifficultyTuning intermediateTuning = new StageDifficultyTuning();
        [SerializeField, InspectorName("X-3 Khó")] private StageDifficultyTuning hardTuning = new StageDifficultyTuning();

        /// <summary>Player attack power this stage is balanced for. Zero means the shared formula. Nightmare always uses the formula.</summary>
        public float GetExpectedAttackPower(StageDifficulty difficulty) =>
            difficulty == StageDifficulty.Nightmare ? 0f : expectedAttackPower;

        /// <summary>Extra factors for one campaign map. Nightmare has none.</summary>
        internal StageDifficultyTuning GetTuning(StageDifficulty difficulty) => difficulty switch
        {
            StageDifficulty.Basic => basicTuning,
            StageDifficulty.Intermediate => intermediateTuning,
            StageDifficulty.Hard => hardTuning,
            _ => null
        } ?? StageDifficultyTuning.None;

        [Header("Star Milestone Rewards · Thưởng theo sao")]
        [InspectorName("X-1 Cơ bản: thưởng theo sao")]
        [SerializeField] private StageDifficultyStarRewards basicStarRewards = new StageDifficultyStarRewards();
        [InspectorName("X-2 Trung bình: thưởng theo sao")]
        [SerializeField] private StageDifficultyStarRewards intermediateStarRewards = new StageDifficultyStarRewards();
        [InspectorName("X-3 Khó: thưởng theo sao")]
        [SerializeField] private StageDifficultyStarRewards hardStarRewards = new StageDifficultyStarRewards();

        public StageStarReward GetStarReward(StageDifficulty difficulty, int star) => difficulty switch
        {
            StageDifficulty.Basic => basicStarRewards?.GetReward(star),
            StageDifficulty.Intermediate => intermediateStarRewards?.GetReward(star),
            StageDifficulty.Hard => hardStarRewards?.GetReward(star),
            _ => null
        };

        [Header("Encounter Tuning · Tinh chỉnh trận đấu")]
        [InspectorName("Hệ số máu boss (×)"), Tooltip("Chỉ áp dụng cho boss, nhân thêm sau các hệ số của ải.")]
        [SerializeField, Min(1f)] private float bossHpFactor = 1f;
        [InspectorName("Hệ số sát thương boss (×)"), Tooltip("Chỉ áp dụng cho boss, nhân thêm sau các hệ số của ải.")]
        [SerializeField, Min(1f)] private float bossDamageFactor = 1f;
        [InspectorName("Hệ số hồi máu sau mỗi đợt"), Tooltip("Nhân vào chỉ số hồi máu mỗi đợt của người chơi. 1 là hồi đủ, 0.3 là còn 30%, 0 là không hồi.")]
        [SerializeField, Range(0f, 1f)] private float waveRecoveryFactor = 1f;
        [InspectorName("Rương Quỷ: phần máu hiện tại bị trừ"), Tooltip("Từ 0 đến 1. Ví dụ 0.22 là mở rương mất 22% máu đang có.")]
        [SerializeField, Range(0f, 1f)] private float evilChestCurrentHpCost;
        [InspectorName("Boss dùng đòn thử thách"), Tooltip("Bật để các boss có hỗ trợ, như Slime Băng và Mặt Nạ Bí Ẩn, dùng bộ đòn khó hơn.")]
        [SerializeField] private bool useChallengeBossPatterns;
        [InspectorName("Cảnh báo khi máu thấp")]
        [SerializeField] private bool showLowHealthWarning;

        public float BossHpFactor => bossHpFactor;
        public float BossDamageFactor => bossDamageFactor;
        public float WaveRecoveryFactor => waveRecoveryFactor;
        public float EvilChestCurrentHpCost => evilChestCurrentHpCost;
        public bool UseChallengeBossPatterns => useChallengeBossPatterns;
        public bool ShowLowHealthWarning => showLowHealthWarning;

        public bool UsesDifficulties => enableDifficulties;
        public bool IsEndless(StageDifficulty difficulty) => difficulty == StageDifficulty.Nightmare && nightmareEndless;

        public Vector2 GetBossMultipliers(StageDifficulty difficulty)
        {
            if (difficulty != StageDifficulty.Nightmare)
            {
                // Bosses also take the enemy multipliers, so divide them out to keep both sets of factors independent.
                var tuning = GetTuning(difficulty);
                return new Vector2(BossDamageFactor * tuning.BossDamage / tuning.EnemyDamage,
                    BossHpFactor * tuning.BossHp / tuning.EnemyHp);
            }

            return new Vector2(
                nightmareBossDamageFactor > 0f ? nightmareBossDamageFactor : BossDamageFactor,
                nightmareBossHpFactor > 0f ? nightmareBossHpFactor : BossHpFactor);
        }

        public Vector2 GetEnemyMultipliers(StageDifficulty difficulty, int roomIndex, int waveIndex, int nightmareCycle = 0)
        {
            var tuning = GetTuning(difficulty);
            return Vector2.Scale(GetAuthoredEnemyMultipliers(difficulty, roomIndex, waveIndex, nightmareCycle),
                new Vector2(tuning.EnemyDamage, tuning.EnemyHp));
        }

        private Vector2 GetAuthoredEnemyMultipliers(StageDifficulty difficulty, int roomIndex, int waveIndex, int nightmareCycle)
        {
            float damage = EnemyDamageMultiplier + EnemyDamageMultiplierRoomStep * roomIndex +
                EnemyDamageMultiplierWaveStep * waveIndex;
            float hp = EnemyHPMultiplier + EnemyHPMultiplierRoomStep * roomIndex +
                EnemyHPMultiplierWaveStep * waveIndex;

            switch (difficulty)
            {
                case StageDifficulty.Intermediate:
                    return new Vector2(damage * Mathf.Max(1f, intermediateDamageFactor), hp * Mathf.Max(1f, intermediateHpFactor));
                case StageDifficulty.Hard:
                    return new Vector2(damage * Mathf.Max(1f, intermediateDamageFactor, hardDamageFactor),
                        hp * Mathf.Max(1f, intermediateHpFactor, hardHpFactor));
                case StageDifficulty.Nightmare:
                    var hard = GetAuthoredEnemyMultipliers(StageDifficulty.Hard, roomIndex, waveIndex, 0);
                    float step = Mathf.Max(0, nightmareCycle) + 1f;
                    return new Vector2(
                        hard.x * (1f + Mathf.Clamp(step * nightmareCycleDamageStep, 0f, 0.5f)),
                        hard.y * (1f + Mathf.Clamp(step * nightmareCycleHpStep, 0f, 1.5f)));
                default:
                    return new Vector2(damage, hp);
            }
        }

        public ClearStageThroughDifficultyCondition GetDifficultyUnlock(int stageIndex)
        {
            if (!enableDifficulties || stageIndex <= 0) return null;
            foreach (var condition in unlockConditions)
            {
                if (condition is ClearStageThroughDifficultyCondition difficultyCondition)
                    return difficultyCondition;
            }

            return new ClearStageThroughDifficultyCondition();
        }

        [InspectorName("Mô tả điều kiện mở ải"), Tooltip("Chữ hiện ở ải đang khóa.")]
        [Space]
        [SerializeField, TextArea] protected string unlockDescription;
        public string UnlockDescription => unlockDescription;

        [InspectorName("Điều kiện mở ải")]
        [SerializeReference] protected List<StageUnlockCondition> unlockConditions = new List<StageUnlockCondition>();
        public List<StageUnlockCondition> UnlockConditions => unlockConditions;

        public float EnemyHPMultiplier => enemyHPMulitplier;
        public float EnemyHPMultiplierRoomStep => enemyHPMultiplierRoomStep;
        public float EnemyHPMultiplierWaveStep => enemyHPMultiplierWaveStep;

        [InspectorName("Giá đổi thẻ kỹ năng lần đầu"), Tooltip("Trả bằng vàng kiếm được trong trận.")]
        [SerializeField] protected Price abilityRerollPrice = new Price("gold", 200);
        [InspectorName("Hệ số tăng giá mỗi lần đổi thẻ (×)"), Tooltip("Ví dụ 2 là lần đổi sau đắt gấp đôi lần trước.")]
        [SerializeField] protected float nextAbilityRerollMultiplier = 2f;

        public Price AbilityRerollPrice => abilityRerollPrice;
        public float NextAbilityRerollMultiplier => nextAbilityRerollMultiplier;

        [Header("Rooms · Các phòng")]
        [InspectorName("Danh sách phòng")]
        [SerializeField] protected List<RoomData> rooms = new List<RoomData>();
        public List<RoomData> Rooms => rooms;

        public int RoomsCount => rooms.Count;

        public virtual RoomData GetRoom(int index)
        {
            return rooms[index];
        }

        internal StageData CloneForTutorial(params WaveData[] waves)
        {
            var copy = Instantiate(this);
            copy.hideFlags = HideFlags.DontSave;
            copy.energyCost = 0;
            copy.showStageObjective = false;
            copy.showAbilitySelector = false;
            copy.scaleEnemiesToPlayerLevel = false;
            copy.enemyPcLevel = 1;
            copy.rooms.RemoveRange(1, copy.rooms.Count - 1);
            copy.rooms[0].SetTutorialWaves(waves);
            return copy;
        }

        public virtual PurchasedCondition GetPurchaseUnlockCondition()
        {
            for(int i = 0; i < unlockConditions.Count; i++)
            {
                if (unlockConditions[i] is PurchasedCondition condition) return condition;
            }

            return null;
        }

        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(stageId))
            {
                stageId = System.Guid.NewGuid().ToString();
            }
        }
    }
}
