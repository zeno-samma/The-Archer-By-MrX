using MrX.Audio;
using MrX.Combat;
using MrX.Drop;
using MrX.Easing;
using MrX.Extensions;
using MrX.StatusEffects;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Enemy
{
    public abstract class EnemyBehavior : MonoBehaviour, IDefeatable, IProjectileTarget
    {
        protected static readonly int MOVEMENT_BLEND_FLOAT = Animator.StringToHash("Movement Blend");
        protected static readonly int DEFEAT_TRIGGER = Animator.StringToHash("Defeat");
        protected static readonly int HIT_TRIGGER = Animator.StringToHash("Hit");
        protected static readonly int ATTACK_TRIGGER = Animator.StringToHash("Attack");
        protected static readonly int ATTACK_ENDED_TRIGGER = Animator.StringToHash("Attack Ended");

        protected static readonly int HIDE_TRIGGER = Animator.StringToHash("Hide");
        protected static readonly int SHOW_TRIGGER = Animator.StringToHash("Show");

        protected static readonly int ATTACK_TYPE_INT = Animator.StringToHash("Attack Type");
        private static readonly int MapBodyLightingId = Shader.PropertyToID("_EnemyMapBodyLighting");
        private static readonly int MapSpecularLightingId = Shader.PropertyToID("_EnemyMapSpecularLighting");

        [Header("References")]
        [SerializeField] protected Animator animator;
        [SerializeField] protected Collider enemyCollider;
        [SerializeField] protected NavigationHandler navigationHandler;
        [SerializeField] protected RenderersHandler renderersHandler;
        [SerializeField] protected StatusEffectsHandler statusEffectsHandler;
        [SerializeField] protected HealthbarBehavior healthbar;
        [SerializeField] protected GameObject graphicsObject;
        [SerializeField] protected GameObject targetRingPrefab;

        [Header("Dying")]
        [SerializeField] protected GameObject deathParticlesPrefab;

        [Header("Hit Effect")]
        [SerializeField] protected bool useHitRimEffect = true;
        [SerializeField] protected Vector3 hitScale = new Vector3(0.8f, 1.6f, 0.8f);
        [SerializeField] protected Float hitScaleDuration = 0.1f;
        [SerializeField] protected EasingType hitScaleEasing = EasingType.SineIn;

        [Header("Knockback effect")]
        [SerializeField] protected bool useKnockback = true;
        [SerializeField] protected Float knockbackMagnitude = 8f;
        [SerializeField] protected Float knockbackCooldown = 1f;

        [Header("Settings")]
        [SerializeField] protected Float baseHealth = 100;
        [SerializeField] protected Float baseDamage = 1;
        [SerializeField] protected Float collisionDamageMultiplier = (5, 8);

        public Float Damage { get; protected set; }
        public Float PoisonDamageMultiplier { get; protected set; }
        public Float CollisionDamage { get; protected set; }

        public Float BaseDamage => baseDamage;
        public Float BaseHP => baseHealth;

        [Header("Sounds")]
        [SerializeField] protected AudioData spawnSound;
        [SerializeField] protected AudioData getHitSound;
        [SerializeField] protected AudioData deathSound;

        public EnemyData Data { get; protected set; }
        public WuxingElement Element { get; private set; }

        protected void SetSummonedElement(WuxingElement element)
        {
            Element = element;
            healthbar.SetElement(element);
        }
        private PcEnemyCombatStats.Profile combatProfile;
        private float recoveryTime;
        public int Accuracy => RageRating(combatProfile?.GetAccuracy(Data.StatBonuses.Accuracy) ?? 0);
        public int Defence => RageRating(combatProfile?.GetDefence(Data.StatBonuses.Defence) ?? 0);

        private ContinuePlayingSave.BossCheckpoint bossCheckpoint;
        private float freezeSpeed = 1f;
        private float stunSpeed = 1f;
        private float slowSpeed = 1f;
        private float slowUntil;
        private Coroutine stunCoroutine, slowCoroutine;
        private float towerAnimationSpeed = 1f;
        internal bool IsBossEnraged { get; private set; }
        protected float BossTempo => IsBossEnraged ? 1.5f : 1f;
        protected float BossMoveSpeed => IsBossEnraged ? 1.3f : 1f;

        private int RageRating(int rating) => IsBossEnraged
            ? (int)System.Math.Min(int.MaxValue, System.Math.Round(rating * 1.3d)) : rating;

        internal void BeginTimedBossFight(ContinuePlayingSave save)
        {
            bossCheckpoint = save.GetBossCheckpoint(lootSpawnIndex);
            if (bossCheckpoint != null) healthbar.RestoreBossHealth(bossCheckpoint.healthFraction);
            CheckBossRage();
        }

        internal void CheckBossRage()
        {
            if (IsBossEnraged || !StageController.BossRageAvailable || !IsAlive ||
                (healthbar.HP > healthbar.MaxHP * 0.5f && bossCheckpoint?.enraged != true)) return;

            IsBossEnraged = true;
            if (bossCheckpoint != null) bossCheckpoint.enraged = true;
            Damage *= 1.5f;
            CollisionDamage *= 1.5f;
            ApplyCombatSpeed();
            StageController.GameScreen.BossProgressbar.ShowEnraged();
        }

        private void ApplyCombatSpeed()
        {
            if (animator != null) animator.speed = freezeSpeed * stunSpeed * slowSpeed * BossTempo * towerAnimationSpeed;
            LookAtPlayerMultiplier = freezeSpeed * stunSpeed * slowSpeed * BossMoveSpeed;
            if (navigationHandler != null) navigationHandler.SetMovementSpeedMultiplier(LookAtPlayerMultiplier);
        }

        private float PlayerElementDamageMultiplier => WuxingEncounter.GetDamageMultiplier(WuxingEncounter.CombatElement, Element);
        private bool ShowDetailedHitEffects => GraphicsEffectsSettings.IsHigh;

        public virtual Transform Transform => transform;
        public virtual Vector3 Position => transform.position;
        public virtual Vector3 Destination => navigationHandler.Destination;

        public virtual int Layer => gameObject.layer;
        public virtual bool IsAlive => healthbar.HP > 0;
        public bool IsColliderEnabled => enemyCollider.enabled;
        internal Vector3 HeadPosition
        {
            get
            {
                var bounds = enemyCollider.bounds;
                return bounds.center + Vector3.up * bounds.extents.y;
            }
        }

        public GameObject TargetRingPrefab => targetRingPrefab;

        protected virtual PlayerDetector TargetDetector { get; set; }
        protected PlayerBehavior Target { get; set; }

        public bool LookAtPlayer { get; set; }
        protected float LookAtPlayerMultiplier { get; set; } = 1;

        public MultiplicativeStat ReceivedDamageMultiplierStat { get; protected set; } = 1;

        protected WaitUntilTrue waitForSpawnToEnd = new WaitUntilTrue();
        protected WaitUntilTrue waitForAttackToEnd = new WaitUntilTrue();

        protected HashSet<int> animatorParameters;

        protected Coroutine knockbackCoroutine;
        protected Coroutine hitEffectCoroutine;
        protected Coroutine behaviorCoroutine;

        protected Vector3 cacheScale;
        protected float lastKnockbackTime = float.NegativeInfinity;

        protected IEasingCoroutine scaleEasingCoroutine;

        protected event UnityAction<IDefeatable> onDefeated;
        protected virtual bool NotifyDefeatAfterAnimation => false;

        protected abstract IEnumerator BehaviorCoroutine();

        public bool UseDrop { get; protected set; }
        private bool bossChestDropped;
        private bool isNightmarePartner;
        private Vector3 lootSpawnPosition;
        private int lootSpawnIndex = -1;
        private int waveSpawnIndex = -1;
        private List<Renderer> mapLightingRenderers;
        private MaterialPropertyBlock mapLightingProperties;
        private bool hasMapLightingOverride;
        public EnemyOverrideData OverrideData { get; protected set; }

        protected virtual void Awake()
        {
            animatorParameters = new HashSet<int>();
            if (animator != null)
            {
                for (int i = 0; i < animator.parameterCount; i++)
                {
                    var parameter = animator.GetParameter(i);
                    animatorParameters.Add(parameter.nameHash);
                }
            }

            cacheScale = graphicsObject.transform.localScale;
        }

        protected virtual void Start()
        {
            if (deathParticlesPrefab != null)
            {
                StageController.ParticlesManager.RegisterParticle(deathParticlesPrefab);
            }
        }

        protected virtual void OnEnable()
        {
            OverrideData = null;
            Element = WuxingElement.None;
            if (healthbar != null) healthbar.SetElement(Element);
            graphicsObject.transform.localScale = cacheScale;
        }

        protected virtual void OnDisable()
        {
            bossCheckpoint = null;
            stunCoroutine = slowCoroutine = null;
            if (IsBossEnraged || freezeSpeed != 1f || stunSpeed != 1f || slowSpeed != 1f || towerAnimationSpeed != 1f)
            {
                towerAnimationSpeed = 1f;
                IsBossEnraged = false;
                freezeSpeed = 1f;
                stunSpeed = slowSpeed = 1f;
                ApplyCombatSpeed();
            }
            if (hasMapLightingOverride) SetMapLighting(Vector3.one, 1f);
            scaleEasingCoroutine?.Stop();
            scaleEasingCoroutine = null;
            if (hitEffectCoroutine != null) StopCoroutine(hitEffectCoroutine);
            if (knockbackCoroutine != null) StopCoroutine(knockbackCoroutine);
            hitEffectCoroutine = null;
            knockbackCoroutine = null;
            lastKnockbackTime = float.NegativeInfinity;
        }

        protected virtual IEnumerator LocateTarget(float interval)
        {
            var wait = new WaitForSeconds(interval);

            while (!TryFindTarget())
            {
                yield return wait;
            }
        }

        public virtual void SetData(EnemyData data)
        {
            Data = data;
        }

        private void SetMapLighting(Vector3 body, float specular)
        {
            bool needsOverride = body != Vector3.one || !Mathf.Approximately(specular, 1f);
            if (!needsOverride && !hasMapLightingOverride) return;

            if (mapLightingRenderers == null)
            {
                mapLightingRenderers = new List<Renderer>();
                foreach (var renderer in graphicsObject.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer) continue;
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null || !material.HasProperty(MapBodyLightingId)) continue;
                        mapLightingRenderers.Add(renderer);
                        break;
                    }
                }
            }

            if (mapLightingRenderers.Count == 0) return;
            mapLightingProperties ??= new MaterialPropertyBlock();
            foreach (var renderer in mapLightingRenderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(mapLightingProperties);
                mapLightingProperties.SetVector(MapBodyLightingId, new Vector4(body.x, body.y, body.z, 1f));
                mapLightingProperties.SetFloat(MapSpecularLightingId, specular);
                renderer.SetPropertyBlock(mapLightingProperties);
            }
            hasMapLightingOverride = needsOverride;
        }

        public virtual void Spawn(EnemySpawnData spawn)
        {
            OverrideData = spawn.OverrideData;
            waveSpawnIndex = StageController.Room != null ? StageController.Room.CurrentWave.EnemySpawns.IndexOf(spawn) : -1;
            try
            {
                Spawn(spawn.TransformData.Position, spawn.TransformData.Rotation);
                lootSpawnIndex = waveSpawnIndex;
            }
            finally { waveSpawnIndex = -1; }
        }

        internal void SpawnNightmarePartner(Vector3 position, Quaternion rotation)
        {
            Spawn(position, rotation, useDrop: false);
            isNightmarePartner = true;
            Damage = (float)Damage * 0.65f;
            CollisionDamage = Damage * collisionDamageMultiplier;
            healthbar.Init(healthbar.MaxHP * 0.7f);
        }

        public virtual void Spawn(Vector3 position, Quaternion rotation, bool useDrop = true)
        {
            isNightmarePartner = false;
            bossChestDropped = false; lootSpawnPosition = position; lootSpawnIndex = -1;
            var map = StageController.CurrentRoomStage;
            SetMapLighting(map.EnemyBodyLighting, map.EnemySpecularLighting);
            var pcCombat = StageController.PcCombat;
            var pcNpc = pcCombat != null && pcCombat.AppliesTo(Data) ? pcCombat.Npc : null;
            Element = pcNpc?.Series ?? WuxingEncounter.GetEnemyElement(Data, waveSpawnIndex);
            combatProfile = StageController.EnemyCombatStats?.GetProfile(Data.EnemyType, Data.IsBoss, Element);
            recoveryTime = 0f;
            healthbar.SetElement(Element);
            transform.position = position;
            transform.rotation = rotation;

            UseDrop = useDrop;

            enemyCollider.enabled = true;

            navigationHandler.Enable();

            var stage = StageController.StageData;
            var multipliers = StageController.GetEnemyCombatMultipliers(Data.IsBoss);
            var healthBeforeStage = combatProfile != null ? Data.StatBonuses.ApplyHealth(combatProfile.BaseHealth) : baseHealth;
            var damageBeforeStage = combatProfile != null ? Data.StatBonuses.ApplyDamage(combatProfile.BaseDamage) : baseDamage;
            Damage = pcNpc != null ? pcNpc.PhysicalDamageBase : damageBeforeStage * multipliers.x;
            var scaledHealth = healthBeforeStage * multipliers.y;
            float hp;

            if (pcCombat == null && stage.ScaleEnemiesToPlayerLevel)
            {
                Damage = OverrideData != null ? OverrideData.ResolveScaledDamage(Damage, stage.EnemyAttackBonus)
                    : StageData.ResolveEnemyStatRange(Damage, null, false, true, stage.EnemyAttackBonus, 0f);
                hp = OverrideData != null ? OverrideData.ResolveScaledHealth(scaledHealth, stage.EnemyHealthBonus)
                    : StageData.ResolveEnemyStatRange(scaledHealth, null, false, true, stage.EnemyHealthBonus, 1f);
            }
            else
            {
                hp = pcNpc != null ? pcNpc.Life : scaledHealth;
                if (OverrideData != null)
                {
                    Damage = OverrideData.ApplyDamageOverride(Damage);
                    hp = OverrideData.ApplyHPOverride(hp);
                }
            }
            var tower = StageController.Tower;
            if (tower != null && Data.IsBoss)
            {
                int floor = tower.IndexOf(Data.EnemyType);
                if (floor >= 0)
                {
                    var stats = tower[floor];
                    hp = stats.Hp;
                    Damage = stats.Damage;
                    // Golem's attack clock follows the animator. Totem owns its own telegraph/attack clock.
                    if (Data.EnemyType == EnemyType.Golem)
                    {
                        towerAnimationSpeed = stats.Tempo;
                        ApplyCombatSpeed();
                    }
                }
            }
            CollisionDamage = pcNpc != null ? (float)Damage : Damage * collisionDamageMultiplier;

            healthbar.Init(hp);

            if (Data.IsBoss)
            {
                StageController.GameScreen.BossProgressbar.AddHealthbar(healthbar);

                healthbar.ForceHide();
            }
            else
            {
                healthbar.Show();
            }

            behaviorCoroutine = StartCoroutine(BehaviorCoroutine());

            GameController.AudioManager.PlayAudio(spawnSound);
        }

        public void RegisterPlayerDetector(PlayerDetector playerDetector)
        {
            TargetDetector = playerDetector;
        }

        /// <summary>
        /// Finds a closest target, or gets the player from the Stage Controller if the enemy does not have Player Detector Registered
        /// </summary>
        /// <returns>true if the target is detected</returns>
        protected bool TryFindTarget()
        {
            if (TargetDetector == null)
            {
                Target = StageController.Player;

                return true;
            }
            else
            {
                Target = TargetDetector.GetClosestPlayer();

                return Target != null;
            }
        }

        public virtual void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            if (healthbar.HP <= 0 || StageController.IsResultFinalized || StageController.ResultTimedOut) return;
            if (!StageController.Player.IsAlive && !StageController.Player.CanBeRevived) return;

            var receivedDamage = damage * PlayerElementDamageMultiplier * GetResistanceMultiplier(damageType) *
                ReceivedDamageMultiplierStat * StageController.Player.Stats.GetDamageMultiplier(damageType);

            if (Data.IsBoss) receivedDamage *= StageController.Player.Stats.DamageToBossesMultiplierStat;

            ApplyReceivedDamage(receivedDamage, damageType, isCrit, disableSound);
        }

        internal void TakeReflectedDamage(float receivedDamage)
        {
            if (!IsAlive || !isActiveAndEnabled || StageController.IsResultFinalized ||
                receivedDamage <= 0f || !float.IsFinite(receivedDamage)) return;

            ApplyReceivedDamage(receivedDamage, DamageType.Physical, false, false);
        }

        private void ApplyReceivedDamage(float damage, DamageType damageType, bool isCrit, bool disableSound)
        {
            float hpBeforeHit = healthbar.HP;
            var displayedDamage = healthbar.Subtract(damage);
            float hpLost = hpBeforeHit - healthbar.HP;
            if (Data.IsBoss && healthbar.HP > 0f)
            {
                if (bossCheckpoint != null) bossCheckpoint.healthFraction = healthbar.HP / healthbar.MaxHP;
                CheckBossRage();
            }
            StageController.RecordDamageDealt(hpLost);

            var textSpawnPosition = healthbar.transform.position;
            var text = displayedDamage.ToString();

            WorldSpaceTextType textType;
            if (isCrit)
            {
                textType = WorldSpaceTextType.CritDamage;
            }
            else
            {
                textType = DamageHelper.GetTextTypeFromDamageType(damageType);
            }

            StageController.GameScreen.WorldSpaceTextManager.SpawnText(textSpawnPosition, text, textType);

            if (healthbar.HP <= 0)
            {
                Defeat();
            }
            else
            {
                if (animatorParameters.Contains(HIT_TRIGGER))
                {
                    animator.SetTrigger(HIT_TRIGGER);
                }
            }

            if (!disableSound)
            {
                GameController.AudioManager.PlayAudio(getHitSound);
            }

            if (IsAlive && hpLost > 0f) OnDamagedWhileAlive();
        }

        protected virtual void OnDamagedWhileAlive() { }

        public virtual void ShowHitEffect(Vector3 direction, bool useKnockBack)
        {
            if (healthbar.HP <= 0) return;
            if (!gameObject.activeSelf) return;

            if (useHitRimEffect && ShowDetailedHitEffects)
            {
                renderersHandler.PlayHitEffect();

                if (hitEffectCoroutine != null) StopCoroutine(hitEffectCoroutine);
                hitEffectCoroutine = StartCoroutine(HitEffectCoroutine());
            }

            if (useKnockBack && this.useKnockback && knockbackCoroutine == null && lastKnockbackTime + knockbackCooldown <= Time.time)
            {
                lastKnockbackTime = Time.time;
                knockbackCoroutine = StartCoroutine(HitKickBackCoroutine(direction, 0.1f, EasingType.QuintOut));
            }
        }

        protected virtual IEnumerator HitKickBackCoroutine(Vector3 direction, float duration, EasingType easingType)
        {
            var time = 0f;

            while (time < duration)
            {
                time += Time.deltaTime;

                var shift = direction * Time.deltaTime * EasingFunctions.ApplyEasing(time / duration, easingType) * knockbackMagnitude;
                transform.position += shift;

                yield return null;
            }

            knockbackCoroutine = null;
        }

        /// <summary>Holds a normal enemy still. Bosses are not affected.</summary>
        internal void Stun(float duration)
        {
            if (duration <= 0f || !IsAlive || !isActiveAndEnabled || Data.IsBoss) return;
            if (stunCoroutine != null) StopCoroutine(stunCoroutine);
            stunCoroutine = StartCoroutine(StunCoroutine(duration));
        }

        /// <summary>Slows a normal enemy. Calling again extends the time and never stacks. Bosses are not affected.</summary>
        internal void Slow(float ratio, float duration)
        {
            if (ratio <= 0f || duration <= 0f || !IsAlive || !isActiveAndEnabled || Data.IsBoss) return;
            slowUntil = Time.time + duration;
            if (slowSpeed != 1f - ratio)
            {
                slowSpeed = 1f - ratio;
                ApplyCombatSpeed();
            }
            if (slowCoroutine == null) slowCoroutine = StartCoroutine(SlowCoroutine());
        }

        private IEnumerator SlowCoroutine()
        {
            while (Time.time < slowUntil) yield return null;
            slowCoroutine = null;
            EndSlow();
        }

        private void EndSlow()
        {
            if (slowCoroutine != null) StopCoroutine(slowCoroutine);
            slowCoroutine = null;
            if (slowSpeed == 1f) return;
            slowSpeed = 1f;
            ApplyCombatSpeed();
        }

        private IEnumerator StunCoroutine(float duration)
        {
            stunSpeed = 0f;
            ApplyCombatSpeed();
            yield return new WaitForSeconds(duration);
            stunCoroutine = null;
            EndStun();
        }

        private void EndStun()
        {
            if (stunCoroutine != null) StopCoroutine(stunCoroutine);
            stunCoroutine = null;
            if (stunSpeed == 1f) return;
            stunSpeed = 1f;
            ApplyCombatSpeed();
        }

        protected virtual IEnumerator HitEffectCoroutine()
        {
            float duration = hitScaleDuration;
            float firstDuration = duration / 3;

            scaleEasingCoroutine?.Stop();
            scaleEasingCoroutine = graphicsObject.transform.DoLocalScale(new Vector3(cacheScale.x * hitScale.x, cacheScale.y * hitScale.y, cacheScale.z * hitScale.z), firstDuration);

            yield return new WaitForSeconds(firstDuration);

            float secondDuration = duration - firstDuration;

            scaleEasingCoroutine = graphicsObject.transform.DoLocalScale(cacheScale, secondDuration).SetEasing(hitScaleEasing);

            yield return new WaitForSeconds(secondDuration);
            hitEffectCoroutine = null;
        }

        protected virtual void Defeat()
        {
            StopCoroutine(behaviorCoroutine);
            EndStun();
            EndSlow();

            if (animatorParameters.Contains(DEFEAT_TRIGGER)) animator.SetTrigger(DEFEAT_TRIGGER);

            enemyCollider.enabled = false;

            if (healthbar.HP > 0) healthbar.Subtract(healthbar.HP);
            healthbar.Hide();

            navigationHandler.Disable();

            GameController.AudioManager.PlayAudio(deathSound);

            if (!NotifyDefeatAfterAnimation) NotifyDefeated();
        }

        protected void NotifyDefeated()
        {
            onDefeated?.Invoke(this);

            ClearOnDefeatCallbacks();
        }

        protected virtual void Update()
        {
            if (!IsAlive) return;

            UpdateLifeRecovery();

            if (animatorParameters.Contains(MOVEMENT_BLEND_FLOAT))
            {
                animator.SetFloat(MOVEMENT_BLEND_FLOAT, navigationHandler.GetMovementMultiplier());
            }

            LookAtPlayerUpdate();
        }

        private void UpdateLifeRecovery()
        {
            if (combatProfile == null || WuxingEncounter.IsPreviewing) return;

            float recovery = healthbar.MaxHP * combatProfile.RecoveryFraction + Data.StatBonuses.RecoveryPerTick;
#if UNITY_EDITOR
            if (!Data.IsBoss && StageController.HasTrialPacing)
                recovery = Mathf.Min(recovery, healthbar.MaxHP * StageController.EnemyRecoveryLimit);
#endif
            if (healthbar.IsMax || recovery <= 0f)
            {
                recoveryTime = 0f;
                return;
            }

            recoveryTime += Time.deltaTime;
            if (recoveryTime < PcEnemyCombatStats.Profile.RecoveryInterval) return;

            recoveryTime -= PcEnemyCombatStats.Profile.RecoveryInterval;
            healthbar.AddHP(recovery);
            if (bossCheckpoint != null) bossCheckpoint.healthFraction = healthbar.HP / healthbar.MaxHP;
        }

        internal bool CanReceiveWeaponHit()
        {
            var pcCombat = StageController.PcCombat;
            if (pcCombat != null && pcCombat.AppliesTo(Data)) return pcCombat.HeroHits();

            int defence = Defence;
            return defence <= 0 || Random.value >= PcEnemyCombatStats.Profile.GetDodgingChance(StageController.Player.Stats.Accuracy, defence);
        }

        private float GetResistanceMultiplier(DamageType type)
        {
            float multiplier = combatProfile?.GetResistanceMultiplier(type, WuxingEncounter.CombatElement, Data.StatBonuses) ?? 1f;
            // Add ten percentage points, respecting the combat profile's 85% cap.
            return IsBossEnraged ? Mathf.Max(0.15f, multiplier - 0.10f) : multiplier;
        }

        protected virtual void LookAtPlayerUpdate()
        {
            if (LookAtPlayer)
            {
                if (TargetDetector == null)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation((StageController.Player.Position - Position).NormalizeXZ()), Time.deltaTime * 10 * LookAtPlayerMultiplier);
                }
                else if (TargetDetector.HasDetectedPlayers)
                {
                    var closestPlayer = TargetDetector.GetClosestPlayer();
                    if (closestPlayer != null)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation((closestPlayer.Position - Position).NormalizeXZ()), Time.deltaTime * 10 * LookAtPlayerMultiplier);
                    }
                }
            }
        }

        public virtual bool ApplyStatusEffect(StatusEffectType type, float multiplier)
        {
            var applied = statusEffectsHandler.ApplyStatusEffect(type);

            if (applied && type == StatusEffectType.Freeze)
            {
                freezeSpeed = multiplier;
                ApplyCombatSpeed();
            }

            if (applied && type == StatusEffectType.Poison)
            {
                Damage *= multiplier;
                PoisonDamageMultiplier = multiplier;
            }

            return applied;
        }

        public virtual void RemoveStatusEffect(StatusEffectType type)
        {
            if (type == StatusEffectType.Freeze)
            {
                freezeSpeed = 1f;
                ApplyCombatSpeed();
            }
            else if (type == StatusEffectType.Poison)
            {
                Damage /= PoisonDamageMultiplier;
                PoisonDamageMultiplier = 1f;
            }

            if (statusEffectsHandler != null) statusEffectsHandler.RemoveStatusEffect(type);
        }

        public virtual float GetStatusEffectDurationMultiplier(StatusEffectType statusEffect)
        {
            if (statusEffectsHandler == null) return 1;

            return statusEffectsHandler.GetStatusEffectDurationMultiplier(statusEffect);
        }

        public virtual void Kill()
        {
            // Scripted kills retain their original damage regardless of the matchup.
            TakeDamage((healthbar.HP + 1) / (PlayerElementDamageMultiplier * GetResistanceMultiplier(DamageType.Physical)),
                DamageType.Physical);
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

        #region Animator Events

        public virtual void OnDefeatEndedEventFired()
        {
            if (deathParticlesPrefab != null && ShowDetailedHitEffects)
            {
                StageController.ParticlesManager.PlayParticle(deathParticlesPrefab, Position);
            }

            gameObject.SetActive(false);
        }

        public virtual void OnAttackEventFired() { }

        public virtual void OnAttackEndedEventFired() { }

        public virtual void OnHideEndedEventFired() { }

        public virtual void OnSpawnEndedEventFired() { }

        #endregion

        protected virtual bool TryMove(Vector3 destination)
        {
            return navigationHandler.TryMove(destination);
        }

        protected virtual bool TryMoveStraight(Vector3 destination)
        {
            if (StageController.NavigationManager.IsPositionAvailable(destination))
            {
                if (StageController.NavigationManager.IsStraightPathAvailable(transform.position, destination, out var obstaclePosition, out var hitNormal))
                {
                    navigationHandler.Move(destination);
                    return true;
                }
                return false;
            }
            return false;
        }

        protected virtual bool TryMoveStraightInRadius(float radius, float minRadius, int maxNumberOfTries)
        {
            for (int counter = 0; counter < maxNumberOfTries; counter++)
            {
                var distance = Mathf.Lerp(radius, minRadius, (float)counter / maxNumberOfTries);
                var randomPosition = Position + Random.insideUnitSphere.SetY(0).normalized * distance;
                if (StageController.Room.IsCloseToOtherEnemyDestination(this, randomPosition, 1f)) continue;
                if (TryMoveStraight(randomPosition)) return true;
            }

            return false;
        }

        protected virtual void MoveTowardsTarget()
        {
            if (Target != null)
            {
                navigationHandler.Move(Target.Position);
            }

        }

        public virtual void SlowDown(float multiplier)
        {

        }

        internal void CollectNightmareBossStone()
        {
            // A partner has no ordinary drops. Summons with drops disabled stay ineligible.
            if (!UseDrop && !isNightmarePartner) return;
            StageController.DropManager.CollectNightmareBossStone(Data.EnemyType, lootSpawnIndex, lootSpawnPosition);
        }

        private void DropConfiguredBossRewards()
        {
            var config = Resources.Load<Crafting.CraftingDatabase>(Crafting.CraftingDatabase.ResourcePath);
            var stageTable = OverrideData?.BossChestRewards;
            var difficulty = StageController.CurrentDifficulty;
            if (difficulty == StageDifficulty.Nightmare && stageTable?.useDifficultyPools == true &&
                !stageTable.HasNightmarePool)
                stageTable = null;
            var table = stageTable ?? Data.BossChestRewards ?? config?.defaultBossRewards;
            var run = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            string key = DropManager.GetBossLootKey(run, Data.EnemyType, lootSpawnIndex, lootSpawnPosition);
            var legacyDrops = OverrideData != null && OverrideData.DropOverrides.Exists(d => d.DropType == DropType.Item)
                ? OverrideData.DropOverrides : Data.Drops;
            bool useLegacyItemPool = stageTable?.overrideLegacyItemDrops != true &&
                legacyDrops.Exists(d => d.DropType == DropType.Item);
            var bossChests = GameController.ArmoryManager.BossChests;
            var nightmareStone = StageController.NightmareBossStoneReward;
            var receipt = useLegacyItemPool
                ? bossChests.PrepareFromDrops(run.RunToken, key, legacyDrops, StageController.Player.NormalizedHP,
                    Random.value, Random.value, nightmareStone)
                : bossChests.Prepare(run.RunToken, key, table, Random.value, Random.value,
                    includeBonuses: !run.IsEndlessRun, difficulty: difficulty,
                    stoneOverride: difficulty == StageDifficulty.Nightmare ? nightmareStone : null,
                    campaignNumber: stageTable != null ? StageController.StageData.CampaignNumber : 0);
            StageController.DropManager.DropBossChest(receipt, transform.position);

            var shardDrop = OverrideData?.HeroShardDrop;
            int shardAmount = shardDrop?.GetAmount(difficulty) ?? 0;
            if (!run.IsEndlessRun && shardAmount > 0 && shardDrop.Shard != null)
            {
                var shardReceipt = bossChests.PrepareHeroShard(run.RunToken, key, shardDrop.Shard, shardAmount);
                StageController.DropManager.DropBossChest(shardReceipt, transform.position);
            }
        }

        public virtual void Drop(float experience)
        {
            // Đặt dòng này lên trên cùng để xem hàm có được gọi tới không
            // Debug.Log($"[TỔNG KIỂM TRA DROP] Quái: {gameObject.name} | Gọi hàm Drop: CÓ | UseDrop: {UseDrop}");
            if (!UseDrop) return;
            if (Data.IsBoss && !StageController.IsTowerRun && !StageController.IsCampaignNightmare && !bossChestDropped)
            {
                bossChestDropped = true;
                DropConfiguredBossRewards();
            }

            int counter = 0;
            bool droppedExperience = false;

            for (int i = 0; i < Data.Drops.Count; i++)
            {
                var data = Data.Drops[i];
                if (data.DropType == DropType.Item || data.DropType == DropType.CraftingResource || data.DropType == DropType.BossChest) continue;

                if (OverrideData != null)
                {
                    if (OverrideData.RemoveDrop.Contains(data.DropType)) continue;

                    var dropOverride = GetOverride(data.DropType);
                    if (dropOverride != null) data = dropOverride;
                }

                var chance = data.GetChance(StageController.Player.NormalizedHP);

                if (chance <= 0) continue;
                if (data.DropType == DropType.XPGem && droppedExperience) continue;

                if (chance >= 100 || Random.value * 100 <= chance)
                {
                    var amount = data.GetDropAmount(StageController.Player.NormalizedHP).Value;

                    for (int j = 0; j < amount; j++)
                    {
                        var delay = counter * 0.1f;
                        counter++;

                        var drop = StageController.DropManager.Drop(data.DropType, transform.position, delay);

                        if (drop is XPDropBehavior gem)
                        {
                            gem.XPAmount = experience / amount;
                            droppedExperience = true;
                        }
                    }
                }
            }

            var assignAdditionalExperience = !droppedExperience;

            if (OverrideData != null)
            {
                for (int i = 0; i < OverrideData.AdditionalDrop.Count; i++)
                {
                    var data = OverrideData.AdditionalDrop[i];
                    if (data.DropType == DropType.Item || data.DropType == DropType.CraftingResource || data.DropType == DropType.BossChest) continue;

                    var chance = data.GetChance(StageController.Player.NormalizedHP);
                    if (chance <= 0) continue;

                    if (data.DropType == DropType.XPGem && droppedExperience) continue;
                    if (chance >= 100 || Random.value * 100 <= chance)
                    {
                        var amount = data.GetDropAmount(StageController.Player.NormalizedHP).Value;
                        for (int j = 0; j < amount; j++)
                        {
                            var delay = counter * 0.1f;
                            counter++;

                            var drop = StageController.DropManager.Drop(data.DropType, transform.position, delay);

                            if (drop is XPDropBehavior gem)
                            {
                                if (assignAdditionalExperience)
                                {
                                    gem.XPAmount = experience / amount;

                                    droppedExperience = true;
                                }
                            }
                        }
                    }
                }
            }

            if (experience > 0 && !droppedExperience)
            {
                var gem = StageController.DropManager.Drop(DropType.XPGem, transform.position, counter * 0.1f) as XPDropBehavior;
                gem.XPAmount = experience;
            }
        }

        protected virtual EnemyDropData GetOverride(DropType dropType)
        {
            if (OverrideData == null) return null;

            var validOverrides = new List<EnemyDropData>();
            for (int i = 0; i < OverrideData.DropOverrides.Count; i++)
            {
                if (OverrideData.DropOverrides[i].DropType == dropType)
                {
                    validOverrides.Add(OverrideData.DropOverrides[i]);
                }
            }

            if (validOverrides.Count == 0) return null;
            if (validOverrides.Count == 1) return validOverrides[0];

            float totalChance = 0;
            foreach (var drop in validOverrides)
            {
                totalChance += drop.GetChance(StageController.Player.NormalizedHP);
            }

            float roll = Random.Range(0f, totalChance);
            float currentSum = 0;

            foreach (var drop in validOverrides)
            {
                currentSum += drop.GetChance(StageController.Player.NormalizedHP);
                if (roll <= currentSum)
                {
                    return drop;
                }
            }

            return validOverrides[0];
        }

        // Apply once when striking the player or when launching an enemy-owned projectile.
        protected float ScaleDamageAgainstPlayer(float damage) =>
            damage * WuxingEncounter.GetDamageMultiplier(Element, WuxingEncounter.CombatElement);

        protected bool DealDamageToPlayer(PlayerBehavior player, float damage, DamageType type, bool isMelee = false) =>
            player.TakeEnemyDamage(ScaleDamageAgainstPlayer(damage), type, Accuracy,
                meleeSource: isMelee ? this : null, element: Element);

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (IsAlive && other.TryGetComponent(out PlayerBehavior player))
            {
                var pcCombat = StageController.PcCombat;
                if (pcCombat != null && pcCombat.AppliesTo(Data) && !pcCombat.NpcHits())
                {
                    StageController.GameScreen.WorldSpaceTextManager.SpawnText(player.Position, "Miss", WorldSpaceTextType.Dodge);
                    return;
                }

                DealDamageToPlayer(player, CollisionDamage, DamageType.Physical, isMelee: true);
            }
        }

        /// <summary>
        /// If cannot find valid random position, returns the position of the enemy
        /// </summary>
        /// <param name="radius">Max distance from the enemy to a random position</param>
        /// <param name="minRadius">Min distance from the enemy to a random position</param>
        /// <param name="vaildate">Check if the position is available to navigate</param>
        /// <returns>Random Vector3 point around the enemy</returns>
        protected virtual Vector3 GetRandomPositionInRadius(float radius, float minRadius = 0, bool vaildate = true)
        {
            var randomPosition = Position + Random.insideUnitSphere.SetY(0).normalized * Random.Range(minRadius, radius);

            if (vaildate)
            {
                var counter = 0;

                while (!StageController.NavigationManager.IsPositionAvailable(randomPosition))
                {
                    randomPosition = Position + Random.insideUnitSphere.SetY(0).normalized * Random.Range(minRadius, radius);
                    // endless loop prevention
                    counter++;
                    if (counter >= 20) return Position;
                }
            }

            return randomPosition;
        }

        protected virtual Vector3 GetRandomPositionAroundPointInRadius(Vector3 position, float radius, float minRadius = 0, bool vaildate = true, System.Func<Vector3, bool> customValidationFunc = null, int triesCout = 20)
        {
            var randomPosition = position + Random.insideUnitSphere.SetY(0).normalized * Random.Range(minRadius, radius);

            if (vaildate)
            {
                var counter = 0;

                while (!StageController.NavigationManager.IsPositionAvailable(randomPosition) || (customValidationFunc != null && !customValidationFunc(randomPosition)))
                {
                    randomPosition = position + Random.insideUnitSphere.SetY(0).normalized * Random.Range(minRadius, radius);

                    // endless loop prevention
                    counter++;
                    if (counter >= triesCout) return position;
                }
            }

            return randomPosition;
        }

        protected virtual Vector3 GetRandomPositionAroundPointInRadius(Vector3 position, float radius, bool vaildate = true)
        {
            var randomPosition = position + Random.insideUnitSphere.SetY(0).normalized * Random.value * radius;

            if (vaildate)
            {
                var counter = 0;

                while (!StageController.NavigationManager.IsPositionAvailable(randomPosition))
                {
                    randomPosition = position + Random.insideUnitSphere.SetY(0).normalized * Random.value * radius;

                    // endless loop prevention
                    counter++;
                    if (counter >= 20) return Position;
                }
            }

            return randomPosition;
        }
    }
}
