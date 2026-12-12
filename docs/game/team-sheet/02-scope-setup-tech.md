# Demo scope, setup, technical design (tabs "O2 Phạm vi demo", "O3 Setup 3 giờ đầu", "O4 Thiết kế kỹ thuật")

Verbatim from the team sheet, snapshot 2026-12-12 (see `README.md`). The project's real stack and architecture are
in `../08-architecture.md` and `CLAUDE.md`; O3/O4 are the team's pre-hackathon plan.

## O2 Phạm vi demo

| Hạng mục | Mô tả | Mức | Tiêu chí hoàn thành | Phụ trách chính | Ghi chú |
|---|---|---|---|---|---|
| Intro | Hoàng hôn. Cảnh cắt, các góc nhìn cố định chuyển bằng fade: toàn cảnh 7 ngọn đèn ngoài khơi đều tắt → căn phòng của cha, người con cầm radio, giọng cha nói 3 câu → sàn nứt (tùy chọn) → người con nhảy lên thuyền. Người chơi không thao tác | Bắt buộc | Người chơi hiểu mục tiêu trong tối đa 60 giây | Rose, Ethan, Ngân | |
| Chèo thuyền bằng hai tay | Ngồi quay mặt về mũi; đẩy đều hai cán để đi thẳng; đẩy mạnh tay phải để rẽ trái, tay trái để rẽ phải; một tay đẩy một tay kéo để quay đầu; giữ yên lưỡi trong nước để dừng | Bắt buộc | Đi thẳng, rẽ hai phía, quay đầu, dừng được; tới hải đăng trong 60–90 giây; người test không chóng mặt sau 3 phút | Ethan | Không chèo lùi bằng cả hai mái, không xoay cổ tay đổi góc lưỡi. Chi tiết ở O13 |
| Chống say | Vignette khi quay, giới hạn tốc độ, snap turn, camera không lắc theo sóng | Bắt buộc | Theo thông số ở O4 | Ethan | |
| Haptics | Rung theo lực chèo, khi vòng Fresnel khớp và khi nhảy lên/xuống thuyền | Bắt buộc | Cảm nhận được rung ở 2 tình huống trên | Ethan | |
| Chướng ngại trên biển | Đá ngầm, sóng | Có thì tốt | Va đá thì thuyền tự đẩy ra nhẹ | Ethan | Phase 6 (đắp thêm): chỉ làm nếu Phase 1–5 đạt trước 15:30 |
| Thời tiết | Hoàng hôn, trời lặng; nắng thấp để dùng cho câu đố gương | Bắt buộc | | Rose | Câu đố gương cần có nắng |
| Cập bến, vào phòng đèn | Thuyền tự cập bến khi đủ gần và đủ chậm; hiệu ứng nhảy lên bến (fade đen, rung nhẹ), rồi vào phòng đèn | Bắt buộc | Người chơi ở phòng đèn, mọi vật cần dùng trong tầm tay | Ethan | Đã bỏ buộc dây |
| Câu đố thắp đèn | Theo O6: quẹt diêm nhưng không lên lửa (gây nhiễu) → xoay gương dẫn ánh nắng tới bấc → lắp 3 vòng Fresnel → xoay thấu kính đúng hướng → đèn sáng | Bắt buộc | Bấc cháy nhờ gương, đủ 3 vòng khóa và thấu kính đúng hướng thì luồng sáng chiếu ra biển | Ethan, Rose | Cắt còn 1 vòng Fresnel nếu chưa xong lúc 09:00; vẫn chưa kịp thì bỏ bước xoay thấu kính |
| Đèn sáng làm biển ấm lên | Đổi màu biển và ánh sáng từ lạnh sang ấm | Có thì tốt | | Rose | |
| Radio AI | Theo O5. Người con nhận radio trong intro; từ cảnh 2 radio đi theo người chơi, giữ A để hỏi cha | Bắt buộc | Hỏi được ngay từ cảnh 2; hỏi bằng giọng nói, nghe giọng cha trả lời đúng vai trong tối đa 5 giây; mất mạng vẫn có câu dự phòng | Ethan, Ngân | Cắt còn câu thu sẵn nếu chưa chạy lúc 12:00 |
| Kỷ vật và 1 ký ức 360° | Hộp nhạc ở chân tường dưới cửa sổ, lộ ra khi đèn sáng; xoay chìa 1 vòng thì nhạc phát → fade → ký ức 360° kèm giọng cha → fade về | Bắt buộc | Xem trọn 1 ký ức rồi quay lại được | Ethan, Rose | Dùng ảnh tĩnh nếu chưa xong lúc 14:00 |
| Âm thanh không gian | Sóng, gió, mái chèo, nhiễu radio, nhạc nền | Bắt buộc | Âm thanh đến đúng hướng nguồn | Ngân | |
| Phụ đề | Phụ đề cho lời cha | Có thì tốt | | Ngân | Giúp giám khảo xem video không cần tiếng |
| Cảnh kết rút gọn | Đèn sáng; một con tàu sắp va vào đá ngầm thì thấy đèn, quay đầu và kéo còi tu tu để cảm ơn; hiện tên game | Bắt buộc | Demo có điểm kết rõ ràng | Rose, Ngân | |
| Đảo, nhiều ngọn hải đăng, gương hội tụ ánh sáng 7 ngọn đèn (chặng cuối), gợi ý thưa dần | Tầm nhìn bản đầy đủ | Không làm | Trình bày trong slide và tài liệu, mục Phạm vi ngoài sản phẩm | Kaitlyn | |
| Vật gây nhiễu: sổ tay người gác đèn | Chỉ cầm và lật trang, không chứa gợi ý câu đố (O13 phần C) | Có thì tốt | Cầm và lật trang được, không làm rối câu đố | Kaitlyn | Phase 6: chỉ làm nếu Phase 1–5 đạt trước 15:30. Kính hội tụ và trượt giá lấy nét đã bỏ |

## O3 Setup 3 giờ đầu

"Giá trị (Ethan điền)" and "Thời gian dự kiến" are empty in the sheet for every row.

| Bước | Việc | Chi tiết cần ghi | Ghi chú |
|---|---|---|---|
| 1 | Kiểm tra máy công ty | Unity Hub; Unity 6000.3 bản chính xác; Android Build Support (OpenJDK, Android SDK, NDK) | Phụ thuộc câu trả lời O1 câu 1 |
| 2 | Kiểm tra kính Quest 3 | Chế độ nhà phát triển, cáp USB-C, cho phép gỡ lỗi USB, pin | Phụ thuộc câu trả lời O1 câu 2 |
| 3 | Tạo project | Template, tên project, đường dẫn trên máy | Chỉ làm sau 20:00 ngày 11/12 |
| 4 | Chuyển nền tảng | Android; cách nén texture | |
| 5 | Cài package | OpenXR; Meta XR Core SDK; Interaction SDK; Voice SDK; XR Audio SDK; URP 17.3 – ghi phiên bản từng cái | Theo bài đã nộp |
| 6 | Thiết lập XR | OpenXR, nhóm tính năng Meta Quest, các tính năng bật thêm | |
| 7 | Thiết lập Player | Graphics API (Vulkan), backend, kiến trúc, API level tối thiểu, hướng màn hình | |
| 8 | Thiết lập URP | Foveated rendering, MSAA, render scale, tắt post-process | Theo bài đã nộp |
| 9 | Repo | File .gitignore cho Unity; Git LFS cho file lớn; cấu trúc thư mục (O4); commit đầu tiên | Phụ thuộc câu trả lời O1 câu 7 |
| 10 | Nạp API key | Cách đọc key từ file cấu hình nằm ngoài repo | Key không bao giờ được commit |
| 11 | Build APK cảnh trống | Cách build, cách cài lên kính, thời gian một lần build | Mốc 22:15 |
| 12 | Đo fps baseline | Công cụ đo, số đo được | Mục tiêu 72 Hz |

| Tài khoản | Dịch vụ | Việc cần làm | Trạng thái | Người giữ | Ghi chú |
|---|---|---|---|---|---|
| A | Tài khoản nhà phát triển Meta | Tạo, bật chế độ nhà phát triển cho kính | | Ethan | |
| B | Nhận giọng nói (theo O5) | Tạo tài khoản / app, lấy key | | Ethan | |
| C | Mô hình ngôn ngữ (theo O5) | Tạo tài khoản, nạp tiền, lấy key | | Ethan | Key của đội, tự chịu phí |
| D | Đọc giọng nói (theo O5) | Tạo tài khoản, nạp tiền, lấy key | | Ethan | Key của đội, tự chịu phí |

## O4 Thiết kế kỹ thuật

"Người điền" is Ethan for every row unless noted.

| Phần | Tên | Mô tả / trách nhiệm | Giá trị / điều kiện | Ghi chú |
|---|---|---|---|---|
| Scene | Persistent | Luôn mở: người chơi, thuyền, radio, GameFlow, âm thanh chung | | Theo bài đã nộp |
| Scene | Intro | Căn nhà của cha lúc hoàng hôn; cảnh cắt dựng bằng Timeline (Rose dựng): chuỗi góc nhìn cố định chuyển bằng fade, người con cầm radio (góc nhìn người thứ ba), 3 câu của cha thu sẵn; sàn nứt (tùy chọn); nhảy lên thuyền. Người chơi không thao tác | | Load/unload additive sau fade |
| Scene | Biển – Hải đăng 1 | Vùng biển, đá ngầm, hải đăng, phòng đèn | | |
| Scene | Ký ức 360° | Ảnh hoặc video 360° trên skybox kèm giọng cha 3D | Cách làm: (điền theo việc 9) | |
| Scene | Kết | Outro: con tàu sắp va đá ngầm thấy đèn thì quay đầu, kéo còi; hiện tên game | | |
| Module | GameFlow | Giữ trạng thái game; module duy nhất được đổi scene | | Theo bài đã nộp |
| Module | Chèo thuyền | Ngồi quay mặt về mũi, đẩy cán để đi tới; mái chèo xoay quanh chốt; lưỡi chìm thì sinh lực đặt tại chốt nên đẩy mạnh một bên thì rẽ; lưỡi tự xoay đúng góc; lực được làm mượt (chi tiết O13 phần E) | Hệ số lực, độ mượt: (điền) | Theo bài đã nộp |
| Module | Chống say | Vignette khi quay, giới hạn tốc độ, snap turn, trợ lực, camera không lắc theo sóng, thân thuyền làm buồng lái cố định | | Theo bài đã nộp |
| Module | Haptics | Rung theo lực chèo; rung khi vòng Fresnel khớp; rung một nhịp khi nhảy lên/xuống thuyền | Cường độ, thời lượng: (điền) | |
| Module | Câu đố thắp đèn | Theo O6: quẹt diêm không lên lửa (gây nhiễu); xoay gương, tia phản xạ chạm bấc thì bấc cháy; lắp 3 vòng Fresnel; xoay thấu kính đúng hướng thì đèn sáng. Sổ tay người gác đèn là vật gây nhiễu (chỉ cầm, lật trang). Mỗi câu đố là một PuzzleDefinition | | Theo bài đã nộp |
| Module | Đèn hải đăng | Bật luồng sáng khi câu đố xong; hộp nhạc lộ ra dưới cửa sổ | | |
| Module | Kỷ vật và ký ức | Hộp nhạc ẩn trong bóng tối, lộ ra khi đèn sáng; xoay chìa 1 vòng thì nhạc phát → khoảng 5 giây → fade → ký ức → fade về; camera không bị di chuyển | | Theo bài đã nộp |
| Module | Radio AI | Theo O5. Radio là vật phẩm: người con nhận radio trong intro; từ cảnh 2 radio đi theo người chơi suốt game, nút A dùng được ngay | | |
| Module | Âm thanh | Âm thanh 3D, nhạc nền, nhiễu radio | | |
| Module | Phụ đề | Hiển lời cha theo thời gian | | Có thì tốt |
| Sự kiện | Bước câu đố thay đổi | Radio AI nhận để gợi ý đúng bước | | Giao tiếp qua sự kiện ScriptableObject |
| Sự kiện | Đèn đã sáng | GameFlow chuyển sang bước kỷ vật; hộp nhạc cầm được | | |
| Sự kiện | Kỷ vật đã mở | GameFlow chuyển sang ký ức | | |
| Sự kiện | Thuyền đã cập bến | Tự phát khi thuyền đủ gần và đủ chậm; GameFlow fade sang phòng đèn | | |
| Trạng thái | Luồng GameFlow | Intro (cảnh cắt: fade các góc, cầm radio, lời cha, sàn nứt tùy chọn) → Nhảy lên thuyền → Chèo (hai tay cầm sẵn mái chèo; cha hướng dẫn theo bước: Làm quen mái chèo, Đi thẳng, Rẽ, Quay đầu; cần sự kiện cho từng bước để phát gợi ý theo O6) → Cập bến (tự động, nhảy lên bến) → Câu đố → Đèn sáng → Kỷ vật → Ký ức → Outro | Điều kiện chuyển từng bước: (điền) | Đối chiếu O7 |
| Thông số | Tốc độ thuyền tối đa | | 2,5 m/s | Theo bài đã nộp |
| Thông số | Tốc độ quay tối đa | | 30°/s | Theo bài đã nộp |
| Thông số | Tần số khung hình | | 72 Hz (13,9 ms mỗi khung) | Theo bài đã nộp |
| Thông số | Draw call | | ≤ 400 | Theo bài đã nộp |
| Thông số | Tam giác | | ≤ 750k | Theo bài đã nộp |
| Thông số | Ảnh / video 360° | | ≤ 4K | Theo bài đã nộp |
| Thông số | Ngưỡng lệch: lắp vòng Fresnel, xoay thấu kính, tia gương chạm bấc | | (điền độ) | Dùng chung với O6 |
| Thông số | Độ trễ radio mục tiêu | | ≤ 5 giây (đề xuất) | |
| Quy ước | Cấu trúc thư mục | | (điền) | |
| Quy ước | Đặt tên scene, asset | | (điền) | Rose, Ngân theo khi đưa asset vào |
| Quy ước | Commit | Commit ít nhất mỗi giờ và sau mỗi mốc; nội dung commit ghi rõ việc | | Lịch sử commit là căn cứ kiểm tra của BTC |
| Quy ước | File lớn | Git LFS cho model, âm thanh, ảnh 360° | | |
| Quy ước | Ai được sửa gì | Rose, Ngân chỉ làm trong thư mục asset / scene được giao để tránh xung đột | (điền) | |
| Quy ước | Không viết code trước giờ G | Tab này chỉ gồm mô tả và thông số | | Vi phạm bị hủy kết quả |
