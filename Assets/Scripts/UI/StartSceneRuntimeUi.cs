using System;
using System.Collections.Generic;
using ClassroomQuiz.Data;
using ClassroomQuiz.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ClassroomQuiz.UI
{
    [System.Serializable]
    public sealed class StartSceneUiRefs
    {
        public Canvas Canvas;
        public GameObject MainPanel;
        public GameObject CharacterPanel;
        public GameObject LeaderboardPanel;
        public GameObject HistoryDetailPanel;
        public GameObject StudyPanel;
        public GameObject SettingsPanel;
        public GameObject RoomHubPanel;
        public GameObject CreateRoomPanel;
        public GameObject JoinRoomPanel;
        public GameObject WaitingRoomPanel;
        public GameObject ConnectingPanel;
        public GameObject QuestionEditorPanel;
        public TMP_Text WelcomeText;
        public TMP_Text MainStatusText;
        public TMP_Text HubStatusText;
        public TMP_Text SettingsStatusText;
        public TMP_Text CreateStatusText;
        public TMP_Text JoinStatusText;
        public TMP_Text WaitingStatusText;
        public TMP_Text LessonSummaryText;
        public TMP_Text RoomCodeText;
        public TMP_Text RosterText;
        public TMP_Text LeaderboardText;
        public TMP_Text HistoryStatusText;
        public TMP_Text HistoryColumnsText;
        public TMP_Text HistoryDetailTitle;
        public TMP_Text StudyDetailTitle;
        public TMP_Text StudyDetailText;
        public TMP_Text StudyStatusText;
        public TMP_Text ConnectingStatusText;
        public TMP_Text EditorStatusText;
        public TMP_Dropdown ModeDropdown;
        public Button[] ModeChoiceButtons;
        public TMP_Text ModeDescriptionText;
        public TMP_Dropdown TeamCountDropdown;
        public Button[] TeamCountButtons;
        public GameObject TeamCountRow;
        public TMP_Dropdown DurationDropdown;
        public Button[] DurationChoiceButtons;
        public TMP_Dropdown LessonDropdown;
        public RectTransform LessonListContent;
        public TMP_Dropdown QuestionSetDropdown;
        public TMP_InputField RoomCodeInput;
        public TMP_InputField RoomNameInput;
        public TMP_InputField ServerAddressInput;
        public TMP_InputField ServerPortInput;
        public TMP_InputField LessonTitleInput;
        public Slider VolumeSlider;
        public Button CreateRoomButton;
        public Button JoinRoomButton;
        public Button SubmitCreateRoomButton;
        public Button SubmitJoinRoomButton;
        public Button EditQuestionsButton;
        public Button SaveSettingsButton;
        public Button StartGameButton;
        public Button AutoAssignTeamsButton;
        public Button QuestionEditorAddButton;
        public Button QuestionEditorSaveButton;
        public Button QuestionEditorCancelButton;
        public RectTransform RosterContent;
        public RectTransform QuestionEditorContent;
        public TMP_Text AvatarPreview;
        public Image AvatarPreviewImage;
        public Image ConnectingProgressFill;
        public Button PlayButton;
        public Button CharacterButton;
        public Button LeaderboardButton;
        public Button SettingsButton;
        public Button ExitButton;
        public Button CharacterBackButton;
        public Button CharacterConfirmButton;
        public Button[] AvatarChoiceButtons;
        public string[] AvatarChoices;
        public Button LeaderboardBackButton;
        public Button SettingsBackButton;
        public Button RoomHubBackButton;
        public Button CreateRoomHubButton;
        public Button FindRoomHubButton;
        public Button CreateBackButton;
        public Button JoinBackButton;
        public Button CopyRoomCodeButton;
        public Button WaitingLeaveButton;
        public Button ConnectingRetryButton;
        public Button ConnectingBackButton;
        public Button StudyButton;
        public Button StudyBackButton;
        public Button StudyToggleAnswersButton;
        public RectTransform HistoryContent;
        public RectTransform HistoryDetailsContent;
        public RectTransform StudyListContent;
    }

    public sealed class QuestionEditorRow
    {
        public TMP_InputField Prompt;
        public TMP_InputField Explanation;
        public TMP_Dropdown CorrectAnswer;
        public int CorrectAnswerIndex;
        public Button[] CorrectAnswerButtons;
        public List<TMP_InputField> Options = new List<TMP_InputField>(4);
        public Button RemoveButton;

        public void SetCorrectAnswerIndex(int index)
        {
            CorrectAnswerIndex = Mathf.Clamp(index, 0, 3);
            if (CorrectAnswer != null)
            {
                CorrectAnswer.SetValueWithoutNotify(CorrectAnswerIndex);
                CorrectAnswer.RefreshShownValue();
            }
            if (CorrectAnswerButtons != null)
            {
                for (var i = 0; i < CorrectAnswerButtons.Length; i++)
                {
                    var btn = CorrectAnswerButtons[i];
                    if (btn == null) continue;
                    var selected = i == CorrectAnswerIndex;
                    var outline = btn.GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                    var img = btn.GetComponent<Image>();
                    if (img != null) img.color = selected ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.9f);
                }
            }
        }

        public LessonQuestionData Build(int lessonId, string lessonTitle, int sequenceIndex)
        {
            var question = new LessonQuestionData
            {
                lessonId = lessonId,
                lessonTitle = lessonTitle,
                questionId = $"lesson-{lessonId}-question-{sequenceIndex}",
                sequenceIndex = sequenceIndex,
                prompt = Prompt != null ? Prompt.text.Trim() : string.Empty,
                correctIndex = Mathf.Clamp(CorrectAnswerIndex, 0, 3),
                explanation = Explanation != null ? Explanation.text.Trim() : string.Empty,
                options = new List<string>(4)
            };
            foreach (var option in Options)
            {
                question.options.Add(option != null ? option.text.Trim() : string.Empty);
            }
            return question;
        }
    }

    public static class StartSceneRuntimeUi
    {
        public static StartSceneUiRefs Build(Transform owner)
        {
            var authoredUi = UnityEngine.Object.FindFirstObjectByType<StartSceneUiReferences>(FindObjectsInactive.Include);
            if (authoredUi != null && authoredUi.References != null)
            {
                EnsureModeControls(authoredUi.References);
                EnsureWaitingRoomControls(authoredUi.References);
                EnsureCharacterAvatarVisuals(authoredUi.References);
                EnsureQuestionEditorControls(authoredUi.References);
                EnsureStudyControls(authoredUi.References);
                return authoredUi.References;
            }

            var refs = new StartSceneUiRefs();
            refs.Canvas = RuntimeUiFactory.CreateCanvas("ClassroomQuiz Start Canvas");
            BuildMain(refs);
            BuildCharacter(refs);
            BuildLeaderboard(refs);
            BuildStudy(refs);
            BuildSettings(refs);
            BuildRoomHub(refs);
            BuildCreateRoom(refs);
            EnsureModeControls(refs);
            BuildJoinRoom(refs);
            BuildWaitingRoom(refs);
            EnsureWaitingRoomControls(refs);
            EnsureCharacterAvatarVisuals(refs);
            BuildConnecting(refs);
            BuildQuestionEditor(refs);
            EnsureQuestionEditorControls(refs);
            EnsureStudyControls(refs);
            ShowOnly(refs, refs.MainPanel);
            refs.Canvas.gameObject.AddComponent<StartSceneUiReferences>().SetReferences(refs);
            return refs;
        }

        public static void EnsureAuthoredControls(StartSceneUiRefs refs)
        {
            if (refs == null) return;
            EnsureModeControls(refs);
            EnsureWaitingRoomControls(refs);
            EnsureCharacterAvatarVisuals(refs);
            EnsureQuestionEditorControls(refs);
            EnsureStudyControls(refs);
        }

        private static void EnsureStudyControls(StartSceneUiRefs refs)
        {
            if (refs == null || refs.StudyPanel == null) return;
            var panel = refs.StudyPanel.transform;

            var title = panel.Find("Study Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.text = "Học tập & Ôn luyện theo bài giảng";
                title.color = RuntimeUiFactory.Gold;
                title.raycastTarget = false;
            }

            if (refs.StudyStatusText != null)
            {
                refs.StudyStatusText.text = "Bám sát nội dung các bài giảng. Không giới hạn thời gian — tự học & ôn tập câu hỏi.";
                refs.StudyStatusText.color = RuntimeUiFactory.Hex("A2D9CE");
                refs.StudyStatusText.raycastTarget = false;
            }

            var listHeading = panel.Find("Study List Heading")?.GetComponent<TMP_Text>();
            if (listHeading != null)
            {
                listHeading.text = "DANH SÁCH BÀI GIẢNG";
                listHeading.color = RuntimeUiFactory.Gold;
                listHeading.raycastTarget = false;
            }

            if (refs.StudyDetailTitle != null)
            {
                refs.StudyDetailTitle.color = RuntimeUiFactory.Gold;
                refs.StudyDetailTitle.raycastTarget = false;
                refs.StudyDetailTitle.fontSize = 26;
                var rt = refs.StudyDetailTitle.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(900, 56);
                rt.anchoredPosition = new Vector2(315, 294);
            }

            // Ensure StudyDetailText lives inside a scrollable viewport and has bright chalk contrast on BoardFrame
            var scrollTransform = panel.Find("Study Article Scroll");
            RectTransform scrollContent = null;
            if (scrollTransform == null)
            {
                scrollContent = RuntimeUiFactory.ScrollContent(panel, "Study Article Scroll", new Vector2(910, 566), new Vector2(315, -18), out _);
                var scrollImg = scrollContent.parent.parent.GetComponent<Image>();
                if (scrollImg != null)
                {
                    scrollImg.color = new Color(0.06f, 0.14f, 0.08f, 0.55f);
                }
            }
            else
            {
                scrollContent = scrollTransform.Find("Viewport/Content") as RectTransform;
                var sRect = scrollTransform.GetComponent<RectTransform>();
                if (sRect != null)
                {
                    sRect.anchorMin = sRect.anchorMax = new Vector2(0.5f, 0.5f);
                    sRect.sizeDelta = new Vector2(910, 566);
                    sRect.anchoredPosition = new Vector2(315, -18);
                }
            }

            if (refs.StudyDetailText != null && scrollContent != null)
            {
                refs.StudyDetailText.transform.SetParent(scrollContent, false);
                refs.StudyDetailText.color = RuntimeUiFactory.Hex("F8F9FA");
                refs.StudyDetailText.fontSize = 20;
                refs.StudyDetailText.richText = true;
                refs.StudyDetailText.alignment = TextAlignmentOptions.TopLeft;
                refs.StudyDetailText.textWrappingMode = TextWrappingModes.Normal;
                refs.StudyDetailText.overflowMode = TextOverflowModes.Overflow;
                refs.StudyDetailText.raycastTarget = false;
                var existingFitter = refs.StudyDetailText.GetComponent<ContentSizeFitter>();
                if (existingFitter != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(existingFitter);
                    else UnityEngine.Object.DestroyImmediate(existingFitter);
                }
            }

            // Toggle answers button for self-practice
            var toggleBtnTransform = panel.Find("Toggle Study Answers");
            if (toggleBtnTransform != null)
            {
                refs.StudyToggleAnswersButton = toggleBtnTransform.GetComponent<Button>();
            }
            else
            {
                refs.StudyToggleAnswersButton = RuntimeUiFactory.Button(panel, "Toggle Study Answers", "Hiện đáp án & giải thích",
                    new Vector2(340, 48), new Vector2(315, -346), RuntimeUiFactory.Gold, null, fontSize: 18);
            }
            if (refs.StudyToggleAnswersButton != null)
            {
                var r = refs.StudyToggleAnswersButton.GetComponent<RectTransform>();
                if (r != null)
                {
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(340, 48);
                    r.anchoredPosition = new Vector2(315, -346);
                }
                var lbl = refs.StudyToggleAnswersButton.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.raycastTarget = false;
                refs.StudyToggleAnswersButton.transform.SetAsLastSibling();
            }

            if (refs.StudyBackButton != null)
            {
                var lbl = refs.StudyBackButton.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.raycastTarget = false;
                refs.StudyBackButton.transform.SetAsLastSibling();
            }
        }

        private static void EnsureQuestionEditorControls(StartSceneUiRefs refs)
        {
            if (refs == null || refs.QuestionEditorPanel == null) return;

            var panel = refs.QuestionEditorPanel.transform;
            var title = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.color = RuntimeUiFactory.Gold;
                title.raycastTarget = false;
            }
            var nameLabel = panel.Find("Lesson Name Label")?.GetComponent<TMP_Text>();
            if (nameLabel != null)
            {
                nameLabel.color = Color.white;
                nameLabel.raycastTarget = false;
            }

            // Fix overlapping footer layout so EditorStatusText NEVER blocks Add/Save buttons
            if (refs.QuestionEditorAddButton != null)
            {
                var r = refs.QuestionEditorAddButton.GetComponent<RectTransform>();
                if (r != null)
                {
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(260, 56);
                    r.anchoredPosition = new Vector2(-520, -390);
                }
                refs.QuestionEditorAddButton.transform.SetAsLastSibling();
                var lbl = refs.QuestionEditorAddButton.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.raycastTarget = false;
            }

            if (refs.QuestionEditorSaveButton != null)
            {
                var r = refs.QuestionEditorSaveButton.GetComponent<RectTransform>();
                if (r != null)
                {
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(240, 56);
                    r.anchoredPosition = new Vector2(530, -390);
                }
                refs.QuestionEditorSaveButton.transform.SetAsLastSibling();
                var lbl = refs.QuestionEditorSaveButton.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.raycastTarget = false;
            }

            if (refs.EditorStatusText != null)
            {
                var r = refs.EditorStatusText.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(740, 58);
                r.anchoredPosition = new Vector2(0, -390);
                refs.EditorStatusText.raycastTarget = false;
                refs.EditorStatusText.color = Color.white;
                refs.EditorStatusText.alignment = TextAlignmentOptions.Center;
            }

            if (refs.QuestionEditorCancelButton != null)
            {
                var lbl = refs.QuestionEditorCancelButton.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.raycastTarget = false;
                refs.QuestionEditorCancelButton.transform.SetAsLastSibling();
            }

            if (refs.QuestionEditorContent != null)
            {
                var scroll = panel.Find("Question Editor Scroll") as RectTransform;
                if (scroll != null)
                {
                    scroll.sizeDelta = new Vector2(1320, 640);
                    scroll.anchoredPosition = new Vector2(0, 10);
                }
            }
        }

        private static void EnsureModeControls(StartSceneUiRefs refs)
        {
            if (refs == null || refs.ModeDropdown == null) return;
            var currentIndex = Mathf.Clamp(refs.ModeDropdown.value, 0, 2);
            refs.ModeDropdown.ClearOptions();
            refs.ModeDropdown.AddOptions(new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData("Kiểm tra"),
                new TMP_Dropdown.OptionData("Đấu tổ đội"),
                new TMP_Dropdown.OptionData("Đoàn kết")
            });
            refs.ModeDropdown.SetValueWithoutNotify(currentIndex);
            refs.ModeDropdown.RefreshShownValue();

            var parent = refs.ModeDropdown.transform.parent;
            if (parent == null) return;

            // Hide the fragile TMP_Dropdown and replace with direct, crisp, single-click 3D mode buttons
            refs.ModeDropdown.gameObject.SetActive(false);

            var modeLabels = new[] { "Kiểm tra", "Đấu tổ đội", "Đoàn kết" };
            var modeRow = parent.Find("Mode Choice Row");
            if (modeRow == null)
            {
                var rowGo = new GameObject("Mode Choice Row", typeof(RectTransform));
                rowGo.transform.SetParent(parent, false);
                modeRow = rowGo.transform;
            }
            var modeRowRect = modeRow.GetComponent<RectTransform>();
            modeRowRect.anchorMin = modeRowRect.anchorMax = new Vector2(0.5f, 0.5f);
            modeRowRect.sizeDelta = new Vector2(520, 62);
            modeRowRect.anchoredPosition = new Vector2(0, 118);
            modeRow.gameObject.SetActive(true);

            var modeColors = new[] { RuntimeUiFactory.Blue, RuntimeUiFactory.Purple, RuntimeUiFactory.Cyan };
            refs.ModeChoiceButtons = new Button[modeLabels.Length];
            for (var i = 0; i < modeLabels.Length; i++)
            {
                var btnName = $"Mode Button {i}";
                var existingBtn = modeRow.Find(btnName);
                Button btn;
                if (existingBtn != null)
                {
                    btn = existingBtn.GetComponent<Button>();
                }
                else
                {
                    btn = RuntimeUiFactory.Button(modeRow, btnName, modeLabels[i], new Vector2(164, 54), Vector2.zero, modeColors[i], null, fontSize: 19);
                }
                var bRect = btn.GetComponent<RectTransform>();
                if (bRect != null)
                {
                    bRect.anchorMin = bRect.anchorMax = new Vector2(0.5f, 0.5f);
                    bRect.sizeDelta = new Vector2(164, 54);
                    bRect.anchoredPosition = new Vector2(-174 + i * 174, 0);
                }
                var bTxt = btn.GetComponentInChildren<TMP_Text>(true);
                if (bTxt != null)
                {
                    bTxt.text = modeLabels[i];
                    bTxt.fontSize = 19;
                    bTxt.raycastTarget = false;
                }
                var outline = btn.GetComponent<Outline>() ?? btn.gameObject.AddComponent<Outline>();
                outline.effectColor = RuntimeUiFactory.Gold;
                outline.effectDistance = new Vector2(4, -4);
                outline.enabled = i == currentIndex;
                btn.interactable = true;
                refs.ModeChoiceButtons[i] = btn;
            }

            var descTransform = parent.Find("Mode Description");
            if (descTransform != null)
            {
                refs.ModeDescriptionText = descTransform.GetComponent<TMP_Text>();
            }
            else
            {
                refs.ModeDescriptionText = RuntimeUiFactory.Label(parent, "Mode Description", "Kiểm tra cá nhân — trả lời nhanh, điểm cao.", new Vector2(520, 32), new Vector2(0, 74), 16, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            }
            if (refs.ModeDescriptionText != null)
            {
                refs.ModeDescriptionText.rectTransform.anchoredPosition = new Vector2(0, 74);
                refs.ModeDescriptionText.raycastTarget = false;
            }

            // Ensure Team Count Row with direct 2/3/4 team buttons (no dropdown popup bug)
            if (refs.TeamCountRow == null)
            {
                var existingRow = parent.Find("Team Count Row");
                if (existingRow != null)
                {
                    refs.TeamCountRow = existingRow.gameObject;
                    refs.TeamCountDropdown = existingRow.GetComponentInChildren<TMP_Dropdown>(true);
                }
            }
            if (refs.TeamCountRow == null)
            {
                refs.TeamCountRow = new GameObject("Team Count Row", typeof(RectTransform));
                refs.TeamCountRow.transform.SetParent(parent, false);
                RuntimeUiFactory.Label(refs.TeamCountRow.transform, "Team Count Label", "Số đội", new Vector2(520, 28), new Vector2(0, 28), 18, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
                refs.TeamCountDropdown = RuntimeUiFactory.Dropdown(refs.TeamCountRow.transform, "Team Count Dropdown", new[] { "2 đội", "3 đội", "4 đội" }, new Vector2(500, 48), new Vector2(0, -14));
            }

            var rowRect = refs.TeamCountRow.GetComponent<RectTransform>();
            if (rowRect != null)
            {
                rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0.5f);
                rowRect.sizeDelta = new Vector2(520, 82);
                rowRect.anchoredPosition = new Vector2(0, 20);
            }
            if (refs.TeamCountDropdown != null)
            {
                refs.TeamCountDropdown.gameObject.SetActive(false);
            }

            var teamLabels = new[] { "2 đội", "3 đội", "4 đội" };
            refs.TeamCountButtons = new Button[teamLabels.Length];
            var selectedTeamIdx = refs.TeamCountDropdown != null ? Mathf.Clamp(refs.TeamCountDropdown.value, 0, 2) : 0;
            for (var i = 0; i < teamLabels.Length; i++)
            {
                var tBtnName = $"Team Count Button {i}";
                var existingTBtn = refs.TeamCountRow.transform.Find(tBtnName);
                Button tBtn = existingTBtn != null
                    ? existingTBtn.GetComponent<Button>()
                    : RuntimeUiFactory.Button(refs.TeamCountRow.transform, tBtnName, teamLabels[i], new Vector2(154, 44), Vector2.zero, RuntimeUiFactory.Purple, null, fontSize: 18);
                var tRect = tBtn.GetComponent<RectTransform>();
                if (tRect != null)
                {
                    tRect.anchorMin = tRect.anchorMax = new Vector2(0.5f, 0.5f);
                    tRect.sizeDelta = new Vector2(154, 44);
                    tRect.anchoredPosition = new Vector2(-168 + i * 168, -14);
                }
                var tTxt = tBtn.GetComponentInChildren<TMP_Text>(true);
                if (tTxt != null)
                {
                    tTxt.text = teamLabels[i];
                    tTxt.raycastTarget = false;
                }
                var tOutline = tBtn.GetComponent<Outline>() ?? tBtn.gameObject.AddComponent<Outline>();
                tOutline.effectColor = RuntimeUiFactory.Gold;
                tOutline.effectDistance = new Vector2(3, -3);
                tOutline.enabled = i == selectedTeamIdx;
                tBtn.interactable = true;
                refs.TeamCountButtons[i] = tBtn;
            }

            MoveExistingControl(parent, "Room Name", new Vector2(0, 226));
            MoveExistingControl(parent, "Mode Label", new Vector2(0, 170));
            MoveExistingControl(parent, "Duration Label", new Vector2(0, -52));
            MoveExistingControl(parent, "Duration Dropdown", new Vector2(0, -98));
            MoveExistingControl(parent, "Teacher Note", new Vector2(0, -198));

            // Replace fragile DurationDropdown with direct 1-click buttons (5s, 10s, 15s, 20s)
            if (refs.DurationDropdown != null)
            {
                refs.DurationDropdown.gameObject.SetActive(false);
                var durRow = parent.Find("Duration Choice Row");
                if (durRow == null)
                {
                    var durGo = new GameObject("Duration Choice Row", typeof(RectTransform));
                    durGo.transform.SetParent(parent, false);
                    durRow = durGo.transform;
                }
                var durRowRect = durRow.GetComponent<RectTransform>();
                durRowRect.anchorMin = durRowRect.anchorMax = new Vector2(0.5f, 0.5f);
                durRowRect.sizeDelta = new Vector2(520, 56);
                durRowRect.anchoredPosition = new Vector2(0, -100);
                durRow.gameObject.SetActive(true);

                var durLabels = new[] { "5 giây", "10 giây", "15 giây", "20 giây" };
                refs.DurationChoiceButtons = new Button[durLabels.Length];
                var curDurIdx = Mathf.Clamp(refs.DurationDropdown.value, 0, durLabels.Length - 1);
                for (var i = 0; i < durLabels.Length; i++)
                {
                    var dBtnName = $"Duration Button {i}";
                    var existingDBtn = durRow.Find(dBtnName);
                    Button dBtn = existingDBtn != null
                        ? existingDBtn.GetComponent<Button>()
                        : RuntimeUiFactory.Button(durRow, dBtnName, durLabels[i], new Vector2(122, 46), Vector2.zero, RuntimeUiFactory.Cyan, null, fontSize: 17);
                    var dRect = dBtn.GetComponent<RectTransform>();
                    if (dRect != null)
                    {
                        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0.5f);
                        dRect.sizeDelta = new Vector2(122, 46);
                        dRect.anchoredPosition = new Vector2(-195 + i * 130, 0);
                    }
                    var dTxt = dBtn.GetComponentInChildren<TMP_Text>(true);
                    if (dTxt != null)
                    {
                        dTxt.text = durLabels[i];
                        dTxt.fontSize = 17;
                        dTxt.raycastTarget = false;
                    }
                    var dOutline = dBtn.GetComponent<Outline>() ?? dBtn.gameObject.AddComponent<Outline>();
                    dOutline.effectColor = RuntimeUiFactory.Gold;
                    dOutline.effectDistance = new Vector2(3, -3);
                    dOutline.enabled = i == curDurIdx;
                    dBtn.interactable = true;
                    refs.DurationChoiceButtons[i] = dBtn;
                }
            }

            // Replace fragile LessonDropdown with a scrollable direct-click lesson list
            EnsureLessonPickerControls(refs);

            refs.TeamCountRow.SetActive(currentIndex == 1);
        }

        private static void EnsureLessonPickerControls(StartSceneUiRefs refs)
        {
            if (refs == null || refs.LessonDropdown == null) return;
            var rightCol = refs.LessonDropdown.transform.parent;
            if (rightCol == null) return;

            refs.LessonDropdown.gameObject.SetActive(false);
            if (refs.QuestionSetDropdown != null) refs.QuestionSetDropdown.gameObject.SetActive(false);
            var qsLabel = rightCol.Find("Question Set Label");
            if (qsLabel != null) qsLabel.gameObject.SetActive(false);

            MoveExistingControl(rightCol, "Lesson Label", new Vector2(0, 224));
            var lessonLabel = rightCol.Find("Lesson Label")?.GetComponent<TMP_Text>();
            if (lessonLabel != null)
            {
                lessonLabel.text = "Chọn bài giảng (cuộn & bấm chọn)";
                lessonLabel.raycastTarget = false;
            }

            var existingScroll = rightCol.Find("Lesson Choice Scroll");
            if (existingScroll != null)
            {
                var content = existingScroll.Find("Viewport/Content") as RectTransform;
                if (content != null)
                {
                    refs.LessonListContent = content;
                }
                existingScroll.gameObject.SetActive(true);
                var sRect = existingScroll.GetComponent<RectTransform>();
                if (sRect != null)
                {
                    sRect.anchorMin = sRect.anchorMax = new Vector2(0.5f, 0.5f);
                    sRect.sizeDelta = new Vector2(540, 352);
                    sRect.anchoredPosition = new Vector2(0, 18);
                }
            }
            else
            {
                refs.LessonListContent = RuntimeUiFactory.ScrollContent(rightCol, "Lesson Choice Scroll", new Vector2(540, 352), new Vector2(0, 18), out _);
                var scrollImg = refs.LessonListContent.parent.parent.GetComponent<Image>();
                if (scrollImg != null)
                {
                    scrollImg.color = new Color(0.95f, 0.97f, 1f, 0.92f);
                }
            }

            MoveExistingControl(rightCol, "Edit Questions", new Vector2(0, -206));
        }

        private static void EnsureDropdownSorting(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;
            var caption = dropdown.captionText;
            if (caption != null) caption.raycastTarget = false;
            var arrow = dropdown.transform.Find("Arrow");
            if (arrow != null)
            {
                var arrowText = arrow.GetComponent<TMP_Text>();
                if (arrowText != null) arrowText.raycastTarget = false;
            }
            if (dropdown.template != null)
            {
                var item = dropdown.template.Find("Viewport/Content/Item");
                if (item != null)
                {
                    var toggle = item.GetComponent<Toggle>();
                    if (toggle != null)
                    {
                        toggle.interactable = true;
                        if (toggle.targetGraphic != null) toggle.targetGraphic.raycastTarget = true;
                    }
                    var itemLabel = item.Find("Item Label");
                    if (itemLabel != null)
                    {
                        var labelText = itemLabel.GetComponent<TMP_Text>();
                        if (labelText != null) labelText.raycastTarget = false;
                    }
                }
            }
        }

        private static void EnsureCharacterAvatarVisuals(StartSceneUiRefs refs)
        {
            if (refs == null || refs.CharacterPanel == null) return;

            var card = refs.CharacterPanel.transform.Find("Card");
            if (card != null)
            {
                var cardRect = card.GetComponent<RectTransform>();
                if (cardRect != null)
                {
                    cardRect.sizeDelta = new Vector2(1140, 820);
                }
            }

            MoveExistingControl(refs.CharacterPanel.transform, "Title", new Vector2(0, 336));
            MoveExistingControl(refs.CharacterPanel.transform, "Hint", new Vector2(0, 286));
            var title = refs.CharacterPanel.transform.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) title.text = "Chọn nhân vật (2 Nam · 2 Nữ)";
            var hint = refs.CharacterPanel.transform.Find("Hint")?.GetComponent<TMP_Text>();
            if (hint != null) hint.text = "Chọn nhân vật bên dưới — avatar tương ứng sẽ hiển thị trong phòng học và bảng xếp hạng.";

            if (refs.AvatarPreview != null)
            {
                var previewRect = refs.AvatarPreview.rectTransform;
                refs.AvatarPreviewImage = ClassroomQuizAvatarCatalog.EnsureChildImage(
                    refs.CharacterPanel.transform,
                    "Avatar Preview Sprite",
                    new Vector2(180, 180),
                    new Vector2(0, 166));
                var savedAvatar = ClassroomQuizAvatarCatalog.NormalizeStudentKey(ClassroomQuizPreferences.GetString("ClassroomQuiz.Avatar", "A"));
                var avatarSprite = ClassroomQuizAvatarCatalog.GetStudentSprite(savedAvatar);
                if (avatarSprite != null && refs.AvatarPreviewImage != null)
                {
                    refs.AvatarPreviewImage.sprite = avatarSprite;
                    refs.AvatarPreviewImage.color = Color.white;
                    refs.AvatarPreview.fontSize = 23;
                    refs.AvatarPreview.color = RuntimeUiFactory.Gold;
                    refs.AvatarPreview.text = $"Avatar của bạn: {ClassroomQuizAvatarCatalog.DisplayNameForKey(savedAvatar)}";
                    previewRect.sizeDelta = new Vector2(560, 42);
                    previewRect.anchoredPosition = new Vector2(0, 50);
                }
            }

            if (refs.AvatarChoiceButtons == null || refs.AvatarChoices == null) return;
            for (var i = 0; i < refs.AvatarChoiceButtons.Length && i < refs.AvatarChoices.Length; i++)
            {
                var button = refs.AvatarChoiceButtons[i];
                if (button == null) continue;
                var key = ClassroomQuizAvatarCatalog.NormalizeStudentKey(refs.AvatarChoices[i]);
                var charSprite = ClassroomQuizAvatarCatalog.GetStudentCharacterSprite(key);
                var btnRect = button.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    btnRect.sizeDelta = new Vector2(174, 232);
                    btnRect.anchoredPosition = new Vector2(-300 + i * 200, -104);
                }

                if (charSprite != null)
                {
                    var img = button.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = charSprite;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = Color.white;
                    }
                    button.colors = new ColorBlock
                    {
                        normalColor = Color.white,
                        highlightedColor = new Color(1f, 1f, 0.92f, 1f),
                        pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f),
                        selectedColor = Color.white,
                        disabledColor = new Color(1f, 1f, 1f, 0.45f),
                        colorMultiplier = 1f,
                        fadeDuration = 0.1f
                    };
                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    if (label != null)
                    {
                        label.text = string.Empty;
                        label.raycastTarget = false;
                    }
                }

                var outline = button.GetComponent<Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = RuntimeUiFactory.Hex("F1C40F");
                outline.effectDistance = new Vector2(6, -6);
            }

            if (refs.CharacterConfirmButton != null)
            {
                var confirmRect = refs.CharacterConfirmButton.GetComponent<RectTransform>();
                if (confirmRect != null) confirmRect.anchoredPosition = new Vector2(0, -304);
            }
        }

        private static void MoveExistingControl(Transform parent, string childName, Vector2 position)
        {
            var child = parent.Find(childName);
            if (child == null) return;
            var rect = child.GetComponent<RectTransform>();
            if (rect != null) rect.anchoredPosition = position;
        }

        private static void EnsureWaitingRoomControls(StartSceneUiRefs refs)
        {
            if (refs == null || refs.AutoAssignTeamsButton != null || refs.StartGameButton == null) return;
            var parent = refs.StartGameButton.transform.parent;
            if (parent == null) return;
            refs.AutoAssignTeamsButton = RuntimeUiFactory.Button(parent, "Auto Assign Teams", "Tự chia đội", new Vector2(250, 56), new Vector2(-150, -340), RuntimeUiFactory.Purple, null, fontSize: 20);
            refs.AutoAssignTeamsButton.gameObject.SetActive(false);
        }

        private static GameObject Screen(StartSceneUiRefs refs, string name, Color color)
        {
            var image = RuntimeUiFactory.Panel(refs.Canvas.transform, name, Vector2.zero, Vector2.zero, color);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            var bgSprite = Resources.Load<Sprite>("ClassroomQuiz/Sprites/BackgroundLobby");
            if (bgSprite != null)
            {
                image.sprite = bgSprite;
                image.color = Color.white;
                image.type = Image.Type.Simple;
            }
            return image.gameObject;
        }

        private static Image Card(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var image = RuntimeUiFactory.Panel(parent, name, size, position, RuntimeUiFactory.Surface);
            image.raycastTarget = true;
            var board = Resources.Load<Sprite>("ClassroomQuiz/Sprites/BoardFrame");
            if (board != null)
            {
                image.sprite = board;
                image.color = Color.white;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private static void BuildMain(StartSceneUiRefs refs)
        {
            refs.MainPanel = Screen(refs, "Main Menu", RuntimeUiFactory.Background);
            Card(refs.MainPanel.transform, "Main Card", new Vector2(910, 900), Vector2.zero);
            RuntimeUiFactory.Label(refs.MainPanel.transform, "Brand", "CLASSROOMQUIZ", new Vector2(740, 46), new Vector2(0, 365), 26, RuntimeUiFactory.Cyan, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.MainPanel.transform, "Title", "Lớp học của bạn, cùng một nhịp", new Vector2(800, 74), new Vector2(0, 295), 42, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.MainPanel.transform, "Subtitle", "Học tập tương tác qua TCP trong mạng LAN", new Vector2(780, 46), new Vector2(0, 244), 22, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.WelcomeText = RuntimeUiFactory.Label(refs.MainPanel.transform, "Welcome", "Xin chào Guest", new Vector2(760, 44), new Vector2(0, 192), 22, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.PlayButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Play", "Chơi / Kết nối", new Vector2(660, 62), new Vector2(0, 142), RuntimeUiFactory.Gold, null);
            refs.StudyButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Study", "Học tập và ôn luyện", new Vector2(660, 62), new Vector2(0, 66), RuntimeUiFactory.Cyan, null);
            refs.CharacterButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Character", "Chọn nhân vật", new Vector2(660, 62), new Vector2(0, -10), RuntimeUiFactory.Blue, null);
            refs.LeaderboardButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Played Rooms", "Phòng đã chơi", new Vector2(660, 62), new Vector2(0, -86), RuntimeUiFactory.Purple, null);
            refs.SettingsButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Settings", "Cài đặt máy chủ", new Vector2(660, 62), new Vector2(0, -162), RuntimeUiFactory.Orange, null);
            refs.ExitButton = RuntimeUiFactory.Button(refs.MainPanel.transform, "Exit", "Thoát", new Vector2(660, 62), new Vector2(0, -238), RuntimeUiFactory.Red, null);
            refs.MainStatusText = RuntimeUiFactory.Label(refs.MainPanel.transform, "Status", "", new Vector2(800, 54), new Vector2(0, -350), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
        }

        private static void BuildCharacter(StartSceneUiRefs refs)
        {
            refs.CharacterPanel = Screen(refs, "Character Screen", RuntimeUiFactory.Background);
            Card(refs.CharacterPanel.transform, "Card", new Vector2(1000, 720), Vector2.zero);
            RuntimeUiFactory.Label(refs.CharacterPanel.transform, "Title", "Chọn avatar", new Vector2(820, 72), new Vector2(0, 270), 42, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.CharacterPanel.transform, "Hint", "Avatar được lưu vào tài khoản của bạn.", new Vector2(820, 44), new Vector2(0, 218), 20, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.AvatarPreview = RuntimeUiFactory.Label(refs.CharacterPanel.transform, "Avatar Preview", "A", new Vector2(220, 190), new Vector2(0, 90), 96, RuntimeUiFactory.Blue, TextAlignmentOptions.Center, true);
            var avatars = new[] { "A", "B", "C", "D" };
            refs.AvatarChoices = avatars;
            refs.AvatarChoiceButtons = new Button[avatars.Length];
            for (var i = 0; i < avatars.Length; i++)
            {
                var avatar = avatars[i];
                var button = RuntimeUiFactory.Button(refs.CharacterPanel.transform, $"Avatar {avatar}", avatar, new Vector2(120, 70), new Vector2(-240 + i * 160, -50), RuntimeUiFactory.Purple, null, fontSize: 30);
                var outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = RuntimeUiFactory.Hex("39FF88");
                outline.effectDistance = new Vector2(5, -5);
                outline.enabled = false;
                refs.AvatarChoiceButtons[i] = button;
            }
            refs.CharacterConfirmButton = RuntimeUiFactory.Button(refs.CharacterPanel.transform, "Confirm Avatar", "Xác nhận nhân vật", new Vector2(360, 62), new Vector2(0, -178), RuntimeUiFactory.Green, null);
            refs.CharacterBackButton = RuntimeUiFactory.Button(refs.CharacterPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        private static void BuildLeaderboard(StartSceneUiRefs refs)
        {
            refs.LeaderboardPanel = Screen(refs, "Played Rooms", RuntimeUiFactory.Background);
            Card(refs.LeaderboardPanel.transform, "Card", new Vector2(1680, 930), Vector2.zero);
            RuntimeUiFactory.Label(refs.LeaderboardPanel.transform, "Title", "Phòng đã chơi", new Vector2(1400, 70), new Vector2(0, 410), 38, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.HistoryStatusText = RuntimeUiFactory.Label(refs.LeaderboardPanel.transform, "History Status", "", new Vector2(1420, 40), new Vector2(0, 360), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.HistoryColumnsText = RuntimeUiFactory.Label(refs.LeaderboardPanel.transform, "History Columns", "TÊN PHÒNG                         CHỦ PHÒNG                     MÃ THAM GIA                NGÀY TẠO                 HẠNG CỦA BẠN", new Vector2(1500, 48), new Vector2(0, 310), 17, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.HistoryContent = RuntimeUiFactory.ScrollContent(refs.LeaderboardPanel.transform, "Room History Scroll", new Vector2(1520, 700), new Vector2(0, -48), out _);
            refs.HistoryDetailPanel = new GameObject("Room History Detail", typeof(RectTransform));
            refs.HistoryDetailPanel.transform.SetParent(refs.LeaderboardPanel.transform, false);
            refs.HistoryDetailPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(1560, 770);
            refs.HistoryDetailPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -10);
            refs.HistoryDetailTitle = RuntimeUiFactory.Label(refs.HistoryDetailPanel.transform, "Room Detail Title", "Chi tiết phòng", new Vector2(1450, 56), new Vector2(0, 350), 28, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.HistoryDetailPanel.transform, "Detail Columns", "TÊN HIỂN THỊ                       TOP                ĐÚNG / SAI / BỎ QUA                THỜI GIAN                ĐIỂM", new Vector2(1480, 46), new Vector2(0, 300), 17, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.HistoryDetailsContent = RuntimeUiFactory.ScrollContent(refs.HistoryDetailPanel.transform, "Room Detail Scroll", new Vector2(1500, 650), new Vector2(0, -35), out _);
            refs.HistoryDetailPanel.SetActive(false);
            refs.LeaderboardBackButton = RuntimeUiFactory.Button(refs.LeaderboardPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        private static void BuildStudy(StartSceneUiRefs refs)
        {
            refs.StudyPanel = Screen(refs, "Study Library", RuntimeUiFactory.Background);
            Card(refs.StudyPanel.transform, "Study Card", new Vector2(1680, 930), Vector2.zero);
            RuntimeUiFactory.Label(refs.StudyPanel.transform, "Study Title", "Thư viện học tập", new Vector2(1400, 70), new Vector2(0, 410), 38, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.StudyStatusText = RuntimeUiFactory.Label(refs.StudyPanel.transform, "Study Status", "Không giới hạn thời gian. Các ví dụ ở đây tách riêng khỏi câu hỏi trong phòng.", new Vector2(1420, 40), new Vector2(0, 360), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            RuntimeUiFactory.Label(refs.StudyPanel.transform, "Study List Heading", "CHỦ ĐỀ", new Vector2(430, 42), new Vector2(-570, 315), 19, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.StudyListContent = RuntimeUiFactory.ScrollContent(refs.StudyPanel.transform, "Study Topics Scroll", new Vector2(500, 700), new Vector2(-570, -48), out _);
            Card(refs.StudyPanel.transform, "Study Article Card", new Vector2(990, 748), new Vector2(315, -38));
            refs.StudyDetailTitle = RuntimeUiFactory.Label(refs.StudyPanel.transform, "Study Article Title", "Chọn một chủ đề để học", new Vector2(900, 64), new Vector2(315, 292), 28, RuntimeUiFactory.Blue, TextAlignmentOptions.Center, true);
            refs.StudyDetailText = RuntimeUiFactory.Label(refs.StudyPanel.transform, "Study Article Text", "", new Vector2(870, 610), new Vector2(315, -28), 23, RuntimeUiFactory.Navy, TextAlignmentOptions.TopLeft);
            refs.StudyDetailText.overflowMode = TextOverflowModes.Overflow;
            refs.StudyBackButton = RuntimeUiFactory.Button(refs.StudyPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        private static void BuildSettings(StartSceneUiRefs refs)
        {
            refs.SettingsPanel = Screen(refs, "Settings Screen", RuntimeUiFactory.Background);
            Card(refs.SettingsPanel.transform, "Card", new Vector2(1040, 800), Vector2.zero);
            RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Title", "Cài đặt kết nối", new Vector2(900, 70), new Vector2(0, 310), 40, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Address Label", "Địa chỉ server", new Vector2(360, 40), new Vector2(-230, 225), 20, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.ServerAddressInput = RuntimeUiFactory.Input(refs.SettingsPanel.transform, "Server Address", "127.0.0.1", new Vector2(500, 58), new Vector2(170, 225));
            RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Port Label", "Cổng TCP", new Vector2(360, 40), new Vector2(-230, 140), 20, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.ServerPortInput = RuntimeUiFactory.Input(refs.SettingsPanel.transform, "Server Port", "7777", new Vector2(500, 58), new Vector2(170, 140), TMP_InputField.ContentType.IntegerNumber);
            RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Volume Label", "Âm lượng", new Vector2(360, 40), new Vector2(-230, 48), 20, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.VolumeSlider = RuntimeUiFactory.Slider(refs.SettingsPanel.transform, "Volume Slider", new Vector2(500, 40), new Vector2(170, 48), 0, 1, 1);
            RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Lan Note", "Mặc định 127.0.0.1. Máy khác trong LAN cần dùng IPv4 của máy chạy server.", new Vector2(820, 86), new Vector2(0, -50), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.SettingsStatusText = RuntimeUiFactory.Label(refs.SettingsPanel.transform, "Settings Status", "", new Vector2(820, 42), new Vector2(0, -112), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.SaveSettingsButton = RuntimeUiFactory.Button(refs.SettingsPanel.transform, "Save Settings", "Lưu cài đặt", new Vector2(320, 62), new Vector2(-180, -175), RuntimeUiFactory.Blue, null);
            refs.SettingsBackButton = RuntimeUiFactory.Button(refs.SettingsPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        private static void BuildRoomHub(StartSceneUiRefs refs)
        {
            refs.RoomHubPanel = Screen(refs, "Room Hub", RuntimeUiFactory.Background);
            Card(refs.RoomHubPanel.transform, "Card", new Vector2(1040, 760), Vector2.zero);
            RuntimeUiFactory.Label(refs.RoomHubPanel.transform, "Title", "Chọn cách tham gia", new Vector2(900, 72), new Vector2(0, 270), 40, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.RoomHubPanel.transform, "Connected", "Đã kết nối TCP với server", new Vector2(800, 44), new Vector2(0, 210), 20, RuntimeUiFactory.Green, TextAlignmentOptions.Center, true);
            refs.CreateRoomHubButton = RuntimeUiFactory.Button(refs.RoomHubPanel.transform, "Create Room", "Tạo phòng mới", new Vector2(700, 82), new Vector2(0, 90), RuntimeUiFactory.Blue, null, fontSize: 30);
            refs.FindRoomHubButton = RuntimeUiFactory.Button(refs.RoomHubPanel.transform, "Find Room", "Tìm / tham gia phòng", new Vector2(700, 82), new Vector2(0, -18), RuntimeUiFactory.Cyan, null, fontSize: 30);
            refs.RoomHubBackButton = RuntimeUiFactory.Button(refs.RoomHubPanel.transform, "Back To Menu", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
            refs.HubStatusText = RuntimeUiFactory.Label(refs.RoomHubPanel.transform, "Status", "", new Vector2(880, 65), new Vector2(0, -260), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
        }

        private static void BuildCreateRoom(StartSceneUiRefs refs)
        {
            refs.CreateRoomPanel = Screen(refs, "Create Room", RuntimeUiFactory.Background);
            Card(refs.CreateRoomPanel.transform, "Card", new Vector2(1480, 900), Vector2.zero);
            RuntimeUiFactory.Label(refs.CreateRoomPanel.transform, "Title", "Tạo phòng học", new Vector2(1300, 66), new Vector2(0, 382), 38, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            var left = Card(refs.CreateRoomPanel.transform, "Left Column", new Vector2(620, 550), new Vector2(-330, 50));
            var right = Card(refs.CreateRoomPanel.transform, "Right Column", new Vector2(620, 550), new Vector2(330, 50));
            left.color = RuntimeUiFactory.Hex("F8FBFE");
            right.color = RuntimeUiFactory.Hex("F8FBFE");

            refs.RoomNameInput = RuntimeUiFactory.Input(left.transform, "Room Name", "Tên phòng (mặc định theo bài học)", new Vector2(500, 54), new Vector2(0, 255));
            RuntimeUiFactory.Label(left.transform, "Mode Label", "Chế độ", new Vector2(500, 40), new Vector2(0, 190), 21, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.ModeDropdown = RuntimeUiFactory.Dropdown(left.transform, "Mode Dropdown", new[] { "Kiểm tra", "Đấu tổ đội", "Đoàn kết" }, new Vector2(500, 58), new Vector2(0, 142));
            refs.TeamCountRow = new GameObject("Team Count Row", typeof(RectTransform));
            refs.TeamCountRow.transform.SetParent(left.transform, false);
            var teamRowRect = refs.TeamCountRow.GetComponent<RectTransform>();
            teamRowRect.anchorMin = teamRowRect.anchorMax = new Vector2(0.5f, 0.5f);
            teamRowRect.sizeDelta = new Vector2(500, 92);
            teamRowRect.anchoredPosition = new Vector2(0, 61);
            RuntimeUiFactory.Label(refs.TeamCountRow.transform, "Team Count Label", "Số đội", new Vector2(500, 32), new Vector2(0, 34), 19, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.TeamCountDropdown = RuntimeUiFactory.Dropdown(refs.TeamCountRow.transform, "Team Count Dropdown", new[] { "2 đội", "3 đội", "4 đội" }, new Vector2(500, 52), new Vector2(0, -8));
            refs.TeamCountRow.SetActive(false);
            RuntimeUiFactory.Label(left.transform, "Duration Label", "Thời gian mỗi câu", new Vector2(500, 40), new Vector2(0, -54), 21, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.DurationDropdown = RuntimeUiFactory.Dropdown(left.transform, "Duration Dropdown", new[] { "5 giây", "10 giây", "15 giây", "20 giây" }, new Vector2(500, 58), new Vector2(0, -102), 2);
            RuntimeUiFactory.Label(left.transform, "Teacher Note", "Giáo viên tạo phòng sẽ là người điều khiển buổi học.", new Vector2(500, 100), new Vector2(0, -205), 19, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);

            RuntimeUiFactory.Label(right.transform, "Lesson Label", "Bài 1–42", new Vector2(500, 40), new Vector2(0, 190), 21, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.LessonDropdown = RuntimeUiFactory.Dropdown(right.transform, "Lesson Dropdown", new[] { "Đang tải bài học…" }, new Vector2(500, 58), new Vector2(0, 142));
            RuntimeUiFactory.Label(right.transform, "Question Set Label", "Bộ câu hỏi đã lưu", new Vector2(500, 40), new Vector2(0, 52), 21, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.QuestionSetDropdown = RuntimeUiFactory.Dropdown(right.transform, "Question Set Dropdown", new[] { "Bộ câu hỏi của bài" }, new Vector2(500, 58), new Vector2(0, 4));
            refs.EditQuestionsButton = RuntimeUiFactory.Button(right.transform, "Edit Questions", "Chỉnh sửa câu hỏi", new Vector2(500, 56), new Vector2(0, -82), RuntimeUiFactory.Purple, null, fontSize: 22);
            refs.LessonSummaryText = RuntimeUiFactory.Label(refs.CreateRoomPanel.transform, "Lesson Summary", "", new Vector2(1200, 60), new Vector2(0, -280), 20, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.CreateStatusText = RuntimeUiFactory.Label(refs.CreateRoomPanel.transform, "Status", "", new Vector2(1200, 54), new Vector2(0, -330), 18, RuntimeUiFactory.Orange, TextAlignmentOptions.Center);
            refs.SubmitCreateRoomButton = RuntimeUiFactory.Button(refs.CreateRoomPanel.transform, "Create", "Tạo phòng", new Vector2(340, 62), new Vector2(210, -390), RuntimeUiFactory.Blue, null);
            refs.CreateBackButton = RuntimeUiFactory.Button(refs.CreateRoomPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        private static void BuildJoinRoom(StartSceneUiRefs refs)
        {
            refs.JoinRoomPanel = Screen(refs, "Join Room", RuntimeUiFactory.Background);
            Card(refs.JoinRoomPanel.transform, "Card", new Vector2(1040, 700), Vector2.zero);
            RuntimeUiFactory.Label(refs.JoinRoomPanel.transform, "Title", "Tham gia phòng", new Vector2(900, 70), new Vector2(0, 250), 40, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.JoinRoomPanel.transform, "Room Code Label", "Nhập mã phòng 6 ký tự", new Vector2(750, 50), new Vector2(0, 140), 24, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.RoomCodeInput = RuntimeUiFactory.Input(refs.JoinRoomPanel.transform, "Room Code", "Ví dụ: ABC234", new Vector2(640, 72), new Vector2(0, 62));
            refs.SubmitJoinRoomButton = RuntimeUiFactory.Button(refs.JoinRoomPanel.transform, "Join", "Tham gia", new Vector2(300, 64), new Vector2(170, -65), RuntimeUiFactory.Cyan, null);
            refs.JoinBackButton = RuntimeUiFactory.Button(refs.JoinRoomPanel.transform, "Back", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
            refs.JoinStatusText = RuntimeUiFactory.Label(refs.JoinRoomPanel.transform, "Status", "", new Vector2(850, 70), new Vector2(0, -180), 18, RuntimeUiFactory.Orange, TextAlignmentOptions.Center);
        }

        private static void BuildWaitingRoom(StartSceneUiRefs refs)
        {
            refs.WaitingRoomPanel = Screen(refs, "Waiting Room", RuntimeUiFactory.Background);
            Card(refs.WaitingRoomPanel.transform, "Card", new Vector2(1120, 880), Vector2.zero);
            RuntimeUiFactory.Label(refs.WaitingRoomPanel.transform, "Title", "Phòng chờ", new Vector2(900, 62), new Vector2(0, 365), 38, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.RoomCodeText = RuntimeUiFactory.Label(refs.WaitingRoomPanel.transform, "Room Code", "------", new Vector2(620, 100), new Vector2(0, 275), 64, RuntimeUiFactory.Blue, TextAlignmentOptions.Center, true);
            refs.CopyRoomCodeButton = RuntimeUiFactory.Button(refs.WaitingRoomPanel.transform, "Copy Code", "Sao chép mã", new Vector2(250, 54), new Vector2(0, 205), RuntimeUiFactory.Cyan, null, fontSize: 20);
            RuntimeUiFactory.Label(refs.WaitingRoomPanel.transform, "Roster Heading", "Danh sách người tham gia", new Vector2(800, 52), new Vector2(0, 145), 24, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.RosterContent = RuntimeUiFactory.ScrollContent(refs.WaitingRoomPanel.transform, "Roster Scroll", new Vector2(820, 390), new Vector2(0, -62), out _);
            refs.RosterText = RuntimeUiFactory.Label(refs.RosterContent, "Roster", "Đang tải danh sách…", new Vector2(760, 140), Vector2.zero, 21, RuntimeUiFactory.Navy, TextAlignmentOptions.TopLeft);
            refs.StartGameButton = RuntimeUiFactory.Button(refs.WaitingRoomPanel.transform, "Start Game", "Bắt đầu", new Vector2(330, 64), new Vector2(200, -340), RuntimeUiFactory.Green, null);
            refs.AutoAssignTeamsButton = RuntimeUiFactory.Button(refs.WaitingRoomPanel.transform, "Auto Assign Teams", "Tự chia đội", new Vector2(250, 56), new Vector2(-150, -340), RuntimeUiFactory.Purple, null, fontSize: 20);
            refs.AutoAssignTeamsButton.gameObject.SetActive(false);
            refs.WaitingLeaveButton = RuntimeUiFactory.Button(refs.WaitingRoomPanel.transform, "Leave Room", "Rời phòng", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
            refs.WaitingStatusText = RuntimeUiFactory.Label(refs.WaitingRoomPanel.transform, "Status", "", new Vector2(880, 46), new Vector2(0, -400), 18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
        }

        private static void BuildConnecting(StartSceneUiRefs refs)
        {
            refs.ConnectingPanel = Screen(refs, "Connecting Overlay", new Color(0.06f, 0.13f, 0.22f, 0.52f));
            var card = Card(refs.ConnectingPanel.transform, "Connecting Card", new Vector2(680, 340), Vector2.zero);
            refs.ConnectingStatusText = RuntimeUiFactory.Label(card.transform, "Status", "Connecting…", new Vector2(600, 76), new Vector2(0, 72), 28, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            refs.ConnectingProgressFill = RuntimeUiFactory.ProgressBar(card.transform, "Progress", new Vector2(500, 20), new Vector2(0, -25), RuntimeUiFactory.Cyan);
            refs.ConnectingRetryButton = RuntimeUiFactory.Button(card.transform, "Retry", "Thử lại", new Vector2(220, 54), new Vector2(-120, -110), RuntimeUiFactory.Blue, null, fontSize: 21);
            refs.ConnectingBackButton = RuntimeUiFactory.Button(card.transform, "Back", "Quay lại", new Vector2(200, 50), new Vector2(-220, 120), RuntimeUiFactory.Navy, null, fontSize: 20);
            refs.ConnectingPanel.SetActive(false);
        }

        private static void BuildQuestionEditor(StartSceneUiRefs refs)
        {
            refs.QuestionEditorPanel = Screen(refs, "Question Editor", RuntimeUiFactory.Hex("EAF1F7"));
            Card(refs.QuestionEditorPanel.transform, "Card", new Vector2(1500, 1000), Vector2.zero);
            RuntimeUiFactory.Label(refs.QuestionEditorPanel.transform, "Title", "Chỉnh sửa bộ câu hỏi", new Vector2(1320, 62), new Vector2(0, 440), 36, RuntimeUiFactory.Navy, TextAlignmentOptions.Center, true);
            RuntimeUiFactory.Label(refs.QuestionEditorPanel.transform, "Lesson Name Label", "Tên bài", new Vector2(230, 50), new Vector2(-510, 376), 20, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            refs.LessonTitleInput = RuntimeUiFactory.Input(refs.QuestionEditorPanel.transform, "Lesson Title", "Tên bài học", new Vector2(850, 54), new Vector2(90, 376));
            refs.QuestionEditorContent = RuntimeUiFactory.ScrollContent(refs.QuestionEditorPanel.transform, "Question Editor Scroll", new Vector2(1320, 650), new Vector2(0, 18), out _);
            refs.QuestionEditorAddButton = RuntimeUiFactory.Button(refs.QuestionEditorPanel.transform, "Add Question", "+ Thêm câu", new Vector2(270, 55), new Vector2(-460, -380), RuntimeUiFactory.Purple, null, fontSize: 21);
            refs.EditorStatusText = RuntimeUiFactory.Label(refs.QuestionEditorPanel.transform, "Editor Status", "", new Vector2(720, 54), new Vector2(0, -380), 17, RuntimeUiFactory.Muted, TextAlignmentOptions.Center);
            refs.QuestionEditorSaveButton = RuntimeUiFactory.Button(refs.QuestionEditorPanel.transform, "Save Questions", "Lưu", new Vector2(210, 55), new Vector2(350, -380), RuntimeUiFactory.Green, null, fontSize: 21);
            refs.QuestionEditorCancelButton = RuntimeUiFactory.Button(refs.QuestionEditorPanel.transform, "Cancel Questions", "Quay lại", new Vector2(220, 54), new Vector2(-820, 478), RuntimeUiFactory.Navy, null, fontSize: 20);
        }

        public static QuestionEditorRow BuildQuestionRow(RectTransform content, LessonQuestionData question, int index, Action onRemove)
        {
            var card = RuntimeUiFactory.Rect(content, $"Question {index + 1}", new Vector2(1280, 326), Vector2.zero);
            var cardBg = card.gameObject.AddComponent<Image>();
            cardBg.color = RuntimeUiFactory.Hex("F8FBFE");
            var layoutElement = card.gameObject.AddComponent<LayoutElement>();
            layoutElement.minHeight = 326;
            layoutElement.preferredHeight = 326;
            var row = new QuestionEditorRow();
            var numberLabel = RuntimeUiFactory.Label(card, "Question Number", $"Câu {index + 1}", new Vector2(220, 42), new Vector2(-500, 134), 21, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            numberLabel.raycastTarget = false;
            row.RemoveButton = RuntimeUiFactory.Button(card, "Remove", "Xóa câu", new Vector2(140, 42), new Vector2(520, 134), RuntimeUiFactory.Red, () => onRemove?.Invoke(), fontSize: 18);
            var rmLabel = row.RemoveButton.GetComponentInChildren<TMP_Text>(true);
            if (rmLabel != null) rmLabel.raycastTarget = false;
            row.Prompt = RuntimeUiFactory.Input(card, "Prompt", "Nội dung câu hỏi", new Vector2(1160, 54), new Vector2(0, 82));
            row.Prompt.text = question != null ? question.prompt : string.Empty;
            for (var optionIndex = 0; optionIndex < 4; optionIndex++)
            {
                var column = optionIndex % 2;
                var rowIndex = optionIndex / 2;
                var position = new Vector2(column == 0 ? -300 : 300, 20 - rowIndex * 62);
                var option = RuntimeUiFactory.Input(card, $"Option {optionIndex + 1}", $"Đáp án {(char)('A' + optionIndex)}", new Vector2(550, 50), position);
                option.text = question != null && question.options != null && optionIndex < question.options.Count ? question.options[optionIndex] : string.Empty;
                row.Options.Add(option);
            }
            var correctLabel = RuntimeUiFactory.Label(card, "Correct Label", "Đáp án đúng:", new Vector2(160, 42), new Vector2(-500, -102), 18, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, true);
            correctLabel.raycastTarget = false;

            var initialCorrect = question != null ? Mathf.Clamp(question.correctIndex, 0, 3) : 0;
            row.CorrectAnswer = RuntimeUiFactory.Dropdown(card, "Correct Answer", new[] { "A", "B", "C", "D" }, new Vector2(1, 1), new Vector2(-9999, -9999), initialCorrect);
            row.CorrectAnswer.gameObject.SetActive(false);

            // Direct 1-click A/B/C/D buttons (no clipped dropdown popup inside ScrollRect)
            row.CorrectAnswerButtons = new Button[4];
            var letters = new[] { "A", "B", "C", "D" };
            for (var i = 0; i < 4; i++)
            {
                var answerIdx = i;
                var btn = RuntimeUiFactory.Button(card, $"Correct {letters[i]}", letters[i], new Vector2(56, 44), new Vector2(-390 + i * 64, -102), RuntimeUiFactory.Blue, () => row.SetCorrectAnswerIndex(answerIdx), fontSize: 18);
                var btnLabel = btn.GetComponentInChildren<TMP_Text>(true);
                if (btnLabel != null) btnLabel.raycastTarget = false;
                var outline = btn.gameObject.AddComponent<Outline>();
                outline.effectColor = RuntimeUiFactory.Gold;
                outline.effectDistance = new Vector2(3, -3);
                row.CorrectAnswerButtons[i] = btn;
            }
            row.SetCorrectAnswerIndex(initialCorrect);

            row.Explanation = RuntimeUiFactory.Input(card, "Explanation", "Giải thích (tùy chọn)", new Vector2(680, 50), new Vector2(240, -102));
            row.Explanation.text = question != null ? question.explanation : string.Empty;
            return row;
        }

        public static void ShowOnly(StartSceneUiRefs refs, GameObject panel)
        {
            RuntimeUiFactory.SetVisible(refs.MainPanel, refs.MainPanel == panel);
            RuntimeUiFactory.SetVisible(refs.CharacterPanel, refs.CharacterPanel == panel);
            RuntimeUiFactory.SetVisible(refs.LeaderboardPanel, refs.LeaderboardPanel == panel);
            RuntimeUiFactory.SetVisible(refs.StudyPanel, refs.StudyPanel == panel);
            RuntimeUiFactory.SetVisible(refs.SettingsPanel, refs.SettingsPanel == panel);
            RuntimeUiFactory.SetVisible(refs.RoomHubPanel, refs.RoomHubPanel == panel);
            RuntimeUiFactory.SetVisible(refs.CreateRoomPanel, refs.CreateRoomPanel == panel);
            RuntimeUiFactory.SetVisible(refs.JoinRoomPanel, refs.JoinRoomPanel == panel);
            RuntimeUiFactory.SetVisible(refs.WaitingRoomPanel, refs.WaitingRoomPanel == panel);
            RuntimeUiFactory.SetVisible(refs.QuestionEditorPanel, refs.QuestionEditorPanel == panel);
            RuntimeUiFactory.SetVisible(refs.ConnectingPanel, false);
        }
    }
}
