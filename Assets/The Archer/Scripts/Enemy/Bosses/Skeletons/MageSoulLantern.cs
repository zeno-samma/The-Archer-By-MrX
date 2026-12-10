using UnityEngine;

namespace MrX.Enemy
{
    public sealed class MageSoulLantern : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly Color ChargedTint = new Color(0.61f, 0.17f, 0.97f);
        private static readonly Color ArrivalTint = new Color(0.62f, 1f, 0.95f);

        [SerializeField] private Transform pivot;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Renderer[] darkMetal;
        [SerializeField] private Renderer[] brassTrim;
        [SerializeField] private Renderer crystal;
        [SerializeField] private Renderer lens;

        private MaterialPropertyBlock finish;
        private Vector3 crystalScale;
        private Vector3 lensScale;
        private WuxingElement element;
        private Color dormantTint;
        private bool dormant;
        private float charge;
        private float arrival;

        public Transform Muzzle => muzzle;

        private void Awake()
        {
            finish = new MaterialPropertyBlock();
            crystalScale = crystal.transform.localScale;
            lensScale = lens.transform.localScale;
            SetElement(element);
        }

        public void Aim(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) pivot.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        public void SetCharge(float normalized)
        {
            charge = Mathf.Clamp01(normalized);
            RefreshLight();
        }

        public void SetArrivalFlash(float strength)
        {
            arrival = Mathf.Clamp01(strength);
            RefreshLight();
        }

        public void SetDormant(bool value)
        {
            dormant = value;
            RefreshLight();
        }

        public void SetElement(WuxingElement value)
        {
            element = value;
            if (finish == null) return;

            (Color casing, Color trim, Color crystalTint) = value switch
            {
                WuxingElement.Metal => (new Color(0.18f, 0.17f, 0.11f), new Color(0.97f, 0.78f, 0.38f), new Color(0.95f, 0.85f, 0.62f)),
                WuxingElement.Wood  => (new Color(0.055f, 0.16f, 0.09f), new Color(0.34f, 0.63f, 0.25f), new Color(0.39f, 0.79f, 0.32f)),
                WuxingElement.Water => (new Color(0.055f, 0.11f, 0.24f), new Color(0.26f, 0.49f, 0.84f), new Color(0.31f, 0.56f, 0.98f)),
                WuxingElement.Fire  => (new Color(0.26f, 0.075f, 0.045f), new Color(0.92f, 0.34f, 0.14f), new Color(0.97f, 0.46f, 0.19f)),
                WuxingElement.Earth => (new Color(0.19f, 0.12f, 0.07f), new Color(0.56f, 0.31f, 0.15f), new Color(0.68f, 0.38f, 0.18f)),
                _ => (new Color(0.095f, 0.085f, 0.14f), new Color(0.55f, 0.3f, 0.09f), new Color(0.19f, 0.075f, 0.3f))
            };
            dormantTint = crystalTint;
            foreach (var part in darkMetal)
                ApplyFinish(part, casing, casing * 0.12f, 0.55f, 0.43f);
            foreach (var part in brassTrim)
                ApplyFinish(part, trim, trim * 0.17f, 0.56f, 0.53f);
            RefreshLight();
        }

        private void RefreshLight()
        {
            if (finish == null) return;
            float activity = dormant ? 0.28f : 1f;
            var light = Color.Lerp(charge > 0f ? ChargedTint : dormantTint * activity, ArrivalTint, arrival);
            float power = (charge > 0f ? 0.42f : 0.32f * activity) + charge * 2.65f + arrival * 3.3f;
            float pulse = 0.42f + activity * 0.1f + charge * 0.48f + arrival * 0.19f;
            crystal.transform.localScale = crystalScale * pulse;
            lens.transform.localScale = lensScale * (0.75f + charge * 0.25f + arrival * 0.14f);
            ApplyFinish(crystal, light, light * power, 0.18f, 0.62f);
            ApplyFinish(lens, light, light * power * 0.8f, 0.26f, 0.71f);
        }

        private void ApplyFinish(Renderer renderer, Color color, Color emission, float metallic, float smoothness)
        {
            finish.SetColor(BaseColor, color);
            finish.SetColor(Emission, emission);
            finish.SetFloat(Metallic, metallic);
            finish.SetFloat(Smoothness, smoothness);
            renderer.SetPropertyBlock(finish);
        }
    }
}
