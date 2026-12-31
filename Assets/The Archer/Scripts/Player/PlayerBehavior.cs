using MrX.Armory;
using MrX.Easing;
using MrX.Enemy;
using MrX.Extensions;
using MrX.Player;
using MrX.StatusEffects;
using MrX.Weapon;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX
{
    public class PlayerBehavior : MonoBehaviour, IProjectileTarget
    {
        private const float ElementStatusBaseChance = 0.20f;
        public virtual Vector3 Position => transform.position;
        public virtual int Layer => gameObject.layer;
        public virtual Transform Transform => transform;

        [SerializeField] protected HealthbarBehavior healthbar;
        [SerializeField] protected NavigationHandler navigationHandler;
        [SerializeField] protected PlayerOrbsManager orbsManager;
        [SerializeField] protected PlayerSpiritsManager spiritsManager;

        [Space]
        [SerializeField] protected Collider trigger;

        [Header("Hero Resources")]
        [SerializeField, Min(0f)] private float manaRecoveryPerSecond = 2.5f;
        [SerializeField, Min(0f)] private float staminaRecoveryPerSecond = 20f;
        [SerializeField, Range(HeroRunResources.WalkBlend, 1f)] private float exhaustedWalkSpeed = 0.55f;
        private readonly HeroRunResources heroResources = new HeroRunResources();

        protected EnemiesDetector EnemiesDetector { get; set; }
        public PlayerOrbsManager OrbsManager => orbsManager;
        public PlayerSpiritsManager SpiritsManager => spiritsManager;
        public PlayerStatsHandler Stats { get; protected set; } = new PlayerStatsHandler();

        public IHeroBehavior Hero { get; protected set; }
        public AbstractWeaponBehavior Weapon { get; protected set; }
        protected HeroData HeroData { get; set; }
        protected WeaponData WeaponData { get; set; }

        protected event UnityAction<IDefeatable> onDefeated;
        public UnityAction<float> onTakenDamage;
        public UnityAction onHPChanged;

        public bool IsInvincible { get; protected set; }
        public bool IsMovingAlowed { get; set; }
        public bool IsPiercingArrowEnabled { get; set; }
        public bool ProjectilesIgnoreObstacles { get; set; }
        public bool MovedThisFrame { get; protected set; }

        public float Damage => Stats.AttackDamageStat.Value;
        public float HP => healthbar.HP;
        public float MaxHP => healthbar.MaxHP;
        public float NormalizedHP => healthbar.HP / healthbar.MaxHP;
        public float Mana => heroResources.Mana;
        public float MaxMana => heroResources.MaxMana;
        public float Stamina => heroResources.Stamina;
        public float MaxStamina => heroResources.MaxStamina;
        public bool IsExhausted => heroResources.IsExhausted;

        public bool IsAlive => healthbar.HP > 0;
        public bool CanBeRevived => Stats.RevivesStat.Value > RevivedTimes;

        protected virtual float DodgeChance => Stats.DodgeChancePercent / 100f;

        protected int RevivedTimes { get => ContinuePlayingSave.RevivedTimes; set => ContinuePlayingSave.RevivedTimes = value; }

        public UnityAction<EnemyBehavior> onClosestEnemyChanged;
        public UnityAction onStartedMoving;
        public UnityAction onStoppedMoving;

        public UnityAction onPerfectStanceActivated;
        public UnityAction onPerfectStanceDeactivated;

        public UnityAction onInvincibilityActivated;
        public UnityAction<bool> onInvincibilityDeactivated;

        public UnityAction onHurryActivated;
        public UnityAction onHurryDeactivated;

        protected EnemyBehavior closestEnemy;
        public EnemyBehavior ClosestEnemy
        {
            get => closestEnemy;
            protected set
            {
                var prevClosestEnemy = closestEnemy;
                closestEnemy = value;
                if (closestEnemy != prevClosestEnemy)
                {
                    onClosestEnemyChanged?.Invoke(closestEnemy);
                }
            }
        }

        protected IEasingCoroutine slowDownEasingCoroutine;
        public AnimationCurve DistanceDamageMultiplierCurve { get; set; }
        protected StatMultiplier hurryMovementStatMultiplier = StatMultiplier.Temporary();

        protected List<StatusEffect> projectileStatusEffects = new List<StatusEffect>();
        protected List<InvincibilityData> invincibilities = new List<InvincibilityData>();

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }

        public bool IsPlaying { get; protected set; } = false;

        protected StatMultiplier PoisonedDamageMultiplier { get; set; } = StatMultiplier.Temporary();
        private readonly StatMultiplier elementSlowMultiplier = StatMultiplier.Temporary();
        private readonly StatMultiplier elementWeakenMultiplier = StatMultiplier.Temporary();
        private float elementHurtUntil, elementSlowUntil, elementStunUntil, elementWeakenUntil;
        private IgniteStatusEffect elementBurn;
        internal bool IsElementStunned => Time.time < elementStunUntil;
        internal bool IsElementAttackInterrupted => IsElementStunned || Time.time < elementHurtUntil;

        protected bool isWaitingForRevive = false;

        [Header("Dash")]
        [SerializeField] private TrailRenderer dashTrail;
        private const float MinDashDistance = 1f;
        private const float DashBodyRadius = 0.4f;
        private Vector3 dashStep;
        private float dashDuration, dashRemaining, dashImmuneUntil, dashShotUntil;
        private float dashShotMultiplier = 1f;
        internal bool IsDashing => dashRemaining > 0f;

        protected virtual void Awake()
        {
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            StageController.RegisterPlayerBehavior(this);

            Hero = GameController.ArmoryManager.SpawnHero();
            Hero.Transform.SetParent(transform);
            Hero.Transform.ResetLocal();

            Weapon = GameController.ArmoryManager.SpawnWeapon();

            var animationsSet = GameController.ArmoryManager.GetWeaponAnimationSet(Hero, Weapon);
            Hero.PlaceWeapon(Weapon, animationsSet);

            healthbar.Init(1);
            healthbar.SetElement(WuxingEncounter.CombatElement);

            Stats.MaxHPStat.onStatChanged += OnMaxHPStatChanged;
            Stats.MovementSpeedStat.onStatChanged += OnMovementSpeedStatChanged;
            Stats.SizeStat.onStatChanged += OnSizeChanged;
            Stats.MovementSpeedStat.AddMultiplier(hurryMovementStatMultiplier);

            Stats.Init();
            heroResources.Initialize(Stats.MaxMana, Stats.MaxStamina);
            var pcCombat = StageController.PcCombat;
            if (pcCombat != null)
            {
                Stats.MaxHPStat.ChangeInitialValue(pcCombat.HeroHealth);
                Stats.AttackDamageStat.ChangeInitialValue(pcCombat.HeroPhysicalAttack);
                Stats.CritDamageMultiplierStat.ChangeInitialValue(pcCombat.CritMultiplier);
            }
            if (ContinuePlayingSave.HasUnfinishedStageData && ContinuePlayingSave.EvilChestMaxHpMultiplier < 1f)
            {
                var maxHpStat = Stats.MaxHPStat;
                maxHpStat.ChangeInitialValue(maxHpStat.InitialValue * ContinuePlayingSave.EvilChestMaxHpMultiplier);
            }
            Stats.AttackDamageStat.AddMultiplier(PoisonedDamageMultiplier);
            Stats.MovementSpeedStat.AddMultiplier(elementSlowMultiplier);
            Stats.AttackDamageStat.AddMultiplier(elementWeakenMultiplier);


            healthbar.ResetHP();

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            // Bind ONLY the player's HP bar, after initial stats and HP setup.
            RunTelemetry.BindPlayerHealthbar(healthbar);
#endif

            Hero.SetMovementSpeed(Stats.MovementSpeedStat);
        }

        protected virtual void SaveHP()
        {
            ContinuePlayingSave.HP = HP;
            ContinuePlayingSave.HeroMaxHP = MaxHP;
        }

        internal float LastSkillTime { get; private set; } = float.NegativeInfinity;

        /// <summary>Pays for a hero skill. Dash spends stamina instead.</summary>
        public bool TrySpendMana(float cost)
        {
            if (!IsPlaying || !IsAlive || StageController.IsResultFinalized || !heroResources.TrySpendMana(cost))
                return false;

            LastSkillTime = Time.time;
            ContinuePlayingSave.HeroResources = heroResources.Snapshot;
            return true;
        }

        public float DrainStamina(float amount)
        {
            if (!IsPlaying || !IsAlive || StageController.IsResultFinalized || WuxingEncounter.IsPreviewing)
                return 0f;

            float drained = heroResources.DrainStamina(amount);
            if (drained > 0f) ContinuePlayingSave.HeroResources = heroResources.Snapshot;
            return drained;
        }

        /// <summary>Starts a short dash along the joystick, or forward when it is idle. Walls shorten the path.</summary>
        internal bool TryDash(float distance, float duration, float staminaCost, float immunity, EnemyBehavior idleAim = null)
        {
            if (!IsPlaying || !IsAlive || !IsMovingAlowed || IsDashing || IsElementStunned || Stamina < staminaCost) return false;

            var input = GameController.InputManager.MovementValue.X0Y();
            var idle = idleAim != null ? (idleAim.Position - transform.position).SetY(0) : transform.forward;
            // A large boss can stand on the same spot as the player, which gives no direction.
            if (idle.sqrMagnitude < 0.01f) idle = transform.forward;
            var direction = (input.sqrMagnitude > 0.01f ? input : idle).SetY(0).normalized;
            if (!TryGetDashStep(direction, distance, out var step) || !heroResources.TrySpendStamina(staminaCost)) return false;

            ContinuePlayingSave.HeroResources = heroResources.Snapshot;
            dashStep = step;
            dashDuration = dashRemaining = Mathf.Max(0.05f, duration * step.magnitude / distance);
            dashImmuneUntil = Time.time + immunity;
            if (dashTrail != null && !GraphicsEffectsSettings.ReduceEffects)
            {
                dashTrail.Clear();
                dashTrail.emitting = true;
            }
            transform.rotation = Quaternion.LookRotation(step.normalized, Vector3.up);
            return true;
        }

        private bool TryGetDashStep(Vector3 direction, float distance, out Vector3 step)
        {
            step = GetClearStep(direction * distance, out var wallNormal);
            if (step.magnitude >= MinDashDistance) return true;

            // Already touching a wall: slide along it instead of wasting the button press.
            var slide = Vector3.ProjectOnPlane(direction, wallNormal).SetY(0);
            if (wallNormal == Vector3.zero || slide.magnitude < 0.3f) return false;
            step = GetClearStep(slide.normalized * distance, out _);
            return step.magnitude >= MinDashDistance;
        }

        private Vector3 GetClearStep(Vector3 step, out Vector3 wallNormal)
        {
            var clear = (navigationHandler.GetReachablePoint(transform.position + step, out wallNormal) - transform.position).SetY(0);
            float length = clear.magnitude;
            if (length > 0f && Physics.SphereCast(transform.position + Vector3.up * 1.1f, DashBodyRadius, clear / length, out var wall,
                length, LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore))
            {
                wallNormal = wall.normal;
                clear *= wall.distance / length;
            }

            return clear;
        }

        private void AdvanceDash()
        {
            float time = Mathf.Min(Time.deltaTime, dashRemaining);
            dashRemaining -= time;
            transform.position += dashStep * (time / dashDuration);
            if (!IsDashing) EndDash();
        }

        private void EndDash()
        {
            dashRemaining = 0f;
            if (dashTrail != null) dashTrail.emitting = false;
        }

        internal void SetDashShot(float bonus, float window)
        {
            dashShotMultiplier = 1f + bonus;
            dashShotUntil = Time.time + window;
        }

        /// <summary>Damage factor for the next shot. Only the first shot after a dash gets the bonus.</summary>
        internal float TakeDashShotMultiplier()
        {
            float multiplier = Time.time < dashShotUntil ? dashShotMultiplier : 1f;
            dashShotUntil = 0f;
            return multiplier;
        }

        protected virtual void Start()
        {
            StageController.DoAfterRoomLoaded(() => StageController.Room.OnExitSpawned += OnExitSpawned);
        }

        protected virtual void OnExitSpawned()
        {
            hurryMovementStatMultiplier.Value = 1.5f;
            onHurryActivated?.Invoke();
        }

        protected virtual void OnSizeChanged(MultiplicativeStat sizeStat)
        {
            transform.localScale = Vector3.one * sizeStat.Value;
        }

        protected virtual void OnArrowRangeChanged(MultiplicativeStat stat)
        {
            if (EnemiesDetector.InitialRadius != stat.Value)
            {
                EnemiesDetector.ShowRangeIndicator();
            }
            else
            {
                EnemiesDetector.HideRangeIndicator();
            }
        }

        protected virtual void OnMaxHPStatChanged(MultiplicativeStat maxHPStat)
        {
            // Loadout and permanent stats initialize full HP before gameplay or restoring a save.
            if (IsPlaying)
                healthbar.ChangeMaxHP(maxHPStat, scaleHP: false);
            else
                healthbar.Init(maxHPStat);

            onHPChanged?.Invoke();
        }

        protected virtual void OnMovementSpeedStatChanged(MultiplicativeStat movementSpeedStat)
        {
            Hero.SetMovementSpeed(movementSpeedStat);
        }

        public virtual void StartPlaying(Vector3 spawnPoint)
        {
            hurryMovementStatMultiplier.Value = 1f;
            onHurryDeactivated?.Invoke();

            IsMovingAlowed = true;
            EndDash();
            if (dashTrail != null) dashTrail.Clear();

            navigationHandler.Enable();
            navigationHandler.Teleport(spawnPoint);

            SpiritsManager.ResetPosition();

            EasingManager.DoNextFrame(() =>
            {
                Hero.ClearTrails();
                OrbsManager.ResetTrails();
            });

            onHPChanged -= SaveHP;
            onHPChanged += SaveHP;

            bool firstEntry = !IsPlaying;
            IsPlaying = true;

            if (firstEntry)
            {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
                // Record starting HP after all setup modifiers and any saved HP have been applied.
                RunTelemetry.UnbindPlayerHealthbar(healthbar);
                try
                {
#endif
                    if (ContinuePlayingSave.HasUnfinishedStageData)
                    {
                        heroResources.Restore(ContinuePlayingSave.HeroResources);
                        float savedHP = Mathf.Clamp(ContinuePlayingSave.HP, 0f, MaxHP);
                        if (savedHP != HP) healthbar.Subtract(HP - savedHP);
                    }
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
                }
                finally
                {
                    RunTelemetry.BindPlayerHealthbar(healthbar);
                }
#endif

                ContinuePlayingSave.HeroResources = heroResources.Snapshot;
                onHPChanged?.Invoke();
            }
        }

        public virtual void RegisterEnemiesDetector(EnemiesDetector detector)
        {
            EnemiesDetector = detector;
            float heroRange = GameController.ArmoryManager?.EquippedHero?.AttackRange ?? 0f;
            if (heroRange > 0f) detector.SetInitialRadius(heroRange);

            Stats.ArrowRangeStat.ChangeInitialValue(EnemiesDetector.InitialRadius);

            Stats.ArrowRangeStat.onStatChanged += OnArrowRangeChanged;
        }

        public virtual void SlowDown(float multiplier)
        {
            Stats.SlowDownMultiplier.Value = multiplier;

            slowDownEasingCoroutine.StopIfExists();
            float duration = Stats.GetDurationMultiplier(StatType.SlowDurationReduction);
            slowDownEasingCoroutine = EasingManager.DoAfter(duration, () => Stats.SlowDownMultiplier.Value = 1);
        }

        public virtual void ShowPerfectStance()
        {
            onPerfectStanceActivated?.Invoke();
        }

        public virtual void HidePerfectStance()
        {
            onPerfectStanceDeactivated?.Invoke();
        }

        private float equipmentRegenerationTime;

        protected virtual void Update()
        {
            if (healthbar.IsZero) return;
            UpdateElementStatus();
            UpdateEquipmentLifeRegeneration();
            UpdateHeroResources();

            if (EnemiesDetector != null)
            {
                EnemiesDetector.GetClosestEnemy(out var newClosestEnemy, !ProjectilesIgnoreObstacles);

                if (newClosestEnemy != ClosestEnemy)
                {
                    ClosestEnemy = newClosestEnemy;
                }
            }

            if (IsDashing && (!IsMovingAlowed || WuxingEncounter.IsPreviewing || IsElementStunned)) EndDash();
            if (!IsMovingAlowed) return;

            var input = WuxingEncounter.IsPreviewing || IsElementStunned ? Vector3.zero : GameController.InputManager.MovementValue.X0Y();
            var joystickPower = IsDashing ? 1f : input.magnitude;

            float movementBlend = IsExhausted ? Mathf.Min(joystickPower, HeroRunResources.WalkBlend) : joystickPower;
            if (Time.timeScale > 0.1f) Hero.SetMovementBlend(movementBlend);

            if (!Mathf.Approximately(joystickPower, 0) && Time.timeScale > 0)
            {
                if (IsDashing)
                {
                    AdvanceDash();
                }
                else
                {
                    var movement = IsExhausted ? Vector3.ClampMagnitude(input, exhaustedWalkSpeed) : input;
                    var frameMovement = movement * Time.deltaTime * Hero.Speed;

                    transform.position += frameMovement;

                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(input.normalized, Vector3.up), Time.deltaTime * 10);
                }

                if (!MovedThisFrame) onStartedMoving?.Invoke();
                MovedThisFrame = true;
            }
            else
            {
                if (MovedThisFrame) onStoppedMoving?.Invoke();
                MovedThisFrame = false;

                if (ClosestEnemy != null)
                {
                    var lookDirection = (ClosestEnemy.Position - transform.position).SetY(0).normalized;

                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection, Vector3.up), Time.deltaTime * 20);
                }
            }

            for (int i = 0; i < invincibilities.Count; i++)
            {
                var invincibility = invincibilities[i];

                if (invincibility.duration > 0)
                {
                    if (Time.time - invincibility.startTime >= invincibility.duration)
                    {
                        RemoveInvincibility(invincibility);
                        i--;
                    }
                }
            }
        }

        private void UpdateHeroResources()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || !IsPlaying || WuxingEncounter.IsPreviewing || StageController.IsResultFinalized) return;

            var recoveries = Stats.EquipmentRecoveries;
            bool hasEquipmentRecovery = StageController.Room != null && recoveries.Count > 0;
            if (!IsMovingAlowed && !hasEquipmentRecovery) return;

            if (IsMovingAlowed)
                heroResources.Advance(deltaTime, manaRecoveryPerSecond * Stats.ManaRecoveryMultiplier,
                    staminaRecoveryPerSecond * Stats.StaminaRecoveryMultiplier,
                    Stats.StaminaRecoveryPerFiveSeconds);

            float lifeRecovered = hasEquipmentRecovery
                ? heroResources.AdvanceEquipmentRecovery(deltaTime, recoveries, Stats.ManaRecoveryMultiplier) : 0f;
            ContinuePlayingSave.HeroResources = heroResources.Snapshot;
            if (lifeRecovered > 0f && HP < MaxHP) AddHP(lifeRecovered, withSound: false);
        }

        private void UpdateEquipmentLifeRegeneration()
        {
            if (Stats.LifeRegeneration <= 0 || !IsPlaying || HP >= MaxHP ||
                StageController.IsResultFinalized || StageController.Room == null || StageController.Room.AliveEnemiesCount <= 0)
            {
                equipmentRegenerationTime = 0;
                return;
            }

            equipmentRegenerationTime += Time.deltaTime;
            if (equipmentRegenerationTime < 1f) return;
            int elapsedSeconds = Mathf.FloorToInt(equipmentRegenerationTime);
            equipmentRegenerationTime -= elapsedSeconds;
            AddHP(Stats.LifeRegeneration * elapsedSeconds, withSound: false);
        }

        public virtual void SubscribeOnDefeat(UnityAction<IDefeatable> action)
        {
            onDefeated += action;
        }

        public virtual void UnsubscribeOnDefeat(UnityAction<IDefeatable> action)
        {
            onDefeated -= action;
        }

        protected virtual void ClearOnDefeatCallbacks()
        {
            if (onDefeated == null) return;

            var callbacks = onDefeated.GetInvocationList();

            for (int i = 0; i < callbacks.Length; i++)
            {
                onDefeated -= (UnityAction<IDefeatable>)callbacks[i];
            }
        }

        public virtual void OnDefeatEndedEventFired()
        {
            gameObject.SetActive(false);
        }

        public virtual void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            ApplyDamage(damage, damageType, 0, isCrit, disableSound);
        }

        internal bool TakeEnemyDamage(float damage, DamageType damageType, int accuracy, bool isCrit = false,
            bool disableSound = false, EnemyBehavior meleeSource = null, WuxingElement element = WuxingElement.None,
            bool applyElementStatus = true) =>
            ApplyDamage(damage, damageType, accuracy, isCrit, disableSound, meleeSource,
                applyElementStatus ? element : WuxingElement.None);

        private bool ApplyDamage(float damage, DamageType damageType, int accuracy, bool isCritical, bool disableSound,
            EnemyBehavior meleeSource = null, WuxingElement element = WuxingElement.None)
        {
            if (HP <= 0) return false;
            if (StageController.Room.AliveEnemiesCount == 0) return false;

            bool isImmune = IsInvincible || Time.time < dashImmuneUntil;
            onTakenDamage?.Invoke(isImmune ? 0 : damage);

            if (isImmune) return false;

            Hero.PlayHitEffect(disableSound);

            float dodgeChance = DodgeChance * (100f / (100f + Mathf.Max(0, accuracy)));
            if (Random.value < dodgeChance)
            {
                StageController.GameScreen.WorldSpaceTextManager.SpawnText(healthbar.transform.position, "Dodge", WorldSpaceTextType.Dodge);

                return false;
            }

            damage *= Stats.DamageReduction.Value * Stats.GetResistanceMultiplier(damageType);
            if (isCritical) damage *= 1f - Mathf.Clamp01(Stats.CriticalDamageTakenReductionPercent / 100f);

            float hpBeforeHit = healthbar.HP;
            var subtractedHP = healthbar.Subtract(damage);
            float hpLost = hpBeforeHit - healthbar.HP;
            if (hpLost > 0f && healthbar.HP > 0f && heroResources.RestoreMana(hpLost * (Stats.DamageTakenToManaPercent / 100f)))
                ContinuePlayingSave.HeroResources = heroResources.Snapshot;

            onHPChanged?.Invoke();

            var damageTextSpawnPosition = healthbar.transform.position;
            var textType = DamageHelper.GetTextTypeFromDamageToPlayerType(damageType);
            StageController.GameScreen.WorldSpaceTextManager.SpawnText(damageTextSpawnPosition, $"-{subtractedHP}", textType);

            if (healthbar.HP <= 0)
            {
                ClearElementStatus();
                healthbar.Hide();

                Hero.OnDefeat();
                trigger.enabled = false;

                onDefeated?.Invoke(this);
            }
            else if (hpLost > 0f)
            {
                if (CanReceiveElementStatus(element, ElementStatusBaseChance)) ApplyElementStatus(element, hpLost);
                if (meleeSource != null && Stats.MeleeReflectPercent > 0f)
                    meleeSource.TakeReflectedDamage(hpLost * (Stats.MeleeReflectPercent / 100f));
            }

            return true;
        }

        internal bool CanReceiveElementStatus(WuxingElement element, float baseChance)
        {
            if (!IsAlive || StageController.IsResultFinalized) return false;
            float chance = Stats.GetIncomingElementStatusChance(element, baseChance);
            return chance >= 1f || (chance > 0f && Random.value < chance);
        }

        private void ApplyElementStatus(WuxingElement element, float hpLost)
        {
            float now = Time.time;
            switch (element)
            {
                case WuxingElement.Metal when elementHurtUntil <= now:
                    elementHurtUntil = now + 0.25f * Stats.GetDurationMultiplier(StatType.HurtDurationReduction);
                    break;
                case WuxingElement.Water when elementSlowUntil <= now:
                    elementSlowUntil = now + Stats.GetDurationMultiplier(StatType.SlowDurationReduction);
                    if (elementSlowUntil > now) elementSlowMultiplier.Value = 0.7f;
                    break;
                case WuxingElement.Fire when GetStatusEffectDurationMultiplier(StatusEffectType.Ignite) > 0f:
                    if (elementBurn == null)
                    {
                        elementBurn = gameObject.AddComponent<IgniteStatusEffect>();
                        elementBurn.IsEnemyOwned = true;
                        elementBurn.Duration = 2.5f;
                        elementBurn.DamageInterval = 0.5f;
                        elementBurn.EffectDamageMultiplier = 0.1f;
                    }
                    elementBurn.ApplyToTarget(this, hpLost);
                    break;
                case WuxingElement.Earth when elementStunUntil <= now:
                    elementStunUntil = now + 0.4f * Stats.GetDurationMultiplier(StatType.StunDurationReduction);
                    break;
                case WuxingElement.Wood when elementWeakenUntil <= now:
                    elementWeakenUntil = now + 1.5f * Stats.GetDurationMultiplier(StatType.WeakenDurationReduction);
                    if (elementWeakenUntil > now) elementWeakenMultiplier.Value = 0.8f;
                    break;
            }
        }

        private void UpdateElementStatus()
        {
            if (elementSlowMultiplier.Value != 1f && Time.time >= elementSlowUntil) elementSlowMultiplier.Value = 1f;
            if (elementWeakenMultiplier.Value != 1f && Time.time >= elementWeakenUntil) elementWeakenMultiplier.Value = 1f;
        }

        private void ClearElementStatus()
        {
            elementHurtUntil = elementSlowUntil = elementStunUntil = elementWeakenUntil = 0f;
            elementSlowMultiplier.Value = 1f;
            elementWeakenMultiplier.Value = 1f;
            if (elementBurn != null) elementBurn.Clear();
        }

        public bool TryPayHealthCost(int cost)
        {
            if (cost <= 0 || HP <= cost) return false;

            healthbar.Subtract(cost);
            onHPChanged?.Invoke();
            return true;
        }

        internal void ApplyEvilChestMaxHpPenalty(float lossProportion)
        {
            ContinuePlayingSave.RecordEvilChestMaxHpPenalty(lossProportion);
            var maxHpStat = Stats.MaxHPStat;
            maxHpStat.ChangeInitialValue(maxHpStat.InitialValue * (1f - lossProportion));
        }

        public virtual void HealProportion(float maxProportionHP, bool withSound = true)
        {
            if (!IsPlaying || !IsAlive) return;

            var addedHP = healthbar.AddPercentage(maxProportionHP * 100 * Stats.HealingStat);

            if (addedHP > 0)
            {
                StageController.GameScreen.WorldSpaceTextManager.SpawnText(healthbar.transform.position, $"+{addedHP}", WorldSpaceTextType.PlayerHeal);

                Hero.PlayHealEffect(withSound);
            }

            onHPChanged?.Invoke();
        }

        public virtual void AddHP(float hp, bool withSound = true)
        {
            if (!IsPlaying || !IsAlive) return;

            var hpToAdd = hp * Stats.HealingStat;

            var addedHP = healthbar.AddHP(hpToAdd);

            if (addedHP > 0)
            {
                StageController.GameScreen.WorldSpaceTextManager.SpawnText(healthbar.transform.position, $"+{addedHP}", WorldSpaceTextType.PlayerHeal);

                Hero.PlayHealEffect(withSound);
            }

            onHPChanged?.Invoke();
        }

        public virtual void ShowHitEffect(Vector3 direction, bool useKnockBack)
        {

        }

        public virtual bool ApplyStatusEffect(StatusEffectType type, float multiplier)
        {
            var applied = Hero.ApplyStatusEffect(type, multiplier);

            if (applied && type == StatusEffectType.Freeze)
            {
                navigationHandler.SetMovementSpeedMultiplier(multiplier);
            }

            if (applied && type == StatusEffectType.Poison)
            {
                PoisonedDamageMultiplier.Value = multiplier;
            }

            return applied;
        }

        public virtual void RemoveStatusEffect(StatusEffectType type)
        {
            Hero.RemoveStatusEffect(type);

            if (type == StatusEffectType.Freeze)
            {
                if (navigationHandler != null) navigationHandler.SetMovementSpeedMultiplier(1);
            }
            else if (type == StatusEffectType.Poison)
            {
                PoisonedDamageMultiplier.Value = 1;
            }
        }

        public virtual float GetStatusEffectDurationMultiplier(StatusEffectType statusEffect)
        {
            float equipmentMultiplier = statusEffect switch
            {
                StatusEffectType.Ignite => Stats.GetDurationMultiplier(StatType.BurnDurationReduction),
                StatusEffectType.Freeze => Stats.GetDurationMultiplier(StatType.SlowDurationReduction),
                _ => 1f
            };
            return Hero.GetStatusEffectDurationMultiplier(statusEffect) * equipmentMultiplier;
        }

        public virtual InvincibilityData MakeInvincible(float duration, bool explode)
        {
            var data = new InvincibilityData()
            {
                startTime = Time.time,
                duration = duration,
                explode = explode,
            };

            invincibilities.Add(data);

            RecalculateInvincibilityBar();

            if (!IsInvincible)
            {
                IsInvincible = true;

                onInvincibilityActivated?.Invoke();
            }
            return data;
        }

        public virtual void RemoveInvincibility(InvincibilityData data)
        {
            invincibilities.Remove(data);
            if (invincibilities.Count == 0)
            {
                IsInvincible = false;

                onInvincibilityDeactivated?.Invoke(data.explode);
            }
            RecalculateInvincibilityBar();
        }

        protected virtual void RecalculateInvincibilityBar()
        {
            var furthestEndTime = 0f;
            InvincibilityData furthestInvinsibility = null;

            for (int i = 0; i < invincibilities.Count; i++)
            {
                var invincibility = invincibilities[i];

                if (invincibility.duration <= 0)
                {
                    furthestInvinsibility = invincibility;
                    break;
                }

                var endTime = invincibility.startTime + invincibility.duration;
                if (endTime > furthestEndTime)
                {
                    furthestEndTime = endTime;
                    furthestInvinsibility = invincibility;
                }
            }

            healthbar.SetInvincibilityData(furthestInvinsibility);
        }

        public virtual void DetachWeapon()
        {
            Hero.DetachWeapon();
            Hero.Weapon.OnDetachedFromHero();
        }

        public virtual void AttachWeapon()
        {
            Hero.AttachWeapon();
            Hero.Weapon.OnAttachedToHero();
        }

        public virtual bool TryToRevive()
        {
            if (Stats.RevivesStat.Value > RevivedTimes)
            {
                IsMovingAlowed = false;

                RevivedTimes++;

                isWaitingForRevive = true;

                Hero.Revive();
                MakeInvincible(4f, false);
                EasingManager.DoAfter(1.1f, () =>
                {
                    onHPChanged?.Invoke();
                });

                healthbar.Show();
                healthbar.ResetHP(1);

                return true;
            }

            return false;
        }

        public virtual void OnReviveFinished()
        {
            if (isWaitingForRevive)
            {
                trigger.enabled = true;
                IsMovingAlowed = true;

                isWaitingForRevive = false;
            }
        }

        public virtual void SetProjectileEffect(StatusEffect effect)
        {
            projectileStatusEffects.Add(effect);
            Hero.Weapon.ApplyStatusEffect(effect);
        }

        public virtual void RemoveProjectileEffect(StatusEffect effect)
        {
            projectileStatusEffects.Remove(effect);
            Hero.Weapon.RemoveStatusEffect(effect);
        }

        protected virtual void OnDestroy()
        {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            RunTelemetry.UnbindPlayerHealthbar(healthbar);
#endif

            Stats.ArrowRangeStat.onStatChanged -= OnArrowRangeChanged;

            onHPChanged -= SaveHP;
        }
    }

    public class InvincibilityData
    {
        public float startTime;
        public float duration;
        public bool explode = false;
    }
}
