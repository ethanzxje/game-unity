# Team sheet mirror — "The Kernels - The Seven Lights: A Keeper's Story"

Verbatim copy of every tab of the team's Google Sheet
(<https://docs.google.com/spreadsheets/d/1VKZf_BG78Hw5K9ZEkhdDOVttl1kUmXadWjbVj416dco/edit>), imported 2026-12-12.
Cell text is kept in Vietnamese as written by the team; only headings and file structure are in English.

- **Status:** a snapshot. The sheet keeps changing; re-import before relying on a cell that says "(điền)" or "Chưa làm".
- **Authority:** the design docs (`../README.md` and its decision log) stay the source of truth for the game. Where
  this mirror and a design doc disagree, the difference is listed in `../16-scene-script.md` ("Differences from the
  other docs") or must be raised as an open question — nothing here overrides a decision-log row on its own.
- Team roles named in the cells: **Kaitlyn** (leader, game design), **Ngân** (content, script, audio), **Rose**
  (visuals, 3D, 360°, video), **Ethan** (dev). "BTC" = the hackathon organisers. "Giờ G" = 20:00 11/12, the start of
  the 24 h hacking.

## Which file holds which tab

| Tab | File |
|---|---|
| Hướng dẫn (timeline, submission items, rules, roles) | this file, below |
| 1. Details các task · 2. 24h Hacking · 3. Pitching | `01-tasks-and-plan.md` |
| O2 Phạm vi demo · O3 Setup 3 giờ đầu · O4 Thiết kế kỹ thuật | `02-scope-setup-tech.md` |
| O5 Radio AI (character, diary, 22 intents with the father's replies) | `03-radio-ai.md` |
| O6 Câu đố thắp đèn · O13 Điều khiển & phản hồi · guide | `04-puzzle-controls-guide.md` |
| O7 Kịch bản cảnh | `../16-scene-script.md` |
| O8 Asset & âm thanh · O9 Bản đồ & phác thảo | `05-assets-map.md` |
| O10 Hồ sơ nộp · O11 Kiểm thử theo mốc · Bài đã nộp | `06-submission-tests-pitch.md` |
| Dropdown options | not copied (only the status lists: Chưa làm / Đang làm / Chờ review / Xong / Bị chặn) |

## Tab "Hướng dẫn"

**The Seven Lights: A Keeper's Story – Vòng 24h Hacking và Pitching**

### Mốc quan trọng

| Khi | Việc |
|---|---|
| 10/12 | Warm-up Meeting, hạn cuối hỏi BTC về đề và luật. |
| 12:00 ngày 11/12 | Nộp lần 1: kế hoạch 24 giờ và phân công; giải pháp, tech stack, sơ đồ kiến trúc tối đa 1 trang. |
| 15:00 ngày 11/12 | Được nghỉ từ 15:00 để nghỉ ngơi trước đêm thi. |
| 18:00 – 20:00 ngày 11/12 | Check-in (nên trước 18:30), ăn tối chung. Có mặt chậm nhất 20:00. |
| 20:00 ngày 11/12 | Giờ G: bắt đầu 24h Hacking. |
| 20:00 ngày 12/12 | Nộp lần 2 (bản chốt) và khóa bài. Mục tiêu của team: nộp xong lúc 19:00. |
| Chiều 14/12 (dự kiến) | Pitching trên thiết bị của BTC. |
| 19/12 | Trao giải tại Đêm Gala. |

### Hạng mục nộp lần 2 (bắt buộc)

| Hạng mục | Yêu cầu |
|---|---|
| Sản phẩm | Link repository hoặc file APK, kèm hướng dẫn cài đặt và chạy. |
| Slide pitching | PDF, tối đa 12 slide. |
| Video demo | Tối đa 3 phút. Bắt buộc, vì khi pitching chỉ demo trực tiếp nếu mở được trên thiết bị của BTC. |
| Tài liệu mô tả | Tối đa 3 trang: bài toán, giải pháp, phạm vi ngoài sản phẩm, đề xuất bước tiếp theo. |
| Nhật ký dùng AI | Công cụ và API AI đã dùng, dùng cho việc gì, phần nào do người làm. Kèm khai báo asset và thư viện công khai. |
| Tên file | [HackAIthon] The Seven Lights – Tên tài liệu |

### Luật bắt buộc nhớ

| Luật | Nội dung |
|---|---|
| Trước giờ G | Chỉ được tìm hiểu, ghi chú ý tưởng, phác thảo trên giấy hoặc tài liệu. Không code, không tạo project Unity, không làm model hay file thiết kế hoàn chỉnh, kể cả do AI tạo. Vi phạm bị hủy kết quả. |
| Công cụ AI | Chỉ dùng tài khoản AI do BTC cấp để làm bài. Công cụ AI khác (tạo hình, đọc giọng nói, tạo nhạc) phải đề xuất với BTC trước giờ G. |
| API trong sản phẩm | Radio AI dùng API key của đội, tự chịu phí và khai báo. Không dùng key công ty cấp cho công việc. Không để lộ key trong code, slide, video. |
| Asset công khai | Được dùng thư viện, SDK, asset công khai nhưng phải khai báo. |
| Repository | Làm trên repo BTC cấp, commit thường xuyên. Lịch sử commit là căn cứ kiểm tra. |
| Nộp muộn | Dưới 15 phút: trừ 10 điểm. Từ 15 phút trở lên: hủy kết quả. Thiếu hạng mục: không xét giải chính. |
| Sau khi khóa bài | Không sửa gì nữa. Pitching dùng đúng slide, video đã nộp. |

### Các tab

| Tab | Nội dung |
|---|---|
| 1. Details các task | 22 việc từ hôm nay tới 20:00 ngày 11/12. Mỗi việc ghi rõ cụ thể làm gì và có link tới tab output. |
| 2. 24h Hacking | Kế hoạch theo phase (Phase 0–6): khung giờ, việc từng người, mốc Kaitlyn nghiệm thu, phương án cắt. |
| 3. Pitching | Chuẩn bị thuyết trình sau khi khóa bài. |
| Bài đã nộp | Nội dung ý tưởng đã nộp vòng sơ loại, dùng để đối chiếu khi làm slide và pitching. |
| O2 – O13 | Tab output của từng việc trước giờ G. Khung và nội dung lấy từ bài đã nộp đã điền sẵn; người phụ trách điền phần còn trống ngay trong tab. |

### Phân vai

| Người | Vai trò |
|---|---|
| Kaitlyn – Leader, game design | Thiết kế câu đố, điều khiển và luồng chơi; điều phối, kiểm thử, slide, nộp bài. |
| Ngân – Nội dung | Kịch bản, lời thoại, nhân vật người cha, gợi ý câu đố, âm thanh, tài liệu mô tả, nhật ký AI. |
| Rose – Hình ảnh | Bản đồ, phác thảo, asset 3D, ký ức 360°, phản hồi hình ảnh, video demo. |
| Ethan – Dev | Chỉ phụ trách code và giải pháp kỹ thuật (setup, kiến trúc, radio AI, cơ chế chèo). Với phần thiết kế của 3 người còn lại, Ethan chỉ tư vấn xem có làm được trong 24 giờ không. |
