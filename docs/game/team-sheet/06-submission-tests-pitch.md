# Submission package, milestone tests, submitted idea (tabs "O10 Hồ sơ nộp", "O11 Kiểm thử theo mốc", "Bài đã nộp")

Verbatim from the team sheet, snapshot 2026-12-12 (see `README.md`).

## O10 Hồ sơ nộp

### Slide (12 trang)

| Phần | Nội dung dự kiến | Ai làm |
|---|---|---|
| 1. Bìa | Tên game, tagline, tên team | Kaitlyn |
| 2. Vấn đề | Nhân vật trong game VR chỉ nói theo kịch bản, cảm giác nhập vai bị đứt gãy | Kaitlyn |
| 3. Ý tưởng | Người con, người cha giữ hải đăng, chiếc radio AI | Kaitlyn |
| 4. Core loop | Sơ đồ: chèo thuyền → cập hải đăng → giải đố, thắp đèn → chèo tiếp | Kaitlyn |
| 5. Ba core mechanics | Chèo bằng hai tay; giải đố để thắp đèn (gương, Fresnel, xoay thấu kính); khám phá kỷ vật | Kaitlyn |
| 6. Radio AI | Người con nhận radio của cha ở intro, mang theo suốt game; AI hiểu câu hỏi (phân loại ý định), giọng cha gợi ý theo bước; gợi ý thưa dần là tầm nhìn | Kaitlyn |
| 7. Demo | Ảnh chụp trong game hoặc mã QR tới video | Kaitlyn |
| 8. Kiến trúc kỹ thuật | Sơ đồ từ O4 | Ethan |
| 9. Làm được trong 24 giờ | Danh sách hạng mục đã xong theo O2 | Kaitlyn |
| 10. Tầm nhìn 7 ngọn hải đăng | Đảo, mỏm đá, gương hội tụ, gợi ý thưa dần | Kaitlyn |
| 11. Giá trị | Cho người chơi và cho BSS (module NPC AI giọng nói dùng lại được) | Kaitlyn |
| 12. Team và cảm ơn | | Kaitlyn |

### Tài liệu (tối đa 3 trang) — Ngân

- **Bài toán:** VR cho người chơi cử động như ngoài đời và nhập vai sâu (Moss: hơn 160 giải thưởng và đề cử, hơn 7.000
  đánh giá 5 sao). Nhưng nhân vật chỉ nói theo kịch bản, người chơi không trò chuyện thật được nên cảm giác nhập vai bị
  đứt gãy. Nhiều game VR lại thiên về bắn súng hoặc thử thách hành động ngắn. Thị trường đang mở: người dùng Quest đạt
  kỷ lục năm 2025, Meta dành hơn 120 triệu USD hỗ trợ game bên thứ ba.
- **Giải pháp:** The Seven Lights: game VR nhập vai, người con tìm lại ký ức về cha (người giữ hải đăng đã mất) bằng
  cách tự chèo thuyền và thắp lại 7 ngọn đèn.
  - Ba core mechanics: chèo bằng hai tay; giải đố thắp đèn (diêm không cháy, xoay gương dẫn nắng tới bấc, lắp vòng
    Fresnel, xoay thấu kính); kỷ vật mở ra ký ức 360°.
  - Radio AI: người chơi giữ A để hỏi bằng giọng nói, AI phân loại câu hỏi vào 22 ý định kèm bước câu đố hiện tại, rồi
    phát giọng cha theo đúng bước; gợi ý tăng dần, không cho đáp án; mất mạng vẫn có câu dự phòng.
  - Kỹ thuật: Unity 6 + URP, Meta XR SDK (Interaction, Voice, Audio), 72 Hz, các biện pháp chống say theo O4.
  - Demo 24 giờ: intro, hải đăng 1, radio của cha, 1 ký ức 360°, cảnh kết rút gọn.
- **Phạm vi ngoài sản phẩm:** Các hạng mục "Không làm" ở O2
- **Đề xuất bước tiếp theo:**
  1. Làm 6 ngọn hải đăng còn lại theo nhật ký của cha (ý 2–7 ở O5), xen kẽ đảo và mỏm đá, thêm mưa, bão, sương mù;
     chặng cuối xoay gương hội tụ ánh sáng 7 ngọn đèn.
  2. Nâng radio AI: từ phát câu thu sẵn sang AI tự sinh lời đáp đọc bằng giọng cha; gợi ý thưa dần qua từng ngọn, tới
     ngọn cuối radio im lặng.
  3. Playtest với người chơi ngoài team để chỉnh độ khó câu đố và mức chống say.
  4. Với BSS: tách module NPC AI giọng nói để dùng lại cho đào tạo nhân viên và các sản phẩm sau; tìm hiểu chương trình
     hỗ trợ game bên thứ ba của Meta để phát hành trên Quest.

### Video (tối đa 3 phút) — Rose

| Đoạn | Nội dung |
|---|---|
| 0:00 – 0:20 | Intro: 7 ngọn đèn tắt, người con cầm radio và nghe giọng cha, nhảy lên thuyền |
| 0:20 – 0:50 | Cha hướng dẫn chèo, chèo thuyền, cập bến |
| 0:50 – 1:40 | Câu đố thắp đèn (diêm không cháy, gương, Fresnel, xoay thấu kính), hỏi radio và nghe giọng cha |
| 1:40 – 2:10 | Đèn sáng, biển ấm lên |
| 2:10 – 2:40 | Kỷ vật và ký ức 360° |
| 2:40 – 3:00 | Outro: tàu suýt va đá ngầm quay đầu, còi cảm ơn, tên game |

### Nhật ký AI, khai báo, tên file

| Hạng mục | Phần | Nội dung | Ai làm |
|---|---|---|---|
| Nhật ký AI | Mẫu cột | Thời gian / Người / Công cụ hoặc API / Dùng cho việc gì / Phần do người làm | Ngân |
| Khai báo | Danh sách | Thư viện, SDK, asset công khai (từ O8), API AI dùng trong sản phẩm | Ngân |
| Tên file | Mẫu | [HackAIthon] The Seven Lights – Tên tài liệu | Kaitlyn |

## O11 Kiểm thử theo mốc

"Kết quả (ghi trong 24 giờ)" is empty in the sheet for every row.

| Mốc | Kiểm tra gì | Cách test | Ai test | Đạt khi |
|---|---|---|---|---|
| 22:15 | APK chạy trên kính | Cài APK, mở app trên kính | Kaitlyn | Vào được cảnh trống, đạt 72 Hz |
| 02:30 | Chèo thuyền | Chèo thẳng, rẽ trái, rẽ phải, quay đầu tại chỗ cả hai chiều, dừng; cập bến tự động và nhảy lên bến | Kaitlyn | Đẩy mạnh tay phải thì mũi sang trái và ngược lại; một tay đẩy một tay kéo thì xoay tại chỗ; tự cập bến khi đủ gần và chậm |
| 02:30 | Chống say | Người test chèo liên tục 3 phút | Ngân | Không chóng mặt, không khó chịu |
| 02:30 | Haptics | Chèo mạnh và nhẹ | Kaitlyn | Rung mạnh yếu theo lực chèo |
| 09:00 | Luồng chèo → câu đố → đèn | Chơi từ đầu tới khi đèn sáng | Kaitlyn | Không kẹt; diêm không cháy; gương thắp được bấc; đủ 3 vòng Fresnel và xoay thấu kính đúng hướng thì đèn sáng |
| 12:00 | Radio AI | Từ cảnh 2, giữ A hỏi 5 kiểu câu khác nhau, cả câu ngoài lề | Ngân | Hỏi được ngay từ cảnh 2; trả lời đúng vai cha, không nói thẳng đáp án, tối đa 5 giây |
| 12:00 | Mất mạng | Tắt Wi-Fi rồi hỏi radio | Ngân | Có câu dự phòng, game không đứng |
| 14:00 | Ký ức 360° | Thử xoay hộp nhạc trước khi đèn sáng, rồi sau khi đèn sáng | Kaitlyn | Trước khi đèn sáng không thấy hộp, không cầm được; sau khi đèn sáng hộp lộ ra dưới cửa sổ, xoay chìa 1 vòng thì nhạc phát rồi vào ký ức |
| 15:30 | Toàn bộ luồng (intro → outro) | Một người chưa chơi thử chơi từ đầu tới cuối | Kaitlyn | Xong trong 5–7 phút, không cần ai hướng dẫn bên ngoài |
| 17:30 | Hiệu năng | Đo fps ở cảnh nặng nhất (đèn sáng, ký ức 360°) | Ethan | Ổn định 72 Hz |
| 17:30 | Cài đặt sạch | Xóa app, cài lại APK chỉ theo README | Ethan | Chạy được mà không cần hỏi ai |
| 17:30 | Không lộ key | Rà repo, slide, video | Kaitlyn | Không có API key nào xuất hiện |
| 19:30 | Hồ sơ nộp | Đối chiếu 5 hạng mục bắt buộc và tên file | Kaitlyn | Đủ hạng mục, đúng mẫu tên |

## Bài đã nộp (vòng sơ loại, bản nháp)

Note: this is the qualifying-round text. Several details were changed later (e.g. the demo puzzle is now matches →
mirror → Fresnel rings → lens, not "three lens pieces with a pilot flame"); later tabs win.

### 0. Tên ý tưởng
The Seven Lights: A Keeper's Story — *(comment in the sheet: "C Rose thêm thể loại - nhớ cho role playing nhá")*

### 1. Mục đích ý tưởng (20 điểm)
VR cho người chơi sống trong thế giới game, cử động như ngoài đời, họ yêu trải nghiệm nhập vai ấy, điển hình là Moss
(160+ giải thưởng và đề cử, 7.000+ đánh giá 5 sao). Tuy nhiên, nhân vật chỉ nói theo kịch bản, không thể trò chuyện
thật nên cảm giác nhập vai bị đứt gãy. The Seven Lights kết hợp AI vào VR, tái hiện giọng người cha từ nhật ký ông để
lại, lắng nghe và đáp đúng điều được hỏi. Bạn vào vai người con đang tìm lại ký ức về cha, người giữ hải đăng đã mất,
tự tay thắp lại 7 ngọn đèn. *(Nguồn: UploadVR, 11/09/2026)*

### 2. Giá trị ý tưởng mang lại (20 điểm)
Người chơi nhận về một trải nghiệm chữa lành khi đi lại con đường của cha, hiểu thông điệp giữ đèn là giữ bình yên
cho bao con tàu và tiếp nối ánh sáng ấy. Nhờ trò chuyện trực tiếp với AI, mỗi lượt chơi là một trải nghiệm khác. Với
BSS, đây là hướng kinh doanh mới trong thị trường game VR + AI tiềm năng, khi người dùng Quest đạt kỷ lục năm 2025 và
Meta dành hơn 120 triệu USD hỗ trợ game bên thứ ba. Module NPC AI giọng nói còn có thể ứng dụng cho đào tạo nhân viên
và các sản phẩm sau.

### 3. Tổng quan tính năng (30 điểm)
1. **Mục tiêu và core loop:** Bạn tiếp nối công việc của cha bằng cách tự chèo thuyền đến từng ngọn hải đăng, hoàn
   thành nhiệm vụ để thắp đèn rồi chèo tiếp. Hành trình qua bảy ngọn đèn xen kẽ hai loại điểm dừng và các loại hiện
   tượng thời tiết khác nhau (mưa, bão, sương mù,...). Trên mỏm đá giữa biển, bạn thực hiện một nhiệm vụ ngắn. Khi cập
   đảo, bạn lên bờ, giải đố và tìm một mảnh ký ức về cha.
2. **3 core mechanics:**
   - *Chèo thuyền bằng hai tay* — Chơi ở tư thế ngồi, dùng hai tay mô phỏng động tác chèo. Chèo đều hai bên để đi
     thẳng, chèo một bên để rẽ, chèo mạnh hay nhẹ để thay đổi tốc độ.. Từng nhịp tay đưa thuyền vượt sóng, lách qua đá
     ngầm và băng qua màn sương, để khi cập hải đăng, bạn cảm nhận được mình đã tự chèo đến đó.
   - *Giải đố để thắp đèn* — Mỗi chặng một kiểu đố mới. Mỗi chặng có một câu đố riêng. Ở chặng đầu (demo), đèn mồi vẫn
     cháy nhưng ánh sáng chỉ hắt xuống sàn. Bạn tìm ba mảnh thấu kính trên bàn sửa đèn của cha rồi xoay và đặt từng
     mảnh vào khung sao cho các đường vân tròn nối liền nhau. Khi mảnh cuối cùng khớp vào vị trí, ánh đèn gom thành một
     luồng chiếu ra biển. Ở các chặng sau, bạn tiếp tục giải các câu đố khác. Ở chặng cuối, bạn xoay gương để ánh sáng
     từ 7 ngọn hải đăng đã thắp hội tụ để thắp sáng vùng biển.
   - *Khám phá kỷ vật để ghép lại câu chuyện* — Trên đảo, bạn tìm những kỷ vật cha để lại. Khi mở một lá thư, lật tấm
     ảnh hay lên dây cót hộp nhạc, bạn bước vào một ký ức 360° của cha. Qua từng ký ức, bạn dần hiểu vì sao đêm nào cha
     cũng chèo thuyền đi thắp bảy ngọn đèn, những ai đã nhờ ánh đèn ấy mà tìm được đường về và cha đã nhớ đến bạn như
     thế nào trong những năm bạn xa đảo.
3. **Tính năng hỗ trợ:** Radio của cha (tích hợp AI hội thoại). Khi gặp khó, bạn có thể cầm radio, hỏi bằng giọng nói
   và nghe giọng cha gợi ý. AI điều chỉnh lời đáp theo bước giải hiện tại. Qua mỗi ngọn đèn, lời chỉ dẫn thưa dần. Ở
   ngọn cuối, radio im lặng và bạn tự thắp đèn.
4. **Demo 24 giờ:** intro, thắp sáng ngọn hải đăng 1, radio của cha và cảnh kết rút gọn; thời lượng 5-7p

### 4. Tổng quan giải pháp kỹ thuật (30 điểm)
**Công nghệ.** Unity 6000.3 + URP 17.3 (Vulkan, foveated), OpenXR + Meta XR SDK: Interaction SDK (grab, teleport,
vignette), Voice SDK, XR Audio SDK; Unity VideoPlayer cho ký ức 360°.

**Kiến trúc.** Scene Persistent (người chơi, thuyền) luôn mở; chặng load/unload additive sau fade. Hệ thống giao tiếp
qua sự kiện ScriptableObject; chỉ GameFlow được đổi scene. Logic là C# thuần, test EditMode được.

**3 core mechanics.**
1. Chèo bằng hai tay: mái chèo xoay quanh cọc; bản chèo ngập nước thì sinh lực ngược vận tốc tương đối, đặt tại cọc,
   nên chèo một bên tự rẽ. Lực được làm mượt để thuyền tăng tốc từ từ; haptics theo lực.
2. Câu đố thấu kính: cầm, xoay 3 mảnh thấu kính (GrabFreeTransformer) rồi gắn vào khung; lệch dưới ngưỡng thì vân tròn
   nối liền và mảnh khóa lại. Đủ 3 mảnh, luồng sáng bật. Mỗi câu là một PuzzleDefinition.
3. Kỷ vật và ký ức 360°: mở thư, lật ảnh, lên dây hộp nhạc (xoay một trục) → fade → video 360° trên skybox kèm giọng
   cha 3D → fade về đảo. Camera không bị di chuyển.

**Radio của cha (AI).** Cầm radio hỏi bằng giọng nói; Voice SDK chuyển thành chữ, gửi kèm bước giải hiện tại cho LLM
qua API, LLM đáp trong vai cha bằng TTS. Gợi ý thưa dần theo số đèn đã thắp; ngọn cuối radio im lặng. Mất mạng dùng
câu ghi sẵn.

**Hiệu năng.** 72 Hz (13,9 ms), ≤ 400 draw call, ≤ 750k tam giác. Low-poly stylized, 1 atlas gradient 256², 1 shader
Lit ramp, bóng bake, không post-process. Nước toon dùng depth bake. Video 360° ≤ 4K H.265.

**Chống say.** Chèo mặt tiến, thuyền tăng tốc từ từ; thân thuyền làm buồng lái cố định; tốc độ ≤ 2,5 m/s, quay ≤
30°/s, vignette khi quay; camera không lắc theo sóng; chuyển cảnh dùng fade; có trợ lực, snap turn.

**Kế hoạch 24 giờ** (demo 5–7 phút: intro, hải đăng 1, radio, kết rút gọn):
- 0–3h: dựng project, build APK đo baseline.
- 3–9h: prototype chèo + haptics.
- 9–14h: câu đố thấu kính, đèn bật sáng.
- 14–17h: radio AI + câu gợi ý dự phòng.
- 17–20h: 1 ký ức 360°, intro, cảnh kết.
- 20–24h: art, âm thanh, tối ưu, playtest, build nộp.

### 5. Tài liệu khác
Roadmap hoặc vision, hình ảnh, âm thanh

- Với người chơi: Người chơi vận động qua động tác chèo thuyền trong VR và thư giãn theo nhịp chèo giữa tiếng sóng
  biển. Hành trình thắp lại bảy ngọn hải đăng và tìm lại ký ức về cha mang đến trải nghiệm chữa lành.
- Với BSS: Mở ra hướng kinh doanh mới trong thị trường game VR + AI tiềm năng, khi người dùng Quest đạt kỷ lục năm 2025
  và Meta dành hơn 120 triệu USD hỗ trợ game bên thứ ba. Module NPC AI giọng nói còn có thể ứng dụng cho đào tạo nhân
  viên và các sản phẩm sau.

Loạt game Moss cho thấy sức hút của VR với hơn 160 giải thưởng và đề cử. Riêng phần đầu nhận hơn 7.000 đánh giá 5 sao.
Tuy nhiên, nhiều game VR tập trung vào bắn súng hoặc các thử thách hành động ngắn, còn nhân vật chỉ nói theo kịch bản.
Trong The Seven Lights, bạn tự tay thắp lại 7 ngọn hải đăng cha từng trông giữ để tìm lại ký ức về ông. Bạn có thể hỏi
người cha đã mất bằng lời của mình. AI dựa vào nhật ký của cha để đáp bằng giọng ông.
