using System.Collections;
using MrX.Abilities;
using MrX.UI;
using TMPro;
using MrX.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrX
{
    public sealed class WheelTrackTrial : MonoBehaviour
    {
        private const string ResourcePath = "Onboarding/Dau banh xe";
#if UNITY_EDITOR
        public const string Request = "ArcBorn.WheelTrack.Play";
        public const string PrefabPath = "Assets/The Archer/Prefabs/UI/Resources/" + ResourcePath + ".prefab";
#endif
        public static bool Active { get; private set; }
        public static bool InRun { get; private set; }
        private static WheelTrackTrial view;
        internal static bool Picking => InRun && view && view.step == Step.Pick;

        private void OnDestroy()
        {
            if (view != this) return;
            view = null;
            Active = InRun = false;
        }

        [Header("Cốt truyện")]
        public GameObject introduction, confirm, victory, defeat;
        public Button chase, skip, goBack, giveUp, journey, retry, exitDefeat;
        public TMP_Text reward;
        [Header("Trong phòng")]
        public RectTransform cloth;
        public GameObject lesson, abilityPicker;
        public TMP_Text hint;
        public Button diagonal, fast, bounce;
        [Header("Phiêu lưu")]
        public GameObject settingsTip, performance;
        public Button reduce, keep;
        [Header("Hướng dẫn đầu game")]
        public Vector3 target = new Vector3(0, 0, -6.5f);
        [Min(.25f)] public float radius = 1.45f;
        [Min(1)] public int fpsThreshold = 25;
        public float reminderDuration = 6f;

        enum Step { Opening, Confirm, Loading, Move, Fire, Pick, Dodge, Fight, Won, Lost, Returning, Menu }
        private Step step, beforeConfirm;
        private bool choiceDone, recommend, leaving;
        private float priorScale;
        private Camera gameCamera;
        private readonly bool[] slow = new bool[20];
        private int bucket, lowCount, frames;
        private float sample;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitTrial()
        {
            view = null;
            Active = InRun = false;
        }

        // GameController calls this once, after the profile has been read. A scene
        // change back to the lobby must never create a second tutorial.
        internal static void BeginIfNeeded()
        {
            if (view || StageDifficultyTrial.IsActive || !WheelTrackTrialReward.ShouldStart) return;
#if UNITY_EDITOR
            bool preview = UnityEditor.SessionState.GetBool(Request, false);
            if (!preview && !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(
                Save.SerializationHelper.VerificationDirectoryKey, ""))) return;
            if (GameController.SaveManager.GetSave<StageSave>("Stage").GetTestingData() != null) return;
#endif
            var source = Resources.Load<GameObject>(ResourcePath);
            if (!source || !source.GetComponent<WheelTrackTrial>())
            {
                Debug.LogError("Missing Wheel Track tutorial prefab.");
                return;
            }
            MenuLanguage.Initialize();
#if UNITY_EDITOR
            if (preview) MenuLanguage.Select("vi");
#endif
            Active = true;
            view = Instantiate(source).GetComponent<WheelTrackTrial>();
            DontDestroyOnLoad(view.gameObject);
            view.Localize();
        }

        private static string Copy(string vi, string en) => MenuLanguage.Code == "vi" ? vi : en;

        private void Localize()
        {
            if (MenuLanguage.Code == "vi") return;
            foreach (var label in GetComponentsInChildren<TMP_Text>(true))
                label.text = EnglishLabel(label.text);
        }

        private static string EnglishLabel(string text) => text switch
        {
            "DẤU BÁNH XE" => "WAGON TRACKS",
            "Chúng đưa dân làng đi rồi!" => "They took the villagers!",
            "Đuổi theo" => "Follow them",
            "Hoàn thành lần đầu nhận 100 vàng" => "Finish the tutorial to earn 100 gold",
            "Bỏ qua" => "Skip",
            "CHỌN KỸ NĂNG" => "CHOOSE A SKILL",
            "Bắn chéo" => "Diagonal shot",
            "Thêm hai mũi tên chéo" => "Fire two extra arrows at an angle",
            "Bắn nhanh" => "Quick shot",
            "Tăng tốc độ bắn" => "Shoot faster",
            "Đạn nảy" => "Ricochet",
            "Đạn nảy sang kẻ địch khác" => "Arrows bounce to another enemy",
            "MỞ ĐƯỢC LỐI RỒI!" => "THE WAY IS CLEAR!",
            "Vết bánh xe dẫn tới Giếng Cạn." => "The tracks lead to the Dry Well.",
            "Về Phiêu lưu" => "Go to Journey",
            "CHƯA MỞ ĐƯỢC LỐI" => "THE PATH IS BLOCKED",
            "Kéo sang bên để né hạt lửa.\nThả tay khi đã an toàn để bắn trả." => "Move sideways to dodge.\nRelease to fire when it is safe.",
            "Thử lại" => "Try again",
            "BỎ QUA HƯỚNG DẪN?" => "SKIP THE TUTORIAL?",
            "Nếu bỏ qua, bạn sẽ không nhận\n100 vàng thưởng lần đầu." => "If you skip, you will miss out\non the 100 gold reward.",
            "Tiếp tục hướng dẫn" => "Keep playing",
            "Bỏ qua, không nhận quà" => "Skip without reward",
            "Chỉnh hiệu ứng ở Cài đặt" => "Effects are in Settings",
            "CHƠI MƯỢT HƠN?" => "SMOOTHER GAMEPLAY?",
            "Trận vừa rồi hơi giật. Bạn muốn\ngiảm hiệu ứng phụ?" => "Your frame rate dropped.\nReduce extra effects?",
            "Vẫn giữ vệt đạn và vùng cảnh báo." => "Shot trails and warnings stay visible.",
            "Giảm hiệu ứng" => "Reduce effects",
            "Giữ nguyên" => "Keep current settings",
            _ => text
        };

        private IEnumerator Start()
        {
            chase.onClick.AddListener(StartRun);
            skip.onClick.AddListener(AskSkip);
            exitDefeat.onClick.AddListener(AskSkip);
            goBack.onClick.AddListener(CancelSkip);
            giveUp.onClick.AddListener(ConfirmSkip);
            diagonal.onClick.AddListener(() => Choose(AbilityType.Weapon_DiagonalShot));
            fast.onClick.AddListener(() => Choose(AbilityType.Weapon_QuickShot));
            bounce.onClick.AddListener(() => Choose(AbilityType.Weapon_Ricochet));
            journey.onClick.AddListener(() => Return(false));
            retry.onClick.AddListener(() => Return(true));
            reduce.onClick.AddListener(() => AnswerPerformance(true));
            keep.onClick.AddListener(() => AnswerPerformance(false));
            yield return new WaitUntil(() => GameController.IsInitialized && GameController.MainMenuScreenBehavior);
            yield return null;
            yield return null;
            if (WheelTrackTrialReward.Resolved) ShowMenu(false);
            else Focus(chase);
        }

        private static void Focus(Button button)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(button ? button.gameObject : null);
        }

        private void AskSkip()
        {
            if (step != Step.Opening && step != Step.Lost) return;
            beforeConfirm = step;
            step = Step.Confirm;
            confirm.SetActive(true);
            Focus(goBack);
        }
        private void CancelSkip()
        {
            if (step != Step.Confirm) return;
            confirm.SetActive(false);
            step = beforeConfirm;
            Focus(step == Step.Opening ? chase : retry);
        }
        private void ConfirmSkip()
        {
            if (step != Step.Confirm || !WheelTrackTrialReward.TrySkip()) return;
            confirm.SetActive(false);
            if (beforeConfirm == Step.Lost) Return(false);
            else ShowMenu(false);
        }

        private void StartRun()
        {
            if ((step != Step.Opening && step != Step.Returning) || WheelTrackTrialReward.Resolved ||
                GameController.IsChangingScene || !GameController.IsInitialized) return;
            InRun = true;
            GameController.LoadWheelTrackTrial();
            if (!GameController.IsChangingScene)
            {
                InRun = false;
                Debug.LogError("Dấu bánh xe chưa thể tải. Kiểm tra vũ khí và danh sách scene.");
                return;
            }
            leaving = false;
            bucket = frames = lowCount = 0;
            sample = 0;
            System.Array.Clear(slow, 0, slow.Length);
            step = Step.Loading;
            introduction.SetActive(false);
            defeat.SetActive(false);
            Focus(null);
        }

        public static IEnumerator WaitForMarker()
        {
            while (!StageController.Player || !StageController.Player.IsPlaying || GameController.IsChangingScene)
            {
                if (!InRun || StageController.IsResultFinalized) yield break;
                yield return null;
            }
            view.gameCamera = Camera.main;
            view.Lesson(Step.Move, Copy("Kéo cần tới mảnh vải đỏ", "Move to the red cloth"));
            view.cloth.gameObject.SetActive(true);
            while (InRun && !StageController.IsResultFinalized)
            {
                var delta = StageController.Player.transform.position - view.target;
                delta.y = 0;
                if (delta.sqrMagnitude <= view.radius * view.radius) break;
                yield return null;
            }
            view.cloth.gameObject.SetActive(false);
            if (InRun && !StageController.IsResultFinalized)
                view.Lesson(Step.Fire, Copy("Thả tay để tự bắn", "Release to shoot automatically"));
        }

        private void LateUpdate()
        {
            if (step != Step.Move || !cloth.gameObject.activeSelf) return;
            if (!gameCamera) gameCamera = Camera.main;
            if (gameCamera) cloth.position = gameCamera.WorldToScreenPoint(target);
        }

        private void Lesson(Step next, string text)
        {
            step = next;
            hint.text = text;
            lesson.SetActive(true);
        }

        public static IEnumerator PickAbility()
        {
            if (!InRun || StageController.IsResultFinalized) yield break;
            while (StageController.GameScreen.HasAnyOpenedPage() || Time.timeScale <= 0)
            {
                if (!InRun || StageController.IsResultFinalized) yield break;
                yield return null;
            }
            view.step = Step.Pick;
            view.choiceDone = false;
            view.lesson.SetActive(false);
            view.priorScale = Time.timeScale;
            Time.timeScale = 0;
            view.abilityPicker.SetActive(true);
            Focus(view.diagonal);
            while (InRun && !view.choiceDone && !StageController.IsResultFinalized) yield return null;
            if (InRun && !StageController.IsResultFinalized)
                view.Lesson(Step.Dodge, Copy("Kéo sang bên để né đạn", "Move sideways to dodge"));
        }

        private void Choose(AbilityType type)
        {
            if (step != Step.Pick || choiceDone || StageController.IsResultFinalized) return;
            var abilities = StageController.AbilitiesManager;
            var data = abilities.AbilitiesDatabase.GetAbility(type);
            if (!data) { Debug.LogError("Thiếu kỹ năng " + type); return; }
            if (abilities.IsAbilityAquired(type)) abilities.IncreaseAbilityLevel(data);
            else abilities.AddAbility(data);
            if (!abilities.IsAbilityAquired(type)) { Debug.LogError("Không thể học " + type); return; }
            choiceDone = true;
            abilityPicker.SetActive(false);
            Focus(null);
            Time.timeScale = priorScale;
        }

        private void Update()
        {
            if (!InRun || !StageController.IsLoaded || !StageController.Room || !StageController.Room.IsLoaded ||
                StageController.IsResultFinalized || !StageController.Player || !StageController.Player.IsPlaying) return;
            bool interrupted = StageController.GameScreen.HasAnyOpenedPage() || Time.timeScale <= 0;
            if (step == Step.Dodge && StageController.Room.CurrentWaveIndex >= 2)
            {
                Lesson(Step.Fight, Copy("Dừng để bắn, di chuyển để né", "Stop to shoot, move to dodge"));
                StartCoroutine(HideFinalTip());
            }
            if (step == Step.Move || step == Step.Fire || step == Step.Dodge)
            {
                if (lesson.activeSelf == interrupted) lesson.SetActive(!interrupted);
                if (step == Step.Move && cloth.gameObject.activeSelf == interrupted) cloth.gameObject.SetActive(!interrupted);
            }
            if (recommend || interrupted || !Application.isFocused || StageController.Room.AliveEnemiesCount == 0 ||
                GameController.IsChangingScene || Time.unscaledDeltaTime > .5f)
            {
                frames = 0; sample = 0; return;
            }
            if (OnDemandRendering.willCurrentFrameRender) frames++;
            sample += Time.unscaledDeltaTime;
            if (sample < .5f) return;
            if (slow[bucket]) lowCount--;
            slow[bucket] = frames < fpsThreshold * sample;
            if (slow[bucket]) lowCount++;
            bucket = (bucket + 1) % slow.Length;
            recommend = lowCount >= 16;
            sample = 0; frames = 0;
        }

        private IEnumerator HideFinalTip()
        {
            yield return new WaitForSeconds(3f);
            if (step == Step.Fight) lesson.SetActive(false);
        }

        public static void Win() => view.Finish(true);
        public static void Lose() => view.Finish(false);

        private void Finish(bool won)
        {
            if (!InRun || step == Step.Won || step == Step.Lost || step == Step.Returning) return;
            Time.timeScale = 0f;
            lesson.SetActive(false);
            cloth.gameObject.SetActive(false);
            abilityPicker.SetActive(false);
            if (won)
            {
                bool paid = WheelTrackTrialReward.TryWin();
                if (!paid) WheelTrackTrialReward.ClearRun();
                reward.text = paid ? "+" + WheelTrackTrialReward.Gold + Copy(" vàng", " gold") : Copy("Đã kết thúc lượt", "Run complete");
                step = Step.Won;
                victory.SetActive(true);
                Focus(journey);
            }
            else
            {
                WheelTrackTrialReward.ClearRun();
                step = Step.Lost;
                defeat.SetActive(true);
                Focus(retry);
            }
        }

        private void Return(bool playAgain)
        {
            if (leaving || !InRun || GameController.IsChangingScene) return;
            leaving = true;
            step = Step.Returning;
            Time.timeScale = 1f;
            InRun = false;
            victory.SetActive(false);
            defeat.SetActive(false);
            StageController.ReturnToMainMenu();
            StartCoroutine(WaitForMenu(playAgain));
        }

        private IEnumerator WaitForMenu(bool playAgain)
        {
            yield return new WaitUntil(() => !GameController.IsChangingScene &&
                SceneManager.GetActiveScene().name == GameController.SceneSettings.MainMenuScene.SceneName &&
                GameController.MainMenuScreenBehavior);
            yield return null;
            if (playAgain) StartRun();
            else ShowMenu(WheelTrackTrialReward.Claimed);
        }

        private void ShowMenu(bool cleared)
        {
            introduction.SetActive(false);
            step = Step.Menu;
            Focus(null);
            var menu = GameController.MainMenuScreenBehavior;
            if (menu && menu.CurrentPage && menu.CurrentPageType != MainMenuPageType.Stages)
                menu.OpenPage(MainMenuPageType.Stages);
            if (!cleared) { Close(); return; }
            if (recommend && !GraphicsEffectsSettings.ReduceEffects)
            {
                performance.SetActive(true);
                Focus(keep);
            }
            else StartCoroutine(ShowTip());
        }
        private IEnumerator ShowTip()
        {
            settingsTip.SetActive(true);
            float until = Time.unscaledTime + reminderDuration;
            var menu = GameController.MainMenuScreenBehavior;
            while (menu && menu.CurrentPage && menu.CurrentPageType == MainMenuPageType.Stages &&
                !menu.SettingsPopup.isActiveAndEnabled && !GameController.IsChangingScene &&
                Time.unscaledTime < until) yield return null;
            Close();
        }

        private void AnswerPerformance(bool yes)
        {
            if (yes) GraphicsEffectsSettings.SetReduceEffects(true);
            Focus(null);
            Close();
        }

        private void Close()
        {
            Active = false;
            Destroy(gameObject);
        }
    }
}
