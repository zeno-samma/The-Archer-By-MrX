using System;
using MrX.Armory;
using MrX.Enemy;
using MrX.Projectile;
using MrX.Skills;
using UnityEngine;

namespace MrX.Player
{
    [Serializable]
    internal struct HeroSkillProgress
    {
        public string heroId;
        public float cooldownRemaining;
        public float buffRemaining;
        public float secondCooldownRemaining;
    }

    public sealed class HeroSkillController : MonoBehaviour
    {
        [SerializeField] private UI.RunRageBar view;
        [SerializeField, Tooltip("Lướt và Mưa Tên, dùng chung cho mọi hero.")] private RunSkillController sharedSkills;
        [SerializeField, Tooltip("Hai kỹ năng riêng của hero dùng Hero Kit Skill Data.")] private HeroKitController kitSkills;
        [SerializeField, Tooltip("Nút Tự động dùng kỹ năng.")] private AutoSkillController autoSkills;

        private PlayerBehavior player;
        private HeroBehavior caster;
        private HeroSkillData skill;
        private ContinuePlayingSave checkpoint;
        private string heroId;
        private float cooldownRemaining;
        private float buffRemaining;
        private float shotRemaining;
        private float cooldownDuration;
        private float manaCost;
        private StatMultiplier speedBuff;
        private StatMultiplier damageBuff;

        public void Begin(PlayerBehavior runPlayer, HeroData hero, ContinuePlayingSave run)
        {
            End();
            if (sharedSkills != null) sharedSkills.Begin(runPlayer, run, hero != null && hero.SecondSkill != null);
            if (hero == null || runPlayer == null || run == null || !(runPlayer.Hero is HeroBehavior runHero)) return;
            if (autoSkills != null) autoSkills.Begin(runPlayer);

            var configuredSkill = hero.ActiveSkill;
            if (configuredSkill is HeroKitSkillData)
            {
                if (kitSkills != null) kitSkills.Begin(runPlayer, runHero, hero, run, sharedSkills);
                return;
            }
            if (configuredSkill is MageIceOrbSkillData iceOrb)
            {
                if (iceOrb.ProjectilePrefab == null || StageController.ProjectilesManager == null) return;
                StageController.ProjectilesManager.RegisterProjectile(iceOrb.ProjectilePrefab);
            }
            else if (!(configuredSkill is RangerFurySkillData))
            {
                return;
            }

            player = runPlayer;
            caster = runHero;
            checkpoint = run;
            heroId = hero.Id;
            skill = configuredSkill;
            cooldownDuration = skill.Cooldown * SkillTree.SkillCooldownMultiplier;
            manaCost = SkillTree.GetManaCost(HeroSkillSlot.First);
            player.SubscribeOnDefeat(OnPlayerDefeated);

            if (checkpoint.HasUnfinishedStageData && checkpoint.HeroSkill.heroId == heroId)
            {
                var saved = checkpoint.HeroSkill;
                cooldownRemaining = Mathf.Clamp(saved.cooldownRemaining, 0f, cooldownDuration);
                if (skill is RangerFurySkillData fury && saved.buffRemaining > 0f)
                    ApplyFury(fury, Mathf.Min(saved.buffRemaining, fury.Duration));
            }

            if (view != null)
                view.Bind(skill.DisplayName, skill.Icon, manaCost, OnCastPressed);
            RefreshView();
        }

        private void LateUpdate()
        {
            if (player == null) return;

            float deltaTime = Time.deltaTime;
            if (deltaTime > 0f && player.IsAlive && !StageController.IsResultFinalized && !WuxingEncounter.IsPreviewing)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - deltaTime);

                if (skill is RangerFurySkillData fury)
                    UpdateFury(fury, deltaTime);

                RecordProgress();
            }

            RefreshView();
        }

        internal static bool CanUseControls(PlayerBehavior player) =>
            player != null && player.IsPlaying && player.IsAlive && player.IsMovingAlowed && !player.IsElementStunned && Time.timeScale > 0f &&
            StageController.CanUseHeroSkillInput && !WuxingEncounter.IsPreviewing &&
            StageController.GameScreen != null && !StageController.GameScreen.HasAnyOpenedPage();

        private void OnCastPressed() => TryCast();

        private bool TryCast()
        {
            // Revalidate here as well as in the HUD so repeated clicks cannot spend mana twice.
            if (skill == null || !CanUseControls(player) || cooldownRemaining > 0f || buffRemaining > 0f ||
                player.Mana < manaCost)
                return false;

            if (skill is MageIceOrbSkillData iceOrb)
            {
                if (!TryCastIceOrb(iceOrb)) return false;
            }
            else if (skill is RangerFurySkillData fury)
            {
                if (!player.TrySpendMana(manaCost)) return false;
                ApplyFury(fury, fury.Duration);
            }

            cooldownRemaining = cooldownDuration;
            RecordProgress();
            RefreshView();
            return true;
        }

        internal string SkillName => skill != null ? Localization.MenuLanguage.Text(skill.DisplayName) : null;

        /// <summary>Fury only fires while the hero stands still, so casting it on the run would waste it.</summary>
        internal bool TryAutoCast(bool isStanding)
        {
            if (skill is RangerFurySkillData &&
                (!isStanding || !StageController.CanCastHeroSkill || !HeroStrikes.CanHit(player.ClosestEnemy)))
                return false;
            return TryCast();
        }

        private void UpdateFury(RangerFurySkillData fury, float deltaTime)
        {
            if (buffRemaining > 0f)
            {
                buffRemaining = Mathf.Max(0f, buffRemaining - deltaTime);
                if (buffRemaining <= 0f) RemoveFury();
            }

            if (buffRemaining <= 0f || !CanUseControls(player) || !StageController.CanCastHeroSkill || player.MovedThisFrame)
                return;

            shotRemaining -= deltaTime;
            if (shotRemaining <= 0f && caster.TryShootFuryVolley())
                shotRemaining = fury.ShotInterval;
        }

        private bool TryCastIceOrb(MageIceOrbSkillData iceOrb)
        {
            var target = player.ClosestEnemy;
            if (!MageIceOrbProjectile.CanLaunchAt(player, target)) return false;

            var orb = StageController.ProjectilesManager.GetProjectile<MageIceOrbProjectile>(iceOrb.ProjectilePrefab);
            if (orb == null || !orb.LaunchAt(player, target, player.Damage * iceOrb.DamageMultiplier * SkillTree.SkillDamageMultiplier,
                Mathf.Clamp(player.Stats.CriticalChance + iceOrb.BonusCriticalChance, 0f, 100f),
                player.Stats.CritDamageMultiplierStat.Value, iceOrb.Radius, iceOrb.TravelSpeed))
                return false;

            if (!player.TrySpendMana(manaCost))
            {
                orb.Clear();
                return false;
            }

            return true;
        }

        private void ApplyFury(RangerFurySkillData fury, float remaining)
        {
            buffRemaining = remaining;
            shotRemaining = 0f;
            speedBuff = StatMultiplier.Temporary(fury.AttackSpeedMultiplier);
            // Fury already fires more arrows, so the skill tree only raises its own damage bonus.
            damageBuff = StatMultiplier.Temporary(1f + (fury.DamageMultiplier - 1f) * SkillTree.SkillDamageMultiplier);
            caster.SetFuryShooting(true);
            player.Stats.AttackSpeedStat.AddMultiplier(speedBuff);
            player.Stats.AttackDamageStat.AddMultiplier(damageBuff);
        }

        private void RemoveFury()
        {
            if (speedBuff == null) return;

            if (caster != null) caster.SetFuryShooting(false);
            if (player != null)
            {
                player.Stats.AttackSpeedStat.RemoveMultiplier(speedBuff);
                player.Stats.AttackDamageStat.RemoveMultiplier(damageBuff);
            }

            speedBuff = null;
            damageBuff = null;
            buffRemaining = 0f;
        }

        private void RecordProgress()
        {
            if (checkpoint?.HasUnfinishedStageData != true) return;

            checkpoint.HeroSkill = new HeroSkillProgress
            {
                heroId = heroId,
                cooldownRemaining = cooldownRemaining,
                buffRemaining = buffRemaining
            };
        }

        private void RefreshView()
        {
            if (view == null || skill == null || player == null) return;

            bool canUseControls = CanUseControls(player);
            bool hasMana = player.Mana >= manaCost;
            bool hasTarget = !(skill is MageIceOrbSkillData) ||
                (canUseControls && hasMana && cooldownRemaining <= 0f &&
                    MageIceOrbProjectile.CanLaunchAt(player, player.ClosestEnemy));
            view.ShowState(cooldownRemaining, cooldownDuration, buffRemaining, canUseControls, hasMana, hasTarget);
        }

        private void OnPlayerDefeated(IDefeatable _)
        {
            RemoveFury();
            RecordProgress();
        }

        public void End()
        {
            if (sharedSkills != null) sharedSkills.End();
            if (kitSkills != null) kitSkills.End();
            if (autoSkills != null) autoSkills.End();
            RemoveFury();
            if (player != null) player.UnsubscribeOnDefeat(OnPlayerDefeated);
            player = null;
            caster = null;
            skill = null;
            checkpoint = null;
            heroId = null;
            cooldownRemaining = 0f;
            if (view != null) view.Hide();
        }

        private void OnDisable() => End();
    }
}
