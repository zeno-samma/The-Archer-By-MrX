using System.Collections;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Enemy;
using MrX.Extensions;
using MrX.Particles;
using MrX.Projectile;
using MrX.Skills;
using MrX.UI;
using MrX.Weapon;
using UnityEngine;

namespace MrX.Player
{
    /// <summary>Runs a hero's two own skills. The second one takes the Arrow Rain button.</summary>
    public sealed class HeroKitController : MonoBehaviour
    {
        private const float BoltInterval = 0.06f;
        private const float MinCooldown = 1f;
        private const float DashAimRange = 9f;
        private const float DashImmunityTail = 0.15f;

        private sealed class Slot
        {
            public HeroKitSkillData Data;
            public RunRageBar View;
            public int Animation, FinishAnimation;
            public float Cooldown, CooldownDuration, Active;
            // The skill's own numbers with the hero's tree on top, read once when the run starts.
            public int Targets;
            public float ManaCost, DamageMultiplier, Radius, Stun, Duration, Heal, AttackBonus;

            public void Read(HeroSkillSlot slot)
            {
                float Bonus(SkillNodeEffect effect) => SkillTree.GetBonus(effect, slot);
                ManaCost = SkillTree.GetManaCost(slot);
                DamageMultiplier = Data.DamageMultiplier * (1f + Bonus(SkillNodeEffect.KitDamage)) * SkillTree.SkillDamageMultiplier;
                CooldownDuration = Mathf.Max(MinCooldown, Data.Cooldown - Bonus(SkillNodeEffect.KitCooldown)) * SkillTree.SkillCooldownMultiplier;
                Targets = Data.MaxTargets + Mathf.RoundToInt(Bonus(SkillNodeEffect.KitTargets));
                Radius = Data.Radius + Bonus(SkillNodeEffect.KitRadius);
                Stun = Data.Stun + Bonus(SkillNodeEffect.KitStun);
                Duration = Data.Duration + Bonus(SkillNodeEffect.KitDuration);
                Heal = Data.HealFraction + Bonus(SkillNodeEffect.KitHeal);
                AttackBonus = Data.AttackBonus + Bonus(SkillNodeEffect.KitAttackBonus);
            }
        }

        [SerializeField] private RunRageBar firstView;
        [SerializeField] private RunRageBar secondView;
        [SerializeField, Tooltip("Hiệu ứng trên đầu quái bị kỹ năng làm choáng.")] private GameObject stunEffect;

        private readonly Slot[] slots = { new Slot(), new Slot() };
        private readonly List<EnemyBehavior> targets = new List<EnemyBehavior>();
        private readonly List<EnemyBehavior> dashed = new List<EnemyBehavior>();
        private readonly List<LightningBolt> bolts = new List<LightningBolt>();
        private readonly List<FallingSpell> spells = new List<FallingSpell>();
        private readonly List<BladeWave> blades = new List<BladeWave>();
        private RunSkillController sharedSkills;
        private PlayerBehavior player;
        private HeroBehavior caster;
        private ContinuePlayingSave checkpoint;
        private string heroId;
        private InvincibilityData shield;
        private StatMultiplier attackBuff, speedBuff, guardBuff;

        internal void Begin(PlayerBehavior runPlayer, HeroBehavior runHero, HeroData hero, ContinuePlayingSave run,
            RunSkillController shared)
        {
            End();
            player = runPlayer;
            caster = runHero;
            checkpoint = run;
            heroId = hero.Id;
            sharedSkills = shared;
            Prepare(slots[0], HeroSkillSlot.First, hero.ActiveSkill as HeroKitSkillData, firstView);
            // Without data the slot has no button, and Auto neither casts nor names it.
            Prepare(slots[1], HeroSkillSlot.Second, SkillTree.IsSecondSkillOpen(hero) ? hero.SecondSkill as HeroKitSkillData : null, secondView);
            player.SubscribeOnDefeat(OnPlayerDefeated);

            if (checkpoint.HasUnfinishedStageData && checkpoint.HeroSkill.heroId == heroId)
            {
                var saved = checkpoint.HeroSkill;
                slots[0].Cooldown = Mathf.Clamp(saved.cooldownRemaining, 0f, slots[0].CooldownDuration);
                slots[1].Cooldown = Mathf.Clamp(saved.secondCooldownRemaining, 0f, slots[1].CooldownDuration);
                if (saved.buffRemaining > 0f && slots[0].Data.Kind == HeroKitSkillKind.WarCry)
                    ApplyBuff(slots[0], Mathf.Min(saved.buffRemaining, slots[0].Duration));
            }
            RefreshViews();
        }

        private void Prepare(Slot slot, HeroSkillSlot index, HeroKitSkillData data, RunRageBar view)
        {
            slot.Data = data;
            slot.View = view;
            if (data == null) return;
            slot.Animation = Animator.StringToHash(data.AnimationState);
            slot.FinishAnimation = Animator.StringToHash(data.FinishAnimationState);
            slot.Read(index);
            if (slot.Stun > 0f) StageController.ParticlesManager?.RegisterParticle(stunEffect);
            StageController.ParticlesManager?.RegisterParticle(data.CastEffect);
            StageController.ParticlesManager?.RegisterParticle(data.ImpactEffect);
            if (view != null) view.Bind(data.DisplayName, data.Icon, slot.ManaCost, () => TryCast(slot));
        }

        private void LateUpdate()
        {
            if (player == null) return;

            float deltaTime = Time.deltaTime;
            if (deltaTime > 0f && player.IsAlive && !StageController.IsResultFinalized && !WuxingEncounter.IsPreviewing)
            {
                foreach (var slot in slots)
                {
                    slot.Cooldown = Mathf.Max(0f, slot.Cooldown - deltaTime);
                    if (slot.Active <= 0f) continue;
                    slot.Active -= deltaTime;
                    if (slot.Active <= 0f) Expire(slot);
                }
                RecordProgress();
            }
            RefreshViews();
        }

        private bool TryCast(Slot slot)
        {
            // The view is one frame old, so check again before spending mana.
            if (player == null || slot.Cooldown > 0f || slot.Active > 0f || player.Mana < slot.ManaCost ||
                !HeroSkillController.CanUseControls(player) || !CanCast(slot.Data) || !Cast(slot)) return false;

            player.TrySpendMana(slot.ManaCost);
            slot.Cooldown = slot.CooldownDuration;
            if (slot.Data.CastSound != null) GameController.AudioManager?.PlayAudio(slot.Data.CastSound);
            // The shield already blocks everything, so its Guard starts when it drops.
            if (slot.Data.Kind != HeroKitSkillKind.Guard) StartGuard();
            RecordProgress();
            RefreshViews();
            return true;
        }

        internal void AddSkillNames(List<string> names)
        {
            foreach (var slot in slots)
                if (slot.Data != null) names.Add(slot.Data.DisplayName);
        }

        /// <summary>Casts one skill that would do something useful right now.</summary>
        internal bool TryAutoCast(float healBelow)
        {
            if (player == null) return false;

            foreach (var slot in slots)
            {
                if (slot.Data == null || slot.Data.Kind != HeroKitSkillKind.Heal || slot.Cooldown > 0f ||
                    player.HP > player.MaxHP * healBelow || player.MaxMana < slot.ManaCost) continue;
                // Keep the mana for this heal instead of spending it on the other skill.
                return TryCast(slot);
            }

            foreach (var slot in slots)
                if (slot.Data != null && slot.Data.Kind != HeroKitSkillKind.Heal && slot.Cooldown <= 0f && HasUseFor(slot) && TryCast(slot))
                    return true;
            return false;
        }

        private bool HasUseFor(Slot slot)
        {
            switch (slot.Data.Kind)
            {
                case HeroKitSkillKind.SwordDash:
                    return HasDashTarget(slot);
                case HeroKitSkillKind.Guard:
                case HeroKitSkillKind.WarCry:
                    HeroStrikes.Collect(player.Position, slot.Radius, targets);
                    return targets.Count > 0;
                default:
                    // Spells already check their range before casting.
                    return true;
            }
        }

        /// <summary>The dash follows the joystick, so an enemy has to stand on that path.</summary>
        private bool HasDashTarget(Slot slot)
        {
            var direction = GameController.InputManager.MovementValue.X0Y().SetY(0f);
            if (direction.sqrMagnitude <= 0.01f)
            {
                var nearest = FindNearest(slot.Data.DashDistance);
                if (nearest == null) return false;
                direction = (nearest.Position - player.Position).SetY(0f);
                if (direction.sqrMagnitude < 0.01f) return true;
            }

            direction.Normalize();
            float length = HeroStrikes.GetClearDistance(player.Position, direction, slot.Data.DashDistance);
            HeroStrikes.CollectBox(player.Position + direction * (length * 0.5f) + Vector3.up,
                new Vector3(slot.Radius, 1f, length * 0.5f), Quaternion.LookRotation(direction), targets);
            return targets.Count > 0;
        }

        private void StartGuard()
        {
            if (sharedSkills != null) sharedSkills.StartGuard();
        }

        private bool CanCast(HeroKitSkillData data)
        {
            if (data.Kind == HeroKitSkillKind.Heal) return player.HP < player.MaxHP;
            if (!StageController.CanCastHeroSkill) return false;
            return data.Kind != HeroKitSkillKind.Lightning && data.Kind != HeroKitSkillKind.Meteor ||
                HeroStrikes.CanHit(player.ClosestEnemy) && Distance(player.ClosestEnemy) <= data.Range;
        }

        private bool Cast(Slot slot)
        {
            var data = slot.Data;
            // Fixed at the button press, so a buff that ends before the hit does not change it.
            float damage = player.Damage * slot.DamageMultiplier;
            switch (data.Kind)
            {
                case HeroKitSkillKind.Lightning:
                    StartCoroutine(Lightning(slot, damage));
                    break;
                case HeroKitSkillKind.Meteor:
                    DropMeteor(slot, damage);
                    break;
                case HeroKitSkillKind.SwordDash:
                    var aim = FindNearest(DashAimRange);
                    if (!player.TryDash(data.DashDistance, slot.Duration, 0f, slot.Duration + DashImmunityTail, aim)) return false;
                    StartCoroutine(SwordDash(slot, damage));
                    break;
                case HeroKitSkillKind.Guard:
                    slot.Active = slot.Duration;
                    shield = player.MakeInvincible(slot.Duration, false);
                    break;
                case HeroKitSkillKind.WarCry:
                    ApplyBuff(slot, slot.Duration);
                    StartCoroutine(Burst(slot, damage, data.CastDelay));
                    break;
                case HeroKitSkillKind.Heal:
                    player.HealProportion(slot.Heal);
                    break;
            }

            PlayEffect(data.CastEffect, player.Position);
            caster.PlaySkillAnimation(slot.Animation);
            return true;
        }

        private IEnumerator Lightning(Slot slot, float damage)
        {
            var data = slot.Data;
            int room = StageController.CurrentRoomIndex;
            yield return new WaitForSeconds(data.CastDelay);
            if (!CanContinue(room)) yield break;

            HeroStrikes.Collect(player.Position, data.Range, targets);
            targets.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
            var struck = targets.GetRange(0, Mathf.Min(slot.Targets, targets.Count));
            foreach (var enemy in struck)
            {
                if (!HeroStrikes.CanHit(enemy)) continue;
                var ground = enemy.Position;
                if (data.LightningBolt != null) LightningBolt.Take(data.LightningBolt, bolts).Strike(ground);
                PlayEffect(data.ImpactEffect, ground);
                if (data.ImpactSound != null) GameController.AudioManager?.PlayAudio(data.ImpactSound);
                Hit(slot, enemy, damage, Vector3.zero);
                yield return new WaitForSeconds(BoltInterval);
                if (!CanContinue(room)) yield break;
            }
        }

        private void DropMeteor(Slot slot, float damage)
        {
            var data = slot.Data;
            int room = StageController.CurrentRoomIndex;
            FallingSpell.Take(data.FallingSpell, spells).Fall(FindBestCluster(slot), slot.Duration, ground =>
            {
                if (!CanContinue(room)) return;
                PlayEffect(data.ImpactEffect, ground);
                if (data.ImpactSound != null) GameController.AudioManager?.PlayAudio(data.ImpactSound);
                HitArea(slot, damage, ground);
            }, data.CastDelay);
        }

        private IEnumerator SwordDash(Slot slot, float damage)
        {
            var data = slot.Data;
            int room = StageController.CurrentRoomIndex;
            if (caster.Weapon is StrikeWeaponBehavior weapon) weapon.BeginSwing(slot.Duration + DashImmunityTail);
            if (data.DashBlade != null)
                BladeWave.Take(data.DashBlade, blades).Follow(player.transform, slot.Duration, slot.Radius * 2f / data.DashBlade.Width);
            dashed.Clear();
            for (float time = 0f; time < slot.Duration + 0.05f; time += Time.deltaTime)
            {
                HeroStrikes.Collect(player.Position, slot.Radius, targets);
                for (int i = 0; i < targets.Count; i++)
                {
                    var enemy = targets[i];
                    if (dashed.Contains(enemy) || !HeroStrikes.CanHit(enemy)) continue;
                    dashed.Add(enemy);
                    PlayEffect(data.ImpactEffect, enemy.Position);
                    if (data.ImpactSound != null) GameController.AudioManager?.PlayAudio(data.ImpactSound);
                    Hit(slot, enemy, damage, player.transform.forward);
                    if (!CanContinue(room)) yield break;
                }
                yield return null;
                if (!CanContinue(room)) yield break;
            }
        }

        private IEnumerator Burst(Slot slot, float damage, float delay)
        {
            var data = slot.Data;
            int room = StageController.CurrentRoomIndex;
            yield return new WaitForSeconds(delay);
            if (!CanContinue(room)) yield break;
            PlayEffect(data.ImpactEffect, player.Position);
            if (data.ImpactSound != null) GameController.AudioManager?.PlayAudio(data.ImpactSound);
            HitArea(slot, damage, player.Position);
        }

        private void HitArea(Slot slot, float damage, Vector3 center)
        {
            HeroStrikes.Collect(center, slot.Radius, targets);
            // A kill can end the run, which clears this list.
            for (int i = 0; i < targets.Count; i++) Hit(slot, targets[i], damage, targets[i].Position - center);
            targets.Clear();
        }

        private void Hit(Slot slot, EnemyBehavior enemy, float damage, Vector3 direction)
        {
            // Read before the hit: a kill can end the run, which clears the slot.
            float knockback = slot.Data.Knockback;
            HeroStrikes.Hit(player, enemy, damage, slot.Data.BonusCriticalChance);
            if (enemy == null || !enemy.IsAlive) return;
            var push = direction.SetY(0f).normalized * knockback;
            enemy.ShowHitEffect(push == Vector3.zero ? Vector3.down : push, push != Vector3.zero);
            enemy.Stun(slot.Stun);
            if (slot.Stun > 0f && !enemy.Data.IsBoss) ShowStun(enemy, slot.Stun);
        }

        private void ShowStun(EnemyBehavior enemy, float duration)
        {
            if (stunEffect == null) return;
            var effect = StageController.ParticlesManager?.PlayParticle(stunEffect, enemy.Position, Quaternion.identity);
            if (effect != null && effect.TryGetComponent<EnemyHeadEffect>(out var head)) head.Follow(enemy, duration);
        }

        private bool CanContinue(int room) => player != null && player.IsAlive && !StageController.IsResultFinalized &&
            StageController.CurrentRoomIndex == room;

        private float Distance(EnemyBehavior enemy) => (enemy.Position - player.Position).SetY(0f).magnitude;

        private EnemyBehavior FindNearest(float range)
        {
            HeroStrikes.Collect(player.Position, range, targets);
            EnemyBehavior nearest = null;
            foreach (var enemy in targets)
                if (nearest == null || Distance(enemy) < Distance(nearest)) nearest = enemy;
            return nearest;
        }

        /// <summary>The enemy with the most others around it. Ties go to the closest one.</summary>
        private EnemyBehavior FindBestCluster(Slot slot)
        {
            HeroStrikes.Collect(player.Position, slot.Data.Range, targets);
            var best = player.ClosestEnemy;
            int bestCount = 0;
            foreach (var enemy in targets)
            {
                int count = 0;
                foreach (var other in targets)
                    if ((other.Position - enemy.Position).SetY(0f).sqrMagnitude <= slot.Radius * slot.Radius) count++;
                if (count < bestCount || count == bestCount && Distance(enemy) >= Distance(best)) continue;
                best = enemy;
                bestCount = count;
            }
            return best;
        }

        private static void PlayEffect(GameObject effect, Vector3 position)
        {
            if (effect != null) StageController.ParticlesManager?.PlayParticle(effect, position);
        }

        private void ApplyBuff(Slot slot, float duration)
        {
            RemoveBuff();
            slot.Active = duration;
            attackBuff = StatMultiplier.Temporary(1f + slot.AttackBonus);
            speedBuff = StatMultiplier.Temporary(1f + slot.Data.AttackSpeedBonus);
            guardBuff = StatMultiplier.Temporary(1f - slot.Data.DamageTakenReduction);
            player.Stats.AttackDamageStat.AddMultiplier(attackBuff);
            player.Stats.AttackSpeedStat.AddMultiplier(speedBuff);
            player.Stats.DamageReduction.AddMultiplier(guardBuff);
        }

        private void RemoveBuff()
        {
            if (attackBuff == null) return;
            if (player != null)
            {
                player.Stats.AttackDamageStat.RemoveMultiplier(attackBuff);
                player.Stats.AttackSpeedStat.RemoveMultiplier(speedBuff);
                player.Stats.DamageReduction.RemoveMultiplier(guardBuff);
            }
            attackBuff = speedBuff = guardBuff = null;
        }

        private void DropShield()
        {
            if (shield == null) return;
            if (player != null) player.RemoveInvincibility(shield);
            shield = null;
        }

        private void Expire(Slot slot)
        {
            slot.Active = 0f;
            if (slot.Data.Kind == HeroKitSkillKind.WarCry) RemoveBuff();
            if (slot.Data.Kind != HeroKitSkillKind.Guard) return;

            DropShield();
            StartGuard();
            if (!StageController.CanCastHeroSkill) return;
            caster.PlaySkillAnimation(slot.FinishAnimation);
            StartCoroutine(Burst(slot, player.Damage * slot.DamageMultiplier, slot.Data.CastDelay));
        }

        private void RecordProgress()
        {
            if (checkpoint?.HasUnfinishedStageData != true) return;
            checkpoint.HeroSkill = new HeroSkillProgress
            {
                heroId = heroId,
                cooldownRemaining = slots[0].Cooldown,
                buffRemaining = attackBuff != null ? slots[0].Active : 0f,
                secondCooldownRemaining = slots[1].Cooldown
            };
        }

        private void RefreshViews()
        {
            if (player == null) return;
            bool controls = HeroSkillController.CanUseControls(player);
            foreach (var slot in slots)
            {
                if (slot.Data == null || slot.View == null) continue;
                slot.View.ShowState(slot.Cooldown, slot.CooldownDuration, slot.Active, controls,
                    player.Mana >= slot.ManaCost, controls && CanCast(slot.Data),
                    slot.Data.Kind == HeroKitSkillKind.Heal && player.HP >= player.MaxHP);
            }
        }

        private void OnPlayerDefeated(IDefeatable _)
        {
            Interrupt();
            RecordProgress();
        }

        private void Interrupt()
        {
            StopAllCoroutines();
            RemoveBuff();
            DropShield();
            foreach (var slot in slots) slot.Active = 0f;
            foreach (var spell in spells)
                if (spell != null) spell.Cancel();
            foreach (var blade in blades)
                if (blade != null) blade.Cancel();
        }

        internal void End()
        {
            Interrupt();
            foreach (var spell in spells)
                if (spell != null) Destroy(spell.gameObject);
            foreach (var bolt in bolts)
                if (bolt != null) Destroy(bolt.gameObject);
            foreach (var blade in blades)
                if (blade != null) Destroy(blade.gameObject);
            spells.Clear();
            bolts.Clear();
            blades.Clear();
            targets.Clear();
            dashed.Clear();
            if (player != null) player.UnsubscribeOnDefeat(OnPlayerDefeated);
            foreach (var slot in slots)
            {
                if (slot.Data != null && slot.View != null) slot.View.Hide();
                slot.Data = null;
                slot.Cooldown = 0f;
            }
            player = null;
            caster = null;
            checkpoint = null;
            sharedSkills = null;
            heroId = null;
        }

        private void OnDisable() => End();
    }
}
