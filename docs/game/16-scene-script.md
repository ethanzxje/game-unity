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
- **Updated 2026-12-17** The intro runs for about 20 s at one standing viewpoint. The scripted hands lift the
  radio from the desk while the player can look around. The memory runs for the length of the narration plus two seconds, with a 15 s minimum. The overall target remains
  **5.75–8.5 min**. Guide G01 appears at the end of the rowing tutorial.

## Overview

| # | Scene | Starts when | Length | Ends when |
|---|---|---|---|---|
| 0 | Màn hình bắt đầu (start screen: Start / Settings / Quit) | Mở game; sau credits | — | Bấm Start |
| 1 | Intro (góc nhìn thứ nhất) | Bấm Start | ~20 s | Người chơi ngồi trên thuyền cùng radio |
| 2 | Lên thuyền (boarding, rowing tutorial) | Cảnh biển hiện ra sau màn đen cuối intro | 30–45 s | Chèo được khoảng 10 m |
| 3 | Chèo tới hải đăng (row to the lighthouse) | Sau cảnh 2 | 60–90 s | Thuyền chạm bến |
| 4 | Cập bến, vào phòng đèn (dock, enter the lamp room) | Thuyền đủ gần bến và đủ chậm | 10 s | Fade xong |
| 5 | Câu đố thắp đèn (lighting puzzle) | Vào phòng đèn | 2–3 min | Bấc cháy, đủ 3 vòng và thấu kính xoay đúng hướng |
| 6 | Đèn sáng (the light comes on) | Câu đố xong | 15–20 s | Nhạc dứt |
| 6→7 | Chuyển tiếp (transition to the music box) | Nhạc đèn sáng dứt (hết cảnh 6) | 0–40 s | Hộp nằm trong tầm nhìn khoảng 1 giây |
| 7 | Kỷ vật (keepsake: music box) | Người chơi nhìn về hộp nhạc (sau chuyển tiếp 6→7) | 30 s | Mở xong kỷ vật |
| 8 | Ký ức trong phòng đèn | Lên dây hộp nhạc xong | max(15 s, lời kể + 2 s) ≈ 23,7 s | Ánh sáng trở lại bình thường |
| 9 | Cảnh kết rút gọn (short ending) | Sau ký ức | 30 s | Hiện tên game |
| 10 | Credits | Hiện tên game | 12 s (≤ 15 s) | Fade về màn hình bắt đầu |
| | **Total** | | **≈ 5.75–8.5 min** | Bài nộp ghi 5–7 phút. Người chơi chậm có thể vượt 7 phút, chủ yếu do cảnh 3 và cảnh 5 |

## 1. Intro

- **Starts when:** Game bắt đầu
- **Hình thức (2026-12-17)** Người chơi đứng ngay trước bàn của cha lúc hoàng hôn. Vị trí và hướng của rig cố định. Người chơi có thể quay đầu quan sát. Ẩn tay thật và khóa toàn bộ thao tác trong cảnh này.
- **Diễn biến** Hai bàn tay theo kịch bản nhấc chiếc radio trên bàn lên ngang ngực. Ngón cái bấm ba lần. Lần đầu nghe tiếng tách, lần hai nghe tiếng rè, lần ba nghe giọng cha. Không cắt cảnh.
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

- **Âm thanh** Sóng xa, gió nhẹ, nhạc nền nhỏ. Giọng cha bằng tiếng Việt phát từ radio.
- **Thời lượng** Khoảng 20 giây, đủ cho ba câu thoại.
- **Kết thúc** Khi cha nói xong, màn hình tối dần một lần. Người chơi đã ngồi trong thuyền cùng radio khi cảnh biển hiện ra.

## 2. Lên thuyền

- **Starts when:** Cảnh biển hiện ra sau màn đen cuối intro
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
- **Player sees / does:** Mở kỷ vật: hộp nhạc. Hộp nằm cố định trên đế. Giữ Grip hoặc Trigger để nắm chìa rồi vặn nhẹ cổ tay. Mỗi nấc xoay kêu lách cách và
  rung nhẹ. Xoay chìa đủ một vòng để mở nắp, phát nhạc và bắt đầu ký ức.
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

## 8. Ký ức trong phòng đèn

- **Starts when:** Kỷ vật đã mở
- **Player sees / does:** Khung hình tối nhẹ rồi sáng lên trong sắc hổ phách. Người chơi vẫn ở nguyên chỗ và có thể nhìn xuống hộp nhạc.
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

- Giai điệu phát ngay khi mở hộp. Sau 0,5 giây, lời cha vang lên từ chính hộp nhạc, kể cả khi cầm trên tay.
- Thời lượng theo `ChapterTimelines.MemoryLength`, tối thiểu 15 giây và luôn dư 2 giây so với lời kể.
  Bản thu tiếng Việt `VO_Memory_01` dài 21,7 giây nên cảnh dài khoảng 23,7 giây.
- Nhạc nhỏ dần trong giây cuối. Ánh sáng phòng đèn được khôi phục khi chuyển sang cảnh kết.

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
- Tàu ở cách người chơi khoảng 106 m, bên phải khung kính. Nếu người chơi nhìn đi nơi khác, tàu kéo còi từ xa rồi đợi. Khi người chơi nhìn lại, tàu đổi hướng lúc ánh đèn chạm cánh buồm, chậm nhất sau 7 giây quan sát.
- Phần kết kéo dài 26 giây kể từ lúc tàu đổi hướng. Tên game hiện hơn 6 giây trước phần ghi công.
- **Ends when:** Hiện tên game "THE SEVEN LIGHTS" (chữ, trên tấm thẻ cạnh cửa sổ); đá ngầm thấy được cách 150 m trên
  đường tàu; sau đó credits 12 giây (đội làm game, nguồn âm thanh CC BY 4.0) rồi fade về màn hình bắt đầu

## Differences from the other docs (to resolve)

Found while importing; nothing else was changed. Each needs a decision-log row once the team picks one side.

| Topic | This script (sheet O7) | Other doc |
|---|---|---|
| Intro format | First-person desk view, scripted hands, one exit fade (2026-12-17). | Supersedes the porch, side and floor shots in the earlier production notes. |
| Memory length | max(15 s, narration + 2 s), about 23.7 s | Same room as the puzzle since 2026-12-17. The archived video plans no longer determine the timing. |
| Total demo length | ≈ 5.75–8.5 min including the 20 s intro. The submission says 5–7 min. | `03-content.md` Checkpoints: one 6–7.5 min run — **synced 2026-12-12** (6–8.5 min) |
| Scene 6→7 transition (music box revealed by the beam, "look at keepsake" event) | defined here | **synced 2026-12-12**: `KeepsakeSeen` event in `03-content.md` §3 and `08-architecture.md` |
| Final Vietnamese lines | written for scenes 4–9; scenes 1–3 are **DRAFT** (2026-12-12, written from the key ideas, waiting for Ngân / the user to approve) | `03-content.md` holds English beat summaries only |
