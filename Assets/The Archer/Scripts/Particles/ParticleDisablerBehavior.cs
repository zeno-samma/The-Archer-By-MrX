using UnityEngine;

namespace MrX.Particles
{
    public class ParticleDisablerBehavior : MonoBehaviour
    {
        [SerializeField] protected float particleLifetime;

        [Tooltip("Copies created up front and the most that can play at once. Extra effects are skipped. 0 means no limit.")]
        [SerializeField, Min(0)] protected int maxActiveCopies;
        public int MaxActiveCopies => maxActiveCopies;

        protected float disableTime;

        protected void OnEnable()
        {
            disableTime = Time.time + particleLifetime;
        }

        protected void Update()
        {
            if(Time.time >= disableTime)
            {
                gameObject.SetActive(false);
            }
        }
    }
}