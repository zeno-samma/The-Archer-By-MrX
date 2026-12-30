using UnityEngine;

namespace MrX.Player
{
    public class HeroEventsHandler : MonoBehaviour
    {
        private static readonly int ATTACK_STEP_INT = Animator.StringToHash("Attack Step");
        private const float AttackChainMemory = 2f;

        protected IHeroBehavior Hero { get; private set; }

        private float attackChainEndTime;

        public virtual void Awake()
        {
            Hero = GetComponentInParent<IHeroBehavior>();
        }

        public virtual void Shoot()
        {
            Hero.OnShootAnimationEventFired();
        }

        // Weapons that strike without a projectile. The number is the step of the attack chain.
        public virtual void Swing()
        {
            if (Hero.Weapon is MrX.Weapon.StrikeWeaponBehavior weapon) weapon.BeginSwing();
        }

        public virtual void Strike(int step)
        {
            if (Hero.Weapon is MrX.Weapon.StrikeWeaponBehavior weapon)
            {
                weapon.SetStep(step);
                SetNextStep(weapon.StepCount > 0 ? (step + 1) % weapon.StepCount : 0);
            }
            Hero.OnShootAnimationEventFired();
        }

        // A short move does not restart the attack chain.
        private void SetNextStep(int step)
        {
            GetComponent<Animator>().SetInteger(ATTACK_STEP_INT, step);
            attackChainEndTime = step > 0 ? Time.time + AttackChainMemory : 0f;
        }

        private void Update()
        {
            if (attackChainEndTime > 0f && Time.time >= attackChainEndTime) SetNextStep(0);
        }

        public virtual void OnDefeatAnimationEnded()
        {
            StageController.OnHeroDied();
        }

        public virtual void OnReviveAnimationEnded()
        {
            Hero.OnReviveAnimationEndedEventFired();
        }

        public virtual void Step()
        {
            Hero.OnStepEventFired();
        }
    }
}