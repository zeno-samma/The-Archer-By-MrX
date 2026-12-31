using System;
using System.Collections.Generic;
using MrX.Audio;
using MrX.Enemy;
using MrX.Extensions;
using MrX.Player;
using MrX.Projectile;
using MrX.UI;
using UnityEngine;

namespace MrX.Weapon
{
    [Serializable]
    public sealed class StrikeStep
    {
        [SerializeField, Min(0f), Tooltip("1 = 100% sức công.")] private float damageMultiplier = 1f;
        [SerializeField, Range(0f, 360f), Tooltip("Góc trúng trước mặt. 360 là đánh quanh người. Phép không dùng.")] private float arc = 130f;
        [SerializeField, Min(0f), Tooltip("Lực đẩy lùi so với một mũi tên. 0 là không đẩy.")] private float knockback = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("Phần máu tối đa hồi lại khi đòn này trúng ít nhất một quái.")] private float healOnHit;
        [SerializeField, Min(0f), Tooltip("Cỡ lưỡi đao phóng về hướng nhìn. 1 là cỡ gốc, 0 là không phóng.")] private float bladeSize;
        [SerializeField, Tooltip("Hiệu ứng tại chỗ khi ra đòn, xoay theo hướng nhìn. Có thể để trống.")] private GameObject effect;
        [SerializeField, Tooltip("Lật hiệu ứng để nhát chém đi ngược chiều.")] private bool mirrorEffect;
        [SerializeField] private AudioData sound;

        public float DamageMultiplier => damageMultiplier;
        public float Arc => arc;
        public float Knockback => knockback;
        public float HealOnHit => healOnHit;
        public float BladeSize => bladeSize;
        public GameObject Effect => effect;
        public bool MirrorEffect => mirrorEffect;
        public AudioData Sound => sound;
    }

    /// <summary>
    /// A weapon that hits without a projectile: a melee chain, or a spell that drops on the target and cannot miss.
    /// The Strike animation event picks the step and the moment of the hit.
    /// </summary>
    public class StrikeWeaponBehavior : AbstractWeaponBehavior
    {
        private const float SwingTail = 0.1f;
        private const float SwingEffectOffset = 1f;
        private const float DiagonalAngle = 45f;
        private const float ShardPush = 0.3f;
        private const float HopTime = 0.28f;
        private const float ExtraSpellDelay = 0.07f;
        // Enough for a full build, and a ceiling for weak phones.
        private const int MaxShards = 24;
        private const float EnemyWidth = 0.4f;

        [SerializeField, Tooltip("Các đòn nối tiếp nhau. Số thứ tự do sự kiện Strike trong hoạt ảnh quyết định.")] private StrikeStep[] steps;

        [Header("Cận chiến")]
        [SerializeField, Min(0f)] private float reach = 3.2f;
        [SerializeField] private TrailRenderer swingTrail;
        [SerializeField, Tooltip("Hiệu ứng trên mỗi quái trúng đòn. Có thể để trống.")] private GameObject hitEffect;

        [Header("Lưỡi đao phóng về trước (để trống nếu chỉ chém tại chỗ)")]
        [SerializeField] private BladeWave bladePrefab;
        [SerializeField, Min(0f), Tooltip("Lưỡi đao bay xa hơn tầm đánh của hero bao nhiêu mét.")] private float bladeOvershoot = 0.5f;

        [Header("Phép giáng (để trống nếu là cận chiến)")]
        [SerializeField] private FallingSpell spellPrefab;
        [SerializeField, Min(0f)] private float splashRadius = 1.5f;
        [SerializeField, Min(0.02f)] private float fallTime = 0.18f;

        [Header("Thẻ kỹ năng trong trận")]
        [SerializeField, Min(0f), Tooltip("Khoảng cách giữa các lưỡi đao bay song song (m).")] private float bladeSpacing = 0.9f;
        [SerializeField, Tooltip("Mảnh văng ra khi có thẻ tách. Để trống thì dùng lưỡi đao thu nhỏ.")] private BladeWave shardPrefab;
        [SerializeField, Min(0.05f)] private float shardSize = 0.4f;
        [SerializeField, Min(0.5f), Tooltip("Mảnh văng xa bao nhiêu mét.")] private float shardRange = 3.5f;
        [SerializeField, Min(0.5f), Tooltip("Tìm quái để nảy sang trong bao nhiêu mét.")] private float bounceRange = 6f;
        [SerializeField, Range(0f, 1f), Tooltip("Cân bằng: nhân thêm vào sát thương ghi trên thẻ Bắn ra sau và Bắn chéo.")] private float sidePower = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("Cân bằng: nhân thêm vào sát thương ghi trên thẻ Tách.")] private float shardPower = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("Cân bằng: nhân thêm vào sát thương ghi trên thẻ Nảy.")] private float bouncePower = 1f;

        private readonly List<EnemyBehavior> targets = new List<EnemyBehavior>();
        private readonly List<FallingSpell> spells = new List<FallingSpell>();
        private readonly List<BladeWave> blades = new List<BladeWave>();
        private readonly List<BladeWave> shards = new List<BladeWave>();
        private readonly List<EnemyBehavior> nearby = new List<EnemyBehavior>();
        private int step;
        private float swingEndTime;

        public override Vector3 DetachedPosition => Vector3.zero;
        public override Vector3 DetachedRotation => Vector3.zero;
        public override Vector3 DetachedScale => Vector3.one;

        private void Start()
        {
            if (swingTrail != null) swingTrail.emitting = false;
            if (!StageController.IsLoaded) return;
            foreach (var entry in steps) StageController.ParticlesManager?.RegisterParticle(entry.Effect);
            StageController.ParticlesManager?.RegisterParticle(hitEffect);
            if (bladePrefab != null) BladeWave.Take(bladePrefab, blades);
        }

        private void Update()
        {
            if (swingTrail != null && swingTrail.emitting && Time.time >= swingEndTime) swingTrail.emitting = false;
        }

        internal int StepCount => steps?.Length ?? 0;
        internal bool CastsSpells => spellPrefab != null;
        internal float SidePower => sidePower;
        internal float ShardPower => shardPower;
        internal float BounceRange => bounceRange;
        internal float BouncePower => bouncePower;
        internal void SetStep(int value) => step = value;

        internal void BeginSwing(float duration = 0.6f)
        {
            if (swingTrail == null || GraphicsEffectsSettings.ReduceEffects) return;
            swingTrail.emitting = true;
            swingEndTime = Time.time + duration;
        }

        public override void Shoot(Transform target, Vector3 direction)
        {
            if (steps == null || steps.Length == 0) return;

            var player = StageController.Player;
            var stats = player.Stats;
            var current = steps[Mathf.Clamp(step, 0, steps.Length - 1)];
            swingEndTime = Mathf.Min(swingEndTime, Time.time + SwingTail);

            // The same roll a bow makes, so attack cards and equipment work alike.
            float attack = (StageController.PcCombat != null ? stats.AttackDamageStat.Value : stats.RollWeaponAttack()) *
                player.TakeDashShotMultiplier();

            if (current.Sound != null) GameController.AudioManager.PlayAudio(current.Sound);
            var enemy = target != null ? target.GetComponent<EnemyBehavior>() : null;
            if (spellPrefab != null) Drop(enemy, current, attack);
            else Swing(enemy, direction.NormalizeXZ(), current, attack);
        }

        private static float GetRowDamage(MultiplicativeStat row, StrikeStep current, float attack) =>
            row.GetValueWithBase(row.InitialValue, StageController.Player.Stats.AttackDamageStat, attack) * current.DamageMultiplier;

        private static bool CanLand(int room) => StageController.Player != null && StageController.Player.IsAlive &&
            !StageController.IsResultFinalized && StageController.CurrentRoomIndex == room;

        private void Swing(EnemyBehavior aim, Vector3 direction, StrikeStep current, float attack)
        {
            var player = StageController.Player;
            var stats = player.Stats;
            var origin = player.Position;
            // An enemy on the same spot gives no direction.
            if (direction == Vector3.zero) direction = player.transform.forward;
            bool around = current.Arc >= 360f;
            bool hasBlade = bladePrefab != null && current.BladeSize > 0f;
            if (current.Effect != null)
                StageController.ParticlesManager.PlayParticle(current.Effect, origin + (around ? Vector3.zero : direction * SwingEffectOffset),
                    Quaternion.LookRotation(direction, current.MirrorEffect ? Vector3.down : Vector3.up));

            // The blade covers everything in front, so only a spin also hits on the spot.
            targets.Clear();
            if (around || !hasBlade) HeroStrikes.Collect(origin, reach, targets);
            if (!around)
                targets.RemoveAll(enemy => enemy != aim &&
                    Vector3.Angle(direction, (enemy.Position - origin).SetY(0f)) > current.Arc * 0.5f);

            bool healed = false;
            int room = StageController.CurrentRoomIndex;
            float front = GetRowDamage(stats.FrontArrowDamageStat, current, attack);
            if (hasBlade)
            {
                int rows = Mathf.Max(1, stats.FrontArrowsCountStat);
                for (int i = 0; i < rows; i++)
                {
                    var blade = Throw(direction, i, rows, front, isMain: i == 0, isSide: false);
                    // The spin already hit these. Extra blades from cards are extra hits.
                    if (i == 0) blade.Struck.AddRange(targets);
                }
                int rear = stats.RearArrowsCountStat;
                for (int i = 0; i < rear; i++) Throw(-direction, i, rear,
                    GetRowDamage(stats.RearArrowDamageStat, current, attack) * sidePower, isMain: false, isSide: true);
                int diagonal = stats.DiagonalArrowsCountStat;
                for (int i = 0; i < diagonal * 2; i++)
                    Throw(Quaternion.Euler(0f, i < diagonal ? -DiagonalAngle : DiagonalAngle, 0f) * direction, i % diagonal, diagonal,
                        GetRowDamage(stats.DiagonalArrowDamageStat, current, attack) * sidePower, isMain: false, isSide: true);
            }
            Land(targets, Vector3.zero, front);

            // Blades are wide, so a side blade would also cut whatever the front blade already covers.
            bool IsInFront(EnemyBehavior enemy)
            {
                var path = (enemy.Position - origin).SetY(0f);
                float forward = Vector3.Dot(path, direction);
                return forward > 0f && (path - direction * forward).magnitude < bladePrefab.Width * current.BladeSize * 0.5f + EnemyWidth;
            }

            BladeWave Throw(Vector3 towards, int index, int count, float damage, bool isMain, bool isSide)
            {
                var from = origin + Quaternion.Euler(0f, 90f, 0f) * towards * (bladeSpacing * (index - (count - 1) * 0.5f));
                var blade = BladeWave.Take(bladePrefab, blades);
                blade.Launch(from, towards, stats.ArrowRangeStat.Value + bladeOvershoot, current.BladeSize, enemies =>
                {
                    if (!CanLand(room)) return;
                    if (isSide) enemies.RemoveAll(IsInFront);
                    if (enemies.Count == 0) return;
                    // Landing clears the list.
                    var first = enemies[0];
                    var spot = first.Position;
                    if (!Land(enemies, towards, damage) || !isMain || !CanLand(room)) return;
                    isMain = false;
                    Scatter(spot, towards, current, damage, room, new List<EnemyBehavior> { first });
                    BounceBlade(spot, current, damage, room, stats.ArrowRicochetCountStat, new List<EnemyBehavior> { first });
                });
                return blade;
            }

            bool Land(List<EnemyBehavior> enemies, Vector3 push, float damage)
            {
                bool landed = HitAll(enemies, origin, current, damage, canMiss: true, push);
                if (landed && !healed) healed = HealOnHit(current);
                return landed;
            }
        }

        private void Drop(EnemyBehavior aim, StrikeStep current, float attack)
        {
            if (!HeroStrikes.CanHit(aim)) return;

            var stats = StageController.Player.Stats;
            var origin = StageController.Player.Position;
            var side = Vector3.Cross(Vector3.up, (aim.Position - origin).SetY(0f));
            float range = stats.ArrowRangeStat.Value;
            var chosen = new List<EnemyBehavior>();
            int extra = 0;

            // Extra forward spells spread to the neighbours and fall back to the same enemy, like parallel arrows would.
            float front = GetRowDamage(stats.FrontArrowDamageStat, current, attack);
            Cast(aim, front, true);
            for (int i = 1; i < stats.FrontArrowsCountStat; i++) Cast(FindNearest(aim.Position, bounceRange, chosen) ?? aim, front, false);
            for (int i = 0; i < stats.RearArrowsCountStat; i++)
                Cast(FindNearest(origin, range, chosen), GetRowDamage(stats.RearArrowDamageStat, current, attack) * sidePower, false);
            for (int i = 0; i < stats.DiagonalArrowsCountStat * 2; i++)
            {
                float sign = i % 2 == 0 ? -1f : 1f;
                Cast(FindNearest(origin, range, chosen, enemy => Vector3.Dot(enemy.Position - origin, side) * sign > 0f),
                    GetRowDamage(stats.DiagonalArrowDamageStat, current, attack) * sidePower, false);
            }

            void Cast(EnemyBehavior enemy, float damage, bool isMain)
            {
                if (enemy == null) return;
                chosen.Add(enemy);
                int room = StageController.CurrentRoomIndex;
                FallingSpell.Take(spellPrefab, spells).Fall(enemy, fallTime,
                    ground => Explode(ground, enemy, current, damage, room, isMain ? stats.ArrowRicochetCountStat : 0, isMain), ExtraSpellDelay * extra++);
            }
        }

        private void Explode(Vector3 ground, EnemyBehavior aim, StrikeStep current, float damage, int room, int hops, bool scatters)
        {
            if (!CanLand(room)) return;
            if (current.Effect != null) StageController.ParticlesManager.PlayParticle(current.Effect, ground);
            HeroStrikes.Collect(ground, splashRadius, targets);
            if (HeroStrikes.CanHit(aim) && !targets.Contains(aim)) targets.Add(aim);
            // Landing clears the list, and the pieces must not hit the same enemies again.
            var burned = new List<EnemyBehavior>(targets) { aim };
            if (HitAll(targets, ground, current, damage, canMiss: false, Vector3.zero)) HealOnHit(current);
            if (!CanLand(room)) return;

            if (scatters) Scatter(ground, Vector3.forward, current, damage, room, burned);
            if (hops <= 0) return;
            var next = FindNearest(ground, bounceRange, burned);
            if (next == null) return;
            float bounced = damage * StageController.Player.Stats.ArrowRicochetDamageStat.Value * bouncePower;
            FallingSpell.Take(spellPrefab, spells).Hop(ground, next, HopTime, spot => Explode(spot, next, current, bounced, room, hops - 1, false));
        }

        /// <summary>Split card: small pieces fly out in a circle. Each one hits a single enemy.</summary>
        private void Scatter(Vector3 from, Vector3 forward, StrikeStep current, float damage, int room, List<EnemyBehavior> skipped)
        {
            var stats = StageController.Player.Stats;
            int count = stats.SplitArrowCountStat;
            float piece = damage * stats.SpliArrowDamageMultiplierStat.Value * shardPower;
            for (int i = 0; i < count; i++)
                ThrowShard(from, Quaternion.Euler(0f, 360f / count * i, 0f) * forward, shardRange, skipped, (enemies, push) =>
                {
                    if (CanLand(room)) HitAll(enemies, from, current, piece, canMiss: spellPrefab == null, push * ShardPush);
                });
        }

        /// <summary>Ricochet card: a small blade jumps from one enemy to the next, weaker each time.</summary>
        private void BounceBlade(Vector3 from, StrikeStep current, float damage, int room, int hops, List<EnemyBehavior> struck)
        {
            if (hops <= 0) return;
            var next = FindNearest(from, bounceRange, struck);
            if (next == null) return;

            float bounced = damage * StageController.Player.Stats.ArrowRicochetDamageStat.Value * bouncePower;
            var path = (next.Position - from).SetY(0f);
            ThrowShard(from, path.sqrMagnitude > 0.01f ? path.normalized : Vector3.forward, path.magnitude + 1f, struck, (enemies, push) =>
            {
                if (!CanLand(room)) return;
                var hit = enemies[0];
                var spot = hit.Position;
                struck.Add(hit);
                HitAll(enemies, from, current, bounced, canMiss: true, push * ShardPush);
                if (CanLand(room)) BounceBlade(spot, current, bounced, room, hops - 1, struck);
            });
        }

        private void ThrowShard(Vector3 from, Vector3 towards, float distance, List<EnemyBehavior> skipped, Action<List<EnemyBehavior>, Vector3> hit)
        {
            var prefab = shardPrefab != null ? shardPrefab : bladePrefab;
            if (prefab == null) return;
            int flying = 0;
            foreach (var shard in shards)
                if (shard.gameObject.activeSelf) flying++;
            if (flying >= MaxShards) return;

            var blade = BladeWave.Take(prefab, shards);
            blade.Launch(from, towards, distance, shardSize, enemies => hit(enemies, towards), stopAtFirst: true);
            blade.Struck.AddRange(skipped);
        }

        private EnemyBehavior FindNearest(Vector3 from, float radius, List<EnemyBehavior> skipped, Predicate<EnemyBehavior> filter = null)
        {
            HeroStrikes.Collect(from, radius, nearby);
            EnemyBehavior nearest = null;
            float best = float.MaxValue;
            foreach (var enemy in nearby)
            {
                if (skipped.Contains(enemy) || filter != null && !filter(enemy)) continue;
                float distance = (enemy.Position - from).SetY(0f).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = enemy;
            }
            nearby.Clear();
            return nearest;
        }

        /// <summary>Without a push direction, enemies are pushed away from the origin. Returns whether any hit landed.</summary>
        private bool HitAll(List<EnemyBehavior> enemies, Vector3 origin, StrikeStep current, float damage, bool canMiss, Vector3 pushDirection)
        {
            var player = StageController.Player;
            var element = WuxingEncounter.CombatElement;
            var seal = GetSealEffect(element);
            bool landed = false;

            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!HeroStrikes.CanHit(enemy)) continue;
                if (canMiss && !enemy.CanReceiveWeaponHit())
                {
                    StageController.GameScreen.WorldSpaceTextManager.SpawnText(enemy.Position, "Miss", WorldSpaceTextType.Dodge);
                    continue;
                }

                landed = true;
                float distance = (enemy.Position - player.Position).SetY(0f).magnitude;
                float dealt = HeroStrikes.Hit(player, enemy, damage * (player.DistanceDamageMultiplierCurve?.Evaluate(distance) ?? 1f));

                if (hitEffect != null) StageController.ParticlesManager.PlayParticle(hitEffect, enemy.Position);

                var away = pushDirection != Vector3.zero ? pushDirection : (enemy.Position - origin).SetY(0f).normalized;
                var push = away * current.Knockback;
                if (element == WuxingElement.Metal) push *= SimpleProjectile.MetalKnockbackMultiplier;
                enemy.ShowHitEffect(push == Vector3.zero ? Vector3.down : push, current.Knockback > 0f);
                ApplyEffects(enemy, dealt, seal);
            }

            enemies.Clear();
            return landed;
        }

        private static bool HealOnHit(StrikeStep current)
        {
            var player = StageController.Player;
            if (current.HealOnHit <= 0f || player == null || !player.IsAlive || player.HP >= player.MaxHP) return false;
            player.HealProportion(current.HealOnHit, withSound: false);
            return true;
        }

        private void ApplyEffects(EnemyBehavior enemy, float damage, StatusEffects.StatusEffect seal)
        {
            if (!enemy.IsAlive) return;
            for (int i = 0; i < appliedEffects.Count; i++)
            {
                appliedEffects[i].ApplyToTarget(enemy, damage);
                if (seal != null && appliedEffects[i].Type == seal.Type) seal = null;
            }
            if (seal != null) seal.ApplyToTarget(enemy, damage);
        }

        public override void SetAnimationLength(float length) { }
        public override void OnShootEventFired() { }
        public override void OnAttachedToHero() => IsDetached = false;
        public override void OnDetachedFromHero() => IsDetached = true;

        private void OnDestroy()
        {
            foreach (var spell in spells)
                if (spell != null) Destroy(spell.gameObject);
            foreach (var blade in blades)
                if (blade != null) Destroy(blade.gameObject);
            foreach (var shard in shards)
                if (shard != null) Destroy(shard.gameObject);
        }
    }
}
