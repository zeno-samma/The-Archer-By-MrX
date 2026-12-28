using MrX.Easing;
using MrX.Particles;
using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Projectile
{
    public abstract class AbstractProjectile : MonoBehaviour
    {
        public float Lifetime { get; set; }
        protected float Damage { get; set; }
        protected int EnemyAccuracy { get; private set; }
        protected WuxingElement EnemyElement { get; private set; }

        public bool IsPiercingEnabled { get; set; }
        public bool IgnoresObstacles { get; set; }

        /// <summary>
        /// Used for magnetic projectiles, like arrows. If set, projectile will follow this target until it hits it or lifetime ends.
        /// </summary>
        public Transform Target { get; set; }

        public AnimationCurve DamageWithDistanceMultiplier { get; set; }

        public event UnityAction<AbstractProjectile> onProjectileHidden;
        public event UnityAction<float> onDamageDealtToTarget;

        public abstract void SetBounceData(int maxBounceCount, float bounceDamageMultiplier);
        public abstract void SetRicochetData(int maxRecochetCount, float recochetDamageMultiplier);
        protected abstract float GetDamageDistanceMultiplier();

        public abstract void Launch(float damage);

        public void LaunchFromEnemy(float damage, int accuracy, WuxingElement element = WuxingElement.None)
        {
            EnemyAccuracy = accuracy;
            EnemyElement = element;
            Launch(damage);
        }

        protected bool TryDamageTarget(IProjectileTarget target, float damage, DamageType damageType, bool isCrit = false,
            bool applyElementStatus = true)
        {
            return TryDamageTarget(target, damage, damageType, EnemyAccuracy, isCrit, EnemyElement, applyElementStatus);
        }

        internal static bool TryDamageTarget(IProjectileTarget target, float damage, DamageType damageType,
            int enemyAccuracy, bool isCrit = false, WuxingElement element = WuxingElement.None, bool applyElementStatus = true)
        {
            if (target is PlayerBehavior player && (enemyAccuracy > 0 || WuxingEncounter.IsElement(element)))
                return player.TakeEnemyDamage(damage, damageType, enemyAccuracy, isCrit,
                    element: element, applyElementStatus: applyElementStatus);

            target.TakeDamage(damage, damageType, isCrit);
            return true;
        }

        protected List<StatusEffect> appliedStatusEffects = new List<StatusEffect>();
        private RoomBehavior subscribedRoom;
        private IEasingCoroutine pendingHide;
        private CombatVisualEffects visualEffects;
        private ReducedProjectileBody reducedBody;
        protected virtual Transform AttackWarning => null;
        protected virtual bool UsesGroundMarker => false;
        protected virtual bool UsesBeamBody => false;

        protected void EnableProjectileGraphics()
        {
            GraphicsEffectsSettings.Changed += RefreshProjectileGraphics;
            RefreshProjectileGraphics();
        }

        protected virtual void RefreshProjectileGraphics()
        {
            // Preserve moving shots and trails at both quality levels. Area attacks
            // still use their lightweight marker, beam or explicit warning.
            bool reduced = GraphicsEffectsSettings.ReduceEffects &&
                (UsesGroundMarker || UsesBeamBody || AttackWarning != null);
            if (reduced)
            {
                var warning = AttackWarning;
                bool useSimpleBody = warning == null;
                visualEffects ??= new CombatVisualEffects(gameObject, hideModels: useSimpleBody, warning: warning);
                if (useSimpleBody)
                    reducedBody ??= new ReducedProjectileBody(gameObject, UsesGroundMarker, UsesBeamBody);
            }

            visualEffects?.SetReduced(reduced);
            reducedBody?.SetVisible(reduced);
        }

        protected void RefreshReducedBodyDimensions()
        {
            if (GraphicsEffectsSettings.ReduceEffects) reducedBody?.RefreshDimensions();
        }

        protected void InvokeOnProjectileHiddenEvent()
        {
            onProjectileHidden?.Invoke(this);
        }

        protected void InvokeOnDamageDealtToTargetEvent(float damage)
        {
            onDamageDealtToTarget?.Invoke(damage);
        }

        public virtual void ApplyStatusEffect(StatusEffect effect)
        {
            appliedStatusEffects.Add(effect);
        }

        public virtual void ApplyStatusEffects(List<StatusEffect> effects)
        {
            appliedStatusEffects.AddRange(effects);
        }

        /// <summary>
        /// Use this method for hiding projectile on hit or lifetime end. Can have delayed calls 
        /// </summary>
        public virtual void Hide()
        {
            onProjectileHidden?.Invoke(this);
            appliedStatusEffects.Clear();
        }

        /// <summary>
        /// Use this method for abrupt disabling of projectile, like exiting to the menu. Should not have any delayed calls
        /// </summary>
        public virtual void Clear()
        {
            EnemyAccuracy = 0;
            EnemyElement = WuxingElement.None;
            appliedStatusEffects.Clear();
        }

        public virtual float GetDamage()
        {
            var damage = Damage;

            for (int i = 0; i < appliedStatusEffects.Count; i++)
            {
                damage *= appliedStatusEffects[i].ArrowDamageMultiplier;
            }

            damage *= GetDamageDistanceMultiplier();

            return damage;
        }

        protected virtual DamageType GetDamageType()
        {
            if (appliedStatusEffects.Count == 0) return DamageType.Physical;
            return DamageHelper.GetDamageTypeFromStatusEffect(appliedStatusEffects[^1].Type);
        }

        protected virtual void OnEnable()
        {
            EnableProjectileGraphics();
            var room = StageController.Room;
            if (room == null) return;

            if (room.AliveEnemiesCount > 0)
            {
                subscribedRoom = room;
                subscribedRoom.onAllEnemiesDefeated += OnAllEnemiesDefeated;
            }
            else
            {
                pendingHide = EasingManager.DoNextFrame(() =>
                {
                    pendingHide = null;
                    if (isActiveAndEnabled) Hide();
                });
            }
        }

        protected virtual void OnDisable()
        {
            GraphicsEffectsSettings.Changed -= RefreshProjectileGraphics;
            EnemyAccuracy = 0;
            EnemyElement = WuxingElement.None;
            pendingHide?.Stop();
            pendingHide = null;
            if (subscribedRoom != null)
            {
                subscribedRoom.onAllEnemiesDefeated -= OnAllEnemiesDefeated;
            }
            subscribedRoom = null;
        }

        protected virtual void OnAllEnemiesDefeated()
        {
            Hide();
        }
    }
}
