using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ClassroomQuiz.Data;
using ClassroomQuiz.Managers;
using ClassroomQuiz.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ClassroomQuiz.UI
{
    public sealed class StartSceneUIController : MonoBehaviour
    {
        [Serializable]
        private sealed class RoomStateData
        {
            public string roomCode;
            public string roomName;
            public string selfRole;
            public RoomPlayerData[] players;
            public int count;
            public int studentCapacity;
            public int lessonId;
            public string lessonTitle;
            public string mode;
            public long serverNowUnixMs;
            public long startAtUnixMs;
            public int durationSeconds;
            public int questionCount;
            public bool started;
            public int selfTeamIndex = -1;
            public int teamCount;
        }

        [Serializable]
        private sealed class RoomPlayerData
        {
            public string playerId;
            public string displayName;
            public string avatarKey;
            public string role;
            public int seatIndex;
            public long joinSequence;
            public int teamIndex = -1;
        }

        [Serializable]
        private sealed class LessonCatalogResponse
        {
            public bool success;
            public string error;
            public LessonCatalogEntry[] lessons;
        }

        [Serializable]
        private sealed class LessonCatalogEntry
        {
            public int lessonId;
            public string title;
            public string summary;
            public LessonQuestionData[] questions;
        }

        [Serializable]
        private sealed class CountdownData
        {
            public int seconds;
            public string roomCode;
            public string roomName;
            public int lessonId;
            public string lessonTitle;
            public string mode;
            public long serverNowUnixMs;
            public long startAtUnixMs;
        }

        [Serializable]
        private sealed class RoomHistoryResponse
        {
            public bool success;
            public string error;
            public RoomHistoryEntry[] rooms;
        }

        [Serializable]
        private sealed class RoomHistoryEntry
        {
            public long roomId;
            public string roomCode;
            public string roomName;
            public string lessonTitle;
            public string mode;
            public string hostName;
            public string createdAt;
            public int rankPosition;
        }

        [Serializable]
        private sealed class RoomDetailsResponse
        {
            public bool success;
            public string error;
            public bool isHost;
            public RoomSummary room;
            public RoomHistoryDetailEntry[] details;
        }

        [Serializable]
        private sealed class RoomSummary
        {
            public long roomId;
            public string roomName;
            public string roomCode;
            public string lessonTitle;
            public string hostName;
        }

        [Serializable]
        private sealed class RoomHistoryDetailEntry
        {
            public string displayName;
            public int rankPosition;
            public int correctCount;
            public int incorrectCount;
            public int unansweredCount;
            public int totalQuestions;
            public int score;
            public long responseTimeMs;
        }

        private JsonLessonRepository _lessonRepository;
        private List<LessonDefinition> _lessons;
        private TcpGameClient _tcpClient;
        private StartSceneUiRefs _ui;
        private readonly List<QuestionEditorRow> _editorRows = new List<QuestionEditorRow>();
        private List<LessonQuestionData> _editingQuestions = new List<LessonQuestionData>();
        private LessonDefinition _editingLesson;
        private GameObject _activePanel;
        private int _waitingStudentCount;
        private bool _waitingRoomStarted;
        private bool _isConnecting;
        private bool _isSendingRoomRequest;
        private bool _historyDetailsOpen;
        private string _lastConnectionError = string.Empty;
        private string _pendingAvatar = "A";
        private int _selectedModeIndex;
        private int _selectedTeamCount = 2;
        private int _selectedLessonIndex;
        private int _selectedDurationIndex = 2;
        private readonly List<Button> _lessonChoiceButtons = new List<Button>();
        private readonly List<Button> _studyTopicButtons = new List<Button>();
        private List<StudyMaterial> _studyMaterials = new List<StudyMaterial>();
        private int _selectedStudyIndex;
        private bool _showStudyAnswers = true;

        private void Awake()
        {
            RemoveDuplicateEventSystems();
            _lessonRepository = new JsonLessonRepository();
            _lessons = _lessonRepository.LoadLessons();
            _ui = StartSceneRuntimeUi.Build(transform);
            _tcpClient = GetOrCreateTcpClient();
            ConfigureSettingsDefaults();
            PopulateLessonDropdown();
            RefreshWelcome();
            UpdateLessonSummary();
            StartCoroutine(LoadLessonCatalog());
            SetScreen(_ui.MainPanel);
        }

        private static void RemoveDuplicateEventSystems()
        {
            var eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
            if (eventSystems == null || eventSystems.Length <= 1) return;
            var keep = UnityEngine.EventSystems.EventSystem.current != null
                ? UnityEngine.EventSystems.EventSystem.current
                : eventSystems[0];
            for (var i = 0; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != null && eventSystems[i] != keep)
                {
                    eventSystems[i].gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator LoadLessonCatalog()
        {
            var token = ClassroomQuizPreferences.GetString(PhpApiClient.AccountTokenPreferenceKey, string.Empty);
            if (string.IsNullOrWhiteSpace(token)) yield break;

            LessonCatalogResponse catalog = null;
            yield return PhpApiClient.Post(PhpApiClient.ConfiguredUrl,
                new ClassroomQuizApiRequest { action = "getLessonCatalog" }, token,
                response =>
                {
                    if (response != null && response.success && !string.IsNullOrWhiteSpace(response.rawJson))
                    {
                        catalog = JsonUtility.FromJson<LessonCatalogResponse>(response.rawJson);
                    }
                    else if (response != null)
                    {
                        _ui.MainStatusText.text = response.error;
                    }
                });

            if (catalog == null || !catalog.success || catalog.lessons == null) yield break;
            foreach (var entry in catalog.lessons)
            {
                if (entry == null || entry.lessonId < 1 || entry.lessonId > _lessons.Count || entry.questions == null) continue;
                var lesson = _lessons[entry.lessonId - 1];
                lesson.title = entry.title;
                lesson.summary = entry.summary;
                lesson.questions = new List<LessonQuestionData>(entry.questions);
                lesson.status = LessonStatus.Ready;
                lesson.isDemo = entry.lessonId == 1;
            }
            PopulateLessonDropdown();
            UpdateLessonSummary();
        }

        private void Start()
        {
            BindButtons();
            _tcpClient.MessageReceived += OnMessageReceived;
            _tcpClient.ErrorReceived += OnConnectionError;
        }

        private void Update()
        {
            if (_isConnecting && _ui != null && _ui.ConnectingProgressFill != null)
            {
                var normalized = 0.12f + Mathf.PingPong(Time.unscaledTime * 0.42f, 0.76f);
                var fillRect = _ui.ConnectingProgressFill.rectTransform;
                fillRect.anchorMax = new Vector2(normalized, 1);
            }
        }

        private void OnDestroy()
        {
            if (_tcpClient != null)
            {
                _tcpClient.MessageReceived -= OnMessageReceived;
                _tcpClient.ErrorReceived -= OnConnectionError;
            }
        }

        private static TcpGameClient GetOrCreateTcpClient()
        {
            if (TcpGameClient.Instance != null)
            {
                return TcpGameClient.Instance;
            }

            var clientObject = new GameObject("ClassroomQuiz TCP Client");
            return clientObject.AddComponent<TcpGameClient>();
        }

        private void BindButtons()
        {
            _ui.PlayButton.onClick.AddListener(OnPlayClicked);
            _ui.CharacterButton.onClick.AddListener(ShowCharacterPanel);
            _ui.LeaderboardButton.onClick.AddListener(ShowLeaderboardPanel);
            _ui.StudyButton.onClick.AddListener(ShowStudyPanel);
            _ui.SettingsButton.onClick.AddListener(ShowSettingsPanel);
            _ui.ExitButton.onClick.AddListener(OnExitClicked);
            _ui.CharacterBackButton.onClick.AddListener(ShowMainMenu);
            _ui.CharacterConfirmButton.onClick.AddListener(ConfirmAvatar);
            for (var i = 0; i < _ui.AvatarChoiceButtons.Length; i++)
            {
                var avatar = _ui.AvatarChoices[i];
                _ui.AvatarChoiceButtons[i].onClick.AddListener(() => SelectAvatar(avatar));
            }
            _ui.LeaderboardBackButton.onClick.AddListener(HandleHistoryBack);
            _ui.StudyBackButton.onClick.AddListener(ShowMainMenu);
            if (_ui.StudyToggleAnswersButton != null)
            {
                _ui.StudyToggleAnswersButton.onClick.RemoveAllListeners();
                _ui.StudyToggleAnswersButton.onClick.AddListener(ToggleStudyAnswers);
            }
            _ui.SettingsBackButton.onClick.AddListener(ShowMainMenu);
            _ui.RoomHubBackButton.onClick.AddListener(ShowMainMenu);
            _ui.CreateRoomHubButton.onClick.AddListener(ShowCreateRoomPanel);
            _ui.FindRoomHubButton.onClick.AddListener(ShowJoinRoomPanel);
            _ui.CreateBackButton.onClick.AddListener(ShowRoomHub);
            _ui.JoinBackButton.onClick.AddListener(ShowRoomHub);
            _ui.SubmitCreateRoomButton.onClick.AddListener(OnCreateRoomClicked);
            _ui.SubmitJoinRoomButton.onClick.AddListener(OnJoinRoomClicked);
            _ui.EditQuestionsButton.onClick.AddListener(OpenQuestionEditor);
            _ui.SaveSettingsButton.onClick.AddListener(SaveSettings);
            _ui.StartGameButton.onClick.AddListener(OnStartGameClicked);
            if (_ui.AutoAssignTeamsButton != null) _ui.AutoAssignTeamsButton.onClick.AddListener(OnAutoAssignTeamsClicked);
            _ui.QuestionEditorAddButton.onClick.RemoveAllListeners();
            _ui.QuestionEditorAddButton.onClick.AddListener(AddEditorQuestion);
            _ui.QuestionEditorSaveButton.onClick.RemoveAllListeners();
            _ui.QuestionEditorSaveButton.onClick.AddListener(SaveEditedQuestions);
            _ui.QuestionEditorCancelButton.onClick.RemoveAllListeners();
            _ui.QuestionEditorCancelButton.onClick.AddListener(ShowCreateRoomPanel);
            _ui.CopyRoomCodeButton.onClick.AddListener(CopyRoomCode);
            _ui.WaitingLeaveButton.onClick.AddListener(LeaveRoom);
            _ui.ConnectingRetryButton.onClick.AddListener(OnRetryConnectionClicked);
            _ui.ConnectingBackButton.onClick.AddListener(() =>
            {
                _isConnecting = false;
                RuntimeUiFactory.SetVisible(_ui.ConnectingPanel, false);
                ShowMainMenu();
            });

            _ui.VolumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);
            if (_ui.LessonDropdown != null)
            {
                _ui.LessonDropdown.onValueChanged.RemoveAllListeners();
                _ui.LessonDropdown.onValueChanged.AddListener(OnLessonSelected);
            }
            if (_ui.DurationChoiceButtons != null)
            {
                for (var i = 0; i < _ui.DurationChoiceButtons.Length; i++)
                {
                    var durBtn = _ui.DurationChoiceButtons[i];
                    if (durBtn == null) continue;
                    var durIdx = i;
                    durBtn.onClick.RemoveAllListeners();
                    durBtn.onClick.AddListener(() => OnDurationChanged(durIdx));
                }
            }
            if (_ui.ModeChoiceButtons != null)
            {
                for (var i = 0; i < _ui.ModeChoiceButtons.Length; i++)
                {
                    var modeBtn = _ui.ModeChoiceButtons[i];
                    if (modeBtn == null) continue;
                    var modeIdx = i;
                    modeBtn.onClick.RemoveAllListeners();
                    modeBtn.onClick.AddListener(() => OnModeChanged(modeIdx));
                }
            }
            if (_ui.TeamCountButtons != null)
            {
                for (var i = 0; i < _ui.TeamCountButtons.Length; i++)
                {
                    var teamBtn = _ui.TeamCountButtons[i];
                    if (teamBtn == null) continue;
                    var count = i + 2;
                    teamBtn.onClick.RemoveAllListeners();
                    teamBtn.onClick.AddListener(() => OnTeamCountChanged(count));
                }
            }
            if (_ui.ModeDropdown != null)
            {
                _ui.ModeDropdown.onValueChanged.RemoveListener(OnModeChanged);
                _ui.ModeDropdown.onValueChanged.AddListener(OnModeChanged);
            }
            _selectedModeIndex = _ui.ModeDropdown != null ? Mathf.Clamp(_ui.ModeDropdown.value, 0, 2) : 0;
            _selectedTeamCount = _ui.TeamCountDropdown != null ? Mathf.Clamp(_ui.TeamCountDropdown.value + 2, 2, 4) : 2;
            _selectedDurationIndex = _ui.DurationDropdown != null ? Mathf.Clamp(_ui.DurationDropdown.value, 0, 3) : 2;
            OnModeChanged(_selectedModeIndex);
            OnTeamCountChanged(_selectedTeamCount);
            OnDurationChanged(_selectedDurationIndex);
        }

        private void OnDurationChanged(int durationIndex)
        {
            _selectedDurationIndex = Mathf.Clamp(durationIndex, 0, 3);
            if (_ui.DurationDropdown != null)
            {
                _ui.DurationDropdown.SetValueWithoutNotify(_selectedDurationIndex);
                _ui.DurationDropdown.RefreshShownValue();
            }
            if (_ui.DurationChoiceButtons != null)
            {
                for (var i = 0; i < _ui.DurationChoiceButtons.Length; i++)
                {
                    var btn = _ui.DurationChoiceButtons[i];
                    if (btn == null) continue;
                    var selected = i == _selectedDurationIndex;
                    var outline = btn.GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                    var img = btn.GetComponent<Image>();
                    if (img != null) img.color = selected ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.9f);
                }
            }
        }

        private void OnLessonSelected(int lessonIndex)
        {
            if (_lessons == null || _lessons.Count == 0) return;
            _selectedLessonIndex = Mathf.Clamp(lessonIndex, 0, _lessons.Count - 1);
            if (_ui.LessonDropdown != null)
            {
                _ui.LessonDropdown.SetValueWithoutNotify(_selectedLessonIndex);
                _ui.LessonDropdown.RefreshShownValue();
            }
            RefreshLessonButtonSelection();
            UpdateLessonSummary();
        }

        private void RefreshLessonButtonSelection()
        {
            for (var i = 0; i < _lessonChoiceButtons.Count; i++)
            {
                var btn = _lessonChoiceButtons[i];
                if (btn == null) continue;
                var selected = i == _selectedLessonIndex;
                var outline = btn.GetComponent<Outline>();
                if (outline != null) outline.enabled = selected;
                var img = btn.GetComponent<Image>();
                if (img != null)
                {
                    var lesson = i < _lessons.Count ? _lessons[i] : null;
                    var ready = lesson != null && lesson.status == LessonStatus.Ready && lesson.IsReadyForRoom;
                    if (img.sprite != null)
                    {
                        img.color = selected
                            ? new Color(1f, 0.95f, 0.72f, 1f)
                            : (ready ? Color.white : new Color(0.84f, 0.86f, 0.9f, 0.86f));
                    }
                    else
                    {
                        img.color = selected
                            ? RuntimeUiFactory.Hex("FFF2B2")
                            : (ready ? RuntimeUiFactory.Hex("EAF4FC") : RuntimeUiFactory.Hex("E9ECEF"));
                    }
                }
            }
        }

        private void OnModeChanged(int modeIndex)
        {
            _selectedModeIndex = Mathf.Clamp(modeIndex, 0, 2);
            if (_ui.ModeDropdown != null)
            {
                _ui.ModeDropdown.SetValueWithoutNotify(_selectedModeIndex);
                _ui.ModeDropdown.RefreshShownValue();
            }

            var isTeamBattle = _selectedModeIndex == 1;
            if (_ui.TeamCountRow != null)
            {
                RuntimeUiFactory.SetVisible(_ui.TeamCountRow, isTeamBattle);
            }

            if (_ui.ModeChoiceButtons != null)
            {
                for (var i = 0; i < _ui.ModeChoiceButtons.Length; i++)
                {
                    var btn = _ui.ModeChoiceButtons[i];
                    if (btn == null) continue;
                    var selected = i == _selectedModeIndex;
                    var outline = btn.GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                    btn.transform.localScale = selected ? Vector3.one * 1.06f : Vector3.one * 0.96f;
                    var img = btn.GetComponent<Image>();
                    if (img != null) img.color = selected ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.9f);
                }
            }

            if (_ui.ModeDescriptionText != null)
            {
                _ui.ModeDescriptionText.text = _selectedModeIndex switch
                {
                    1 => "Đấu tổ đội — Chia đội ngẫu nhiên, cộng điểm theo tổ.",
                    2 => "Đoàn kết — Cả lớp hợp sức đánh bại Boss Kiến Thức.",
                    _ => "Kiểm tra cá nhân — trả lời nhanh, điểm cao."
                };
            }
        }

        private void OnTeamCountChanged(int teamCount)
        {
            _selectedTeamCount = Mathf.Clamp(teamCount, 2, 4);
            var idx = _selectedTeamCount - 2;
            if (_ui.TeamCountDropdown != null)
            {
                _ui.TeamCountDropdown.SetValueWithoutNotify(idx);
                _ui.TeamCountDropdown.RefreshShownValue();
            }
            if (_ui.TeamCountButtons != null)
            {
                for (var i = 0; i < _ui.TeamCountButtons.Length; i++)
                {
                    var btn = _ui.TeamCountButtons[i];
                    if (btn == null) continue;
                    var selected = i == idx;
                    var outline = btn.GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                    var img = btn.GetComponent<Image>();
                    if (img != null) img.color = selected ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.9f);
                }
            }
        }

        private string SelectedMode()
        {
            return _selectedModeIndex switch
            {
                0 => "Exam",
                1 => "TeamBattle",
                2 => "BossRaid",
                _ => "Exam"
            };
        }

        private void ConfigureSettingsDefaults()
        {
            _ui.ServerAddressInput.text = ClassroomQuizPreferences.GetString("ClassroomQuiz.ServerAddress", "127.0.0.1");
            _ui.ServerPortInput.text = ClassroomQuizPreferences.GetInt("ClassroomQuiz.ServerPort", 7777).ToString();
            var volume = ClassroomQuizPreferences.GetFloat("ClassroomQuiz.Volume", 1f);
            _ui.VolumeSlider.SetValueWithoutNotify(volume);
            AudioListener.volume = volume;
            var savedAvatar = ClassroomQuizAvatarCatalog.NormalizeStudentKey(ClassroomQuizPreferences.GetString("ClassroomQuiz.Avatar", "A"));
            if (_ui.AvatarPreviewImage != null)
            {
                _ui.AvatarPreviewImage.sprite = ClassroomQuizAvatarCatalog.GetStudentSprite(savedAvatar);
                _ui.AvatarPreviewImage.color = Color.white;
            }
            _ui.AvatarPreview.text = _ui.AvatarPreviewImage != null && _ui.AvatarPreviewImage.sprite != null
                ? ClassroomQuizAvatarCatalog.DisplayNameForKey(savedAvatar)
                : savedAvatar;
            _ui.ConnectingRetryButton.gameObject.SetActive(false);
        }

        private void PopulateLessonDropdown()
        {
            var options = new List<string>(_lessons.Count);
            for (var i = 0; i < _lessons.Count; i++)
            {
                var lesson = _lessons[i];
                var marker = lesson.status == LessonStatus.Ready && lesson.IsReadyForRoom ? "Sẵn sàng" : "Bản nháp";
                var demo = lesson.isDemo ? " · DEMO" : string.Empty;
                options.Add($"{lesson.lessonId:00} · {lesson.title} — {marker}{demo}");
            }

            _selectedLessonIndex = _lessons.Count == 0 ? 0 : Mathf.Clamp(_selectedLessonIndex, 0, _lessons.Count - 1);
            if (_ui.LessonDropdown != null)
            {
                _ui.LessonDropdown.ClearOptions();
                _ui.LessonDropdown.AddOptions(options);
                _ui.LessonDropdown.SetValueWithoutNotify(_selectedLessonIndex);
                _ui.LessonDropdown.RefreshShownValue();
            }
            if (_ui.QuestionSetDropdown != null)
            {
                _ui.QuestionSetDropdown.ClearOptions();
                _ui.QuestionSetDropdown.AddOptions(new List<string> { "Bộ câu hỏi đang lưu của bài" });
                _ui.QuestionSetDropdown.SetValueWithoutNotify(0);
                _ui.QuestionSetDropdown.RefreshShownValue();
            }

            // Rebuild scrollable direct-click lesson buttons so users can pick any lesson reliably
            _lessonChoiceButtons.Clear();
            if (_ui.LessonListContent != null)
            {
                ClearContent(_ui.LessonListContent);
                for (var i = 0; i < _lessons.Count; i++)
                {
                    var lesson = _lessons[i];
                    var ready = lesson.status == LessonStatus.Ready && lesson.IsReadyForRoom;
                    var badge = ready ? "Sẵn sàng" : "Bản nháp";
                    var demo = lesson.isDemo ? " · DEMO" : string.Empty;
                    var label = $"{lesson.lessonId:00} · {lesson.title}  ({badge}{demo})";
                    var index = i;
                    var rowBtn = RuntimeUiFactory.Button(_ui.LessonListContent, $"Lesson Option {lesson.lessonId}", label,
                        new Vector2(0, 50), Vector2.zero,
                        ready ? RuntimeUiFactory.Blue : RuntimeUiFactory.Muted,
                        () => OnLessonSelected(index), fontSize: 16);
                    var layout = rowBtn.gameObject.AddComponent<LayoutElement>();
                    layout.minHeight = 50;
                    layout.preferredHeight = 50;
                    var txt = rowBtn.GetComponentInChildren<TMP_Text>(true);
                    if (txt != null)
                    {
                        txt.alignment = TextAlignmentOptions.MidlineLeft;
                        txt.margin = new Vector4(12, 2, 10, 2);
                        txt.raycastTarget = false;
                        txt.color = Color.white;
                    }
                    var outline = rowBtn.GetComponent<Outline>() ?? rowBtn.gameObject.AddComponent<Outline>();
                    outline.effectColor = RuntimeUiFactory.Gold;
                    outline.effectDistance = new Vector2(3, -3);
                    outline.enabled = i == _selectedLessonIndex;
                    _lessonChoiceButtons.Add(rowBtn);
                }
                RefreshLessonButtonSelection();
            }
        }

        private void RefreshWelcome()
        {
            var name = ClassroomQuizPreferences.GetString("ClassroomQuiz.DisplayName", "Guest");
            var avatar = ClassroomQuizAvatarCatalog.NormalizeStudentKey(ClassroomQuizPreferences.GetString("ClassroomQuiz.Avatar", "A"));
            _ui.WelcomeText.text = $"Xin chào {name}  ·  {ClassroomQuizAvatarCatalog.DisplayNameForKey(avatar)}";
        }

        private void UpdateLessonSummary()
        {
            var lesson = SelectedLesson();
            if (lesson == null)
            {
                _ui.LessonSummaryText.text = "Chưa chọn được bài học.";
                return;
            }

            var ready = lesson.IsReadyForRoom;
            var demo = lesson.isDemo ? "DEMO · " : string.Empty;
            var status = ready ? "Sẵn sàng tạo phòng" : "Bản nháp — cần chỉnh sửa câu hỏi";
            var count = lesson.questions != null ? lesson.questions.Count : 0;
            _ui.LessonSummaryText.text = $"{demo}{lesson.title}  ·  {count} câu  ·  {status}\n{lesson.summary}";
            _ui.SubmitCreateRoomButton.interactable = ready;
        }

        private LessonDefinition SelectedLesson()
        {
            if (_lessons == null || _lessons.Count == 0)
            {
                return null;
            }

            return _lessons[Mathf.Clamp(_selectedLessonIndex, 0, _lessons.Count - 1)];
        }

        public async void OnPlayClicked()
        {
            var address = _ui.ServerAddressInput.text.Trim();
            var portText = _ui.ServerPortInput.text.Trim();
            Debug.Log($"[ClassroomQuiz][TCP] Chơi/Kết nối clicked. target={address}:{portText}, state={_tcpClient.State}, connected={_tcpClient.IsConnected}, connecting={_isConnecting}.");

            if (_isConnecting)
            {
                Debug.LogWarning("[ClassroomQuiz][TCP] Bỏ qua yêu cầu kết nối vì một lần thử khác đang chạy.");
                return;
            }

            if (_tcpClient.IsConnected)
            {
                Debug.Log("[ClassroomQuiz][TCP] Đã có kết nối; mở sảnh phòng.");
                SetScreen(_ui.RoomHubPanel);
                return;
            }

            _lastConnectionError = string.Empty;
            _isConnecting = true;
            _ui.ConnectingRetryButton.gameObject.SetActive(false);
            _ui.ConnectingStatusText.text = $"Đang kết nối TCP tới {address}:{portText}…";
            RuntimeUiFactory.SetVisible(_ui.ConnectingPanel, true);
            if (!int.TryParse(portText, out var port) || port < 1 || port > 65535)
            {
                _isConnecting = false;
                Debug.LogError($"[ClassroomQuiz][TCP] Cổng không hợp lệ: '{portText}'.");
                ShowConnectionFailure("Cổng server phải là số từ 1 đến 65535.");
                return;
            }

            ClassroomQuizPreferences.SetString("ClassroomQuiz.ServerAddress", address);
            ClassroomQuizPreferences.SetInt("ClassroomQuiz.ServerPort", port);
            ClassroomQuizPreferences.Save();

            try
            {
                var name = ClassroomQuizPreferences.GetString("ClassroomQuiz.DisplayName", "Guest");
                var connected = await _tcpClient.ConnectAsync(address, port, name);
                _isConnecting = false;
                if (!connected)
                {
                    var error = string.IsNullOrWhiteSpace(_lastConnectionError)
                        ? "Kết nối thất bại nhưng client không nhận được chi tiết lỗi. Xem Player.log và cửa sổ TCP server."
                        : _lastConnectionError;
                    Debug.LogError($"[ClassroomQuiz][TCP] Kết nối thất bại: {error}");
                    ShowConnectionFailure(error);
                    return;
                }

                Debug.Log($"[ClassroomQuiz][TCP] Kết nối và bắt tay server thành công tới {address}:{port}.");
                RuntimeUiFactory.SetVisible(_ui.ConnectingPanel, false);
                _ui.HubStatusText.text = $"Đã kết nối {address}:{port}. Tạo phòng hoặc nhập mã phòng.";
                SetScreen(_ui.RoomHubPanel);
            }
            catch (Exception exception)
            {
                _isConnecting = false;
                Debug.LogException(exception);
                ShowConnectionFailure(exception.Message);
            }
        }

        private void OnRetryConnectionClicked()
        {
            Debug.Log("[ClassroomQuiz][TCP] Nút Thử lại được nhấn.");
            _lastConnectionError = string.Empty;
            OnPlayClicked();
        }

        public async void OnCreateRoomClicked()
        {
            var selectedLesson = SelectedLesson();
            Debug.Log($"[ClassroomQuiz][Room] Tạo phòng clicked. connected={_tcpClient.IsConnected}, server={_tcpClient.ServerAddress}:{_tcpClient.ServerPort}, lessonId={selectedLesson?.lessonId}, lessonReady={selectedLesson != null && selectedLesson.IsReadyForRoom}.");
            if (_isSendingRoomRequest)
            {
                Debug.LogWarning("[ClassroomQuiz][Room] Bỏ qua tạo phòng vì yêu cầu trước vẫn đang chạy.");
                return;
            }

            var lesson = selectedLesson;
            if (lesson == null || !lesson.IsReadyForRoom)
            {
                SetStatus($"Bài học cần có {LessonDefinition.MinQuestions}–{LessonDefinition.MaxQuestions} câu hợp lệ. Hãy chọn bài Sẵn sàng hoặc chỉnh sửa bài.", RuntimeUiFactory.Orange);
                return;
            }
            if (!_tcpClient.IsConnected)
            {
                ShowConnectionFailure("Chưa kết nối server. Hãy nhấn Chơi / Kết nối trước.");
                return;
            }

            var payload = BuildRoomPayload(lesson);
            var message = new NetworkMessage
            {
                Type = "CreateRoomRequest",
                RequestId = Guid.NewGuid().ToString("N"),
                RoomName = _ui.RoomNameInput.text.Trim(),
                Mode = SelectedMode(),
                TeamCount = _selectedTeamCount,
                LessonId = lesson.lessonId,
                LessonTitle = lesson.title,
                DurationSeconds = DurationForIndex(_selectedDurationIndex),
                PlayerName = ClassroomQuizPreferences.GetString("ClassroomQuiz.DisplayName", "Guest"),
                Payload = JsonUtility.ToJson(payload)
            };

            _isSendingRoomRequest = true;
            _ui.SubmitCreateRoomButton.interactable = false;
            SetStatus("Đang tạo phòng trên server…", RuntimeUiFactory.Muted);
            try
            {
                await _tcpClient.SendAsync(message);
                Debug.Log($"[ClassroomQuiz][Room] Đã gửi CreateRoomRequest. requestId={message.RequestId}, lessonId={message.LessonId}, questionCount={payload.questions?.Count ?? 0}.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SetStatus(exception.Message, RuntimeUiFactory.Red);
                _isSendingRoomRequest = false;
                UpdateLessonSummary();
                return;
            }
            _isSendingRoomRequest = false;
            UpdateLessonSummary();
        }

        public async void OnJoinRoomClicked()
        {
            var code = (_ui.RoomCodeInput.text ?? string.Empty).Trim().ToUpperInvariant();
            Debug.Log($"[ClassroomQuiz][Room] Tìm phòng clicked. connected={_tcpClient.IsConnected}, server={_tcpClient.ServerAddress}:{_tcpClient.ServerPort}, codeLength={code.Length}.");
            if (!_tcpClient.IsConnected)
            {
                ShowConnectionFailure("Chưa kết nối server. Hãy nhấn Chơi / Kết nối trước.");
                return;
            }

            if (code.Length != 6)
            {
                SetStatus("Mã phòng cần có 6 ký tự.", RuntimeUiFactory.Orange);
                return;
            }

            SetStatus("Đang tìm phòng…", RuntimeUiFactory.Muted);
            try
            {
                var message = new NetworkMessage
                {
                    Type = "JoinRoomRequest",
                    RequestId = Guid.NewGuid().ToString("N"),
                    RoomCode = code,
                    PlayerName = ClassroomQuizPreferences.GetString("ClassroomQuiz.DisplayName", "Guest")
                };
                await _tcpClient.SendAsync(message);
                Debug.Log($"[ClassroomQuiz][Room] Đã gửi JoinRoomRequest. requestId={message.RequestId}.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SetStatus(exception.Message, RuntimeUiFactory.Red);
            }
        }

        private async void OnStartGameClicked()
        {
            if (!_tcpClient.IsConnected || !ClassroomQuizSessionState.IsTeacher)
            {
                SetStatus("Chỉ giáo viên đã kết nối mới được bắt đầu.", RuntimeUiFactory.Orange);
                return;
            }
            if (_waitingRoomStarted || _waitingStudentCount < 2)
            {
                SetStatus("Cần giáo viên và ít nhất 2 học sinh trong phòng mới có thể bắt đầu.", RuntimeUiFactory.Orange);
                return;
            }

            SetStatus("Đang yêu cầu server bắt đầu…", RuntimeUiFactory.Muted);
            try
            {
                await _tcpClient.SendAsync(new NetworkMessage
                {
                    Type = "StartGameRequest",
                    RequestId = Guid.NewGuid().ToString("N"),
                    RoomCode = ClassroomQuizSessionState.RoomCode
                });
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message, RuntimeUiFactory.Red);
            }
        }

        private async void OnAutoAssignTeamsClicked()
        {
            if (!_tcpClient.IsConnected || !ClassroomQuizSessionState.IsTeacher || ClassroomQuizSessionState.Mode != "TeamBattle") return;
            SetStatus("Đang chia đội ngẫu nhiên…", RuntimeUiFactory.Muted);
            try
            {
                await _tcpClient.SendAsync(new NetworkMessage
                {
                    Type = "AssignTeamsRequest",
                    RequestId = Guid.NewGuid().ToString("N"),
                    RoomCode = ClassroomQuizSessionState.RoomCode
                });
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message, RuntimeUiFactory.Red);
            }
        }

        private async void LeaveRoom()
        {
            try
            {
                if (_tcpClient.IsConnected)
                {
                    await _tcpClient.SendAsync(new NetworkMessage
                    {
                        Type = "LeaveRoomRequest",
                        RequestId = Guid.NewGuid().ToString("N"),
                        RoomCode = ClassroomQuizSessionState.RoomCode
                    });
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not send LeaveRoom: {exception.Message}");
            }

            ClassroomQuizSessionState.ClearRoom();
            SetScreen(_ui.RoomHubPanel);
        }

        private void OnMessageReceived(NetworkMessage message)
        {
            if (message == null)
            {
                return;
            }

            switch (message.Type)
            {
                case "Welcome":
                    Debug.Log($"[ClassroomQuiz][TCP] Welcome nhận được. success={message.Success}, error={(message.Success == true ? string.Empty : message.Error)}.");
                    _ui.HubStatusText.text = message.Message;
                    break;
                case "CreateRoomResult":
                case "JoinRoomResult":
                    Debug.Log($"[ClassroomQuiz][Room] {message.Type} nhận được. success={message.Success}, error={(message.Success == true ? string.Empty : message.Error ?? message.Message)}.");
                    if (message.Success == true)
                    {
                        ClassroomQuizSessionState.RoomCode = message.RoomCode ?? string.Empty;
                        ClassroomQuizSessionState.Role = message.Role ?? (message.Type == "CreateRoomResult" ? "Teacher" : "Student");
                        OpenWaitingRoom();
                    }
                    else
                    {
                        SetStatus(message.Error ?? message.Message ?? "Không thể xử lý phòng.", RuntimeUiFactory.Red);
                    }
                    break;
                case "RoomStateUpdate":
                    ApplyRoomState(message);
                    break;
                case "PlayerDisconnected":
                    SetStatus(message.Message ?? "Một người đã rời phòng.", RuntimeUiFactory.Orange);
                    break;
                case "StartCountdown":
                    ApplyCountdown(message);
                    break;
                case "ReturnToMenu":
                    ClassroomQuizSessionState.ClearRoom();
                    SetScreen(_ui.RoomHubPanel);
                    SetStatus(message.Message ?? "Phòng đã bị ngắt kết nối.", RuntimeUiFactory.Red);
                    break;
                case "Error":
                    Debug.LogError($"[ClassroomQuiz][Server] Server trả lỗi. type={message.Type}, error={message.Error}, message={message.Message}.");
                    SetStatus(message.Error ?? message.Message ?? "Server báo lỗi.", RuntimeUiFactory.Red);
                    break;
            }
        }

        private void ApplyRoomState(NetworkMessage message)
        {
            RoomStateData state = null;
            if (!string.IsNullOrWhiteSpace(message.Data))
            {
                try
                {
                    state = JsonUtility.FromJson<RoomStateData>(message.Data);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Room state JSON could not be read: {exception.Message}");
                }
            }
            if (state == null)
            {
                return;
            }

            ClassroomQuizSessionState.RoomCode = state.roomCode ?? message.RoomCode ?? string.Empty;
            ClassroomQuizSessionState.RoomName = state.roomName ?? message.RoomName ?? string.Empty;
            ClassroomQuizSessionState.Role = state.selfRole ?? message.Role ?? "Student";
            ClassroomQuizSessionState.Mode = state.mode ?? "Study";
            ClassroomQuizSessionState.LessonId = state.lessonId;
            ClassroomQuizSessionState.LessonTitle = state.lessonTitle ?? string.Empty;
            ClassroomQuizSessionState.DurationSeconds = state.durationSeconds > 0 ? state.durationSeconds : 15;
            ClassroomQuizSessionState.QuestionCount = state.questionCount;
            ClassroomQuizSessionState.TeamIndex = state.selfTeamIndex;
            ClassroomQuizSessionState.TeamCount = state.teamCount;
            ClassroomQuizSessionState.RoomPlayers = (state.players ?? Array.Empty<RoomPlayerData>())
                .Select(player => new ClassroomQuizPlayerSnapshot
                {
                    playerId = player.playerId,
                    displayName = player.displayName,
                    avatarKey = string.IsNullOrWhiteSpace(player.avatarKey) ? "A" : player.avatarKey,
                    role = player.role,
                    seatIndex = player.seatIndex,
                    joinSequence = player.joinSequence
                }).ToArray();
            OpenWaitingRoom();

            var players = state.players ?? Array.Empty<RoomPlayerData>();
            _waitingStudentCount = players.Count(player => !string.Equals(player.role, "Teacher", StringComparison.Ordinal));
            _waitingRoomStarted = state.started;
            var lines = new List<string>(players.Length + 1)
            {
                $"{players.Length} người tham gia · {_waitingStudentCount} học sinh{(state.studentCapacity > 0 ? $"  ·  tối đa {state.studentCapacity} học sinh" : string.Empty)}"
            };
            foreach (var player in players)
            {
                var isTeacher = string.Equals(player.role, "Teacher", StringComparison.Ordinal);
                var roleText = isTeacher ? "Giáo viên (Host)" : "Học sinh";
                var seatText = isTeacher ? "Bàn giáo viên" : $"Ghế {player.seatIndex + 1}";
                var avatarKey = ClassroomQuizAvatarCatalog.NormalizeStudentKey(player.avatarKey);
                var teamText = state.mode == "TeamBattle" && !isTeacher && player.teamIndex >= 0 ? $"  ·  Tổ {player.teamIndex + 1}" : string.Empty;
                lines.Add($"[{(isTeacher ? "GV" : "HS")}]  {seatText}  ·  {(isTeacher ? "GV" : $"Avatar {avatarKey}")}{teamText}  ·  {player.displayName}  —  {roleText}");
            }

            RenderWaitingRosterVisuals(players, state);
            _ui.RosterText.text = string.Join("\n", lines);
            _ui.RosterText.rectTransform.sizeDelta = new Vector2(740, Mathf.Max(120, lines.Count * 38));
            _ui.RoomCodeText.text = ClassroomQuizSessionState.RoomCode;
            _ui.StartGameButton.gameObject.SetActive(ClassroomQuizSessionState.IsTeacher);
            if (_ui.AutoAssignTeamsButton != null) _ui.AutoAssignTeamsButton.gameObject.SetActive(ClassroomQuizSessionState.IsTeacher && state.mode == "TeamBattle" && !state.started);
            _ui.StartGameButton.interactable = ClassroomQuizSessionState.IsTeacher && _waitingStudentCount >= 2 && !state.started;
            _ui.WaitingStatusText.text = state.started ? "Đang bắt đầu…" : ClassroomQuizSessionState.IsTeacher
                ? _waitingStudentCount < 2
                    ? $"Cần thêm {2 - _waitingStudentCount} học sinh nữa để bắt đầu."
                    : "Đã đủ người. Nhấn Bắt đầu để vào bảng theo dõi."
                : "Đang chờ giáo viên bắt đầu buổi học.";
        }

        private void ApplyCountdown(NetworkMessage message)
        {
            if (!string.IsNullOrWhiteSpace(message.Data))
            {
                try
                {
                    var countdown = JsonUtility.FromJson<CountdownData>(message.Data);
                    if (countdown != null)
                    {
                        ClassroomQuizSessionState.RoomCode = countdown.roomCode ?? ClassroomQuizSessionState.RoomCode;
                        ClassroomQuizSessionState.RoomName = countdown.roomName ?? ClassroomQuizSessionState.RoomName;
                        ClassroomQuizSessionState.LessonId = countdown.lessonId;
                        ClassroomQuizSessionState.LessonTitle = countdown.lessonTitle ?? ClassroomQuizSessionState.LessonTitle;
                        ClassroomQuizSessionState.Mode = countdown.mode ?? ClassroomQuizSessionState.Mode;
                        ClassroomQuizSessionState.CountdownEndsAtUnixMs = countdown.startAtUnixMs;
                        ClassroomQuizSessionState.ServerClockOffsetMs = countdown.serverNowUnixMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Countdown data could not be read: {exception.Message}");
                }
            }
            SceneManager.LoadScene("GamePlay");
        }

        private void OnConnectionError(string error)
        {
            _lastConnectionError = error ?? string.Empty;
            Debug.LogError($"[ClassroomQuiz][TCP] ConnectionError: {_lastConnectionError}");
            _isConnecting = false;
            if (_activePanel == _ui.ConnectingPanel || _activePanel == _ui.MainPanel)
            {
                ShowConnectionFailure(error);
            }
            else
            {
                SetStatus(error, RuntimeUiFactory.Red);
            }
        }

        private void ShowConnectionFailure(string message)
        {
            _isConnecting = false;
            RuntimeUiFactory.SetVisible(_ui.ConnectingPanel, true);
            _ui.ConnectingStatusText.text = message;
            _ui.ConnectingRetryButton.gameObject.SetActive(true);
            _ui.ConnectingProgressFill.rectTransform.anchorMax = new Vector2(1, 1);
        }

        private void SetStatus(string message, Color color)
        {
            if (_activePanel == _ui.CreateRoomPanel)
            {
                _ui.CreateStatusText.text = message;
                _ui.CreateStatusText.color = color;
            }
            else if (_activePanel == _ui.JoinRoomPanel)
            {
                _ui.JoinStatusText.text = message;
                _ui.JoinStatusText.color = color;
            }
            else if (_activePanel == _ui.WaitingRoomPanel)
            {
                _ui.WaitingStatusText.text = message;
                _ui.WaitingStatusText.color = color;
            }
            else if (_activePanel == _ui.RoomHubPanel)
            {
                _ui.HubStatusText.text = message;
                _ui.HubStatusText.color = color;
            }
            else if (_activePanel == _ui.SettingsPanel)
            {
                _ui.SettingsStatusText.text = message;
                _ui.SettingsStatusText.color = color;
            }
            else
            {
                _ui.MainStatusText.text = message;
                _ui.MainStatusText.color = color;
            }
        }

        private void SetScreen(GameObject panel)
        {
            _activePanel = panel;
            StartSceneRuntimeUi.ShowOnly(_ui, panel);
        }

        private void ShowMainMenu()
        {
            RefreshWelcome();
            SetScreen(_ui.MainPanel);
        }

        private void RenderWaitingRosterVisuals(RoomPlayerData[] players, RoomStateData state)
        {
            if (_ui.RosterContent == null) return;
            for (var i = _ui.RosterContent.childCount - 1; i >= 0; i--)
            {
                var child = _ui.RosterContent.GetChild(i);
                if (child.gameObject != _ui.RosterText.gameObject)
                {
                    Destroy(child.gameObject);
                }
            }

            var hasSprites = ClassroomQuizAvatarCatalog.GetTeacherSprite() != null;
            if (!hasSprites)
            {
                _ui.RosterText.gameObject.SetActive(true);
                return;
            }

            _ui.RosterText.gameObject.SetActive(false);

            var summaryText = RuntimeUiFactory.Text(_ui.RosterContent, "Roster Summary",
                $"{players.Length} người tham gia · {_waitingStudentCount} học sinh{(state.studentCapacity > 0 ? $"  ·  tối đa {state.studentCapacity} học sinh" : string.Empty)}",
                18, RuntimeUiFactory.Muted, TextAlignmentOptions.Center, true);
            var summaryLayout = summaryText.gameObject.AddComponent<LayoutElement>();
            summaryLayout.minHeight = 32;
            summaryLayout.preferredHeight = 32;

            foreach (var player in players)
            {
                if (player == null) continue;
                var isTeacher = string.Equals(player.role, "Teacher", StringComparison.Ordinal);
                var avatarKey = ClassroomQuizAvatarCatalog.NormalizeStudentKey(player.avatarKey);
                var rowBg = RuntimeUiFactory.Panel(_ui.RosterContent, $"Roster Row {player.playerId}", Vector2.zero, Vector2.zero,
                    isTeacher ? RuntimeUiFactory.Hex("FFF6D6") : RuntimeUiFactory.Hex("EEF6FD"));
                var rowLayout = rowBg.gameObject.AddComponent<LayoutElement>();
                rowLayout.minHeight = 60;
                rowLayout.preferredHeight = 60;

                var sprite = ClassroomQuizAvatarCatalog.GetSprite(player.role, avatarKey);
                var avatarImg = ClassroomQuizAvatarCatalog.EnsureChildImage(rowBg.transform, "Avatar Icon", new Vector2(48, 48), Vector2.zero);
                avatarImg.rectTransform.anchorMin = new Vector2(0, 0.5f);
                avatarImg.rectTransform.anchorMax = new Vector2(0, 0.5f);
                avatarImg.rectTransform.pivot = new Vector2(0, 0.5f);
                avatarImg.rectTransform.anchoredPosition = new Vector2(12, 0);
                avatarImg.sprite = sprite;
                avatarImg.color = Color.white;

                var roleText = isTeacher ? "Giáo viên (Host)" : $"Học sinh {avatarKey}";
                var seatText = isTeacher ? "Bàn giáo viên" : $"Ghế {player.seatIndex + 1}";
                var teamText = state.mode == "TeamBattle" && !isTeacher && player.teamIndex >= 0 ? $"  ·  Tổ {player.teamIndex + 1}" : string.Empty;
                var label = RuntimeUiFactory.Text(rowBg.transform, "Player Label",
                    $"<b>{player.displayName}</b>   <color=#5A6E82>{roleText}  ·  {seatText}{teamText}</color>",
                    19, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft);
                label.rectTransform.offsetMin = new Vector2(72, 2);
                label.rectTransform.offsetMax = new Vector2(-12, -2);
            }
        }

        private void ShowCharacterPanel()
        {
            _pendingAvatar = ClassroomQuizAvatarCatalog.NormalizeStudentKey(ClassroomQuizPreferences.GetString("ClassroomQuiz.Avatar", "A"));
            UpdateAvatarPreview(_pendingAvatar);
            RefreshAvatarSelection();
            SetScreen(_ui.CharacterPanel);
        }

        private void ShowLeaderboardPanel()
        {
            _historyDetailsOpen = false;
            SetScreen(_ui.LeaderboardPanel);
            SetHistoryListVisible(true);
            ClearContent(_ui.HistoryContent);

            var token = ClassroomQuizPreferences.GetString(PhpApiClient.AccountTokenPreferenceKey, string.Empty);
            if (string.IsNullOrWhiteSpace(token))
            {
                _ui.HistoryStatusText.text = "Đăng nhập tài khoản để xem các phòng đã chơi.";
                return;
            }

            _ui.HistoryStatusText.text = "Đang tải lịch sử phòng…";
            StartCoroutine(PhpApiClient.Post(PhpApiClient.ConfiguredUrl,
                new ClassroomQuizApiRequest { action = "listRooms" }, token, OnRoomHistoryReceived));
        }

        private void OnRoomHistoryReceived(ClassroomQuizApiResponse response)
        {
            var history = response != null && !string.IsNullOrWhiteSpace(response.rawJson)
                ? JsonUtility.FromJson<RoomHistoryResponse>(response.rawJson)
                : null;
            if (response == null || !response.success || history == null || !history.success)
            {
                _ui.HistoryStatusText.text = response?.error ?? history?.error ?? "Không tải được lịch sử. Kiểm tra XAMPP API.";
                return;
            }

            var rooms = history.rooms ?? Array.Empty<RoomHistoryEntry>();
            if (rooms.Length == 0)
            {
                _ui.HistoryStatusText.text = "Chưa có phòng nào được lưu. Lịch sử được ghi sau khi một buổi quiz kết thúc.";
                return;
            }

            _ui.HistoryStatusText.text = $"{rooms.Length} phòng gần đây · chọn một phòng để xem kết quả.";
            for (var i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                var rank = room.rankPosition > 0 ? $"#{room.rankPosition}" : "Giáo viên";
                var text = $"{room.roomName}     |     {room.hostName}     |     {room.roomCode}     |     {room.createdAt}     |     {rank}";
                var capturedRoomId = room.roomId;
                var row = RuntimeUiFactory.Button(_ui.HistoryContent, $"Room History {room.roomId}", text,
                    new Vector2(0, 72), Vector2.zero, i % 2 == 0 ? RuntimeUiFactory.Hex("EAF4FC") : RuntimeUiFactory.Hex("F7FAFD"),
                    () => ShowRoomHistoryDetails(capturedRoomId), fontSize: 18);
                row.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
                var layout = row.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 72;
                layout.preferredHeight = 72;
            }
        }

        private void ShowRoomHistoryDetails(long roomId)
        {
            var token = ClassroomQuizPreferences.GetString(PhpApiClient.AccountTokenPreferenceKey, string.Empty);
            if (string.IsNullOrWhiteSpace(token)) return;
            _historyDetailsOpen = true;
            SetHistoryListVisible(false);
            _ui.HistoryDetailPanel.SetActive(true);
            _ui.HistoryDetailTitle.text = "Đang tải chi tiết phòng…";
            ClearContent(_ui.HistoryDetailsContent);
            StartCoroutine(PhpApiClient.Post(PhpApiClient.ConfiguredUrl,
                new ClassroomQuizApiRequest { action = "getRoomDetails", roomId = roomId }, token, OnRoomDetailsReceived));
        }

        private void OnRoomDetailsReceived(ClassroomQuizApiResponse response)
        {
            var detail = response != null && !string.IsNullOrWhiteSpace(response.rawJson)
                ? JsonUtility.FromJson<RoomDetailsResponse>(response.rawJson)
                : null;
            if (response == null || !response.success || detail == null || !detail.success || detail.room == null)
            {
                _ui.HistoryDetailTitle.text = response?.error ?? detail?.error ?? "Không tải được chi tiết phòng.";
                return;
            }

            _ui.HistoryDetailTitle.text = $"{detail.room.roomName} · Mã {detail.room.roomCode} · Chủ phòng {detail.room.hostName}";
            var entries = detail.details ?? Array.Empty<RoomHistoryDetailEntry>();
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var text = $"{entry.displayName}     |     #{entry.rankPosition}     |     {entry.correctCount} đúng / {entry.incorrectCount} sai / {entry.unansweredCount} bỏ qua     |     {entry.responseTimeMs / 1000f:0.0}s     |     {entry.score} điểm";
                var row = RuntimeUiFactory.Panel(_ui.HistoryDetailsContent, $"History Detail {i + 1}", new Vector2(0, 64), Vector2.zero,
                    i % 2 == 0 ? RuntimeUiFactory.Hex("EAF4FC") : RuntimeUiFactory.Hex("F7FAFD"));
                var layout = row.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 64;
                layout.preferredHeight = 64;
                RuntimeUiFactory.Text(row.transform, "Entry", text, 18, RuntimeUiFactory.Navy, TextAlignmentOptions.MidlineLeft, i == 0);
            }
        }

        private void SetHistoryListVisible(bool visible)
        {
            _ui.HistoryContent.gameObject.SetActive(visible);
            _ui.HistoryStatusText.gameObject.SetActive(visible);
            _ui.HistoryColumnsText.gameObject.SetActive(visible);
            _ui.HistoryDetailPanel.SetActive(!visible);
        }

        private void HandleHistoryBack()
        {
            if (_historyDetailsOpen)
            {
                _historyDetailsOpen = false;
                SetHistoryListVisible(true);
            }
            else
            {
                ShowMainMenu();
            }
        }

        private void ShowStudyPanel()
        {
            SetScreen(_ui.StudyPanel);
            _studyMaterials = StudyMaterialCatalog.Build(_lessons);
            _studyTopicButtons.Clear();
            ClearContent(_ui.StudyListContent);
            _showStudyAnswers = false;
            UpdateStudyToggleLabel();

            if (_studyMaterials.Count == 0)
            {
                _ui.StudyDetailTitle.text = "Chưa có bài giảng sẵn sàng";
                _ui.StudyDetailText.text = "Hãy thêm câu hỏi trong mục Chỉnh sửa câu hỏi rồi quay lại học tập và ôn luyện.";
                return;
            }

            for (var i = 0; i < _studyMaterials.Count; i++)
            {
                var material = _studyMaterials[i];
                var index = i;
                var qCount = material.PracticeQuestions != null ? material.PracticeQuestions.Count : 0;
                var row = RuntimeUiFactory.Button(_ui.StudyListContent, $"Study Topic {material.LessonId}",
                    $"{material.Title}\n<size=14><color=#E8F6F3>{qCount} câu ôn tập</color></size>",
                    new Vector2(0, 74), Vector2.zero,
                    i % 2 == 0 ? RuntimeUiFactory.Blue : RuntimeUiFactory.Cyan,
                    () => ShowStudyMaterial(index), fontSize: 16);
                var label = row.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.margin = new Vector4(12, 4, 10, 4);
                    label.color = Color.white;
                    label.richText = true;
                    label.raycastTarget = false;
                }
                var outline = row.gameObject.AddComponent<Outline>();
                outline.effectColor = RuntimeUiFactory.Gold;
                outline.effectDistance = new Vector2(3, -3);
                outline.enabled = false;
                var layout = row.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 74;
                layout.preferredHeight = 74;
                _studyTopicButtons.Add(row);
            }

            _selectedStudyIndex = Mathf.Clamp(_selectedStudyIndex, 0, _studyMaterials.Count - 1);
            ShowStudyMaterial(_selectedStudyIndex);
        }

        private void ToggleStudyAnswers()
        {
            _showStudyAnswers = !_showStudyAnswers;
            UpdateStudyToggleLabel();
            ShowStudyMaterial(_selectedStudyIndex);
        }

        private void UpdateStudyToggleLabel()
        {
            if (_ui.StudyToggleAnswersButton == null) return;
            var label = _ui.StudyToggleAnswersButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = _showStudyAnswers ? "Ẩn đáp án để tự luyện" : "Hiện đáp án & giải thích";
            }
        }

        private void ShowStudyMaterial(int index)
        {
            if (index < 0 || index >= _studyMaterials.Count) return;
            _selectedStudyIndex = index;
            var material = _studyMaterials[index];
            _ui.StudyDetailTitle.text = material.Title;
            _ui.StudyDetailText.text = StudyMaterialCatalog.FormatBody(material, _showStudyAnswers);

            for (var i = 0; i < _studyTopicButtons.Count; i++)
            {
                var btn = _studyTopicButtons[i];
                if (btn == null) continue;
                var selected = i == index;
                var outline = btn.GetComponent<Outline>();
                if (outline != null) outline.enabled = selected;
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = selected ? new Color(1f, 0.96f, 0.76f, 1f) : Color.white;
            }

            if (_ui.StudyDetailText != null)
            {
                var contentRect = _ui.StudyDetailText.transform.parent as RectTransform;
                if (contentRect != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
                    var scroll = contentRect.GetComponentInParent<ScrollRect>();
                    if (scroll != null)
                    {
                        Canvas.ForceUpdateCanvases();
                        scroll.verticalNormalizedPosition = 1f;
                    }
                }
            }
        }

        private void SelectAvatar(string avatar)
        {
            _pendingAvatar = ClassroomQuizAvatarCatalog.NormalizeStudentKey(avatar);
            UpdateAvatarPreview(_pendingAvatar);
            RefreshAvatarSelection();
        }

        private void UpdateAvatarPreview(string avatarKey)
        {
            var normalized = ClassroomQuizAvatarCatalog.NormalizeStudentKey(avatarKey);
            var sprite = ClassroomQuizAvatarCatalog.GetStudentSprite(normalized);
            if (_ui.AvatarPreviewImage != null && sprite != null)
            {
                _ui.AvatarPreviewImage.sprite = sprite;
                _ui.AvatarPreviewImage.color = Color.white;
                _ui.AvatarPreview.text = $"Avatar của bạn: {ClassroomQuizAvatarCatalog.DisplayNameForKey(normalized)}";
            }
            else
            {
                _ui.AvatarPreview.text = normalized;
            }
        }

        private void ConfirmAvatar()
        {
            ClassroomQuizPreferences.SetString("ClassroomQuiz.Avatar", _pendingAvatar);
            ClassroomQuizPreferences.Save();
            var token = ClassroomQuizPreferences.GetString(PhpApiClient.AccountTokenPreferenceKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(token))
            {
                StartCoroutine(PhpApiClient.Post(PhpApiClient.ConfiguredUrl,
                    new ClassroomQuizApiRequest { action = "updateAvatar", avatarKey = _pendingAvatar }, token,
                    response =>
                    {
                        if (response == null || !response.success)
                        {
                            _ui.MainStatusText.text = response?.error ?? "Không lưu được avatar vào tài khoản.";
                        }
                    }));
            }
            RefreshWelcome();
            ShowMainMenu();
        }

        private void RefreshAvatarSelection()
        {
            if (_ui.AvatarChoiceButtons == null) return;
            for (var i = 0; i < _ui.AvatarChoiceButtons.Length; i++)
            {
                var button = _ui.AvatarChoiceButtons[i];
                var outline = button.GetComponent<Outline>();
                var selected = _ui.AvatarChoices[i] == _pendingAvatar;
                if (outline != null) outline.enabled = selected;
                if (button.targetGraphic is Image img && img.sprite != null)
                {
                    img.color = selected ? Color.white : new Color(0.88f, 0.88f, 0.88f, 0.92f);
                    button.transform.localScale = selected ? Vector3.one * 1.1f : Vector3.one * 0.92f;
                }
                else
                {
                    button.targetGraphic.color = selected ? RuntimeUiFactory.Hex("168A53") : RuntimeUiFactory.Purple;
                }
            }
        }

        private static void ClearContent(Transform content)
        {
            foreach (Transform child in content)
            {
                Destroy(child.gameObject);
            }
        }

        private void ShowSettingsPanel()
        {
            SetScreen(_ui.SettingsPanel);
        }

        private void ShowRoomHub()
        {
            SetScreen(_ui.RoomHubPanel);
        }

        private void ShowCreateRoomPanel()
        {
            UpdateLessonSummary();
            OnModeChanged(_selectedModeIndex);
            OnTeamCountChanged(_selectedTeamCount);
            SetScreen(_ui.CreateRoomPanel);
        }

        private void ShowJoinRoomPanel()
        {
            _ui.RoomCodeInput.text = string.Empty;
            SetScreen(_ui.JoinRoomPanel);
        }

        private void OpenWaitingRoom()
        {
            _ui.RoomCodeText.text = ClassroomQuizSessionState.RoomCode;
            _ui.StartGameButton.gameObject.SetActive(ClassroomQuizSessionState.IsTeacher);
            _ui.StartGameButton.interactable = ClassroomQuizSessionState.IsTeacher && _waitingStudentCount >= 2 && !_waitingRoomStarted;
            if (string.IsNullOrEmpty(_ui.RosterText.text))
            {
                _ui.RosterText.text = ClassroomQuizPreferences.GetString("ClassroomQuiz.DisplayName", "Guest");
            }
            SetScreen(_ui.WaitingRoomPanel);
        }

        private void OpenQuestionEditor()
        {
            _editingLesson = SelectedLesson();
            if (_editingLesson == null)
            {
                SetStatus("Chưa chọn được bài học để chỉnh sửa.", RuntimeUiFactory.Red);
                return;
            }

            _ui.LessonTitleInput.text = _editingLesson.title;
            _editingQuestions = _editingLesson.questions == null
                ? new List<LessonQuestionData>()
                : _editingLesson.questions.Select(CloneQuestion).ToList();
            while (_editingQuestions.Count < LessonDefinition.MinQuestions)
            {
                _editingQuestions.Add(CreateBlankQuestion(_editingLesson.lessonId, _editingLesson.title, _editingQuestions.Count + 1));
            }
            RebuildEditorRows();
            if (_ui.QuestionEditorAddButton != null) _ui.QuestionEditorAddButton.interactable = true;
            if (_ui.QuestionEditorSaveButton != null) _ui.QuestionEditorSaveButton.interactable = true;
            SetEditorStatus(
                $"Đang chỉnh sửa {_editingQuestions.Count}/{LessonDefinition.MaxQuestions} câu ({(_editingLesson.isDemo ? "DEMO" : "Bài học")}).",
                Color.white);
            SetScreen(_ui.QuestionEditorPanel);
        }

        private void SetEditorStatus(string message, Color color)
        {
            if (_ui.EditorStatusText == null) return;
            _ui.EditorStatusText.text = message;
            _ui.EditorStatusText.color = color;
        }

        private void RebuildEditorRows(bool scrollToBottom = false)
        {
            if (_ui.QuestionEditorContent == null) return;
            for (var i = _ui.QuestionEditorContent.childCount - 1; i >= 0; i--)
            {
                var child = _ui.QuestionEditorContent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
            _editorRows.Clear();
            for (var i = 0; i < _editingQuestions.Count; i++)
            {
                var rowIndex = i;
                _editorRows.Add(StartSceneRuntimeUi.BuildQuestionRow(_ui.QuestionEditorContent, _editingQuestions[i], i,
                    () => RemoveEditorQuestion(rowIndex)));
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_ui.QuestionEditorContent);
            if (scrollToBottom)
            {
                var scroll = _ui.QuestionEditorContent.GetComponentInParent<ScrollRect>();
                if (scroll != null)
                {
                    Canvas.ForceUpdateCanvases();
                    scroll.verticalNormalizedPosition = 0f;
                }
            }
        }

        private void AddEditorQuestion()
        {
            if (_editingLesson == null)
            {
                SetEditorStatus("Chưa chọn bài học để thêm câu.", RuntimeUiFactory.Red);
                return;
            }
            CaptureEditorValues();
            if (_editingQuestions.Count >= LessonDefinition.MaxQuestions)
            {
                SetEditorStatus($"Mỗi bài tối đa {LessonDefinition.MaxQuestions} câu.", RuntimeUiFactory.Gold);
                return;
            }

            _editingQuestions.Add(CreateBlankQuestion(_editingLesson.lessonId, _ui.LessonTitleInput.text, _editingQuestions.Count + 1));
            RebuildEditorRows(scrollToBottom: true);
            SetEditorStatus($"Đã thêm câu {_editingQuestions.Count}/{LessonDefinition.MaxQuestions}. Hãy nhập nội dung rồi nhấn Lưu.", RuntimeUiFactory.Gold);
        }

        private void RemoveEditorQuestion(int index)
        {
            if (_editingLesson == null) return;
            CaptureEditorValues();
            if (_editingQuestions.Count <= LessonDefinition.MinQuestions)
            {
                SetEditorStatus($"Mỗi bài cần tối thiểu {LessonDefinition.MinQuestions} câu.", RuntimeUiFactory.Gold);
                return;
            }

            if (index >= 0 && index < _editingQuestions.Count)
            {
                _editingQuestions.RemoveAt(index);
                RebuildEditorRows();
                SetEditorStatus($"Đã xóa câu {index + 1}. Còn {_editingQuestions.Count}/{LessonDefinition.MaxQuestions} câu.", RuntimeUiFactory.Gold);
            }
        }

        private void CaptureEditorValues()
        {
            if (_editingLesson == null) return;
            var title = _ui.LessonTitleInput != null ? _ui.LessonTitleInput.text.Trim() : string.Empty;
            var questions = new List<LessonQuestionData>(_editorRows.Count);
            for (var i = 0; i < _editorRows.Count; i++)
            {
                var row = _editorRows[i];
                if (row == null) continue;
                var question = row.Build(_editingLesson.lessonId, title, i + 1);
                if (string.IsNullOrWhiteSpace(question.questionId))
                {
                    question.questionId = $"lesson-{_editingLesson.lessonId}-question-{i + 1}";
                }
                questions.Add(question);
            }
            _editingQuestions = questions;
        }

        private void SaveEditedQuestions()
        {
            if (_editingLesson == null)
            {
                SetEditorStatus("Không tìm thấy bài học đang sửa.", RuntimeUiFactory.Red);
                return;
            }

            CaptureEditorValues();
            var title = _ui.LessonTitleInput != null ? _ui.LessonTitleInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(title))
            {
                SetEditorStatus("Tên bài không được để trống.", RuntimeUiFactory.Red);
                return;
            }

            var edited = new LessonDefinition
            {
                lessonId = _editingLesson.lessonId,
                title = title,
                status = LessonStatus.Ready,
                isDemo = _editingLesson.isDemo,
                summary = _editingLesson.isDemo
                    ? "DEMO — câu hỏi minh họa đã được giáo viên rà soát/chỉnh sửa."
                    : $"Bộ {_editingQuestions.Count} câu hỏi đã được cập nhật.",
                defaultQuestionDurationSeconds = _editingLesson.defaultQuestionDurationSeconds,
                questions = _editingQuestions
            };
            if (!edited.ValidateQuestions(out var validationError))
            {
                SetEditorStatus(validationError, RuntimeUiFactory.Red);
                return;
            }

            foreach (var question in edited.questions)
            {
                question.lessonId = edited.lessonId;
                question.lessonTitle = edited.title;
            }

            var index = _lessons.FindIndex(lesson => lesson.lessonId == edited.lessonId);
            if (index < 0)
            {
                SetEditorStatus("Không tìm thấy slot bài học cần cập nhật.", RuntimeUiFactory.Red);
                return;
            }

            // Always persist locally right away so changes are never lost when offline
            _lessons[index] = edited;
            _lessonRepository.SaveLessons(_lessons);
            PopulateLessonDropdown();
            OnLessonSelected(index);

            var token = ClassroomQuizPreferences.GetString(PhpApiClient.AccountTokenPreferenceKey, string.Empty);
            if (string.IsNullOrWhiteSpace(token))
            {
                SetScreen(_ui.CreateRoomPanel);
                SetStatus($"Đã lưu {edited.questions.Count} câu cho \"{edited.title}\" (chế độ cục bộ).", RuntimeUiFactory.Green);
                return;
            }

            _ui.QuestionEditorSaveButton.interactable = false;
            SetEditorStatus("Đang lưu bộ câu hỏi vào database…", RuntimeUiFactory.Gold);
            StartCoroutine(PhpApiClient.Post(PhpApiClient.ConfiguredUrl, new ClassroomQuizApiRequest
            {
                action = "saveLessonQuestions",
                lessonId = edited.lessonId,
                title = edited.title,
                summary = edited.summary,
                questions = edited.questions
            }, token, response =>
            {
                _ui.QuestionEditorSaveButton.interactable = true;
                SetScreen(_ui.CreateRoomPanel);
                if (response == null || !response.success)
                {
                    SetStatus($"Đã lưu cục bộ {edited.questions.Count} câu (chưa đồng bộ database: {response?.error ?? "không có kết nối"}).", RuntimeUiFactory.Orange);
                    return;
                }

                SetStatus($"Đã lưu thành công {edited.questions.Count} câu cho \"{edited.title}\"!", RuntimeUiFactory.Green);
            }));
        }

        private void SaveSettings()
        {
            var address = _ui.ServerAddressInput.text.Trim();
            var portText = _ui.ServerPortInput.text.Trim();
            if (string.IsNullOrWhiteSpace(address) || !int.TryParse(portText, out var port) || port < 1 || port > 65535)
            {
                SetStatus("Nhập địa chỉ server và cổng từ 1 đến 65535.", RuntimeUiFactory.Red);
                return;
            }

            ClassroomQuizPreferences.SetString("ClassroomQuiz.ServerAddress", address);
            ClassroomQuizPreferences.SetInt("ClassroomQuiz.ServerPort", port);
            ClassroomQuizPreferences.SetFloat("ClassroomQuiz.Volume", _ui.VolumeSlider.value);
            AudioListener.volume = _ui.VolumeSlider.value;
            ClassroomQuizPreferences.Save();
            SetStatus("Đã lưu IP, cổng và âm lượng.", RuntimeUiFactory.Green);
        }

        private QuizRoomPayload BuildRoomPayload(LessonDefinition lesson)
        {
            var payload = new QuizRoomPayload
            {
                schemaVersion = 1,
                lessonTitle = lesson.title,
                summary = lesson.summary,
                questions = new List<LessonQuestionData>(lesson.questions.Count)
            };
            foreach (var source in lesson.questions)
            {
                var question = CloneQuestion(source);
                question.lessonId = lesson.lessonId;
                question.lessonTitle = lesson.title;
                payload.questions.Add(question);
            }
            return payload;
        }

        private void CopyRoomCode()
        {
            GUIUtility.systemCopyBuffer = ClassroomQuizSessionState.RoomCode;
            _ui.WaitingStatusText.text = "Đã sao chép mã phòng.";
        }

        private void OnExitClicked()
        {
#if UNITY_EDITOR
            Debug.Log("Exit selected in the Unity Editor.");
#else
            Application.Quit();
#endif
        }

        private static int DurationForIndex(int selectedIndex)
        {
            var durations = new[] { 5, 10, 15, 20 };
            return durations[Mathf.Clamp(selectedIndex, 0, durations.Length - 1)];
        }

        private static LessonQuestionData CreateBlankQuestion(int lessonId, string lessonTitle, int index)
        {
            return new LessonQuestionData
            {
                lessonId = lessonId,
                lessonTitle = lessonTitle ?? string.Empty,
                questionId = $"lesson-{lessonId}-question-{index}",
                sequenceIndex = index,
                prompt = string.Empty,
                options = new List<string> { string.Empty, string.Empty, string.Empty, string.Empty },
                correctIndex = 0,
                explanation = string.Empty
            };
        }

        private static LessonQuestionData CloneQuestion(LessonQuestionData source)
        {
            return new LessonQuestionData
            {
                lessonId = source.lessonId,
                lessonTitle = source.lessonTitle,
                questionId = source.questionId,
                sequenceIndex = source.sequenceIndex,
                prompt = source.prompt,
                options = source.options == null ? new List<string>() : new List<string>(source.options),
                correctIndex = source.correctIndex,
                explanation = source.explanation
            };
        }
    }
}
