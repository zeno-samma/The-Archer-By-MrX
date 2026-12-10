using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using MrX.Projectile;
using MrX.StatusEffects;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


namespace MrX.Enemy
{
    public class MaskBossBehavior : EnemyBehavior
    {
        [SerializeField] protected List<MaskAttackType> attacksSequence = new List<MaskAttackType>
        {
            MaskAttackType.Waves,
            MaskAttackType.Crossfire,
            MaskAttackType.Projectiles,
            MaskAttackType.Hands,
        };

        [SerializeField] protected float idleDuration = 2f;
        [SerializeField, Min(0)] protected float maxAngleDeviation = 20f;

        [Header("Projectiles Attack")]
        [SerializeField] protected GameObject projectilePrefab;
        [SerializeField] protected Transform projectileSpawnPosition;
        [SerializeField] protected List<Transform> projectileLaunchPositions;
        [SerializeField] protected Int projectilesAttackCount = 3;
        [SerializeField] protected Float projectileAttackDelay = 0.3f;
        [SerializeField] protected Float projectileSpawnDuration = 0.2f;
        [SerializeField] protected Float projectileDamageMultiplier = (0.9f, 1.1f);

        [Space]
        [SerializeField] protected AudioData projectilesSpawnedSound;
        [SerializeField] protected AudioData projectilesLaunchedSound;

        [Header("Hands Attack")]
        [SerializeField] protected float handsAttacksCount = 3;
        [SerializeField] protected List<Transform> handsSpawnPositions;

        [Space]
        [SerializeField] protected AudioData handsAttackSound;

        [Header("Spinning Waves / Sóng xoáy")]
        [SerializeField] protected GameObject wavePrefab;
        [SerializeField] protected Transform waveSpawnPosition;
        [SerializeField] protected Int wavesCount = 10;
        [SerializeField, FormerlySerializedAs("waveSpinStepDuration"), Min(0.25f)] private float waveVolleyInterval = 0.55f;
        [SerializeField] protected Float waveDamageMultiplier = (0.9f, 1.1f);

        [Space]
        [SerializeField] protected AudioData wavesAttackSound;

        [Header("Crossfire / Gọng kìm")]
        [SerializeField, Min(0.1f)] private float crossfirePairInterval = 0.24f;
        [SerializeField, Min(0.2f)] private float crossfireCenterDelay = 0.48f;
        [SerializeField, Min(0.5f)] private float crossfireSideSpread = 2.2f;
        [SerializeField, Min(0f)] private float crossfireLeadTime = 0.36f;
        [SerializeField, Min(0f)] private float crossfireSideDamageMultiplier = 0.65f;
        [SerializeField, Min(0f)] private float crossfireCenterDamageMultiplier = 0.9f;

        protected List<SimpleProjectile> spawnedProjectiles = new List<SimpleProjectile>();
        protected List<SimpleProjectile> launchedProjectiles = new List<SimpleProjectile>();
        protected List<IEasingCoroutine> projectilesSpawnEasingCoroutines = new List<IEasingCoroutine>();

        protected List<SimpleProjectile> launchedWaves = new List<SimpleProjectile>();

        protected List<HandEnemyBehavior> spawnedHands = new List<HandEnemyBehavior>();

        public MaskAttackType CurrentAttackType { get; protected set; }

        protected int handsCounter = 0;
        private const int WaveVolleyCount = 5;
        private bool waveAnimationReleased;
        private bool isFiringWaves;
        private bool UsesChallengePatterns => StageController.CurrentRoomStage.UseChallengeBossPatterns;
        private bool IsSecondPhase => healthbar.HP <= healthbar.MaxHP * 0.5f;
        private bool CanFire => IsAlive && StageController.Player != null && StageController.Player.IsAlive && !StageController.IsResultFinalized;

        public float WaveDamage => Damage * waveDamageMultiplier;
        public float ProjectileDamage => Damage * projectileDamageMultiplier;

        protected AudioSource handsAttackAudioSource;

        protected override void Awake()
        {
            base.Awake();

            StageController.ProjectilesManager.RegisterProjectile(projectilePrefab);
            StageController.ProjectilesManager.RegisterProjectile(wavePrefab);
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            enemyCollider.enabled = false;

            waitForSpawnToEnd.Reset();
            yield return waitForSpawnToEnd;

            enemyCollider.enabled = true;

            int firstWave = UsesChallengePatterns ? attacksSequence.IndexOf(MaskAttackType.Waves) : -1;
            int i = Mathf.Max(0, firstWave);
            while (IsAlive && !StageController.IsResultFinalized)
            {
                LookAtPlayer = true;
                bool secondPhase = IsSecondPhase;
                yield return new WaitForSeconds(idleDuration * (secondPhase ? 0.7f : 1f));
                if (!CanFire) continue;

                if (attacksSequence[i % attacksSequence.Count] == MaskAttackType.Hands && spawnedHands.Count > 0) i++;

                switch (attacksSequence[i % attacksSequence.Count])
                {
                    case MaskAttackType.Projectiles:
                        yield return ProjectilesAttackCoroutine();
                        break;
                    case MaskAttackType.Hands:
                        yield return HandsAttackCoroutine();
                        if (UsesChallengePatterns && secondPhase && CanFire)
                        {
                            yield return new WaitForSeconds(0.45f);
                            if (CanFire) yield return WavesAttackCoroutine();
                        }
                        break;
                    case MaskAttackType.Waves:
                        yield return WavesAttackCoroutine();
                        break;
                    case MaskAttackType.Crossfire:
                        yield return CrossfireCoroutine();
                        break;
                }

                i++;
            }
        }

        protected virtual IEnumerator ProjectilesAttackCoroutine()
        {
            int bursts = projectilesAttackCount;
            for (int i = 0; i < bursts && CanFire; i++)
            {
                yield return ChargeOrbs(MaskAttackType.Projectiles);
                float delay = projectileAttackDelay;
                while (spawnedProjectiles.Count > 0 && CanFire)
                {
                    var player = StageController.Player;
                    var direction = (player.Position - spawnedProjectiles[0].transform.position).NormalizeXZ();
                    LaunchOrb(player.Position + direction * 0.5f, 1f, player);
                    if (spawnedProjectiles.Count > 0) yield return WaitForAttackBeat(delay);
                }
            }
        }

        private IEnumerator ChargeOrbs(MaskAttackType attack)
        {
            LookAtPlayer = true;
            CurrentAttackType = attack;
            animator.SetInteger(ATTACK_TYPE_INT, (int)MaskAttackType.Projectiles);
            waitForAttackToEnd.Reset();
            animator.SetTrigger(ATTACK_TRIGGER);
            yield return waitForAttackToEnd;
            while (CanFire && (projectilesSpawnEasingCoroutines.Count > 0 || animator.speed < 0.1f))
                yield return null;
        }

        private IEnumerator WaitForAttackBeat(float delay)
        {
            yield return new WaitForSeconds(delay);
            while (CanFire && animator.speed < 0.1f) yield return null;
        }

        private void LaunchOrb(Vector3 destination, float damageMultiplier, PlayerBehavior homingTarget = null)
        {
            var orb = spawnedProjectiles[0];
            spawnedProjectiles.RemoveAt(0);
            orb.transform.forward = (destination - orb.transform.position).normalized;
            orb.Target = homingTarget != null ? homingTarget.Transform : null;
            if (homingTarget == null) orb.Magnetism = 0f;
            orb.onProjectileHidden += OnProjectileHidden;
            launchedProjectiles.Add(orb);
            orb.LaunchFromEnemy(ScaleDamageAgainstPlayer(ProjectileDamage * damageMultiplier), Accuracy, Element);
            GameController.AudioManager.PlayAudio(projectilesLaunchedSound);
        }

        protected virtual void OnProjectileHidden(AbstractProjectile projectile)
        {
            launchedProjectiles.Remove(projectile as SimpleProjectile);
            projectile.onProjectileHidden -= OnProjectileHidden;
        }

        protected virtual IEnumerator HandsAttackCoroutine()
        {
            LookAtPlayer = false;

            CurrentAttackType = MaskAttackType.Hands;

            for(int i = 0; i < handsAttacksCount; i++)
            {
                animator.SetInteger(ATTACK_TYPE_INT, (int)CurrentAttackType);
                animator.SetTrigger(ATTACK_TRIGGER);
                waitForAttackToEnd.Reset();

                handsCounter = 0;

                GameController.AudioManager.PlayAudio(handsAttackSound);

                yield return waitForAttackToEnd;

                handsAttackAudioSource = null;
            }
        }

        protected virtual IEnumerator WavesAttackCoroutine()
        {
            LookAtPlayer = false;
            CurrentAttackType = MaskAttackType.Waves;
            waveAnimationReleased = false;
            isFiringWaves = true;
            animator.SetInteger(ATTACK_TYPE_INT, (int)MaskAttackType.Waves);
            waitForAttackToEnd.Reset();
            animator.SetTrigger(ATTACK_TRIGGER);
            while (!waveAnimationReleased && waitForAttackToEnd.IsActive && CanFire && isFiringWaves)
                yield return null;

            if (waveAnimationReleased && isFiringWaves)
            {
                Vector3 initialHeading = transform.forward;
                int count = Mathf.Clamp((int)wavesCount, 6, 16);
                float angleStep = 360f / count;
                for (int i = 0; i < WaveVolleyCount && CanFire && isFiringWaves; i++)
                {
                    float phase = i * angleStep / WaveVolleyCount;
                    SpawnWaves(Quaternion.Euler(0f, phase, 0f) * initialHeading, count, angleStep);
                    if (i + 1 < WaveVolleyCount) yield return WaitForAttackBeat(waveVolleyInterval);
                }
            }
            if (CanFire) yield return waitForAttackToEnd;
            isFiringWaves = false;
            waveAnimationReleased = false;
        }

        private IEnumerator CrossfireCoroutine()
        {
            yield return ChargeOrbs(MaskAttackType.Crossfire);
            if (!CanFire || spawnedProjectiles.Count == 0) yield break;

            LookAtPlayer = false;
            var player = StageController.Player;
            const float aimSampleTime = 0.16f;
            Vector3 sample = player.Position;
            float sampledAt = Time.time;
            yield return WaitForAttackBeat(aimSampleTime);
            if (!CanFire) yield break;

            Vector3 position = player.Position;
            Vector3 heading = (position - projectileSpawnPosition.position).NormalizeXZ();
            if (heading == Vector3.zero) heading = transform.forward;
            Vector3 lateral = Vector3.Cross(Vector3.up, heading);
            Vector3 velocity = (position - sample).X0Z() / Mathf.Max(aimSampleTime, Time.time - sampledAt);
            Vector3 aim = position + Vector3.up * 0.65f + Vector3.ClampMagnitude(velocity * crossfireLeadTime, 2.4f);
            Vector3 origin = projectileSpawnPosition.position;

            // Keep the orb closest to the center in reserve while the outer pairs cross.
            spawnedProjectiles.Sort((left, right) =>
                Mathf.Abs(Vector3.Dot(right.transform.position - origin, lateral))
                    .CompareTo(Mathf.Abs(Vector3.Dot(left.transform.position - origin, lateral))));

            while (spawnedProjectiles.Count > 1 && CanFire)
            {
                int pairSize = Mathf.Min(2, spawnedProjectiles.Count - 1);
                for (int j = 0; j < pairSize; j++)
                {
                    float sourceSide = Vector3.Dot(spawnedProjectiles[0].transform.position - origin, lateral);
                    LaunchOrb(aim - lateral * (sourceSide * crossfireSideSpread), crossfireSideDamageMultiplier);
                }
                if (spawnedProjectiles.Count > 1) yield return WaitForAttackBeat(crossfirePairInterval);
            }
            yield return WaitForAttackBeat(crossfireCenterDelay);
            if (!CanFire || spawnedProjectiles.Count == 0) yield break;

            LaunchOrb(player.Position + Vector3.up * 0.65f, crossfireCenterDamageMultiplier, player);
            if (IsSecondPhase)
            {
                yield return WaitForAttackBeat(0.35f);
                if (!CanFire) yield break;
                yield return WavesAttackCoroutine();
            }
        }

        public override void OnSpawnEndedEventFired()
        {
            base.OnSpawnEndedEventFired();

            waitForSpawnToEnd.Complete();
        }

        public override void OnAttackEndedEventFired()
        {
            base.OnAttackEndedEventFired();

            waitForAttackToEnd.Complete();
        }

        public override void OnAttackEventFired()
        {
            base.OnAttackEventFired();

            if (!CanFire) return;

            switch (CurrentAttackType)
            {
                case MaskAttackType.Projectiles:
                case MaskAttackType.Crossfire:
                    SpawnProjectiles();
                    break;

                case MaskAttackType.Hands:
                    SpawnHand();
                    break;

                case MaskAttackType.Waves:
                    waveAnimationReleased = true;
                    break;
            }
        }

        protected virtual void SpawnHand()
        {
            var handSpawnPosition = handsSpawnPositions[handsCounter].position;

            var hand = StageController.Room.SpawnAdditionalEnemy(EnemyType.Hand, handSpawnPosition, transform.rotation);
            hand.SubscribeOnDefeat(OnHandDefeated);

            spawnedHands.Add(hand as HandEnemyBehavior);

            handsCounter++;
        }

        protected virtual void OnHandDefeated(IDefeatable hand)
        {
            hand.UnsubscribeOnDefeat(OnHandDefeated);

            spawnedHands.Remove(hand as HandEnemyBehavior);
        }

        protected virtual void SpawnProjectiles()
        {
            float spawnDuration = projectileSpawnDuration;
            for (int i = 0; i < projectileLaunchPositions.Count; i++)
            {
                var projectile = StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(projectilePrefab);
                projectile.ResetOverrides();
                projectile.transform.position = projectileSpawnPosition.position;
                spawnedProjectiles.Add(projectile);

                var spawnPoint = projectileLaunchPositions[i];

                IEasingCoroutine easingCoroutine = null;
                easingCoroutine = projectile.transform.DoPosition(spawnPoint.position, spawnDuration).SetEasing(EasingType.SineOut).SetOnFinish(() => OnProjectileSpawnEnded(easingCoroutine));
                projectilesSpawnEasingCoroutines.Add(easingCoroutine);
            }

            GameController.AudioManager.PlayAudio(projectilesSpawnedSound);
        }

        protected virtual void OnProjectileSpawnEnded(IEasingCoroutine coroutine)
        {
            projectilesSpawnEasingCoroutines.Remove(coroutine);
        }

        protected virtual void SpawnWaves(Vector3 heading, int count, float angleStep)
        {
            float damage = WaveDamage;
            for (int i = 0; i < count; i++)
            {
                var wave = StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(wavePrefab);
                wave.ResetOverrides();
                var direction = Quaternion.Euler(0f, angleStep * i, 0f) * heading;
                wave.transform.SetPositionAndRotation(waveSpawnPosition.position + direction, Quaternion.LookRotation(direction));

                wave.onProjectileHidden += OnWaveHidden;
                launchedWaves.Add(wave);

                wave.LaunchFromEnemy(ScaleDamageAgainstPlayer(damage), Accuracy, Element);
            }

            GameController.AudioManager.PlayAudio(wavesAttackSound);
        }

        protected virtual void OnWaveHidden(AbstractProjectile wave)
        {
            launchedWaves.Remove(wave as SimpleProjectile);
            wave.onProjectileHidden -= OnWaveHidden;
        }

        protected override void LookAtPlayerUpdate()
        {
            if (isFiringWaves) return;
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
            } else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.back), Time.deltaTime * 10 * LookAtPlayerMultiplier);
            }

            if(transform.eulerAngles.y > 0)
            {
                if (transform.eulerAngles.y < -maxAngleDeviation + 180)
                {
                    transform.eulerAngles = transform.eulerAngles.SetY(-maxAngleDeviation + 180);
                }
                else if (transform.eulerAngles.y > maxAngleDeviation + 180)
                {
                    transform.eulerAngles = transform.eulerAngles.SetY(maxAngleDeviation + 180);
                }
            } else if(transform.eulerAngles.y < 0)
            {
                if (transform.eulerAngles.y < -maxAngleDeviation - 180)
                {
                    transform.eulerAngles = transform.eulerAngles.SetY(-maxAngleDeviation - 180);
                }
                else if (transform.eulerAngles.y > maxAngleDeviation - 180)
                {
                    transform.eulerAngles = transform.eulerAngles.SetY(maxAngleDeviation - 180);
                }
            }
        }

        protected override void Defeat()
        {
            base.Defeat();

            for(int i = spawnedHands.Count - 1; i >= 0; i--)
            {
                var hand = spawnedHands[i];

                spawnedHands.RemoveAt(i);
                hand.UnsubscribeOnDefeat(OnHandDefeated);

                hand.Kill();
            }

            StopCoroutine(behaviorCoroutine);
            ClearOwnedProjectiles();

            if (handsAttackAudioSource != null && handsAttackAudioSource.gameObject.activeSelf)
            {
                var data = GameController.AudioManager.GetAudioData(handsAttackAudioSource);
                if (data == handsAttackSound)
                {
                    handsAttackAudioSource.Stop();
                    handsAttackAudioSource = null;
                }
            }
        }

        private void ClearOwnedProjectiles()
        {
            isFiringWaves = false;
            waveAnimationReleased = false;
            for (int i = projectilesSpawnEasingCoroutines.Count - 1; i >= 0; i--)
                projectilesSpawnEasingCoroutines[i].StopIfExists();
            projectilesSpawnEasingCoroutines.Clear();

            foreach (var orb in spawnedProjectiles)
                if (orb != null) orb.Clear();
            spawnedProjectiles.Clear();

            foreach (var orb in launchedProjectiles)
            {
                if (orb == null) continue;
                orb.onProjectileHidden -= OnProjectileHidden;
                orb.Clear();
            }
            launchedProjectiles.Clear();

            foreach (var wave in launchedWaves)
            {
                if (wave == null) continue;
                wave.onProjectileHidden -= OnWaveHidden;
                wave.Clear();
            }
            launchedWaves.Clear();
        }

        public override bool ApplyStatusEffect(StatusEffectType type, float multiplier)
        {
            var applied = base.ApplyStatusEffect(type, multiplier);

            if (applied && type == StatusEffectType.Freeze)
            {
                if (handsAttackAudioSource != null && handsAttackAudioSource.gameObject.activeSelf)
                {
                    var data = GameController.AudioManager.GetAudioData(handsAttackAudioSource);
                    if (data == handsAttackSound)
                    {
                        handsAttackAudioSource.Pause();
                    }
                }
            }

            return applied;
        }

        public override void RemoveStatusEffect(StatusEffectType type)
        {
            base.RemoveStatusEffect(type);

            if (type == StatusEffectType.Freeze)
            {
                if (handsAttackAudioSource != null && handsAttackAudioSource.gameObject.activeSelf)
                {
                    var data = GameController.AudioManager.GetAudioData(handsAttackAudioSource);
                    if (data == handsAttackSound)
                    {
                        handsAttackAudioSource.Play();
                    }
                }
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            StageController.onDefeat += OnPlayerDefeated;
        }

        protected override void OnDisable()
        {
            ClearOwnedProjectiles();
            base.OnDisable();

            StageController.onDefeat -= OnPlayerDefeated;
        }

        protected virtual void OnPlayerDefeated()
        {
            ClearOwnedProjectiles();
            if (handsAttackAudioSource != null && handsAttackAudioSource.gameObject.activeSelf)
            {
                var data = GameController.AudioManager.GetAudioData(handsAttackAudioSource);
                if (data == handsAttackSound)
                {
                    handsAttackAudioSource.Stop();
                    handsAttackAudioSource = null;
                }
            }
        }

        public enum MaskAttackType
        {
            Projectiles = 0,
            Hands = 1,
            Waves = 2,
            Crossfire = 3
        }
    }
}
