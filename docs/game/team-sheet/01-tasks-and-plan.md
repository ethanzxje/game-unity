# Tasks, 24 h plan, pitching (tabs "1. Details các task", "2. 24h Hacking", "3. Pitching")

Verbatim from the team sheet, snapshot 2026-12-12 (see `README.md`).

## 1. Details các task

| STT | Nhóm | Việc cần làm | Cụ thể làm gì | Phụ trách | Hỗ trợ | Hạn | Trạng thái | Output | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Chung | Họp kick-off | Bàn và chốt các điểm trong O0, quan trọng nhất là cách làm radio AI; đi qua O2 và đánh dấu mức Bắt buộc / Có thì tốt / Không làm; xác nhận người phụ trách từng output; chốt giờ họp nhanh 10/12 và 11/12 | Kaitlyn | Cả team | 09/12 21:00 | Xong | O0 Điểm cần bàn kick-off | Không thêm tính năng ngoài bài đã nộp. Ghi quyết định vào cột Quyết định ở O0. |
| 2 | Chung | Hỏi BTC | Rà danh sách câu hỏi ở O1, bổ sung nếu thiếu, gửi qua kênh hỏi đáp chung; ghi câu trả lời vào O1 và báo cả team | Kaitlyn | Ethan | 10/12 10:00 | Xong | O1 Câu hỏi BTC | BTC chỉ trả lời tới hết Warm-up 10/12. Câu 1–3 ảnh hưởng trực tiếp 3 giờ đầu. |
| 3 | Chung | Đề xuất công cụ AI thêm | Điền phần "Công cụ cần duyệt" ở O1: tên công cụ, dùng để làm gì, vì sao cần; gửi BTC | Kaitlyn | Ngân, Rose | 10/12 18:00 | Chưa làm | O1 Câu hỏi BTC | Chưa duyệt thì không dùng. |
| 4 | Ethan | Checklist setup 3 giờ đầu | Điền O3: phiên bản chính xác của Unity và từng package, thiết lập Project Settings cho Quest 3, thứ tự bước, cách build và cài APK, cách đo fps | Ethan | | 10/12 18:00 | Chưa làm | O3 Setup 3 giờ đầu | Chỉ ghi chép. Không tạo project, không cài package vào project trước giờ G. |
| 5 | Ethan | Tài khoản và API key | Tạo tài khoản dịch vụ AI của đội (mô hình ngôn ngữ, đọc giọng nói), nạp tiền nếu cần; tài khoản nhà phát triển Meta; ghi trạng thái vào O3 | Ethan | Kaitlyn | 11/12 12:00 | Chưa làm | O3 Setup 3 giờ đầu | Key lưu ngoài repo, không đưa vào slide hay video. Không dùng key công ty cấp cho công việc. |
| 6 | Ethan | Thiết kế kỹ thuật | Điền O4: danh sách scene, các module và trách nhiệm, sự kiện giữa các module, trạng thái GameFlow và điều kiện chuyển, thông số tinh chỉnh, cấu trúc thư mục, quy ước commit | Ethan | Kaitlyn | 10/12 22:00 | Chưa làm | O4 Thiết kế kỹ thuật | Viết bằng mô tả và bảng, không viết code hay pseudo-code. |
| 7 | Ethan | Thiết kế radio AI | Điền O5 phần Dịch vụ, Luồng, Lỗi: chọn dịch vụ, nghe thử giọng trên trang demo, ước chi phí, độ trễ mục tiêu, dữ liệu gửi kèm mỗi lần hỏi | Ethan | Ngân | 10/12 18:00 | Chưa làm | O5 Radio AI | Phụ thuộc cách làm radio AI chốt ở kick-off (O0). Không viết code gọi API trước giờ G. |
| 8 | Kaitlyn | Thiết kế câu đố thắp đèn | Điền O6: người chơi làm gì ở từng bước, điều kiện đúng, phản hồi khi đúng và khi chưa đúng; Ethan xem từng ý có làm được trong 24 giờ không | Kaitlyn | Rose, Ethan (tư vấn) | 10/12 22:00 | Đang làm | O6 Câu đố thắp đèn | Ethan chỉ xác nhận làm được hay không; ngưỡng góc lệch do Ethan điền ở O4. |
| 9 | Rose | Chốt cách làm ký ức 360° | Chọn ảnh 360° chụp từ scene Unity hay video 360° (O0 điểm 2); mô tả cảnh ký ức vào O7 và O9 | Rose | Ethan (tư vấn) | 10/12 18:00 | Đang làm | O7 Kịch bản cảnh | Ethan xác nhận cách được chọn làm kịp trong 24 giờ. Khuyên dùng ảnh 360° từ scene. |
| 10 | Ethan | Tech stack và sơ đồ kiến trúc 1 trang (nộp lần 1) | Tóm tắt từ O4: công nghệ, module chính, luồng radio AI; vẽ sơ đồ trên giấy hoặc công cụ vẽ | Ethan | Rose | 11/12 10:00 | Chưa làm | O4 Thiết kế kỹ thuật | Hạng mục 2 của nộp lần 1. |
| 11 | Kaitlyn | Bảng điều khiển và phản hồi đa giác quan | Điền O13 phần A và B: mỗi hành động thao tác bằng nút nào, rung gì, âm thanh gì, hình ảnh gì; các yếu tố môi trường tạo cảm giác thật | Kaitlyn | Ngân, Rose, Ethan (tư vấn) | 10/12 22:00 | Chưa làm | O13 Điều khiển & phản hồi | Ngân lo dòng âm thanh, Rose lo dòng hình ảnh. Ethan chỉ xác nhận làm được hay không. |
| 12 | Ethan | Giải pháp kỹ thuật cho cơ chế chèo | Sau khi team chốt O0 điểm 6: điền O13 phần C (cách lấy vị trí tay, giới hạn vùng tay, hướng mái chèo, lực, làm mượt, thông số) | Ethan | Kaitlyn | 10/12 22:00 | Xong | O13 Điều khiển & phản hồi | Chỉ mô tả bằng lời; code viết trong 24 giờ. |
| 13 | Ngân | Nhân vật người cha và nhật ký | Điền O5 phần Nhân vật và Nhật ký của cha: tính cách, xưng hô, giọng, điều cha biết, bí mật không được nói; 5–8 ý chính trong nhật ký để AI dựa vào | Ngân | Kaitlyn | 10/12 18:00 | Chờ review | O5 Radio AI | Ở mức ghi chú ý tưởng. |
| 14 | Ngân | Kịch bản cảnh | Điền O7: với từng cảnh, ý chính lời thoại và âm thanh đi kèm | Ngân | Kaitlyn | 11/12 10:00 | Chờ review | O7 Kịch bản cảnh | Phụ thuộc cách làm radio AI chốt ở kick-off (O0). Ở mức ghi chú ý tưởng. |
| 15 | Ngân | Gợi ý và câu dự phòng | Điền O6 cột Gợi ý mức 1–3 cho từng bước câu đố; điền O5 phần Câu dự phòng (ý chính) | Ngân | Ethan (tư vấn) | 11/12 10:00 | Chờ review | O6 Câu đố thắp đèn | Phụ thuộc cách làm radio AI chốt ở kick-off (O0): cách 1 và 3 cần viết câu trả lời đầy đủ, cách 2 chỉ cần ý chính. |
| 16 | Ngân | Danh sách âm thanh | Điền O8 các dòng Âm thanh và Nhạc: link nguồn, giấy phép (optional), độ dài, dùng ở cảnh nào | Ngân | | 11/12 12:00 | Chờ review | O8 Asset & âm thanh | Chỉ lập link; tải trong 24 giờ trên máy công ty. |
| 17 | Rose | Bản đồ và phác thảo | Phác thảo trên giấy rồi chụp ảnh; điền O9: kích thước, khoảng cách, vị trí các vật trong tầm tay khi ngồi | Rose | Ethan (tư vấn) | 10/12 18:00 | Đang làm | O9 Bản đồ & phác thảo | Không dựng model 3D trước giờ G. |
| 18 | Rose | Danh sách asset 3D | Điền O8 các dòng 3D: link, giấy phép, số tam giác, có cần chỉnh không | Rose | Ethan (tư vấn) | 11/12 12:00 | Đang làm | O8 Asset & âm thanh | Tổng ≤ 750k tam giác; phong cách low-poly. |
| 19 | Rose | Storyboard và kịch bản video demo | Storyboard giấy các cảnh chính; điền O10 phần Video: từng đoạn theo giây, cảnh quay, lời dẫn | Rose | Ngân | 11/12 12:00 | Chưa làm | O10 Hồ sơ nộp | |
| 20 | Rose | Danh sách và wireframe thiết kế 2D (Figma) | Điền O9 phần Thiết kế 2D: phụ đề, gợi ý nút bấm, chỉ báo trên radio, màn tiêu đề và end card, texture kỷ vật, bộ nhận diện slide và video; vẽ wireframe thô cho từng mục | Rose | Kaitlyn, Ethan (tư vấn) | 11/12 12:00 | Chưa làm | O9 Bản đồ & phác thảo | Chỉ wireframe thô trước giờ G; bản hoàn chỉnh làm trong 24 giờ. Ethan xác nhận cách đưa vào game. |
| 21 | Kaitlyn | Dàn ý slide, tài liệu và nhật ký AI | Điền O10 phần Slide (12 trang), Tài liệu (4 phần) và mẫu Nhật ký AI | Kaitlyn | Ngân | 11/12 12:00 | Chưa làm | O10 Hồ sơ nộp | Chỉ dàn ý; slide và tài liệu làm thật trong 24 giờ. |
| 22 | Kaitlyn | Tiêu chí kiểm thử theo mốc | Rà O11, bổ sung cách test và người test cho từng mốc trong 24 giờ | Kaitlyn | Ethan | 11/12 10:00 | Chưa làm | O11 Kiểm thử theo mốc | |
| 23 | Kaitlyn | Nộp lần 1 | Ghép kế hoạch 24 giờ (tab 2) với tech stack và sơ đồ (việc 10); đặt tên file; nộp theo hướng dẫn BTC | Kaitlyn | Ethan | 11/12 11:30 | Chưa làm | 2. 24h Hacking | Hạn thật 12:00. |
| 24 | Cả team | Duyệt chéo output | Mỗi người đọc O2, O4, O7 và các output liên quan tới phần mình; ghi câu hỏi vào cột Ghi chú của output đó | Cả team | | 11/12 14:00 | Chưa làm | O2, O4, O7 | Chỗ nào chưa rõ thì chốt trước 15:00. |
| 25 | Cả team | Hậu cần ngày thi | Làm theo O12: vị trí ngồi, đồ mang theo, ca nghỉ, tài khoản; nghỉ từ 15:00, check-in trước 18:30 | Kaitlyn | Cả team | 11/12 18:30 | Chưa làm | O12 Hậu cần | Thành viên làm việc tại Hà Nội bắt buộc có mặt trực tiếp. |

## 2. 24h Hacking

### Phase 0. Kick-off và setup — 20:00 – 22:15, mốc 22:15 — Chưa làm
- **Nội dung:** Kick-off 15 phút; dựng project, build APK trống
- **Ethan:** 20:00 – 20:15 kiểm tra máy theo O3; dựng project, cài package, build APK theo đúng thứ tự O3
- **Kaitlyn:** Điều phối kick-off 15 phút: nhắc mốc và ca nghỉ; dựng khung slide 12 trang theo dàn ý O10; 22:15 test APK
- **Ngân:** Mở nhật ký dùng AI (mẫu O10). Viết câu hoàn chỉnh từ ý chính đã có: lời thoại 9 cảnh (O7), câu trả lời 22 ý định, mỗi ý 2–3 biến thể (O5). Ghép prompt người cha từ phần Nhân vật, Nhật ký, Luật ở O5
- **Rose:** Mở danh sách asset O8; tải asset 3D theo link ở O8; dựng thuyền, mái chèo (tách riêng để cầm được), mặt biển; skybox hoàng hôn (nắng thấp, đủ cho câu đố gương)
- **Nghiệm thu khi:** Mọi người vào được repo, thư mục nộp, tài khoản AI BTC cấp; APK trống chạy trên kính, đo được fps

### Phase 1. Chèo thuyền và cập bến — 22:15 – 03:00, mốc 02:30 — Chưa làm
- **Nội dung:** Chèo hai tay → thuyền tự cập bến → hiệu ứng nhảy từ thuyền lên bến → vào phòng đèn
- **Ethan:** Code cơ chế chèo theo O13 phần E (giải pháp đã xong, không thiết kế lại); đo trên kính rồi điền thông số E3, E4, E6, E7, E9; haptics, chống say; cập bến tự động. Hiệu ứng nhảy: fade đen 0,5 giây, rung nhẹ một nhịp, đặt người chơi vào vị trí mới; đề xuất dùng chung cho cuối intro và lúc cập bến (chưa chốt dùng 1 hay 2 chỗ)
- **Kaitlyn:** Ngủ 22:30 – 01:30; 01:30 – 03:00 test từng build chèo theo O13 E10 và O11; nghiệm thu lúc 02:30
- **Ngân:** 22:15 – 00:30 viết tiếp câu thoại, tạo giọng cha cho câu dự phòng (I02 theo từng bước, I17); 00:30 – 01:30 tải và cắt âm thanh theo link và đoạn cắt đã ghi ở O8, thêm tiếng "thịch" khi nhảy và gỗ kẽo kẹt; ngủ 01:30 – 04:30
- **Rose:** Ưu tiên vật của câu đố vì Ethan cần lúc 04:30: gương xoay được, đèn có bấc, khung 3 rãnh; hộp diêm và que diêm; 3 vòng Fresnel và khay (tự dựng theo O9); radio cũ cầm được; sau đó hải đăng, phòng đèn, bàn sửa đèn; ngủ 01:00 – 04:30
- **Nghiệm thu khi:** Đi thẳng, rẽ hai phía, quay đầu tại chỗ, dừng được; thuyền tự cập bến khi đủ gần và đủ chậm; có hiệu ứng nhảy lên bến rồi vào phòng đèn; chèo liên tục 3 phút không chóng mặt

### Nghỉ — 03:00 – 04:30
Ethan nghỉ để giữ sức cho nửa sau. Ethan: Ngủ. Kaitlyn: Điền slide phần ý tưởng, core loop, ba core mechanics. Ngân, Rose: (đang ngủ).

### Phase 2. Giải đố thắp đèn — 04:30 – 08:30, mốc 09:00 — Chưa làm
- **Nội dung:** Hộp diêm cũ: quẹt diêm nhưng không lên lửa (gây nhiễu) → xoay gương dẫn ánh nắng tới bấc, bấc cháy → lắp vòng Fresnel → xoay thấu kính đúng hướng → đèn sáng
- **Ethan:** Code câu đố: diêm quẹt không cháy; gương xoay được, tia phản xạ chạm bấc thì bấc cháy; lắp Fresnel; xoay thấu kính đúng hướng thì đèn sáng; ghi ngưỡng lệch vào O4
- **Kaitlyn:** Test câu đố theo O11; chụp ảnh màn hình cho slide; nghiệm thu lúc 09:00
- **Ngân:** Đưa âm thanh vào scene trong thư mục được giao; sửa gợi ý mức 1–3 ở O6 theo câu đố mới (gương, xoay thấu kính); tạo giọng cha cho lời thoại cảnh và câu trả lời ý định
- **Rose:** Ánh sáng hoàng hôn, tia nắng và vệt phản xạ của gương, bảng màu, hiệu ứng đèn sáng (đủ 4 giờ sau khi ngủ dậy); 2D: phụ đề và gợi ý nút bấm theo bảng nút O13 phần A
- **Nghiệm thu khi:** Chơi liền mạch: chèo → cập bến → diêm không cháy → gương thắp bấc → lắp Fresnel → xoay thấu kính → đèn sáng, không kẹt

### Nghỉ — 08:30 – 09:00
Ăn sáng, cả team nghỉ.

### Phase 3. Radio AI giọng người cha — 09:00 – 12:00, mốc 12:00 — Chưa làm
- **Nội dung:** Giọng cha gợi ý cách chơi cho con. Người con nhận radio trong intro; từ cảnh 2 radio đi theo người chơi, giữ A để hỏi cha
- **Ethan:** Radio AI, câu dự phòng, gợi ý thưa dần (luật phát gợi ý ở O6); radio đi theo người chơi từ cảnh 2, nút A dùng được ngay; hướng dẫn chèo theo bước (O6 khối Hướng dẫn chèo thuyền)
- **Kaitlyn:** Test radio theo O11; viết tiếp slide; nghiệm thu lúc 12:00
- **Ngân:** Thử các câu ở cột Ví dụ của O5, sửa prompt khi AI nói lạc vai hoặc phân loại sai ý định; viết lời cha khi người chơi vừa nhặt radio; tiếng rè radio
- **Rose:** Hiệu ứng khi nhặt radio, đèn nhỏ báo đang nghe; cảnh ký ức 360° (O7 cảnh 8: quá khứ thấy 7 ngọn đèn đang sáng); kỷ vật hộp nhạc có trục lên dây cót
- **Nghiệm thu khi:** Lên thuyền nghe radio rè; nhặt radio xong mới hỏi được; hỏi 5 kiểu câu, cha gợi ý đúng bước trong tối đa 5 giây; tắt mạng vẫn có câu dự phòng

### Nghỉ — 12:00 – 12:45
Ăn trưa, cả team nghỉ (Ethan: ăn trưa, chợp mắt 20 phút).

### Phase 3.1. Ký ức 360° — 12:45 – 14:00, mốc 14:00 — Chưa làm
- **Nội dung:** Xoay dây cót hộp nhạc để chiếu ký ức của cha (mẩu story 1/7)
- **Ethan:** Hộp nhạc ẩn trong bóng tối trước khi đèn sáng; xoay chìa 1 vòng thì nhạc phát, khoảng 5 giây sau fade vào ký ức 360° rồi fade về
- **Kaitlyn:** Nghiệm thu lúc 14:00
- **Ngân:** Lời cha trong ký ức (O7 cảnh 8); đoạn chuyển tiếp cảnh 6 → 7
- **Rose:** Hoàn thiện cảnh ký ức 360°, chụp ảnh 360° từ scene
- **Nghiệm thu khi:** Xoay chìa 1 vòng thì ký ức hiện ra; xem trọn rồi quay lại phòng đèn được

### Phase 4. Intro — 12:45 – 15:30, mốc 15:30 — Chưa làm
- **Nội dung:** Cảnh cắt: toàn cảnh 7 ngọn đèn ngoài khơi đều tắt → căn phòng của cha, người con cầm radio, bấm nút, giọng cha nói 3 câu → sàn nứt (tùy chọn) → người con nhảy lên thuyền. Chuyển giữa các góc nhìn cố định bằng fade, không lia camera (tránh say)
- **Ethan:** Trigger chuyển cảnh, fade giữa các góc nhìn; hiệu ứng nhảy lên thuyền (dùng lại từ Phase 1)
- **Kaitlyn:** Playtest toàn bộ luồng, chốt danh sách lỗi ưu tiên; nghiệm thu lúc 15:30
- **Ngân:** Âm thanh intro: nhạc nền, gió, tiếng sàn nứt; phụ đề vào game, âm lượng; viết tài liệu mô tả
- **Rose:** Dựng các góc nhìn intro bằng Timeline (Ethan chỉ gắn trigger); hiệu ứng vết nứt trên sàn
- **Nghiệm thu khi:** Người chơi hiểu mục tiêu trong 60 giây; không chóng mặt khi chuyển cảnh

### Phase 5. Outro — 12:45 – 15:30, mốc 15:30 — Chưa làm
- **Nội dung:** Ngọn hải đăng sáng đèn; một con thuyền sắp va vào đá ngầm, thấy đèn thì quay đầu và kéo còi tu tu để cảm ơn; hiện tên game
- **Ethan:** Trigger outro sau ký ức; ghép chuyển cảnh
- **Kaitlyn:** Nghiệm thu lúc 15:30
- **Ngân:** Nhạc kết dàn nhạc, còi tàu tu tu, sóng
- **Rose:** Đường đi con tàu bằng Timeline; đá ngầm; 2D: màn tiêu đề và end card; quay clip dự phòng
- **Nghiệm thu khi:** Tàu quay đầu trước đá ngầm, có còi cảm ơn, hiện tên game; demo có điểm kết rõ

### Phase 6. Đắp thêm — trước 15:30 nếu còn thời gian, mốc 15:30 — Chưa làm
- **Nội dung:** Chỉ làm nếu Phase 1–5 đã đạt trước 15:30. Phản hồi khi thuyền va đá ngầm; vật gây nhiễu sổ tay người gác đèn: chỉ cầm và lật trang
- **Ethan:** Va đá: rung, thuyền tự đẩy ra; sổ tay: cầm và lật trang
- **Kaitlyn:** Nghiệm thu nếu có làm
- **Ngân:** Tiếng va gỗ vào đá, tiếng lật giấy
- **Rose:** Model sổ tay, các trang viết tay (không chứa gợi ý câu đố)
- **Nghiệm thu khi:** Va đá có phản hồi rõ; sổ tay cầm và lật được, không làm rối câu đố

### Hoàn thiện — 15:30 – 18:00, mốc 18:00 DỪNG SỬA CODE: build cuối ổn định ở 72 Hz — Chưa làm
- **Nội dung:** 15:30 DỪNG THÊM TÍNH NĂNG. Chỉ sửa lỗi và build cuối
- **Ethan:** Chỉ sửa lỗi, tối ưu, build APK cuối, viết README
- **Kaitlyn:** Hoàn thiện slide PDF tối đa 12 trang
- **Ngân:** Hoàn thiện tài liệu 3 trang, nhật ký dùng AI, khai báo công cụ và asset
- **Rose:** Quay video từ build lúc 15:30, dựng video tối đa 3 phút
- **Nghiệm thu khi:** Build cuối ổn định 72 Hz

### Nộp bài — 18:00 – 19:00, mốc 19:00 — Chưa làm
- **Nội dung:** Nộp xong đủ 5 hạng mục, đúng tên file (sớm 15 phút so với trước)
- **Ethan:** Commit cuối; cài thử APK theo README. **Kaitlyn:** Rà checklist hạng mục, đặt tên file, nộp. **Ngân:** Kiểm tra tài liệu và nhật ký AI đã nộp. **Rose:** Xuất và nộp video
- **Nghiệm thu khi:** Đủ hạng mục, đúng mẫu tên file

### Dự phòng — 19:00 – 20:00, mốc 20:00
Dự phòng. 20:00 khóa bài. Ethan: Chỉ sửa lỗi chặn việc nộp. Kaitlyn: Chụp xác nhận đã nộp. Ngân, Rose: Nghỉ.

### Phương án cắt (nếu tới mốc mà chưa đạt)

| Mốc | Phương án |
|---|---|
| 22:15 | APK chưa chạy trên kính: Ethan dồn hết vào build; Rose, Ngân tiếp tục asset và nội dung |
| 02:30 | Chèo chưa ổn: đẩy cần analog trái để đi, nghiêng trái/phải để rẽ, giữ nghiêng để quay đầu; vẫn giữ rung (O13 E11) |
| 09:00 | Câu đố chưa xong: giảm còn 1 vòng Fresnel; vẫn chưa kịp thì bỏ bước xoay thấu kính, đèn tự quay đúng hướng khi lắp xong |
| 12:00 | Radio AI chưa chạy: dùng câu thu sẵn phát theo từng bước câu đố |
| 14:00 | Ký ức 360° chưa xong: dùng ảnh tĩnh kèm giọng cha |
| 15:30 | Intro hoặc outro chưa xong: intro còn 2 góc (7 ngọn đèn tắt; căn phòng có radio và lời cha), bỏ sàn nứt; outro bỏ con tàu, chỉ còn đèn sáng và tên game. Bỏ toàn bộ Phase 6 |

### Thời gian nghỉ

| Ai | Khi nào |
|---|---|
| Ethan | Ngủ 03:00 – 04:30, chợp mắt 20 phút lúc ăn trưa, cộng 2 bữa ăn. Ethan là người duy nhất viết code nên giấc ngủ này không được cắt |
| Kaitlyn | Ngủ 22:30 – 01:30 (3 giờ), cộng 2 bữa ăn |
| Ngân | Ngủ 01:30 – 04:30 (3 giờ), cộng 2 bữa ăn |
| Rose | Ngủ 01:00 – 04:30 (3,5 giờ), cộng 2 bữa ăn. Sau khi dậy có trọn 4 giờ cho ánh sáng, bảng màu |
| Quy tắc | Luôn có ít nhất 1 người thức cùng Ethan để test build. Nghỉ ở khu nghỉ của BTC; muốn rời văn phòng thì báo BTC trực |

## 3. Pitching

| Thời gian | Việc cần làm | Phụ trách | Hỗ trợ | Hạn | Trạng thái | Đầu ra | Ghi chú |
|---|---|---|---|---|---|---|---|
| 12/12 tối | Nghỉ ngơi sau 24 giờ | Cả team | | | Chưa làm | | Sau 20:00 ngày 12/12 không sửa được slide, video, demo. Chỉ chuẩn bị cách trình bày. |
| 13/12 sáng | Hỏi BTC thời lượng thuyết trình, thời lượng Q&A và cách demo VR trên thiết bị của BTC | Kaitlyn | | 13/12 10:00 | Chưa làm | Thông tin từ BTC | |
| 13/12 | Viết kịch bản nói bám đúng slide đã nộp, chia phần nói | Kaitlyn | Ngân | 13/12 14:00 | Chưa làm | Kịch bản thuyết trình | Gợi ý: Kaitlyn mở đầu, bài toán, tầm nhìn; Ngân câu chuyện và giá trị; Ethan kỹ thuật và demo; Rose trải nghiệm hình ảnh. |
| 13/12 | Bộ 15–20 câu hỏi dự kiến, mỗi câu có người trả lời | Ngân | Cả team | 13/12 16:00 | Chưa làm | Bộ câu hỏi và câu trả lời | Ví dụ: chi phí API; độ trễ; khi mất mạng thì sao; chống say; AI giữ đúng vai thế nào; giá trị cho BSS; phần nào làm trong 24 giờ, phần nào là tầm nhìn. |
| 13/12 | Chuẩn bị demo: ai đeo kính, cách chiếu màn hình kính lên máy chiếu, kính sạc đầy, mạng cho radio AI | Ethan | Rose | 13/12 18:00 | Chưa làm | Checklist demo | Video là phương án chính. Chỉ demo trực tiếp nếu mở được trên thiết bị của BTC. |
| 13/12 tối | Diễn tập lần 1 có bấm giờ, góp ý cho nhau | Cả team | | 13/12 20:00 | Chưa làm | Danh sách chỗ cần sửa cách nói | |
| 14/12 sáng | Diễn tập lần 2 và 3, chốt kịch bản nói | Cả team | | 14/12 11:00 | Chưa làm | Kịch bản chốt | |
| 14/12 | Có mặt sớm, thử thiết bị cùng BTC | Kaitlyn | Ethan | | Chưa làm | | Giờ pitching chờ BTC thông báo. Nên có mặt sớm 1 tiếng. |
| 14/12 chiều | Pitching | Cả team | | | Chưa làm | | |
| 19/12 | Tham dự Đêm Gala | Cả team | | | Chưa làm | | |
