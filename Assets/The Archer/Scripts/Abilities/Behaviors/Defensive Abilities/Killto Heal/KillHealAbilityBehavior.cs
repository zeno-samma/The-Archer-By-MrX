using UnityEngine;

namespace MrX.Abilities
{
    public class KillHealAbilityBehavior : AbilityBehavior<KillHealAbilityData, KillToHealAbilityLevel>
    {
        private ContinuePlayingSave run;
        private RoomBehavior room;

        public override void Init(AbilityData data, int levelId)
        {
            base.Init(data, levelId);

            run = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            StageController.DoAfterRoomLoaded(Subscribe);
        }

        private void Subscribe()
        {
            if (!this || run == null || room) return;
            room = StageController.Room;
            room.onEnemyDefeated += OnEnemyDefeated;
        }

        protected virtual void OnEnemyDefeated()
        {
            var player = StageController.Player;
            if (!player || !player.IsPlaying || !player.IsAlive || player.HP >= player.MaxHP ||
                StageController.IsResultFinalized) return;

            float limit = AbilityLevel.GetWaveHealLimit(run, player.MaxHP);
            float remaining = limit - run.KillToHealHPThisWave;
            if (remaining <= 0f || player.HP + remaining <= player.HP || Random.value >= AbilityLevel.HealChance) return;

            float multiplier = player.Stats.HealingStat.Value;
            float amount = AbilityLevel.GetHealAmount(player.MaxHP, multiplier, remaining);
            if (amount <= 0f || multiplier <= 0f) return;
            float before = player.HP;
            // AddHP applies HealingStat internally. The rounded amount already includes it.
            player.AddHP(amount / multiplier);
            run.KillToHealHPThisWave += Mathf.Max(0f, player.HP - before);
        }

        private void Unsubscribe()
        {
            if (room) room.onEnemyDefeated -= OnEnemyDefeated;
            room = null;
            run = null;
        }

        public override void Clear()
        {
            Unsubscribe();
            base.Clear();
        }

        protected override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }
    }
}
