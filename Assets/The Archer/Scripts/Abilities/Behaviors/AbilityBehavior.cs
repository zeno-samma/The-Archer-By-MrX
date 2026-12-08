using MrX.Particles;
using UnityEngine;

namespace MrX.Abilities
{
    public abstract class AbilityBehavior<T, K> : MonoBehaviour, IAbilityBehavior where T : GenericAbilityData<K> where K : AbilityLevel
    {
        [Tooltip("This particle is played when the player gains this ability.\nYou can leave it unassigned")]
        [SerializeField] protected ParticleSystem abilityAcquiredParticle;

        public T Data { get; private set; }
        public AbilityData AbilityData => Data;
        public AbilityType AbilityType => Data.AbilityType;

        public K AbilityLevel { get; private set; }
        public int LevelId { get; private set; }
        private CombatVisualEffects visualEffects;

        public virtual void Init(AbilityData data, int levelId)
        {
            transform.SetParent(StageController.Player.transform);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            GraphicsEffectsSettings.Changed += RefreshAbilityGraphics;
            RefreshAbilityGraphics();
            SetData(data as T);
            SetAbilityLevel(levelId);

            Data.onAbilityUpgraded += OnAbilityUpgraded;
        }

        private void RefreshAbilityGraphics()
        {
            bool reduced = GraphicsEffectsSettings.ReduceEffects;
            if (reduced) visualEffects ??= new CombatVisualEffects(gameObject, hideModels: true);
            visualEffects?.SetReduced(reduced);
        }

        protected virtual void SetData(T data)
        {
            Data = data;
        }

        protected virtual void SetAbilityLevel(int levelId)
        {
            LevelId = levelId;
            AbilityLevel = Data.GetLevel(levelId);

            if (StageController.Player.IsPlaying) GraphicsEffectsSettings.PlayEffect(abilityAcquiredParticle);
        }

        protected virtual void OnAbilityUpgraded(int levelId)
        {
            SetAbilityLevel(levelId);
        }

        protected virtual void OnDestroy()
        {
            GraphicsEffectsSettings.Changed -= RefreshAbilityGraphics;
            if (Data != null) Data.onAbilityUpgraded -= OnAbilityUpgraded;
        }

        public virtual void Clear()
        {
            Destroy(gameObject);
        }
    }
}
