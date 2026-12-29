using MrX.Easing;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>
    /// Track to the next boss. A node is one wave in one-room stages, and one room in the other stages and in Nightmare.
    /// It stays on screen during the fight and makes way for the boss health bar.
    /// </summary>
    public sealed class WaveTrackView : MonoBehaviour
    {
        [SerializeField, InspectorName("Các ô, từ trái sang phải")] private WaveNodeView[] nodes;
        [SerializeField, InspectorName("Hình boss ở cuối")] private RectTransform boss;
        [SerializeField, InspectorName("Dấu chấm khi boss còn xa")] private GameObject farMark;
        [SerializeField, InspectorName("Phần đã qua (Image kiểu Filled)")] private Image fill;
        [SerializeField, Min(0.1f), InspectorName("Tốc độ chạy của phần đã qua")] private float fillSpeed = 0.6f;

        private RunProgress progress;
        private IEasingCoroutine scaling;
        private bool allowed, visible, tracking;
        private RoomData shownRoom;
        private int shownWave = -1, firstStep;
        private float cleared;

        /// <summary>True when the current run uses this track.</summary>
        public bool IsTracking => StageController.TryGetRunProgress(out _);

        private void Awake() => transform.localScale = Vector3.zero;

        /// <summary>Follows the pause button and the gold: hidden before the fight, while choosing an ability and on the result.</summary>
        public void SetAllowed(bool value) => allowed = value;

        private void LateUpdate()
        {
            var room = StageController.Room;
            if (room == null || !room.IsLoaded) return;

            if (room.RoomData != shownRoom || room.CurrentWaveIndex != shownWave)
            {
                shownRoom = room.RoomData;
                shownWave = room.CurrentWaveIndex;
                Refresh();
            }
            SetVisible(allowed && tracking && !StageController.IsResultFinalized && !(progress.IsBossStep && room.IsWaveSpawned));
            if (!visible) return;

            // Enemies summoned during the fight must not pull the bar back.
            cleared = Mathf.Max(cleared, progress.CountsRooms ? room.RoomCleared : room.WaveCleared);
            float target = FillAt(cleared);
            if (!Mathf.Approximately(fill.fillAmount, target))
                fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, fillSpeed * Time.deltaTime);
        }

        private void Refresh()
        {
            cleared = 0f;
            tracking = StageController.TryGetRunProgress(out progress);
            if (!tracking) return;

            int previousFirst = firstStep;
            firstStep = FirstStepOnTrack();
            for (int i = 0; i < nodes.Length; i++)
            {
                int step = firstStep + i;
                nodes[i].gameObject.SetActive(step <= LastStepOnTrack);
                nodes[i].Bind(step, progress.Step);
            }

            boss.gameObject.SetActive(progress.BossStep > 0);
            farMark.SetActive(progress.BossStep > firstStep + nodes.Length);
            // A new group starts from its own first node.
            if (firstStep != previousFirst) fill.fillAmount = FillAt(0f);
        }

        private int LastStepOnTrack => progress.BossStep > 0 ? progress.BossStep - 1 : progress.Total;

        /// <summary>Steps are shown in groups, counted from the previous boss. The last group ends right before the next boss.</summary>
        private int FirstStepOnTrack()
        {
            int size = nodes.Length, start = progress.SectionStart;
            int group = (progress.Step - start) / size * size + start;
            return Mathf.Max(start, Mathf.Min(group, LastStepOnTrack - size + 1));
        }

        private float FillAt(float part)
        {
            int index = progress.Step - firstStep;
            float from = PositionOf(index);
            return Mathf.Lerp(from, PositionOf(index + 1), part);
        }

        /// <summary>
        /// Reads the drawn positions, so moving a node in the prefab also moves the fill.
        /// Nodes, boss and fill share one parent. World positions are useless here because the hidden track has zero scale.
        /// </summary>
        private float PositionOf(int index)
        {
            var target = index < nodes.Length && nodes[index].gameObject.activeSelf ? nodes[index].transform : boss;
            var bar = fill.rectTransform;
            return Mathf.InverseLerp(bar.rect.xMin, bar.rect.xMax, target.localPosition.x - bar.localPosition.x);
        }

        private void SetVisible(bool value)
        {
            if (visible == value) return;
            visible = value;
            scaling.StopIfExists();
            scaling = transform.DoLocalScale(value ? Vector3.one : Vector3.zero, 0.3f).SetUnscaledTime(true)
                .SetEasing(value ? EasingType.CubicOut : EasingType.CubicIn);
        }
    }
}
