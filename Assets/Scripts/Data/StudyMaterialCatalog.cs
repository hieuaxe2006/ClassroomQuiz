using System.Collections.Generic;
using System.Text;

namespace ClassroomQuiz.Data
{
    public sealed class StudyMaterial
    {
        public int LessonId;
        public string Title;
        public string Summary;
        public string Concept;
        public string WorkedExample;
        public string Challenge;
        public List<LessonQuestionData> PracticeQuestions = new List<LessonQuestionData>();
    }

    public static class StudyMaterialCatalog
    {
        private sealed class LessonGuide
        {
            public int LessonId;
            public string Concept;
            public string Example;
            public string Challenge;

            public LessonGuide(int lessonId, string concept, string example, string challenge)
            {
                LessonId = lessonId;
                Concept = concept;
                Example = example;
                Challenge = challenge;
            }
        }

        // Exact 1-to-1 guides matching the 12 lessons in LessonRepository and lesson_questions_seed.json
        private static readonly LessonGuide[] Guides =
        {
            new LessonGuide(
                1,
                "• Diện tích tam giác bằng một nửa tích của đáy và chiều cao tương ứng: S = (đáy × chiều cao) ÷ 2.\n• Đường cao bắt buộc phải vuông góc với đáy đã chọn.\n• Với tam giác vuông, hai cạnh góc vuông có thể chọn làm đáy và chiều cao tương ứng.",
                "Ví dụ 1: Tam giác có đáy 12 cm, chiều cao 5 cm.\n→ S = (12 × 5) ÷ 2 = 60 ÷ 2 = 30 cm².\nVí dụ 2: Tam giác vuông có hai cạnh góc vuông 6 cm và 8 cm.\n→ S = (6 × 8) ÷ 2 = 24 cm².",
                "Thử sức: Một tam giác có diện tích 84 cm² và đáy 14 cm. Hãy tính chiều cao tương ứng.\nGợi ý: Đảo công thức h = (2 × S) ÷ đáy."),

            new LessonGuide(
                2,
                "• Hình chữ nhật: Diện tích S = dài × rộng; Chu vi P = 2 × (dài + rộng).\n• Hình vuông: Diện tích S = cạnh × cạnh; Chu vi P = 4 × cạnh.\n• Muốn tìm chiều rộng khi biết chu vi: lấy nửa chu vi (P ÷ 2) trừ đi chiều dài.",
                "Ví dụ 1: Hình chữ nhật dài 12 cm, rộng 7 cm.\n→ S = 12 × 7 = 84 cm²; P = 2 × (12 + 7) = 38 cm.\nVí dụ 2: Hình chữ nhật có P = 48 cm, dài 15 cm.\n→ Nửa chu vi = 24 cm → rộng = 24 − 15 = 9 cm.",
                "Thử sức: Một mảnh vườn hình chữ nhật có chu vi 54 m và chiều dài 17 m. Hãy tìm chiều rộng và diện tích mảnh vườn."),

            new LessonGuide(
                3,
                "• Phân số tương đương: nhân hoặc chia cả tử và mẫu cho cùng một số khác 0.\n• Cộng/trừ phân số: quy đồng mẫu số chung trước, sau đó cộng/trừ tử số.\n• Nhân phân số: tử × tử, mẫu × mẫu rồi rút gọn.\n• Chia phân số: nhân với phân số nghịch đảo.",
                "Ví dụ 1: 1/4 + 2/3 = 3/12 + 8/12 = 11/12.\nVí dụ 2: 5/6 ÷ 10/9 = 5/6 × 9/10 = 45/60 = 3/4.",
                "Thử sức: Tính 7/10 − 1/4 rồi rút gọn kết quả (nếu có thể). Một bình có 5/6 lít nước, rót mỗi cốc 1/12 lít thì được bao nhiêu cốc?"),

            new LessonGuide(
                4,
                "• Cộng/trừ số thập phân: đặt thẳng hàng dấu phẩy rồi tính như số tự nhiên.\n• Nhân số thập phân: nhân bình thường rồi tách dấu phẩy theo tổng số chữ số thập phân.\n• Phần trăm: p% = p/100. Muốn tìm p% của A ta tính A × p ÷ 100.\n• Đổi số thập phân sang phân số: viết dưới dạng /10, /100... rồi rút gọn tối giản.",
                "Ví dụ 1: 3,6 + 0,45 = 3,60 + 0,45 = 4,05.\nVí dụ 2: Món hàng 480.000đ giảm 10%:\n→ Tiền giảm = 480.000 × 0,10 = 48.000đ.\n→ Giá sau giảm = 480.000 − 48.000 = 432.000đ.",
                "Thử sức: Đổi 0,6 sang phân số tối giản. Tính giá phải trả của quyển sách 200.000đ khi được giảm 15%."),

            new LessonGuide(
                5,
                "• Trên trục số, số nằm bên phải luôn lớn hơn số nằm bên trái (ví dụ −4 > −9).\n• Cộng hai số nguyên khác dấu: lấy độ lớn lớn trừ độ lớn nhỏ, giữ dấu số có độ lớn lớn hơn.\n• Trừ a − b tương đương với a + (−b).\n• Nhân hai số khác dấu cho kết quả âm; giá trị tuyệt đối |x| luôn ≥ 0.",
                "Ví dụ 1: −7 + 12 = 5 (vì 12 − 7 = 5 và 12 > 7).\nVí dụ 2: (−3) × 5 = −15.\nVí dụ 3: |−8| = 8 vì khoảng cách từ −8 đến 0 là 8 đơn vị.",
                "Thử sức: Một thang máy đang ở tầng −4, đi lên 11 tầng rồi xuống 6 tầng. Hỏi thang máy dừng ở tầng nào?"),

            new LessonGuide(
                6,
                "• Tỉ số a : b so sánh hai đại lượng cùng loại; nhân/chia cả hai số với cùng một số > 0 cho tỉ số tương đương.\n• Bài toán tỉ lệ bản đồ: Thực tế = Khoảng cách bản đồ × mẫu số tỉ lệ (nhớ đổi cùng đơn vị cm → m → km).\n• Chia tổng S theo tỉ lệ a : b: tìm tổng số phần (a + b), tính giá trị 1 phần rồi nhân số phần tương ứng.",
                "Ví dụ 1: Bản đồ 1 : 100.000, cách nhau 3 cm.\n→ Thực tế = 3 × 100.000 = 300.000 cm = 3 km.\nVí dụ 2: Chia 80.000đ theo tỉ lệ 3 : 5.\n→ Tổng 8 phần, 1 phần = 10.000đ → phần nhỏ = 30.000đ.",
                "Thử sức: Pha nước theo tỉ lệ si-rô : nước = 2 : 7. Nếu dùng 350 ml nước thì cần bao nhiêu ml si-rô?"),

            new LessonGuide(
                7,
                "• Hệ Mặt Trời (từ trong ra ngoài): Sao Thủy, Sao Kim, Trái Đất, Sao Hỏa, Sao Mộc, Sao Thổ, Sao Thiên Vương, Sao Hải Vương.\n• Quang hợp: cây xanh hấp thụ khí CO₂ và nước dưới ánh sáng Mặt Trời để tạo chất hữu cơ và thải ra khí O₂.\n• Ở áp suất 1 atm, nước đóng băng ở 0 °C và sôi ở 100 °C.\n• Tim co bóp bơm máu tuần hoàn nuôi cơ thể.\n• Năng lượng tái tạo: Mặt Trời, gió, nước... (không cạn kiệt như than đá, dầu mỏ).",
                "Ví dụ: Cây xanh đặt nơi có ánh sáng giúp lọc bớt khí cacbonic (CO₂) và bổ sung oxy (O₂) cho không khí.",
                "Thử sức: Kể tên 2 nguồn năng lượng tái tạo và 2 nguồn năng lượng hóa thạch mà em biết."),

            new LessonGuide(
                8,
                "• Thủ đô Việt Nam là Hà Nội; nước ta thuộc khu vực Đông Nam Á.\n• Sông Hồng là dòng sông lớn nhất miền Bắc, bồi đắp đồng bằng Bắc Bộ.\n• Chiến thắng Điện Biên Phủ diễn ra ngày 7/5/1954.\n• Đỉnh Fansipan (3.143 m, dãy Hoàng Liên Sơn) là đỉnh núi cao nhất Việt Nam và Đông Dương.",
                "Ví dụ: Khi nhắc đến 'Nóc nhà Đông Dương', ta nhớ ngay đến đỉnh Fansipan ở Lào Cai.",
                "Thử sức: Kể tên 1 dòng sông lớn ở miền Nam và 1 di sản thiên nhiên thế giới tại Việt Nam."),

            new LessonGuide(
                9,
                "• Từ loại cơ bản: Danh từ (người, vật), Động từ (hoạt động: chạy nhảy), Tính từ (đặc điểm: nhỏ, xinh đẹp).\n• Biện pháp so sánh thường dùng từ so sánh như 'như', 'là', 'tựa'.\n• Thành ngữ 'Uống nước nhớ nguồn' nhắc nhở lòng biết ơn cội nguồn.\n• Chú ý chính tả phụ âm đầu tr/ch (ví dụ: 'trân trọng').",
                "Ví dụ: 'Mặt trời xuống biển như hòn lửa' → dùng phép so sánh (mặt trời với hòn lửa) qua từ 'như'.",
                "Thử sức: Đặt một câu có sử dụng biện pháp so sánh và chỉ rõ danh từ, động từ, tính từ trong câu đó."),

            new LessonGuide(
                10,
                "• Từ vựng lớp học: chalkboard (bảng phấn), notebook (vở), pencil (bút chì), backpack (ba lô).\n• Thì hiện tại đơn với chủ ngữ số ít (he/she/it): động từ thêm -s/-es (goes, plays).\n• Mẫu câu lượng từ: 'How many' + danh từ đếm được số nhiều (students); 'How much' + danh từ không đếm được.\n• Khẩu lệnh lớp học: 'Raise your hand' (giơ tay lên).",
                "Ví dụ:\n• She goes to school every day.\n• How many students are there in your class?",
                "Thử sức: Hãy đặt 1 câu tiếng Anh dùng 'How many' và nêu từ trái nghĩa của 'happy'."),

            new LessonGuide(
                11,
                "• Thiết bị nhập (Input): bàn phím, chuột, micro. Thiết bị xuất (Output): màn hình, loa, máy in.\n• Phím tắt thông dụng Windows: Ctrl + C (Copy), Ctrl + V (Paste), Ctrl + X (Cut), Ctrl + Z (Undo).\n• Mạng LAN (Local Area Network) là mạng cục bộ trong phạm vi nhỏ như phòng học.\n• Đơn vị dữ liệu: 1 Byte = 8 bit.\n• An toàn số: dùng mật khẩu mạnh và tuyệt đối không chia sẻ mật khẩu cho người khác.",
                "Ví dụ: Muốn gửi câu trả lời trong trò chơi ClassroomQuiz giữa các máy cùng phòng học, ta kết nối qua mạng LAN.",
                "Thử sức: 2 Byte bằng bao nhiêu bit? Hãy nêu 3 nguyên tắc tạo mật khẩu an toàn."),

            new LessonGuide(
                12,
                "• Dãy số quy luật: tìm khoảng cách giữa hai số liên tiếp, phép nhân/chia cố định, hoặc cộng hai số đứng trước (Fibonacci: 1, 1, 2, 3, 5, 8, 13...).\n• Đọc kỹ dữ kiện câu đố mẹo để tránh bị đánh lừa bởi từ ngữ (như 'bạn lấy đi 2 quả', 'có ít nhất 28 ngày').\n• Với bài toán ngày tháng: xác định 'hôm nay' trước rồi suy ra 'ngày mai' hoặc 'hôm qua'.",
                "Ví dụ: Nếu hôm qua là thứ Sáu → hôm nay là thứ Bảy → ngày mai là Chủ Nhật.\nDãy 2, 4, 8, 16 → quy luật ×2 → số tiếp theo là 32.",
                "Thử sức: Tìm số tiếp theo của dãy 3, 6, 12, 24, ... và dãy 1, 4, 9, 16, ...")
        };

        public static List<StudyMaterial> Build(List<LessonDefinition> lessons)
        {
            var result = new List<StudyMaterial>();
            if (lessons == null || lessons.Count == 0)
            {
                return result;
            }

            foreach (var lesson in lessons)
            {
                if (lesson == null) continue;
                var guide = FindGuide(lesson.lessonId);
                var hasQuestions = lesson.questions != null && lesson.questions.Count > 0;

                // Only include lessons that actually have study guide content or saved questions
                if (guide == null && !hasQuestions) continue;

                var questionsCopy = new List<LessonQuestionData>();
                if (hasQuestions)
                {
                    foreach (var q in lesson.questions)
                    {
                        if (q != null) questionsCopy.Add(q);
                    }
                }

                result.Add(new StudyMaterial
                {
                    LessonId = lesson.lessonId,
                    Title = $"{lesson.lessonId:00} · {lesson.title}",
                    Summary = string.IsNullOrWhiteSpace(lesson.summary)
                        ? $"Bài giảng gồm {questionsCopy.Count} câu hỏi ôn tập."
                        : lesson.summary,
                    Concept = guide != null
                        ? guide.Concept
                        : "Đọc kỹ từng câu hỏi và lời giải bên dưới để nắm chắc kiến thức trọng tâm của bài giảng này.",
                    WorkedExample = guide != null
                        ? guide.Example
                        : BuildFallbackExampleFromQuestions(questionsCopy),
                    Challenge = guide != null
                        ? guide.Challenge
                        : "Thử tự trả lời toàn bộ câu hỏi trong phần Ôn tập bên dưới rồi bật xem đáp án để tự chấm điểm.",
                    PracticeQuestions = questionsCopy
                });
            }

            return result;
        }

        public static string FormatBody(StudyMaterial material, bool showAnswers)
        {
            if (material == null) return string.Empty;
            var sb = new StringBuilder();

            sb.AppendLine("<color=#F1C40F><b>TÓM TẮT BÀI GIẢNG</b></color>");
            sb.AppendLine(material.Summary);
            sb.AppendLine();

            sb.AppendLine("<color=#F1C40F><b>Ý CHÍNH CẦN NHỚ</b></color>");
            sb.AppendLine(material.Concept);
            sb.AppendLine();

            sb.AppendLine("<color=#A2D9CE><b>VÍ DỤ MINH HỌA</b></color>");
            sb.AppendLine(material.WorkedExample);
            sb.AppendLine();

            sb.AppendLine("<color=#F9E79F><b>TỰ LUYỆN (KHÔNG TÍNH GIỜ)</b></color>");
            sb.AppendLine(material.Challenge);

            if (material.PracticeQuestions != null && material.PracticeQuestions.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine($"<color=#F1C40F><b>ÔN TẬP CÂU HỎI TRONG BÀI ({material.PracticeQuestions.Count} câu)</b></color>");
                if (!showAnswers)
                {
                    sb.AppendLine("<i><color=#A2D9CE>(Đáp án đang ẩn — hãy tự làm rồi bấm \"Hiện đáp án & giải thích\" để kiểm tra!)</color></i>");
                }
                sb.AppendLine();

                for (var i = 0; i < material.PracticeQuestions.Count; i++)
                {
                    var q = material.PracticeQuestions[i];
                    if (q == null) continue;
                    sb.AppendLine($"<b>Câu {i + 1}:</b> {q.prompt}");
                    if (q.options != null)
                    {
                        for (var optIdx = 0; optIdx < q.options.Count; optIdx++)
                        {
                            var letter = (char)('A' + optIdx);
                            var isCorrect = showAnswers && optIdx == q.correctIndex;
                            if (isCorrect)
                            {
                                sb.AppendLine($"   <color=#7DFFB3><b>{letter}. {q.options[optIdx]}  [ĐÁP ÁN ĐÚNG]</b></color>");
                            }
                            else
                            {
                                sb.AppendLine($"   {letter}. {q.options[optIdx]}");
                            }
                        }
                    }

                    if (showAnswers && !string.IsNullOrWhiteSpace(q.explanation))
                    {
                        sb.AppendLine($"   <color=#F9E79F>Giải thích:</color> {q.explanation}");
                    }
                    sb.AppendLine();
                }
            }

            return sb.ToString().TrimEnd();
        }

        private static LessonGuide FindGuide(int lessonId)
        {
            for (var i = 0; i < Guides.Length; i++)
            {
                if (Guides[i].LessonId == lessonId) return Guides[i];
            }
            return null;
        }

        private static string BuildFallbackExampleFromQuestions(List<LessonQuestionData> questions)
        {
            if (questions == null || questions.Count == 0)
            {
                return "Giáo viên chưa thêm câu hỏi minh họa cho bài giảng này.";
            }

            var first = questions[0];
            var answerText = first.options != null && first.correctIndex >= 0 && first.correctIndex < first.options.Count
                ? $"{(char)('A' + first.correctIndex)}. {first.options[first.correctIndex]}"
                : "—";
            var explanation = string.IsNullOrWhiteSpace(first.explanation) ? string.Empty : $"\nGiải thích: {first.explanation}";
            return $"Câu mẫu: {first.prompt}\n→ Đáp án: {answerText}{explanation}";
        }
    }
}
