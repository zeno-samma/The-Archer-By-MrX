namespace MrX.Drop
{
    public class XPDropBehavior : DropBehavior
    {
        public float XPAmount { get; set; } = 1f;

        public override void OnPickedUp()
        {
            base.OnPickedUp();

            var experience = StageController.ExperienceManager;
            experience.AddXP(experience.GetCombatDropXP(XPAmount));

            gameObject.SetActive(false);
        }
    }
}
