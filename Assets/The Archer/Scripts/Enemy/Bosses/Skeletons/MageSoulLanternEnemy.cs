using System.Collections;
using MrX.StatusEffects;
using UnityEngine;

namespace MrX.Enemy
{
    public sealed class MageSoulLanternEnemy : EnemyBehavior
    {
        private enum State { Unplaced, Dormant, Summoned, Defeated }

        private MageSoulLantern lantern;
        private (GameObject Root, bool Visible)[] presentationRoots;
        private State state;
        private bool reservedBySummoner;

        public override bool IsAlive => state == State.Summoned && base.IsAlive;
        public override Vector3 Destination => Position;

        protected override void Awake()
        {
            base.Awake();
            lantern = GetComponent<MageSoulLantern>();
            presentationRoots = new (GameObject, bool)[transform.childCount];
            for (int i = 0; i < presentationRoots.Length; i++)
            {
                var child = transform.GetChild(i).gameObject;
                presentationRoots[i] = (child, child.activeSelf);
            }
            enemyCollider.enabled = false;
            healthbar.ForceHide();
        }

        public void Place(Vector3 position, Quaternion rotation, WuxingElement element)
        {
            if (state != State.Unplaced) return;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            reservedBySummoner = true;
            state = State.Dormant;
            UseDrop = false;
            Damage = 0f;
            CollisionDamage = 0f;
            transform.SetPositionAndRotation(position, rotation);
            SetPresentationVisible(true);
            SetSummonedElement(element);
            lantern.Aim(transform.forward);
            lantern.SetCharge(0f);
            lantern.SetArrivalFlash(0f);
            lantern.SetElement(element);
            lantern.SetDormant(true);
        }

        public void Summon(WuxingElement element, float hitPoints)
        {
            if (state != State.Dormant) return;
            SetSummonedElement(element);
            healthbar.Init(Mathf.Max(1f, hitPoints));
            healthbar.Show();
            lantern.SetElement(element);
            lantern.SetDormant(false);
            state = State.Summoned;
            enemyCollider.enabled = true;
        }

        public void Dismiss()
        {
            if (!gameObject.activeSelf) return;
            HideTarget();
            gameObject.SetActive(false);
        }

        public override void Spawn(EnemySpawnData spawn)
        {
            OverrideData = spawn.OverrideData;
            int spawnIndex = StageController.Room?.CurrentWave?.EnemySpawns.IndexOf(spawn) ?? -1;
            SpawnAsWaveEnemy(spawn.TransformData.Position, spawn.TransformData.Rotation, spawnIndex);
        }

        public override void Spawn(Vector3 position, Quaternion rotation, bool useDrop = true) =>
            SpawnAsWaveEnemy(position, rotation, -1);

        private void SpawnAsWaveEnemy(Vector3 position, Quaternion rotation, int spawnIndex)
        {
            WuxingElement element = Data != null ? WuxingEncounter.GetEnemyElement(Data, spawnIndex) : WuxingElement.None;
            Place(position, rotation, element);
            reservedBySummoner = false;
            float hp = Data?.StatBonuses?.ApplyHealth(BaseHP) ?? BaseHP;
            if (StageController.StageData != null) hp *= StageController.GetEnemyCombatMultipliers(false).y;
            Summon(element, OverrideData?.ApplyHPOverride(hp) ?? hp);
        }

        public override void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            if (IsAlive) base.TakeDamage(damage, damageType, isCrit, disableSound);
        }

        public override void Kill()
        {
            if (!IsAlive) return;
            healthbar.Subtract(healthbar.HP);
            Defeat();
        }

        public override bool ApplyStatusEffect(StatusEffectType type, float multiplier) => false;

        protected override IEnumerator BehaviorCoroutine()
        {
            yield break;
        }

        protected override void Defeat()
        {
            // Keep a defeated summon leased until its owning Mage dismisses it.
            if (reservedBySummoner) HideTarget();
            else Dismiss();
        }

        protected override void OnDisable()
        {
            state = State.Unplaced;
            reservedBySummoner = false;
            enemyCollider.enabled = false;
            ClearOnDefeatCallbacks();
            base.OnDisable();
        }

        private void HideTarget()
        {
            bool notify = state == State.Summoned;
            state = State.Defeated;
            enemyCollider.enabled = false;
            healthbar.ForceHide();
            SetPresentationVisible(false);
            if (notify) NotifyDefeated();
        }

        private void SetPresentationVisible(bool visible)
        {
            foreach (var (root, wasVisible) in presentationRoots)
                root.SetActive(visible && wasVisible);
        }

        protected override void OnTriggerEnter(Collider other) { }
    }
}
