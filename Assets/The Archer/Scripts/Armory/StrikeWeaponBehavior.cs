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
        [SerializeField, Tooltip("Hiệu ứng trên mặt đất khi ra đòn. Có thể để trống.")] private GameObject effect;
        [SerializeField] private AudioData sound;

        public float DamageMultiplier => damageMultiplier;
        public float Arc => arc;
        public float Knockback => knockback;
        public float HealOnHit => healOnHit;
        public GameObject Effect => effect;
        public AudioData Sound => sound;
    }

    /// <summary>
    /// A weapon that hits without a projectile: a melee chain, or a spell that drops on the target and cannot miss.
    /// The Strike animation event picks the step and the moment of the hit.
    /// </summary>
    public class StrikeWeaponBehavior : AbstractWeaponBehavior
    {
        private const float SwingTail = 0.1f;

        [SerializeField, Tooltip("Các đòn nối tiếp nhau. Số thứ tự do sự kiện Strike trong hoạt ảnh quyết định.")] private StrikeStep[] steps;

        [Header("Cận chiến")]
        [SerializeField, Min(0f)] private float reach = 3.2f;
        [SerializeField] private TrailRenderer swingTrail;

        [Header("Phép giáng (để trống nếu là cận chiến)")]
        [SerializeField] private FallingSpell spellPrefab;
        [SerializeField, Min(0f)] private float splashRadius = 1.5f;
        [SerializeField, Min(0.02f)] private float fallTime = 0.18f;

        private readonly List<EnemyBehavior> targets = new List<EnemyBehavior>();
        private readonly List<FallingSpell> spells = new List<FallingSpell>();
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
        }

        private void Update()
        {
            if (swingTrail != null && swingTrail.emitting && Time.time >= swingEndTime) swingTrail.emitting = false;
        }

        internal int StepCount => steps?.Length ?? 0;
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
            float damage = stats.FrontArrowDamageStat.GetValueWithBase(stats.FrontArrowDamageStat.InitialValue,
                stats.AttackDamageStat, attack) * current.DamageMultiplier;

            if (current.Sound != null) GameController.AudioManager.PlayAudio(current.Sound);
            var enemy = target != null ? target.GetComponent<EnemyBehavior>() : null;
            if (spellPrefab != null) Drop(enemy, current, damage);
            else Swing(enemy, direction.NormalizeXZ(), current, damage);
        }

        private void Swing(EnemyBehavior aim, Vector3 direction, StrikeStep current, float damage)
        {
            var origin = StageController.Player.Position;
            if (current.Effect != null)
                StageController.ParticlesManager.PlayParticle(current.Effect, origin + (current.Arc < 360f ? direction * 1.4f : Vector3.zero));

            HeroStrikes.Collect(origin, reach, targets);
            if (current.Arc < 360f)
                targets.RemoveAll(enemy => enemy != aim &&
                    Vector3.Angle(direction, (enemy.Position - origin).SetY(0f)) > current.Arc * 0.5f);
            HitAll(origin, current, damage, canMiss: true);
        }

        private void Drop(EnemyBehavior aim, StrikeStep current, float damage)
        {
            if (!HeroStrikes.CanHit(aim)) return;
            FallingSpell.Take(spellPrefab, spells).Fall(aim, fallTime, ground =>
            {
                if (current.Effect != null) StageController.ParticlesManager.PlayParticle(current.Effect, ground);
                HeroStrikes.Collect(ground, splashRadius, targets);
                if (HeroStrikes.CanHit(aim) && !targets.Contains(aim)) targets.Add(aim);
                HitAll(ground, current, damage, canMiss: false);
            });
        }

        private void HitAll(Vector3 origin, StrikeStep current, float damage, bool canMiss)
        {
            var player = StageController.Player;
            var element = WuxingEncounter.CombatElement;
            var seal = GetSealEffect(element);
            bool landed = false;

            for (int i = 0; i < targets.Count; i++)
            {
                var enemy = targets[i];
                if (!HeroStrikes.CanHit(enemy)) continue;
                if (canMiss && !enemy.CanReceiveWeaponHit())
                {
                    StageController.GameScreen.WorldSpaceTextManager.SpawnText(enemy.Position, "Miss", WorldSpaceTextType.Dodge);
                    continue;
                }

                landed = true;
                float distance = (enemy.Position - player.Position).SetY(0f).magnitude;
                float dealt = HeroStrikes.Hit(player, enemy, damage * (player.DistanceDamageMultiplierCurve?.Evaluate(distance) ?? 1f));

                var push = (enemy.Position - (canMiss ? player.Position : origin)).SetY(0f).normalized * current.Knockback;
                if (element == WuxingElement.Metal) push *= SimpleProjectile.MetalKnockbackMultiplier;
                enemy.ShowHitEffect(push == Vector3.zero ? Vector3.down : push, current.Knockback > 0f);
                ApplyEffects(enemy, dealt, seal);
            }

            targets.Clear();
            if (landed && current.HealOnHit > 0f && player.IsAlive && player.HP < player.MaxHP)
                player.HealProportion(current.HealOnHit, withSound: false);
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
        }
    }
}
