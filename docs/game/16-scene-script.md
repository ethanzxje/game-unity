# Scene script (demo, lighthouse 1)

Scene-by-scene script of the demo: trigger, what the player sees and does, the father's lines (key ideas and final
Vietnamese wording), sound, length and end condition. Imported verbatim from the team sheet "The Kernels - The Seven
Lights: A Keeper's Story", tab **O7 Kịch bản cảnh**
(<https://docs.google.com/spreadsheets/d/1VKZf_BG78Hw5K9ZEkhdDOVttl1kUmXadWjbVj416dco/edit?gid=286448268>), on
2026-12-12. The dialogue is the game's Vietnamese voice script, so the cell text is kept in Vietnamese; column names
and structure are in English.

- **The sheet is the source for the wording of the lines.** Level layout, numbers and mechanics stay in
  `03-content.md` (per-level beats), `02-gameplay.md` and `15-video-360.md`; when they disagree, see "Differences
  from the other docs" below and resolve it in the decision log.
- The other tabs of the sheet are mirrored in `team-sheet/` (index: `team-sheet/README.md`).
- Cross-references inside the cells point to other tabs of the same sheet: **O4** technical design, **O5** Radio AI
  (intent list), **O6** lighting puzzle + hint rules (levels 1–3), **O9** map and sketches, tab **guide** (tutorial
  cards). Ethan and Rose are team members named in the notes.
- Empty "Final lines" cell = the final wording is not written yet; only the key ideas exist. Scenes 1–3 carry a
  **DRAFT** (2026-12-12) written from the key ideas, for Ngân / the user to approve; the same wording is in
  `Assets/_Game/Data/Radio/father_lines.tsv` (columns `status`, `text_vi`: FINAL = this file, SHEET = team-sheet
  O5/O6, DRAFT = to approve).
- **Decided 2026-12-12 (user):** the intro is a Unity cut scene shown from fixed viewpoints (not a pre-rendered 360° first
  person video); the memory (scene 8) lasts 15 s; the demo total is 6–8.5 min.
  **Update 2026-12-12 (late, user):** no character figure in the intro; the radio stays on the desk (nobody lifts it);
  the room shot is a fixed viewpoint 1.7 m from the desk front, from the side; the intro is 35 s (33–37 s); the demo
  total is **5.75–8.5 min**; guide G01 is requested at the end of the rowing tutorial.

## Overview

| # | Scene | Starts when | Length | Ends when |
|---|---|---|---|---|
| 0 | Màn hình bắt đầu (start screen: Start / Settings / Quit) | Mở game; sau credits | — | Bấm Start |
| 1 | Intro (cảnh cắt real-time trong Unity) | Bấm Start | 33–37 s | Người chơi đã ngồi trên thuyền (sau hiệu ứng nhảy) |
| 2 | Lên thuyền (boarding, rowing tutorial) | Hiệu ứng nhảy lên thuyền xong (hết intro) | 30–45 s | Chèo được khoảng 10 m |
| 3 | Chèo tới hải đăng (row to the lighthouse) | Sau cảnh 2 | 60–90 s | Thuyền chạm bến |
| 4 | Cập bến, vào phòng đèn (dock, enter the lamp room) | Thuyền đủ gần bến và đủ chậm | 10 s | Fade xong |
| 5 | Câu đố thắp đèn (lighting puzzle) | Vào phòng đèn | 2–3 min | Bấc cháy, đủ 3 vòng và thấu kính xoay đúng hướng |
| 6 | Đèn sáng (the light comes on) | Câu đố xong | 15–20 s | Nhạc dứt |
| 6→7 | Chuyển tiếp (transition to the music box) | Nhạc đèn sáng dứt (hết cảnh 6) | 0–40 s | Hộp nằm trong tầm nhìn khoảng 1 giây |
| 7 | Kỷ vật (keepsake: music box) | Người chơi nhìn về hộp nhạc (sau chuyển tiếp 6→7) | 30 s | Mở xong kỷ vật |
| 8 | Ký ức 360° (360° memory) | Kỷ vật đã mở | max(15 s, lời kể + 2 s) ≈ 28.5 s (cập nhật 2026-12-14) | Fade về phòng đèn |
| 9 | Cảnh kết rút gọn (short ending) | Sau ký ức | 30 s | Hiện tên game |
| 10 | Credits | Hiện tên game | 12 s (≤ 15 s) | Fade về màn hình bắt đầu |
| | **Total** | | **≈ 5.75–8.5 min** | Bài nộp ghi 5–7 phút. Người chơi chậm có thể vượt 7 phút, chủ yếu do cảnh 3 và cảnh 5 |

## 1. Intro

- **Starts when:** Game bắt đầu
- **Format (2026-12-14):** cảnh cắt real-time trong Unity (scene `Intro`); bản video 360° đã thử và bỏ (quyết định của
  user). Phụ đề tiếng Anh cho 3 câu của cha.
- **Player sees / does:** Hoàng hôn. Cảnh cắt dựng trong Unity, các góc nhìn cố định chuyển bằng fade (không lia
  camera): toàn cảnh 7 ngọn đèn ngoài khơi đều tắt → quay lại căn phòng của cha: chiếc radio cũ trên bàn của cha (góc nhìn cố định cách bàn 1,7 m, nhìn từ bên cạnh; không có nhân vật, không ai cầm radio lên; cập nhật 2026-12-12) → radio rè rồi phát giọng cha → sàn xuất hiện vết nứt (tùy chọn) → người con
  nhảy lên thuyền (fade đen, rung nhẹ). Người chơi chỉ nhìn và nghe, không thao tác.
- **Key ideas of the lines (Ngân):** Khi người con bấm nút radio: tiếng rè rè, giọng cha cất lên lần đầu, như đang viết
  cho con (người chơi hiểu đây là những dòng cha để lại):
  1. Chào mừng con về nhà.
  2. Bảy ngọn đèn ngoài kia đều đã tắt, tàu đi biển không còn ánh sáng dẫn đường; con hãy tiếp nối công việc của cha.
  3. Dặn con mang radio theo, cần gì thì hỏi cha.
- **Final lines:** *(DRAFT 2026-12-12 — for Ngân / the user to approve)*

  > **[Khi người con bấm nút radio, tiếng rè rồi giọng cha cất lên — ý 1]**
  > Chào mừng con về nhà.
  >
  > **[Ý 2]**
  > Bảy ngọn đèn ngoài khơi kia đều đã tắt, tàu bè đi biển không còn ánh sáng dẫn đường. Con hãy tiếp nối công việc của cha.
  >
  > **[Ý 3]**
  > Con nhớ mang radio theo nhé. Cần gì thì cứ hỏi cha.

- **Sound:** Sóng xa vọng vào nhà; gió hoàng hôn nhẹ; nhạc nền intro chậm, nhẹ (guitar hoặc piano); tiếng "tách" khi
  bấm nút radio, tiếng rè rồi giọng cha; tiếng gỗ nứt khi sàn nứt (tùy chọn); tiếng "thịch" và gỗ kẽo kẹt khi nhảy
  lên thuyền.
- **Length:** 33–37 giây (timeline 35 giây; cập nhật 2026-12-12)
- **Ends when:** Người chơi đã ngồi trên thuyền (sau hiệu ứng nhảy)
- **Notes:** Radio thành vật phẩm của người chơi từ đây; trên thuyền không còn bước nhặt radio.

## 2. Lên thuyền

- **Starts when:** Hiệu ứng nhảy lên thuyền xong (hết intro)
- **Player sees / does:** Radio đã theo người chơi (không phải nhặt), nút A dùng được ngay. Người chơi ngồi quay mặt về
  mũi thuyền, hai tay đã cầm sẵn hai mái chèo (không bấm nút) và bắt đầu chèo; cha hướng dẫn cách chèo bằng giọng
  nói, không có thẻ guide
- **Key ideas of the lines (Ngân):** Cha hướng dẫn chèo thay màn hình hướng dẫn, mỗi ý một câu ngắn, phát theo việc
  người chơi đang làm:
  1. Ngồi vào thuyền (hai tay đã cầm sẵn mái chèo): cha nhắc hai tay con đang cầm hai mái chèo rồi.
  2. Khi mái chèo ở dưới nước, đẩy đều hai tay về phía trước để đi thẳng.
  3. Muốn rẽ bên nào thì đẩy mạnh tay bên kia.
  4. Chèo được vài nhịp: khen, nhắc hồi nhỏ con hay ngồi mũi thuyền xem cha chèo.
  5. Chỉ nói khi người chơi đi sai hướng quá xa hoặc hỏi: muốn quay đầu thì một tay đẩy, một tay kéo.

  Thời điểm phát và gợi ý mức 1–3 của từng bước: theo O6, khối "Hướng dẫn chèo thuyền" (cùng luật gợi ý của O6).
- **Final lines:** *(DRAFT 2026-12-12 — for Ngân / the user to approve)*

  > **[1. Khi vừa ngồi vào thuyền]**
  > Hai tay con đang cầm sẵn hai mái chèo rồi đấy.
  >
  > **[2. Ngay sau câu 1]**
  > Khi mái chèo đã chìm dưới nước, con đẩy đều hai tay về phía trước, thuyền sẽ đi thẳng.
  >
  > **[3. Sau khoảng 3 nhịp đi thẳng]**
  > Muốn rẽ bên nào thì con đẩy mạnh tay bên kia.
  >
  > **[4. Sau khoảng 6 nhịp, khen]**
  > Con chèo khá lắm. Hồi nhỏ con hay ngồi ở mũi thuyền, ngắm cha chèo như thế này đấy.
  >
  > **[5. Khi quay lưng về hải đăng khoảng 10 giây]**
  > Muốn quay đầu thì một tay con đẩy, một tay con kéo.

- **Sound:** Mái chèo khua nước theo lực; sóng vỗ mạn thuyền; nhiễu radio ngắn trước mỗi câu của cha; nhạc intro nhỏ
  dần.
- **Length:** 30–45 giây
- **Ends when:** Chèo được khoảng 10 m
- **Notes:** Thay cho màn hình hướng dẫn (chốt 12/12: cảnh 2 không có thẻ guide, xem tab guide)

## 3. Chèo tới hải đăng

- **Starts when:** Sau cảnh 2
- **Player sees / does:** Chèo qua biển, né đá ngầm, hướng về hải đăng 1
- **Key ideas of the lines (Ngân):** Lời thưa để người chơi tập trung chèo:
  1. Mở đầu: nghe tiếng chuông, đó là phía hải đăng.
  2. Đi lệch hướng lâu: nhắc đi theo tiếng chuông.
  3. Gần đá ngầm (nếu làm): chèo chậm, vòng qua.
  4. Giữa đường, một câu kỷ niệm: đêm nào cha cũng đi đúng đường này.
  5. Khi thấy rõ hải đăng: sắp tới rồi.
- **Final lines:** *(DRAFT 2026-12-12 — for Ngân / the user to approve)*

  > **[1. Mở đầu, khi tới biển]**
  > Con nghe thấy tiếng chuông không? Hải đăng ở phía đó đấy.
  >
  > **[2. Đi lệch hướng lâu]**
  > Đi theo tiếng chuông nhé con.
  >
  > **[3. Gần đá ngầm]**
  > Phía trước có đá ngầm. Chèo chậm thôi, vòng qua nó nhé con.
  >
  > **[4. Giữa đường]**
  > Đêm nào cha cũng chèo đúng con đường này.
  >
  > **[5. Khi thấy rõ hải đăng]**
  > Sắp tới rồi con.

- **Sound:** Sóng và gió (âm thanh không gian, gió theo hướng cố định); chuông xa phát từ hướng hải đăng, to dần khi
  lại gần; mái chèo khua nước; nhạc lúc chèo đặt nhỏ dưới tiếng sóng; va đá (nếu làm): tiếng gỗ va đá ngắn.
- **Length:** 60–90 giây
- **Ends when:** Thuyền chạm bến

## 4. Cập bến, vào phòng đèn

- **Starts when:** Thuyền đủ gần bến và đủ chậm
- **Player sees / does:** Thuyền tự cập bến; hiệu ứng nhảy lên bến (fade đen 0,5 giây, rung nhẹ), rồi người chơi ở
  trong phòng đèn
- **Key ideas of the lines (Ngân):** Khi thuyền cập bến: đây là ngọn đầu tiên, ngọn cha thắp trước tiên mỗi tối. Sau
  fade, vào phòng đèn: cha nhận ra căn phòng, tiếc vì bấc đèn đã tắt từ lâu.
- **Final lines:**

  > **[Khi thuyền cập bến]**
  > Ngọn đầu tiên đây rồi. Ngọn này lúc nào cũng là ngọn cha thắp trước tiên.
  >
  > **[Sau fade, vào phòng đèn]**
  > Căn phòng vẫn y như ngày nào. Chỉ có ngọn lửa... là tắt lâu rồi.

- **Sound:** Mạn thuyền chạm cầu gỗ; tiếng "thịch" khi nhảy lên bến; sóng nhỏ dần trong lúc fade; trong phòng đèn:
  gió lùa qua khe cửa, tiếng biển vọng vào.
- **Length:** 10 giây
- **Ends when:** Fade xong

## 5. Câu đố thắp đèn

- **Starts when:** Vào phòng đèn
- **Player sees / does:** Theo O6: mở hộp tìm diêm, quẹt diêm nhưng không lên lửa (gây nhiễu) → xoay gương dẫn nắng
  hoàng hôn tới bấc → lắp 3 vòng Fresnel → xoay thấu kính đúng hướng; có thể hỏi radio
- **Key ideas of the lines (Ngân):**
  - Lời mở đầu (tự phát): bấc đèn tắt rồi, khung kính cũng trống.
  - Quẹt diêm 2 lần không cháy: diêm để lâu ẩm hết rồi, nắng chiều vẫn còn đó con ạ.
  - Bấc bén lửa nhờ gương: một câu khen ngắn.
  - Khớp vòng 1 và 2: một câu khen ngắn.
  - Khớp vòng 3: nhắc nhẹ đèn phải nhìn ra biển.
  - Xoay thấu kính đúng hướng: cha im lặng, để dành cho khoảnh khắc đèn sáng.
  - Khi người chơi hỏi: gợi ý theo O6 (mức 1 → 3) và danh sách ý định ở O5. Không nói thẳng cách làm.
  - Đứng yên 20 giây: cha chỉ hỏi thăm, không gợi ý (luật O6).
- **Final lines:**

  > **[Lời mở đầu, tự phát khi vào phòng đèn]**
  > Căn phòng này lâu rồi không có ai thắp đèn con ạ. Khung kính cũng trống trơn.

- **Sound:** Khay hộp diêm trượt; tiếng xoẹt và tóe tia khi quẹt (không bén lửa); khớp chân gương xoay; lửa bén bấc
  lách tách khi vệt nắng chạm bấc; tiếng khớp "cạch" khi vòng Fresnel khóa; tiếng khớp xoay của khung thấu kính; gió
  lùa khe cửa; nhiễu radio khi chờ trả lời.
- **Length:** 2–3 phút
- **Ends when:** Bấc cháy, đủ 3 vòng và thấu kính xoay đúng hướng

## 6. Đèn sáng

- **Starts when:** Câu đố xong
- **Player sees / does:** Luồng sáng chiếu ra biển qua cửa sổ
- **Key ideas of the lines (Ngân):** Nhạc lên trước, cha im lặng vài giây. Sau đó cha gợi nhắc: cha có để lại một thứ
  cho con trong phòng này, con hãy nhìn xuống bên dưới cửa sổ xem.
- **Final lines:**

  > **[Nhạc lên, cha im lặng vài giây]**
  > Đèn sáng rồi đấy con.
  > ...
  > Cha có để lại cho con một thứ trong phòng này, con hãy nhìn xuống bên dưới cửa sổ xem.

- **Sound:** Lửa bùng lên khi luồng sáng gom lại; nhạc khi đèn sáng (lên cao rồi lắng); sóng dịu lại; còi tàu rất xa
  (tùy chọn).
- **Length:** 15–20 giây
- **Ends when:** Nhạc dứt
- **Notes:** Khoảnh khắc "wow" của demo

## 6→7. Chuyển tiếp

- **Starts when:** Nhạc đèn sáng dứt (hết cảnh 6)
- **Player sees / does:** Đèn sáng chiếu qua cửa sổ, làm lộ một chiếc hộp gỗ nhỏ ở chân tường dưới cửa sổ (suốt cảnh 5
  hộp chìm trong bóng tối, không nhìn thấy, không cầm được). Người chơi thường vẫn nhìn luồng sáng ngoài biển qua cửa
  sổ, cần nhìn xuống dưới.
- **Key ideas of the lines (Ngân):** Không nói gì. Khi người chơi hỏi: gợi ý theo khối "Hộp nhạc" ở O6 (nói thẳng mức
  3). Đứng yên 20 giây: cha chỉ hỏi thăm (luật O6).
- **Final lines:** *(none: the father is silent)*
- **Sound:** Nhạc đèn sáng lắng còn lớp nền rất nhỏ; gió và sóng dịu; tiếng gỗ khẽ kẽo kẹt khi ánh sáng hắt vào hộp
  (tùy chọn); nhiễu radio ngắn trước mỗi câu gợi ý.
- **Length:** 0–40 giây
- **Ends when:** Hộp nằm trong tầm nhìn khoảng 1 giây (người chơi đã nhìn xuống chân tường dưới cửa sổ)
- **Notes:**
  - Ethan: hộp nhạc chỉ cầm được sau sự kiện Đèn đã sáng (O4); thêm sự kiện "Nhìn kỷ vật" để bắt đầu cảnh 7.
  - Rose: hộp nằm trong tầm tay khi ngồi (O9).

## 7. Kỷ vật

- **Starts when:** Người chơi nhìn về hộp nhạc (sau chuyển tiếp 6→7)
- **Player sees / does:** Mở kỷ vật: hộp nhạc. Grip cầm hộp, Trigger nắm chìa rồi xoay; mỗi nấc xoay kêu lách cách và
  rung nhẹ. Xoay chìa 1 vòng thì nhạc phát, khoảng 5 giây sau fade vào ký ức 360°.
- **Key ideas of the lines (Ngân):** Người chơi đã thấy hộp nên cha nhận ra nó thay vì chỉ chỗ: "Con còn nhớ chiếc hộp
  nhạc này không" → 3 s sau nói tiếp "Xoay dây cót để phát nhạc"
- **Final lines:**

  > **[Khi người chơi nhìn thấy hộp]**
  > Con còn nhớ chiếc hộp nhạc này không?
  >
  > **[3 giây sau]**
  > Con vặn chìa dây cót một vòng... cho nó hát lại như hồi đó.

- **Sound:** Tiếng dây cót lách cách theo từng nấc xoay; hộp nhạc bắt đầu phát giai điệu (dùng tiếp ở cảnh 8); lửa đèn
  và gió nhỏ đi.
- **Length:** 30 giây
- **Ends when:** Mở xong kỷ vật

## 8. Ký ức 360°

- **Starts when:** Kỷ vật đã mở
- **Player sees / does:** Không gian chuyển thành cảnh quá khứ: phòng đèn năm con lên năm
- **Key ideas of the lines (Ngân):** Mẩu story 1/7. Giọng cha kể như đọc nhật ký, rõ và ấm (không còn nhiễu radio).
  Ý chính: đêm đầu tiên con theo cha lên phòng đèn. Cha lên dây hộp nhạc cho con nghe. Con đếm đủ bảy ngọn đèn ngoài
  khơi, hỏi vì sao đêm nào cha cũng đi; cha trả lời: để người ngoài biển biết đường về nhà. Con ngủ quên trên vai cha
  khi hộp nhạc còn đang chạy. Kết: từ ngày con đi xa, mỗi tối thắp đèn cha đều nghĩ đến con.
- **Final lines:**

  > **[Giọng kể như đọc nhật ký, rõ và ấm, không nhiễu radio]**
  > Đêm ấy con lên năm, lần đầu theo cha lên phòng đèn. Cha lên dây hộp nhạc cho con nghe. Con ngồi bên cửa sổ, đếm
  > đủ bảy ngọn đèn ngoài khơi, rồi hỏi sao đêm nào cha cũng phải đi. Cha bảo: để người ngoài biển biết đường về nhà.
  > Hộp nhạc chưa dứt, con đã ngủ trên vai cha.
  > ...
  > Từ ngày con đi xa, mỗi lần thắp đèn, cha lại nghĩ đến con.

- **Sound:** Âm thanh phòng đèn mờ dần; giai điệu hộp nhạc làm nền; giọng cha 3D phát từ một vị trí trong cảnh; biển
  đêm nhỏ, xa; fade về.
- **Length:** max(15 giây, lời kể + 2 giây): bản thu `VO_Memory_01` dài ~26,5 giây nên ký ức dài ~28,5 giây; không
  bao giờ cắt lời cha (cập nhật 2026-12-14, `ChapterTimelines.MemoryLength`)
- **Ends when:** Fade về phòng đèn
- **Notes:**
  - Cách làm: Rose chốt ở việc 9, Ethan tư vấn.
  - Rose: cảnh quá khứ phải thấy 7 ngọn đèn đang sáng ngoài khơi (hiện tại thì đều tắt).

## 9. Cảnh kết rút gọn

- **Starts when:** Sau ký ức
- **Player sees / does:** Đèn chiếu ra biển; một con tàu đang tiến về phía đá ngầm, thấy ánh đèn thì quay đầu tránh
  đá và kéo còi tu tu cảm ơn; hiện tên game
- **Key ideas of the lines (Ngân):** Khi tàu quay đầu: cha nói con tàu ấy tránh được đá nhờ ngọn đèn con vừa thắp;
  giữ lửa là giữ bình yên cho người khác. Ý cuối: còn sáu ngọn nữa, cha tin con sẽ thắp được. Radio tắt dần, hiện
  tên game. Không nhắc đến đêm bão.
- **Final lines:**

  > **[Khi tàu quay đầu, sau tiếng còi]**
  > Con thấy không? Con tàu ấy tránh được đá... là nhờ ngọn đèn con vừa thắp. Giữ lửa cho đèn, là giữ bình yên cho
  > người ta đấy con.
  >
  > **[Câu cuối, trước khi radio tắt dần]**
  > Còn sáu ngọn nữa. Cha tin con thắp được.

- **Sound:** Nhạc kết dàn nhạc, lên cao trào đúng lúc hiện tên game; còi tàu tu tu khi tàu quay đầu; sóng êm; nhiễu
  radio tắt hẳn khi hiện tên game.
- **Length:** 30 giây
- **Ends when:** Hiện tên game "THE SEVEN LIGHTS" (chữ, trên tấm thẻ cạnh cửa sổ); đá ngầm thấy được cách 150 m trên
  đường tàu; sau đó credits 12 giây (đội làm game, nguồn âm thanh CC BY 4.0) rồi fade về màn hình bắt đầu

## Differences from the other docs (to resolve)

Found while importing; nothing else was changed. Each needs a decision-log row once the team picks one side.

| Topic | This script (sheet O7) | Other doc |
|---|---|---|
| Intro format | **2026-12-14:** real-time Unity cut scene kept (a 360° video version was tried and dropped, decision log); cut scene assembled in Unity, fixed viewpoints joined by fades. **Decided 2026-12-12 (user):** Unity cut scene; update (late): no figure, fixed viewpoint beside the desk, radio stays on the desk, 35 s | `15-video-360.md`: pre-rendered 360° video, shot 2 **first person** at the desk; `03-content.md` §1: first person, own hands — **synced 2026-12-12** (03, 15, 08 now say Unity cut scene, third person) |
| Memory length | 15 s (**decided 2026-12-12 (user)**); **2026-12-14:** max(15 s, narration + 2 s) so the recorded 26.5 s narration is never cut | `03-content.md` §4: 15 s; `15-video-360.md`: memory video 25 s — **synced 2026-12-12** (15 s) |
| Total demo length | ≈ 5.75–8.5 min (**decided 2026-12-12 (user)**, intro cut to 35 s; submission says 5–7 min) | `03-content.md` Checkpoints: one 6–7.5 min run — **synced 2026-12-12** (6–8.5 min) |
| Scene 6→7 transition (music box revealed by the beam, "look at keepsake" event) | defined here | **synced 2026-12-12**: `KeepsakeSeen` event in `03-content.md` §3 and `08-architecture.md` |
| Final Vietnamese lines | written for scenes 4–9; scenes 1–3 are **DRAFT** (2026-12-12, written from the key ideas, waiting for Ngân / the user to approve) | `03-content.md` holds English beat summaries only |
