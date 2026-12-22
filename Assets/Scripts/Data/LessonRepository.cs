using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ClassroomQuiz.Data
{
    public enum LessonStatus
    {
        Draft,
        Ready
    }

    [Serializable]
    public sealed class LessonQuestionData
    {
        public int lessonId;
        public string lessonTitle = string.Empty;
        public string questionId = string.Empty;
        public int sequenceIndex;
        public string prompt = string.Empty;
        public List<string> options = new List<string> { string.Empty, string.Empty, string.Empty, string.Empty };
        public int correctIndex;
        public string explanation = string.Empty;

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                error = "Nội dung câu hỏi không được để trống.";
                return false;
            }

            if (options == null || options.Count != 4)
            {
                error = "Mỗi câu hỏi phải có đúng 4 đáp án.";
                return false;
            }

            for (var i = 0; i < options.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(options[i]))
                {
                    error = $"Đáp án {i + 1} không được để trống.";
                    return false;
                }
            }

            if (correctIndex < 0 || correctIndex > 3)
            {
                error = "Đáp án đúng phải nằm trong khoảng 0–3.";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }

    [Serializable]
    public sealed class LessonDefinition
    {
        public int lessonId;
        public string title = string.Empty;
        public LessonStatus status;
        public bool isDemo;
        public string summary = string.Empty;
        public int defaultQuestionDurationSeconds = 15;
        public List<LessonQuestionData> questions = new List<LessonQuestionData>();

        public bool IsReadyForRoom => status == LessonStatus.Ready && ValidateQuestions(out _);

        public bool ValidateQuestions()
        {
            return ValidateQuestions(out _);
        }

        public const int MinQuestions = 2;
        public const int MaxQuestions = 20;

        public bool ValidateQuestions(out string error)
        {
            if (questions == null || questions.Count < MinQuestions || questions.Count > MaxQuestions)
            {
                error = $"Mỗi bài cần từ {MinQuestions} đến {MaxQuestions} câu hỏi.";
                return false;
            }

            for (var i = 0; i < questions.Count; i++)
            {
                if (questions[i] == null)
                {
                    error = $"Câu hỏi {i + 1} không hợp lệ.";
                    return false;
                }

                if (!questions[i].IsValid(out var questionError))
                {
                    error = $"Câu hỏi {i + 1}: {questionError}";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }

    [Serializable]
    public sealed class LessonRepositoryData
    {
        public int schemaVersion = 1;
        public List<LessonDefinition> lessons = new List<LessonDefinition>();
    }

    [Serializable]
    public sealed class QuizRoomPayload
    {
        public int schemaVersion = 1;
        public string lessonTitle = string.Empty;
        public string summary = string.Empty;
        public List<LessonQuestionData> questions = new List<LessonQuestionData>();
    }

    public interface IQuestionRepository
    {
        List<LessonDefinition> LoadLessons();
        LessonDefinition GetLesson(int lessonId);
        bool SaveLessons(List<LessonDefinition> lessons);
    }

    public sealed class JsonLessonRepository : IQuestionRepository
    {
        private readonly string _persistentPath;

        public JsonLessonRepository()
        {
            var baseDirectory = Path.Combine(Application.persistentDataPath, "ClassroomQuiz");
            Directory.CreateDirectory(baseDirectory);
            _persistentPath = Path.Combine(baseDirectory, "ClassroomQuizLessons.json");
            EnsurePersistentDefaultExists();
        }

        public List<LessonDefinition> LoadLessons()
        {
            if (!File.Exists(_persistentPath))
            {
                return BuildDefaultLessons();
            }

            try
            {
                var data = JsonUtility.FromJson<LessonRepositoryData>(File.ReadAllText(_persistentPath));
                if (data != null && IsCompleteLessonSet(data.lessons))
                {
                    var migrated = MigrateDefaultDemoLesson(data.lessons);
                    if (UpgradeEmptyDraftLessons(data.lessons) || migrated)
                    {
                        SaveLessons(data.lessons);
                    }
                    return data.lessons;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Không thể đọc dữ liệu bài học; dùng dữ liệu mặc định. {exception.Message}");
            }

            return BuildDefaultLessons();
        }

        private static bool MigrateDefaultDemoLesson(List<LessonDefinition> lessons)
        {
            var demoLesson = lessons.Find(lesson => lesson.lessonId == 1 && lesson.isDemo);
            if (demoLesson == null || demoLesson.questions == null || demoLesson.questions.Count != 3
                || demoLesson.questions.Exists(question => question == null))
            {
                return false;
            }

            var isOriginalDemo = demoLesson.questions[0].questionId == "demo-triangle-area-1"
                && demoLesson.questions[1].questionId == "demo-triangle-area-2"
                && demoLesson.questions[2].questionId == "demo-triangle-area-3";
            if (!isOriginalDemo)
            {
                return false;
            }

            demoLesson.questions = BuildDemoQuestions(demoLesson.lessonId, demoLesson.title);
            demoLesson.summary = "DEMO — 5 câu hỏi đi từ công thức đến nhận diện dữ kiện và vận dụng tính diện tích tam giác.";
            return true;
        }

        public LessonDefinition GetLesson(int lessonId)
        {
            var lessons = LoadLessons();
            foreach (var lesson in lessons)
            {
                if (lesson.lessonId == lessonId)
                {
                    return lesson;
                }
            }

            return null;
        }

        public bool SaveLessons(List<LessonDefinition> lessons)
        {
            if (!IsCompleteLessonSet(lessons))
            {
                return false;
            }

            try
            {
                var json = JsonUtility.ToJson(new LessonRepositoryData { lessons = lessons }, true);
                var temporaryPath = _persistentPath + ".tmp";
                File.WriteAllText(temporaryPath, json);
                if (File.Exists(_persistentPath))
                {
                    File.Copy(temporaryPath, _persistentPath, true);
                    File.Delete(temporaryPath);
                }
                else
                {
                    File.Move(temporaryPath, _persistentPath);
                }
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Không thể lưu dữ liệu bài học: {exception.Message}");
                return false;
            }
        }

        public string PersistentDataPath => _persistentPath;

        private static bool UpgradeEmptyDraftLessons(List<LessonDefinition> lessons)
        {
            var defaults = BuildDefaultLessons();
            var changed = false;
            for (var i = 0; i < lessons.Count && i < defaults.Count; i++)
            {
                var current = lessons[i];
                var fallback = defaults[i];
                if (current == null || fallback == null) continue;
                if (current.status == LessonStatus.Draft
                    && (current.questions == null || current.questions.Count == 0)
                    && fallback.status == LessonStatus.Ready)
                {
                    lessons[i] = fallback;
                    changed = true;
                }
            }
            return changed;
        }

        public static List<LessonDefinition> BuildDefaultLessons()
        {
            var lessons = new List<LessonDefinition>(42);
            var presetLessons = BuildDiverseExamLessons();
            for (var i = 1; i <= 42; i++)
            {
                var preset = presetLessons.Find(item => item.lessonId == i);
                if (preset != null)
                {
                    lessons.Add(preset);
                    continue;
                }

                lessons.Add(new LessonDefinition
                {
                    lessonId = i,
                    title = $"Bài {i}",
                    status = LessonStatus.Draft,
                    isDemo = false,
                    summary = "Bài nháp — giáo viên cần thêm câu hỏi trước khi tạo phòng.",
                    defaultQuestionDurationSeconds = 15,
                    questions = new List<LessonQuestionData>()
                });
            }

            return lessons;
        }

        private static LessonDefinition CreateReadyLesson(int lessonId, string title, string summary, bool isDemo, params LessonQuestionData[] questions)
        {
            var list = new List<LessonQuestionData>(questions.Length);
            for (var i = 0; i < questions.Length; i++)
            {
                var q = questions[i];
                q.lessonId = lessonId;
                q.lessonTitle = title;
                q.questionId = $"lesson-{lessonId}-q-{i + 1}";
                q.sequenceIndex = i + 1;
                list.Add(q);
            }

            return new LessonDefinition
            {
                lessonId = lessonId,
                title = title,
                status = LessonStatus.Ready,
                isDemo = isDemo,
                summary = summary,
                defaultQuestionDurationSeconds = 15,
                questions = list
            };
        }

        private static LessonQuestionData Q(string prompt, string a, string b, string c, string d, int correctIndex, string explanation)
        {
            return new LessonQuestionData
            {
                prompt = prompt,
                options = new List<string> { a, b, c, d },
                correctIndex = correctIndex,
                explanation = explanation
            };
        }

        private static List<LessonDefinition> BuildDiverseExamLessons()
        {
            var demo = new LessonDefinition
            {
                lessonId = 1,
                title = "Bài 1 — Diện tích tam giác",
                status = LessonStatus.Ready,
                isDemo = true,
                summary = "DEMO — 5 câu hỏi đi từ công thức đến nhận diện dữ kiện và vận dụng tính diện tích tam giác.",
                defaultQuestionDurationSeconds = 15,
                questions = BuildDemoQuestions(1, "Bài 1 — Diện tích tam giác")
            };

            return new List<LessonDefinition>
            {
                demo,
                CreateReadyLesson(2, "Bài 2 — Hình chữ nhật & hình vuông", "Phân biệt diện tích với chu vi, rồi tìm độ dài cạnh còn thiếu từ dữ kiện.", false,
                    Q("Hình chữ nhật dài 12 cm, rộng 7 cm. Diện tích là bao nhiêu?", "19 cm²", "38 cm²", "84 cm²", "168 cm²", 2, "S = dài × rộng = 12 × 7 = 84 cm²."),
                    Q("Hình chữ nhật dài 12 cm, rộng 7 cm. Chu vi là bao nhiêu?", "19 cm", "38 cm", "84 cm", "24 cm", 1, "P = 2 × (12 + 7) = 38 cm."),
                    Q("Hình vuông có cạnh 8 cm. Diện tích của hình vuông là gì?", "16 cm²", "32 cm²", "64 cm²", "128 cm²", 2, "S = 8 × 8 = 64 cm²."),
                    Q("Hình chữ nhật có diện tích 90 cm² và chiều dài 15 cm. Chiều rộng là bao nhiêu?", "5 cm", "6 cm", "75 cm", "105 cm", 1, "Rộng = 90 ÷ 15 = 6 cm."),
                    Q("Hình chữ nhật có chu vi 48 cm và chiều dài 15 cm. Chiều rộng là bao nhiêu?", "9 cm", "18 cm", "24 cm", "33 cm", 0, "Nửa chu vi = 24 cm, rộng = 24 − 15 = 9 cm.")),
                CreateReadyLesson(3, "Bài 3 — Phân số", "Nhận biết phân số tương đương, quy đồng và thực hiện bốn phép tính.", false,
                    Q("Phân số nào bằng 3/5?", "9/20", "12/20", "12/15", "15/12", 1, "Nhân tử và mẫu của 3/5 với 4 được 12/20."),
                    Q("Tính 1/4 + 2/3.", "3/7", "11/12", "3/12", "5/12", 1, "3/12 + 8/12 = 11/12."),
                    Q("Tính 5/6 − 1/4.", "4/2", "7/12", "1/2", "4/10", 1, "10/12 − 3/12 = 7/12."),
                    Q("Tính và rút gọn 3/8 × 4/9.", "1/6", "7/17", "12/17", "3/2", 0, "12/72 rút gọn chia 12 được 1/6."),
                    Q("Tính 5/6 ÷ 10/9.", "3/4", "50/54", "2/3", "4/3", 0, "5/6 × 9/10 = 45/60 = 3/4.")),
                CreateReadyLesson(4, "Bài 4 — Số thập phân & phần trăm", "Cộng, nhân số thập phân và vận dụng phần trăm trong tình huống thực tế.", false,
                    Q("Tính 3,6 + 0,45.", "3,65", "4,05", "4,5", "8,1", 1, "3,60 + 0,45 = 4,05."),
                    Q("Tính 2,4 × 0,5.", "0,12", "1,2", "2,9", "12", 1, "Một nửa của 2,4 là 1,2."),
                    Q("15% của 200 là bao nhiêu?", "15", "20", "30", "185", 2, "0,15 × 200 = 30."),
                    Q("Món hàng 480.000 đồng giảm 10%. Giá sau giảm là bao nhiêu?", "48.000 đồng", "432.000 đồng", "470.000 đồng", "528.000 đồng", 1, "480.000 − 48.000 = 432.000 đồng."),
                    Q("Số 0,75 viết thành phân số tối giản là gì?", "75/10", "3/4", "7/5", "1/4", 1, "75/100 rút gọn chia 25 được 3/4.")),
                CreateReadyLesson(5, "Bài 5 — Số nguyên", "Cộng trừ nhân số nguyên, so sánh trên trục số và giá trị tuyệt đối.", false,
                    Q("Tính −7 + 12.", "−19", "−5", "5", "19", 2, "12 − 7 = 5 và mang dấu dương."),
                    Q("Tính 8 − 13.", "−5", "5", "21", "−21", 0, "8 + (−13) = −5."),
                    Q("Số nào lớn hơn: −4 hay −9?", "−9", "−4", "Bằng nhau", "Không so sánh được", 1, "−4 nằm bên phải −9 trên trục số."),
                    Q("Tính (−3) × 5.", "−15", "15", "−8", "8", 0, "Khác dấu cho tích âm: −15."),
                    Q("Giá trị tuyệt đối của −8 là bao nhiêu?", "−8", "0", "8", "16", 2, "Khoảng cách từ −8 đến 0 là 8.")),
                CreateReadyLesson(6, "Bài 6 — Tỉ số & tỉ lệ", "Rút gọn tỉ số, bài toán tỉ lệ bản đồ và chia phần theo tỉ lệ.", false,
                    Q("Tỉ số 2 : 5 tương đương với tỉ số nào?", "4 : 7", "6 : 15", "5 : 2", "8 : 10", 1, "Nhân cả hai số với 3 được 6 : 15."),
                    Q("Pha 2 phần si-rô với 3 phần nước. Dùng 12 cốc nước cần mấy cốc si-rô?", "6", "8", "9", "18", 1, "12 ÷ 3 = 4, vậy si-rô = 2 × 4 = 8 cốc."),
                    Q("Bản đồ tỉ lệ 1 : 100.000, cách nhau 3 cm thì thực tế là bao nhiêu?", "300 m", "3 km", "30 km", "300 km", 1, "300.000 cm = 3.000 m = 3 km."),
                    Q("4 quyển vở giá 20.000 đồng. 7 quyển giá bao nhiêu?", "27.000 đồng", "30.000 đồng", "35.000 đồng", "40.000 đồng", 2, "Mỗi quyển 5.000 đồng, 7 quyển = 35.000 đồng."),
                    Q("Chia 80.000 đồng theo tỉ lệ 3 : 5. Phần nhỏ hơn là bao nhiêu?", "24.000 đồng", "30.000 đồng", "32.000 đồng", "50.000 đồng", 1, "8 phần → 10.000/phần → 3 phần = 30.000 đồng.")),
                CreateReadyLesson(7, "Bài 7 — Khoa học tự nhiên", "Khám phá hệ Mặt Trời, quang hợp, năng lượng và cơ thể người.", false,
                    Q("Hành tinh nào gần Mặt Trời nhất?", "Sao Kim", "Sao Thủy", "Sao Hỏa", "Trái Đất", 1, "Sao Thủy nằm gần Mặt Trời nhất."),
                    Q("Khí nào cây xanh hấp thụ khi quang hợp?", "Oxy (O₂)", "Nitơ (N₂)", "Cacbonic (CO₂)", "Hydro (H₂)", 2, "Quang hợp hấp thụ CO₂ và thải ra O₂."),
                    Q("Nước tinh khiết sôi ở nhiệt độ bao nhiêu (1 atm)?", "0 °C", "50 °C", "100 °C", "120 °C", 2, "Nước sôi ở 100 °C."),
                    Q("Cơ quan nào bơm máu đi nuôi cơ thể?", "Phổi", "Tim", "Gan", "Dạ dày", 1, "Tim co bóp bơm máu tuần hoàn."),
                    Q("Nguồn năng lượng nào tái tạo được?", "Than đá", "Dầu mỏ", "Ánh sáng Mặt Trời", "Khí đốt", 2, "Năng lượng Mặt Trời luôn tái tạo.")),
                CreateReadyLesson(8, "Bài 8 — Lịch sử & Địa lý Việt Nam", "Kiến thức địa lý đất nước, sông ngòi, thủ đô và mốc lịch sử.", false,
                    Q("Thủ đô của Việt Nam là thành phố nào?", "Đà Nẵng", "TP. Hồ Chí Minh", "Hà Nội", "Huế", 2, "Hà Nội là thủ đô của Việt Nam."),
                    Q("Sông lớn nhất miền Bắc Việt Nam là sông nào?", "Sông Tiền", "Sông Hồng", "Sông Hương", "Sông Cửu Long", 1, "Sông Hồng bồi đắp đồng bằng Bắc Bộ."),
                    Q("Việt Nam thuộc khu vực nào của châu Á?", "Đông Nam Á", "Đông Bắc Á", "Trung Á", "Tây Á", 0, "Việt Nam thuộc Đông Nam Á."),
                    Q("Chiến thắng Điện Biên Phủ diễn ra năm nào?", "1945", "1954", "1968", "1975", 1, "Ngày 7/5/1954."),
                    Q("Đỉnh núi cao nhất Việt Nam là đỉnh nào?", "Bà Đen", "Ngọc Linh", "Fansipan", "Bạch Mã", 2, "Fansipan cao 3.143 m.")),
                CreateReadyLesson(9, "Bài 9 — Ngữ văn & Tiếng Việt", "Từ loại, biện pháp tu từ, thành ngữ và chính tả tiếng Việt.", false,
                    Q("Từ nào sau đây là động từ?", "Xinh đẹp", "Chạy nhảy", "Bàn ghế", "Thông minh", 1, "'Chạy nhảy' chỉ hành động nên là động từ."),
                    Q("Câu 'Mặt trời xuống biển như hòn lửa' dùng biện pháp gì?", "Nhân hóa", "So sánh", "Hoán dụ", "Điệp ngữ", 1, "Từ 'như' biểu thị phép so sánh."),
                    Q("Thành ngữ 'Uống nước nhớ nguồn' khuyên điều gì?", "Tiết kiệm nước", "Biết ơn cội nguồn", "Tập thể thao", "Bảo vệ rừng", 1, "Nhắc nhở lòng biết ơn người đi trước."),
                    Q("Trong 'Chú mèo nhỏ đang sưởi nắng', từ 'nhỏ' là từ loại gì?", "Danh từ", "Động từ", "Tính từ", "Số từ", 2, "'Nhỏ' chỉ đặc điểm nên là tính từ."),
                    Q("Từ nào viết đúng chính tả?", "Chân trọng", "Trân trọng", "Trân chọng", "Chân chọng", 1, "'Trân trọng' là cách viết đúng.")),
                CreateReadyLesson(10, "Bài 10 — Tiếng Anh giao tiếp", "Từ vựng lớp học, ngữ pháp cơ bản và mẫu câu thông dụng.", false,
                    Q("Từ tiếng Anh nào nghĩa là 'bảng phấn'?", "Notebook", "Chalkboard", "Pencil", "Backpack", 1, "'Chalkboard' là bảng phấn."),
                    Q("Chọn từ đúng: 'She ___ to school every day.'", "go", "goes", "going", "gone", 1, "Ngôi thứ ba số ít thêm -es: 'goes'."),
                    Q("Nghĩa của 'Raise your hand' là gì?", "Mở sách", "Giơ tay lên", "Đứng lên", "Ngồi xuống", 1, "Khẩu lệnh giơ tay phát biểu."),
                    Q("Từ trái nghĩa với 'fast' (nhanh) là gì?", "Tall", "Slow", "Happy", "Bright", 1, "'Slow' nghĩa là chậm."),
                    Q("Điền từ: 'How ___ students are there?'", "much", "many", "old", "long", 1, "'Students' đếm được số nhiều nên dùng 'many'.")),
                CreateReadyLesson(11, "Bài 11 — Tin học & Công nghệ", "Phần cứng, phím tắt, mạng LAN, đơn vị dữ liệu và an toàn số.", false,
                    Q("Thiết bị nào là thiết bị nhập dữ liệu (Input)?", "Màn hình", "Loa", "Bàn phím", "Máy in", 2, "Bàn phím dùng để nhập liệu vào máy tính."),
                    Q("Tổ hợp phím để sao chép (Copy) trên Windows là?", "Ctrl + V", "Ctrl + C", "Ctrl + X", "Ctrl + Z", 1, "Ctrl + C là Copy."),
                    Q("LAN là viết tắt của cụm từ nào?", "Large Area Network", "Local Area Network", "Long Access Node", "Light Audio Network", 1, "LAN = mạng cục bộ Local Area Network."),
                    Q("1 Byte bằng bao nhiêu bit?", "4 bit", "8 bit", "16 bit", "1024 bit", 1, "1 Byte = 8 bit."),
                    Q("Hành động nào giúp bảo vệ tài khoản an toàn hơn?", "Dùng mật khẩu 123456", "Chia sẻ mật khẩu", "Dùng mật khẩu mạnh & giữ kín", "Ghi mật khẩu lên bảng", 2, "Mật khẩu mạnh và bảo mật giúp tránh bị chiếm tài khoản.")),
                CreateReadyLesson(12, "Bài 12 — Tư duy Logic & IQ", "Dãy số quy luật, câu đố suy luận nhanh và mẹo tư duy.", false,
                    Q("Tìm số tiếp theo: 2, 4, 8, 16, ...", "20", "24", "30", "32", 3, "Nhân đôi mỗi bước: 16 × 2 = 32."),
                    Q("Có 3 quả táo trên bàn, bạn lấy 2 quả. Bạn có mấy quả?", "1 quả", "2 quả", "3 quả", "5 quả", 1, "Bạn chính là người cầm 2 quả đã lấy!"),
                    Q("Một năm có bao nhiêu tháng có ít nhất 28 ngày?", "1 tháng", "6 tháng", "11 tháng", "12 tháng", 3, "Cả 12 tháng đều có ít nhất 28 ngày."),
                    Q("Tìm số tiếp theo: 1, 1, 2, 3, 5, 8, ...", "11", "12", "13", "15", 2, "Dãy Fibonacci: 5 + 8 = 13."),
                    Q("Nếu hôm qua là thứ Sáu thì ngày mai là thứ mấy?", "Thứ Bảy", "Chủ Nhật", "Thứ Hai", "Thứ Ba", 1, "Hôm nay thứ Bảy nên ngày mai Chủ Nhật."))
            };
        }

        private void EnsurePersistentDefaultExists()
        {
            if (File.Exists(_persistentPath))
            {
                return;
            }

            var defaultData = new LessonRepositoryData { lessons = BuildDefaultLessons() };
            File.WriteAllText(_persistentPath, JsonUtility.ToJson(defaultData, true));
        }

        private static bool IsCompleteLessonSet(List<LessonDefinition> lessons)
        {
            if (lessons == null || lessons.Count != 42)
            {
                return false;
            }

            var seen = new HashSet<int>();
            foreach (var lesson in lessons)
            {
                if (lesson == null || lesson.lessonId < 1 || lesson.lessonId > 42 || !seen.Add(lesson.lessonId) || string.IsNullOrWhiteSpace(lesson.title))
                {
                    return false;
                }

                if (lesson.questions == null || lesson.questions.Count > LessonDefinition.MaxQuestions)
                {
                    return false;
                }

                if (lesson.status == LessonStatus.Ready && !lesson.ValidateQuestions())
                {
                    return false;
                }
            }

            return seen.Count == 42;
        }

        private static List<LessonQuestionData> BuildDemoQuestions(int lessonId, string lessonTitle)
        {
            return new List<LessonQuestionData>
            {
                new LessonQuestionData
                {
                    lessonId = lessonId,
                    lessonTitle = lessonTitle,
                    questionId = "demo-triangle-area-1",
                    sequenceIndex = 1,
                    prompt = "Công thức tính diện tích của một tam giác bất kỳ là gì?",
                    options = new List<string> { "Đáy × chiều cao", "(Đáy × chiều cao) ÷ 2", "(Đáy + chiều cao) ÷ 2", "Đáy + chiều cao" },
                    correctIndex = 1,
                    explanation = "Ghép hai tam giác bằng nhau sẽ tạo thành một hình bình hành có diện tích đáy × chiều cao. Vì một tam giác bằng một nửa hình đó nên S = (đáy × chiều cao) ÷ 2."
                },
                new LessonQuestionData
                {
                    lessonId = lessonId,
                    lessonTitle = lessonTitle,
                    questionId = "demo-triangle-area-2",
                    sequenceIndex = 2,
                    prompt = "Tam giác vuông có hai cạnh góc vuông dài 6 cm và 8 cm. Có thể dùng cạnh nào làm đáy và chiều cao để tính diện tích?",
                    options = new List<string> { "6 cm và 8 cm", "6 cm và cạnh huyền", "8 cm và cạnh huyền", "Chỉ dùng cạnh huyền" },
                    correctIndex = 0,
                    explanation = "Hai cạnh góc vuông vuông góc với nhau nên một cạnh làm đáy thì cạnh còn lại là chiều cao tương ứng. Ở đây có thể chọn đáy 8 cm và chiều cao 6 cm (hoặc đổi lại)."
                },
                new LessonQuestionData
                {
                    lessonId = lessonId,
                    lessonTitle = lessonTitle,
                    questionId = "demo-triangle-area-3",
                    sequenceIndex = 3,
                    prompt = "Một tam giác có đáy 10 cm và chiều cao tương ứng 7 cm. Khi thay vào công thức, biểu thức nào đúng?",
                    options = new List<string> { "10 × 7", "(10 + 7) ÷ 2", "(10 × 7) ÷ 2", "10 + 7" },
                    correctIndex = 2,
                    explanation = "Đáy là 10 cm, chiều cao tương ứng là 7 cm. Công thức yêu cầu lấy tích đáy và chiều cao rồi chia 2: (10 × 7) ÷ 2."
                },
                new LessonQuestionData
                {
                    lessonId = lessonId,
                    lessonTitle = lessonTitle,
                    questionId = "demo-triangle-area-4",
                    sequenceIndex = 4,
                    prompt = "Tính diện tích tam giác có đáy 10 cm và chiều cao tương ứng 7 cm.",
                    options = new List<string> { "17 cm²", "35 cm²", "70 cm²", "140 cm²" },
                    correctIndex = 1,
                    explanation = "Tính theo từng bước: 10 × 7 = 70; 70 ÷ 2 = 35. Vậy diện tích là 35 cm²."
                },
                new LessonQuestionData
                {
                    lessonId = lessonId,
                    lessonTitle = lessonTitle,
                    questionId = "demo-triangle-area-5",
                    sequenceIndex = 5,
                    prompt = "Tam giác vuông có hai cạnh góc vuông dài 6 cm và 8 cm. Diện tích tam giác là bao nhiêu?",
                    options = new List<string> { "14 cm²", "24 cm²", "48 cm²", "28 cm²" },
                    correctIndex = 1,
                    explanation = "Hai cạnh góc vuông có thể làm đáy và chiều cao. S = (6 × 8) ÷ 2 = 48 ÷ 2 = 24 cm²."
                }
            };
        }
    }
}
