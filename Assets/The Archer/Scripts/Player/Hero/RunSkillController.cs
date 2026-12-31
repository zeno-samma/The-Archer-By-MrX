using System;
using System.Collections.Generic;
using MrX.Enemy;
using MrX.Skills;
using MrX.UI;
using UnityEngine;

namespace MrX.Player
{
    [Serializable]
    internal struct RunSkillProgress
    {
        public float dashCooldown;
        public float arrowRainCooldown;
        public float guardRemaining;
    }

    /// <summary>Dash for every hero, and the Arrow Rain learned in the skill tree for heroes without their own second skill.</summary>
    public sealed class RunSkillController : MonoBehaviour
    {
        private const float MinCooldown = 0.5f;
        private const float SlowInterval = 0.1f;
        private const float SlowDuration = 0.25f;

        [SerializeField] private RunRageBar dashView;
        [SerializeField] private RunRageBar arrowRainView;

        private readonly List<EnemyBehavior> targets = new List<EnemyBehavior>();
        private PlayerBehavior player;
        private ContinuePlayingSave checkpoint;
        private DashSettings dash;
        private ArrowRainSettings rain;
        private RunSkillProgress progress;
        private float dashDistance, dashCooldown, dashCost, dashImmunity, dashShotBonus;
        private float rainCost, rainDamage, rainRadius, rainCooldown, rainPin, rainGuard;
        private StatMultiplier guard;
        private bool hasRain;

        // One rain at a time: the cooldown is always longer than the rain itself.
        private ArrowRainZone zone;
        private Vector3 rainCenter;
        private int rainRoom = -1, wavesLeft;
        private float nextWave, nextSlow, waveDamage;

        internal void Begin(PlayerBehavior runPlayer, ContinuePlayingSave run, bool hasOwnSecondSkill)
        {
            End();
            var database = SkillTree.Database;
            if (runPlayer == null || run == null || database == null) return;

            player = runPlayer;
            checkpoint = run;
            dash = database.Dash;
            rain = database.ArrowRain;
            hasRain = SkillTree.HasArrowRain && !hasOwnSecondSkill;
            ReadTree();
            player.SubscribeOnDefeat(OnPlayerDefeated);

            if (checkpoint.HasUnfinishedStageData)
            {
                var saved = checkpoint.RunSkills;
                progress.dashCooldown = Mathf.Clamp(saved.dashCooldown, 0f, dashCooldown);
                if (hasRain)
                {
                    progress.arrowRainCooldown = Mathf.Clamp(saved.arrowRainCooldown, 0f, rainCooldown);
                    if (saved.guardRemaining > 0f) ApplyGuard(Mathf.Min(saved.guardRemaining, rain.GuardDuration));
                }
            }

            bool vi = Localization.MenuLanguage.Code == "vi";
            if (dashView != null) dashView.Bind(dash.GetName(vi), dash.Icon, dashCost, TryDash);
            if (hasRain)
            {
                if (rain.ZonePrefab != null)
                {
                    zone = Instantiate(rain.ZonePrefab);
                    zone.Hide();
                }
                if (arrowRainView != null) arrowRainView.Bind(rain.GetName(vi), rain.Icon, rainCost, () => TryArrowRain());
            }
            if (dash.ParticlePrefab != null) StageController.ParticlesManager?.RegisterParticle(dash.ParticlePrefab);
            RefreshViews();
        }

        private void ReadTree()
        {
            dashDistance = dash.Distance + SkillTree.GetBonus(SkillNodeEffect.DashDistance);
            dashCooldown = Mathf.Max(MinCooldown, dash.Cooldown - SkillTree.GetBonus(SkillNodeEffect.DashCooldown));
            dashCost = Mathf.Max(0f, dash.StaminaCost - SkillTree.GetBonus(SkillNodeEffect.DashStaminaCost));
            dashImmunity = SkillTree.GetBonus(SkillNodeEffect.DashImmunity);
            dashShotBonus = SkillTree.GetBonus(SkillNodeEffect.DashFirstShot);
            rainCost = SkillTree.GetManaCost(HeroSkillSlot.Second);
            rainDamage = (rain.DamageMultiplier + SkillTree.GetBonus(SkillNodeEffect.ArrowRainDamage)) * SkillTree.SkillDamageMultiplier;
            rainRadius = rain.Radius + SkillTree.GetBonus(SkillNodeEffect.ArrowRainRadius);
            rainCooldown = Mathf.Max(MinCooldown, rain.Cooldown - SkillTree.GetBonus(SkillNodeEffect.ArrowRainCooldown)) *
                SkillTree.SkillCooldownMultiplier;
            rainPin = SkillTree.GetBonus(SkillNodeEffect.ArrowRainPin);
            rainGuard = Mathf.Clamp01(SkillTree.GetBonus(SkillNodeEffect.ArrowRainGuard));
        }

        private void LateUpdate()
        {
            if (player == null) return;

            float deltaTime = Time.deltaTime;
            if (deltaTime > 0f && player.IsAlive && !StageController.IsResultFinalized && !WuxingEncounter.IsPreviewing)
            {
                progress.dashCooldown = Mathf.Max(0f, progress.dashCooldown - deltaTime);
                progress.arrowRainCooldown = Mathf.Max(0f, progress.arrowRainCooldown - deltaTime);
                if (progress.guardRemaining > 0f)
                {
                    progress.guardRemaining -= deltaTime;
                    if (progress.guardRemaining <= 0f) RemoveGuard();
                }
                UpdateRain(deltaTime);

                // The last hit can end the run.
                if (player == null) return;
                RecordProgress();
            }

            RefreshViews();
        }

        private void TryDash()
        {
            // The view is one frame old, so check again before spending stamina.
            if (!HeroSkillController.CanUseControls(player) || progress.dashCooldown > 0f ||
                !player.TryDash(dashDistance, dash.Duration, dashCost, dashImmunity))
                return;

            if (dashShotBonus > 0f) player.SetDashShot(dashShotBonus, dash.Duration + dash.FirstShotWindow);
            progress.dashCooldown = dashCooldown;
            PlayDashEffect();
            RecordProgress();
            RefreshViews();
        }

        internal string AutoSkillName => hasRain ? rain.GetName(Localization.MenuLanguage.Code == "vi") : null;

        /// <summary>Dash is left out on purpose: only the player decides when to dash.</summary>
        internal bool TryAutoCast() => TryArrowRain();

        private bool TryArrowRain()
        {
            var aim = player != null ? player.ClosestEnemy : null;
            if (!hasRain || !HeroSkillController.CanUseControls(player) || !StageController.CanCastHeroSkill ||
                progress.arrowRainCooldown > 0f || !HeroStrikes.CanHit(aim) || !player.TrySpendMana(rainCost))
                return false;

            // Lean toward the player, so an enemy running in crosses the whole zone.
            var toPlayer = player.Position - aim.Position;
            toPlayer.y = 0f;
            rainCenter = aim.Position + Vector3.ClampMagnitude(toPlayer, rain.LeadDistance);
            rainCenter.y = player.Position.y;
            rainRoom = StageController.CurrentRoomIndex;
            wavesLeft = rain.Waves;
            nextWave = rain.FirstWaveDelay;
            nextSlow = 0f;
            waveDamage = player.Damage * rainDamage / rain.Waves;

            progress.arrowRainCooldown = rainCooldown;
            StartGuard();
            if (rain.Sound != null) GameController.AudioManager?.PlayAudio(rain.Sound);
            if (zone != null) zone.Show(rainCenter, rainRadius);
            RecordProgress();
            RefreshViews();
            return true;
        }

        private void UpdateRain(float deltaTime)
        {
            if (rainRoom < 0) return;
            if (StageController.CurrentRoomIndex != rainRoom)
            {
                StopRain();
                return;
            }
            if (wavesLeft <= 0) return;

            nextWave -= deltaTime;
            nextSlow -= deltaTime;
            bool lands = nextWave <= 0f;
            if (!lands && nextSlow > 0f) return;

            HeroStrikes.Collect(rainCenter, rainRadius, targets);
            nextSlow = SlowInterval;
            foreach (var target in targets) target.Slow(rain.Slow, SlowDuration);
            if (lands) LandWave();
        }

        private void LandWave()
        {
            bool first = wavesLeft == rain.Waves;
            wavesLeft--;
            nextWave += rain.WaveInterval;

            float criticalChance = player.Stats.CriticalChance / 100f;
            float criticalDamage = waveDamage * player.Stats.CritDamageMultiplierStat.Value;

            // A kill can end the run, which clears this list.
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                bool critical = UnityEngine.Random.value < criticalChance;
                target.TakeDamage(critical ? criticalDamage : waveDamage, DamageType.Physical, critical);
                target.ShowHitEffect(Vector3.down, false);
                if (first) target.Stun(rainPin);
            }
            targets.Clear();
        }

        private void StopRain()
        {
            rainRoom = -1;
            wavesLeft = 0;
            if (zone != null) zone.Hide();
        }

        private void PlayDashEffect()
        {
            if (dash.Sound != null) GameController.AudioManager?.PlayAudio(dash.Sound);
            var particle = StageController.ParticlesManager?.GetParticle(dash.ParticlePrefab);
            if (particle == null) return;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.transform.SetPositionAndRotation(player.Position, player.transform.rotation);
            particle.Play();
        }

        /// <summary>The Guard square also covers heroes that use their own skills instead of Arrow Rain.</summary>
        internal void StartGuard()
        {
            if (player != null) ApplyGuard(rain.GuardDuration);
        }

        private void ApplyGuard(float duration)
        {
            RemoveGuard();
            if (rainGuard <= 0f || duration <= 0f) return;
            progress.guardRemaining = duration;
            guard = StatMultiplier.Temporary(1f - rainGuard);
            player.Stats.DamageReduction.AddMultiplier(guard);
        }

        private void RemoveGuard()
        {
            progress.guardRemaining = 0f;
            if (guard == null) return;
            if (player != null) player.Stats.DamageReduction.RemoveMultiplier(guard);
            guard = null;
        }

        private void RecordProgress()
        {
            if (checkpoint?.HasUnfinishedStageData == true) checkpoint.RunSkills = progress;
        }

        private void RefreshViews()
        {
            if (player == null) return;

            bool controls = HeroSkillController.CanUseControls(player);
            if (dashView != null)
                dashView.ShowState(progress.dashCooldown, dashCooldown, 0f, controls, player.Stamina >= dashCost, true);
            if (!hasRain || arrowRainView == null) return;
            arrowRainView.ShowState(progress.arrowRainCooldown, rainCooldown, 0f, controls, player.Mana >= rainCost,
                HeroStrikes.CanHit(player.ClosestEnemy));
        }

        private void OnPlayerDefeated(IDefeatable _)
        {
            StopRain();
            RemoveGuard();
            RecordProgress();
        }

        internal void End()
        {
            RemoveGuard();
            StopRain();
            if (zone != null) Destroy(zone.gameObject);
            zone = null;
            if (player != null) player.UnsubscribeOnDefeat(OnPlayerDefeated);
            player = null;
            checkpoint = null;
            progress = default;
            hasRain = false;
            targets.Clear();
            if (dashView != null) dashView.Hide();
            if (arrowRainView != null) arrowRainView.Hide();
        }

        private void OnDisable() => End();
    }
}
