using System.Collections.Generic;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Weapon Animations Set", menuName = "MrX Studio/Armory/Weapon Animations Set")]
    public class WeaponAnimationsSet : ScriptableObject
    {
        [InspectorName("Tốc độ chạy khớp với hoạt ảnh"), Tooltip("Tốc độ di chuyển mà bước chân trong hoạt ảnh trông khớp nhất. Game dựa vào số này để chỉnh nhịp bước.")]
        [SerializeField] protected float movementAnimationSpeed = 5;
        [InspectorName("Cách khai báo hoạt ảnh")]
        [SerializeField] protected WeaponAnimationsSetType weaponAnimationsSetType;
        [InspectorName("Các hoạt ảnh riêng lẻ")]
        [SerializeField] protected List<WeaponAnimation> animations;
        [InspectorName("Bộ điều khiển hoạt ảnh")]
        [SerializeField] protected RuntimeAnimatorController runtimeAnimatorController;
        [InspectorName("Độ dài hoạt ảnh đánh (giây)"), Tooltip("Dùng để khớp hoạt ảnh với tốc độ đánh.")]
        [SerializeField] protected float attackAnimationLength;

        public WeaponAnimationsSetType WeaponAnimationsSetType => weaponAnimationsSetType;

        public int AnimationsCount => animations.Count;
        public List<WeaponAnimation> Animations => animations;

        public RuntimeAnimatorController RuntimeAnimatorController => runtimeAnimatorController;

        public float MovementAnimationSpeed => movementAnimationSpeed;
        public float AttackAnimationLength => attackAnimationLength;

        public virtual WeaponAnimation GetAnimation(string name)
        {
            return animations.Find(animation => animation.Name == name);
        }
    }

    [System.Serializable]
    public class WeaponAnimation
    {
        [InspectorName("Tên hoạt ảnh gốc cần thay")]
        [SerializeField] protected string name;
        [InspectorName("Hoạt ảnh thay vào")]
        [SerializeField] protected AnimationClip animationClip;

        public string Name => name;
        public AnimationClip AnimationClip => animationClip;
    }

    public enum WeaponAnimationsSetType
    {
        [InspectorName("Separate_Animations · Từng hoạt ảnh riêng")] Separate_Animations = 0,
        [InspectorName("Animator · Bộ điều khiển hoạt ảnh")] Animator = 1
    }
}