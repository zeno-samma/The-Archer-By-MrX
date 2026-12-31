using UnityEngine;

namespace MrX.Armory
{
    [System.Serializable]
    public class WeaponAnimationSetData
    {
        [InspectorName("Mã vũ khí")]
        [SerializeField] protected string weaponId;
        [InspectorName("Mã hero")]
        [SerializeField] protected string heroId;
        [InspectorName("Bộ hoạt ảnh")]
        [SerializeField] protected WeaponAnimationsSet animationsSet;

        public string WeaponId => weaponId;
        public string HeroId => heroId;
        public WeaponAnimationsSet AnimationsSet => animationsSet;

#if UNITY_EDITOR
        public virtual WeaponAnimationSetData Clone(string newHeroId)
        {
            var newSet = new WeaponAnimationSetData();
            newSet.weaponId = weaponId;
            newSet.heroId = newHeroId;
            newSet.animationsSet = animationsSet;

            return newSet;
        }
#endif
    }
}