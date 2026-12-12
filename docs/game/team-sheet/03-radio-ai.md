# Radio AI — the father (tab "O5 Radio AI")

Verbatim from the team sheet, snapshot 2026-12-12 (see `README.md`). Contains the service/flow plan, the father's
character sheet and diary, fallback lines, and the 22 player intents (I01–I22) with the father's reply variants —
the recorded-voice line list for the radio.

## Dịch vụ, luồng, lỗi

| Phần | Hạng mục | Nội dung | Lựa chọn / giá trị | Người điền | Ghi chú |
|---|---|---|---|---|---|
| Dịch vụ | Nhận giọng nói | Voice SDK theo bài đã nộp | Ngôn ngữ hỗ trợ: (điền) | Ethan | Kiểm tra tiếng Việt |
| Dịch vụ | Mô hình ngôn ngữ | Nhà cung cấp và model | (điền) | Ethan | |
| Dịch vụ | Đọc giọng nói | Giọng nam lớn tuổi, tiếng Việt | Nhà cung cấp, tên giọng: (điền) | Ethan | Nghe thử trên trang demo của nhà cung cấp |
| Dịch vụ | Chi phí ước tính | Cho 24 giờ và buổi pitching | (điền) | Ethan | Đội tự chịu phí và khai báo |
| Luồng | Bước 1 | Người chơi giữ nút A để nói, thả ra để gửi (không cần cầm radio). Dùng được từ cảnh 2: radio đã theo người chơi sau intro | A (đã chốt ở O13) | Ethan | |
| Luồng | Bước 2 | Chuyển giọng nói thành chữ | | Ethan | |
| Luồng | Bước 3 | Gửi câu nói (dạng chữ) cho AI phân loại ý định (Cách 3), kèm bước câu đố hiện tại; AI trả về mã ý định I01–I22 | | Ethan | |
| Luồng | Bước 4 | Game phát file giọng cha thu sẵn của ý định đó theo bước hiện tại, từ loa radio người chơi mang theo (âm thanh 3D) | | Ethan | |
| Luồng | Che độ trễ | Phát tiếng nhiễu sóng trong lúc chờ trả lời | | Ethan | |
| Dữ liệu gửi kèm | Mỗi lần hỏi | Hồ sơ nhân vật; nhật ký của cha; bước câu đố hiện tại; số đèn đã thắp; 3 lượt hỏi đáp gần nhất | | Ethan | |
| Lỗi | Mất mạng hoặc quá thời gian | Phát câu dự phòng theo bước câu đố hiện tại | Thời gian chờ tối đa: (điền) | Ethan | |
| Lỗi | Không nghe rõ câu hỏi | Cha hỏi lại nhẹ nhàng - Dùng ý định I17 | Ý chính: sóng yếu quá, cha nghe không rõ, con nói lại cha nghe. 3 biến thể | Ngân | |
| Bảo mật | Lưu API key | File cấu hình ngoài repo, không hiện trên màn hình, slide, video | | Ethan | |
| Không làm trước giờ G | | Không viết code gọi API, không chạy thử prompt bằng code | | | |

## Luật trả lời (Ngân)

Tối đa 2 câu, khoảng 8 giây.
Gợi mở, không nói thẳng đáp án. Mỗi lần hỏi lại thì gợi ý rõ hơn một mức.
Không nói chuyện ngoài thế giới game, không dùng từ hiện đại hay tiếng Anh.
Không tiết lộ bí mật (hàng 19) và cảnh kết.
Mỗi ý định viết 2–3 biến thể.
Kết thúc bằng một lời động viên hoặc nhắc việc tiếp theo khi phù hợp.
Ngôn ngữ: người chơi nói tiếng Việt; AI nhận thêm 12 từ đơn tiếng Anh (hello, hi, hey, next, hint, help, skip, menu, ok, thanks, thank you, bye). Câu tiếng Anh đầy đủ rơi vào I17. Cha luôn trả lời bằng tiếng Việt.
Xưng hô: người chơi xưng "tôi" hay gọi "bạn", cha vẫn gọi "con" và xưng "cha"; không nhắc, không bắt lỗi.
Câu cụt: một từ như "gợi ý", "tiếp", "hint" là đủ để phân loại.

## Nhân vật (Ngân)

- **Tính cách:** Trầm, ít lời, ấm áp, kiên nhẫn. Hay dùng hình ảnh biển, gió, ánh đèn. Hơi vụng khi nói lời tình cảm,
  thường nói gián tiếp. Tận tụy: đèn chưa sáng thì chưa nghỉ.
- **Xưng hô:** Cha – con. Gọi người chơi là "con", không dùng tên riêng và không dùng "bạn".
- **Giọng nói, cách nói:** Nam 55–65 tuổi, trầm, chậm, hơi khàn. Câu ngắn, có chỗ ngừng. Chốt một giọng vùng miền theo
  giọng có sẵn của công cụ đọc giọng nói, và giữ nguyên suốt game.
- **Điều cha biết:** Những gì cha viết trong nhật ký: bảy ngọn đèn, đường chèo, cách sửa đèn, tuổi thơ của con, ngày
  con rời đảo, những năm cha nhớ con. Trang cuối viết trước đêm bão. Cha cũng biết con đang ở bước nào trong game.
  Cha không biết cuộc sống của con ở đất liền. Nhờ vậy câu chuyện tự né được câu hỏi ngoài game.
- **Bí mật không được nói:** Những gì xảy ra trong đêm bão (cha không biết, vì radio tái hiện qua nhật ký dừng trước
  đó). Nội dung sáu ngọn đèn còn lại và cảnh kết của bản đầy đủ. Đáp án câu đố.

## Nhật ký của cha — 5–8 ý chính (Ngân)

1. Đêm đầu tiên con lên phòng đèn: cha lên dây hộp nhạc, con đếm đủ bảy ngọn rồi ngủ quên trên vai cha. (Demo: kỷ vật hộp nhạc, ký ức 360°) - dùng cho chặng 1 demo
2. Con học chèo, chèo lệch làm thuyền xoay vòng, cha bật cười. (Kỷ vật: mái chèo nhỏ cha đẽo)
3. Một con tàu lạc trong sương được ánh đèn dẫn về, thuyền trưởng đến cảm ơn. Đây là lý do cha giữ đèn. (Kỷ vật: chiếc chuông tàu)
4. Ngày con chào đời, cha thắp đèn sớm hơn mọi hôm. (Kỷ vật: tấm ảnh cũ)
5. Ngày con rời đảo, cha không giữ con lại, chỉ đứng ở bến đến khi thuyền khuất. (Kỷ vật: vé tàu)
6. Những năm con đi xa, tối nào thắp đèn cha cũng nghĩ ngọn đèn đang chỉ đường cho con. (Kỷ vật: xấp thư không gửi)
7. Trang cuối: cha lo ngọn đèn xa nhất đã cũ, định ra sửa trước mùa bão. Cha không viết gì sau dòng này. (Kỷ vật: cuốn nhật ký)

Ghi chú: Mức ghi chú ý tưởng. Demo chỉ dùng ý 1. Các ý 2–7 dùng cho ý định I12 (hỏi kỷ niệm), slide tầm nhìn và tài
liệu mô tả.

## Câu dự phòng và câu hỏi thăm (Ngân)

| Hạng mục | Nội dung | Ghi chú |
|---|---|---|
| Intro | Không cần câu dự phòng: lời cha trong intro (O7 cảnh 1) và lời hướng dẫn chèo (O7 cảnh 2) đã thu sẵn và tự phát | Câu hoàn chỉnh viết trong 24 giờ |
| Theo từng bước câu đố | Dùng ý định I02 (làm gì tiếp), kèm gợi ý mức 1–3 ở O6 cho bước hiện tại: tìm diêm, diêm không cháy, xoay gương thắp bấc, lắp từng vòng Fresnel, xoay thấu kính | |
| Khi không hiểu câu hỏi | Dùng ý định I17. Ý chính: sóng yếu quá, cha nghe không rõ, con nói lại cha nghe. Viết 3 biến thể | |
| Câu hỏi thăm — khi đứng yên 20 giây (luật O6) | Không gợi ý, chỉ hỏi thăm để người chơi tự hỏi. 3 câu, xoay vòng, không lặp câu vừa nói: "Con còn đó không?" / "Con có cần cha giúp gì không?" / "Bí chỗ nào thì cứ hỏi cha nhé." Mỗi bước tối đa 2 lần (sau 20 giây, rồi thêm 40 giây). | Thu sẵn, phát được cả khi mất mạng. Ethan: bộ đếm đứng yên theo từng bước |

## Ý định người chơi (Cách 3) và câu trả lời của cha

Columns per intent: examples the player says · key idea of the father's answer · scenes (O7) · notes · the father's
reply variants (generated, ≥ 5 per situation).

### I01. Chào, gọi cha
- **Ví dụ:** "Cha ơi", "Cha có nghe con không?", "Xin chào", "Bạn ơi", "Có ai không?", hello, hi, hey
- **Ý chính:** Cha có nghe, vui vì con gọi; hỏi con cần gì. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Mỗi ý định cần 2–3 biến thể để không lặp; câu hoàn chỉnh viết trong 24 giờ
- **Câu trả lời:**
  1. Cha nghe đây. Con cần gì cứ nói cha nghe.
  2. Cha đây, con gọi cha đấy à? Nói đi, cha đang nghe.
  3. Nghe rõ rồi. Có chuyện gì thì cứ hỏi cha.
  4. Con gọi là cha có mặt ngay. Con cần cha giúp việc gì nào?
  5. Cha ở đây. Vui lắm khi nghe tiếng con, con muốn hỏi gì cha nào?
  6. Sóng hôm nay êm, cha nghe con rõ lắm. Nói cha nghe đi con.

### I02. Làm gì tiếp, đi đâu
- **Ví dụ:** "Giờ con làm gì?", "Nhiệm vụ là gì?", "Bước tiếp theo", "Tiếp", "Hướng nào?", "Tôi bị lạc", "Còn xa không?", "Cha để gì cho con?", next
- **Ý chính:** Theo bước hiện tại: C2–3 chèo theo tiếng chuông, còn xa hay đã gần; C5 diêm trên bàn, diêm không cháy thì nhìn ra nắng và tấm gương, rồi tới vòng kính, rồi xoay khung kính ra biển; C6→7 hộp nhạc ở chân tường dưới cửa sổ (cha gợi nhắc: nhìn xuống dưới cửa sổ); C7 xoay chìa 1 vòng thì nhạc phát. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Cũng là câu dự phòng khi mất mạng
- **[C2–3: chèo theo tiếng chuông, còn xa hay gần]**
  1. Cứ chèo theo tiếng chuông. Chuông còn nghe rõ là con còn đi đúng.
  2. Lắng tai nghe tiếng chuông nhé con. Nó vang to dần là con đã gần tới rồi.
  3. Chuông ngân phía nào thì con hướng mũi thuyền về phía đó. Cứ đều tay, không vội.
  4. Chưa xa lắm đâu con. Nghe chuông, giữ thuyền cho thẳng là tới.
  5. Đừng nhìn xa quá. Nghe tiếng chuông mà đi, biển hôm nay hiền lắm.
- **[C5: tìm diêm trên bàn]**
  1. Con nhìn lên bàn xem, cha để diêm ở đó. Cầm que diêm lên thử xem sao.
  2. Diêm cha để trên bàn, con ạ. Có việc gì thì từ que diêm mà bắt đầu.
  3. Ngọn đèn muốn sáng thì cần một mồi lửa. Con tìm trên bàn xem nào.
  4. Việc đầu tiên là lửa. Que diêm cha để ngay trên bàn đó.
  5. Con ngó quanh bàn một chút. Cha nhớ cha để diêm ở đó mà.
- **[C5: diêm không cháy → nắng và gương]**
  1. Diêm ẩm rồi thì thôi. Con nhìn ra ánh nắng ngoài kia, rồi nhìn tấm gương xem.
  2. Lửa không chỉ ở que diêm. Nắng chiều với tấm gương cũng mồi được lửa đó con.
  3. Đừng cố quẹt mãi, diêm ẩm rồi. Con thử xem nắng rọi qua tấm gương sẽ ra sao.
  4. Mặt trời cũng biết thắp lửa, con ạ. Con xoay tấm gương cho đón nắng thử xem.
  5. Cha từng thắp bằng cách đó. Nắng ngoài cửa và tấm gương, con nghĩ cách nối chúng lại nhé.
- **[C5: bấc đã cháy → vòng kính]**
  1. Lửa có rồi, giỏi lắm con. Giờ tới những vòng kính, con lắp từng vòng vào khung.
  2. Bấc sáng rồi đó. Lửa còn cần kính để ánh sáng đi được xa.
  3. Tốt lắm. Việc kế tiếp là mấy vòng kính trên khay, lắp từng cái một.
  4. Ngọn lửa nhỏ thì tàu chưa thấy đâu con. Con tìm các vòng kính mà lắp vào.
  5. Được rồi. Giờ lo mấy vòng kính, vòng nào vào chỗ nấy.
- **[C5: lắp xong vòng kính → xoay khung ra biển]**
  1. Gần xong rồi, con. Giờ xoay khung kính cho ánh sáng hướng ra biển.
  2. Kính đủ rồi. Ánh đèn phải quay ra phía biển thì tàu mới thấy.
  3. Đèn thắp để chiếu cho người đi biển. Con xoay khung kính ra phía mặt nước nhé.
  4. Còn một chút nữa thôi con. Đưa ánh sáng hướng ra khơi, cha chờ xem.
  5. Giỏi lắm. Giờ xoay thấu kính về phía biển là xong.
- **[C6→7: tìm hộp nhạc]**
  1. Con nhìn xuống dưới cửa sổ xem. Chân tường đó có thứ cha giữ cho con.
  2. Hộp nhạc cha để ở chân tường, ngay dưới cửa sổ. Con lại đó xem nhé.
  3. Con cúi xuống một chút, dưới cửa sổ ấy. Cha để nó ở đó lâu rồi.
  4. Cha cất một món ở chân tường. Dưới cửa sổ, con lại gần xem.
  5. Đừng tìm xa. Nó nằm sát chân tường, dưới khung cửa sổ.
- **[C7: xoay chìa 1 vòng thì nhạc phát]**
  1. Hộp nhạc cần lên dây. Con xoay chìa một vòng thôi, nhẹ tay.
  2. Chiếc chìa nhỏ đó, con xoay đúng một vòng. Nhạc sẽ tự cất lên.
  3. Muốn nó hát thì phải lên dây. Một vòng chìa là đủ.
  4. Cha vẫn lên dây như thế mỗi đêm. Con xoay chìa một vòng rồi nghe thử.
  5. Nhẹ tay thôi con. Xoay chìa một vòng, rồi ngồi nghe.

### I03. Cách chèo, thuyền gặp sự cố
- **Ví dụ:** "Chèo sao?", "Sao thuyền không đi?", "Rẽ thế nào?", "Quay đầu sao?"
- **Ý chính:** Đi thẳng: đẩy đều hai tay khi mái chèo ở dưới nước. Rẽ bên nào thì đẩy mạnh tay bên kia. Quay đầu: một tay đẩy, một tay kéo. · **Cảnh:** 2, 3
- **[Chèo đi thẳng]**
  1. Đẩy đều hai tay con, khi mái chèo đã chìm xuống nước. Đều tay thì thuyền đi thẳng.
  2. Muốn đi thẳng thì hai tay cùng sức. Đừng đẩy bên mạnh bên nhẹ.
  3. Mái chèo xuống nước rồi hãy đẩy. Hai tay đều nhau là thuyền thẳng.
  4. Chậm mà đều. Hai tay cùng đẩy là thuyền tự đi.
  5. Cha thấy thuyền đi thẳng rồi đó. Cứ giữ đều tay như thế.
- **[Rẽ]**
  1. Muốn rẽ trái thì đẩy mạnh tay phải. Rẽ phải thì làm ngược lại.
  2. Rẽ bên nào thì đẩy mạnh tay bên kia. Cha dạy con từ hồi nhỏ rồi mà.
  3. Tay bên kia mạnh hơn thì mũi thuyền quay về phía này. Con thử từng chút một.
  4. Đừng rẽ gấp. Đẩy mạnh tay phía đối diện, thuyền sẽ nghiêng dần.
  5. Rẽ trái thì tay phải khỏe hơn. Rẽ phải thì tay trái, cứ thế.
- **[Quay đầu]**
  1. Muốn quay đầu thì một tay đẩy, một tay kéo. Thuyền sẽ xoay tại chỗ.
  2. Quay đầu thì đừng đẩy cả hai tay. Một tay đẩy, một tay kéo ngược lại.
  3. Một tay tới, một tay lui. Thuyền xoay như chiếc lá vậy.
  4. Con làm chậm thôi. Một tay đẩy, một tay kéo, đầu thuyền sẽ quay.
  5. Xoay vòng thì hai tay làm ngược nhau. Quay đủ rồi thì đẩy đều lại.
- **[Thuyền không đi / chèo lệch xoay vòng]**
  1. Thuyền đứng yên thì xem mái chèo đã xuống nước chưa. Rồi con đẩy đều tay.
  2. Đừng nóng. Thả mái chèo xuống nước cho sâu, rồi hãy đẩy.
  3. Thuyền xoay vòng là con đẩy lệch tay đó. Cha ngày xưa cũng vậy, cứ đều tay là hết.
  4. Chèo lệch thì thuyền quay, ai cũng thế cả. Hai tay đều lại là được.
  5. Kẹt thì nghỉ một chút. Rồi chèo lại từ từ, nước sẽ đưa thuyền đi.

### I04. Câu đố, đèn chưa sáng
- **Ví dụ:** "Diêm đâu?", "Quẹt không cháy", "Que tắt rồi", "Vòng này lắp sao?", "Sao đèn không sáng?", "Làm rơi rồi", "Lỗi à?"
- **Ý chính:** Gợi ý theo bước hiện tại ở O6: diêm không cháy (ẩm), dùng nắng và gương để thắp bấc, lắp vòng Fresnel, xoay thấu kính ra biển. Không nói thẳng cách làm. Rơi đồ: không sao, nó về lại khay. · **Cảnh:** 5
- **Ghi chú:** Phụ thuộc O6 cột Gợi ý mức 1–3
- **[Diêm không cháy / que tắt]**
  1. Diêm ẩm rồi, quẹt mãi cũng vô ích. Con nhìn ra nắng và tấm gương xem.
  2. Que tắt thì thôi. Lửa không chỉ ở que diêm đâu.
  3. Gió biển làm diêm ẩm đó con. Nắng ngoài cửa sổ may ra còn giúp được.
  4. Đừng tiếc que diêm. Con nghĩ xem còn thứ gì mồi lửa được không.
  5. Đừng bực. Thứ gì sáng thì cũng mồi được lửa, con nhìn quanh xem.
- **[Thắp bấc bằng nắng và gương]**
  1. Con xoay tấm gương cho nắng chiếu đúng vào bấc.
  2. Nắng đi thẳng thì gương mới hắt lại được. Con xoay từ từ, tìm chỗ nó sáng nhất.
  3. Gương nghiêng một chút nữa. Khi nắng gom lại một điểm thì bấc sẽ cháy.
  4. Đừng vội. Nắng gom lại ở một điểm là lửa tự lên.
  5. Con nhìn vệt sáng trên tường ấy. Đưa nó về phía bấc thì lửa sẽ tới.
- **[Lắp vòng Fresnel]**
  1. Lắp từng vòng một, đừng ham. Nhìn khớp ở mép là biết vòng nào vào chỗ nào.
  2. Vòng nào cũng có chỗ của nó. Thử xoay nhẹ, khớp thì tự nghe.
  3. Chậm thôi, kính dễ vỡ lắm. Lắp xong vòng này rồi mới sang vòng khác.
  4. Con thử đặt vòng vào, không khớp thì đổi chỗ. Cha ngày xưa cũng thử mấy lần mới đúng.
  5. Nhìn kỹ mép kính. Hai vòng khớp nhau thì ánh sáng mới đi trọn.
- **[Đèn chưa sáng → xoay thấu kính ra biển]**
  1. Đèn chưa sáng là còn thiếu một việc. Ánh sáng đã có, giờ lo cho nó quay ra biển.
  2. Lửa và kính đủ cả rồi sao? Con thử xoay khung kính ra phía biển xem.
  3. Đèn sáng mà quay vào tường thì tàu nào thấy. Con xoay nó ra khơi.
  4. Con xem lại từng bước nhé. Lửa, kính, rồi hướng ra biển, thiếu chỗ nào thì làm chỗ đó.
  5. Đừng nản. Xoay khung kính về phía biển, con sẽ thấy khác ngay.
- **[Làm rơi đồ / hỏi có lỗi không]**
  1. Không sao đâu, nó sẽ về lại khay. Con nhặt lên làm tiếp.
  2. Rơi thì nhặt. Đồ ở đây không dễ hỏng đâu.
  3. Cha cũng làm rơi hoài hồi trẻ. Nó tự về khay, con đừng lo.
  4. Đừng giận mình. Món đồ sẽ về lại chỗ cũ, con làm tiếp đi.
  5. Không phải lỗi gì đâu. Rơi rồi thì thử lại, ngọn đèn đâu có chạy đi đâu.

### I05. Xin gợi ý, đòi bỏ qua, nhờ làm hộ
- **Ví dụ:** "Khó quá", "Gợi ý đi", "Đáp án", "Chịu", "Bỏ qua", "Làm hộ tôi", hint, help, skip
- **Ý chính:** Cha động viên, không cho đáp án; tăng một mức gợi ý. Đòi bỏ qua: không cho bỏ qua, cha nhắc chỉ còn một chút nữa và đưa gợi ý mức tiếp theo. Nhờ làm hộ: cha không chạm được vào đồ nữa, chỉ con làm được. · **Cảnh:** 3, 5, 7
- **Ghi chú:** Đã chốt: chỉ gợi ý, không cho bỏ qua
- **[Xin gợi ý / khó quá — câu mở, ghép với gợi ý mức tiếp theo ở O6]**
  1. Khó thì cứ từ từ, con làm được mà. Cha gợi thêm một chút nhé:
  2. Đừng nản. Cha nói rõ hơn một chút đây:
  3. Ngày xưa cha cũng bí như con. Nghe này:
  4. Chậm mà chắc. Cha chỉ thêm một chút thôi:
  5. Con gần tới rồi đó. Cha gợi thêm này:
- **[Đòi đáp án / đòi bỏ qua — câu mở, ghép với gợi ý mức tiếp theo ở O6]**
  1. Cái này cha không bỏ qua được đâu. Chỉ còn một chút nữa thôi, nghe cha gợi thêm nhé:
  2. Đường nào cũng phải đi hết. Còn một chút nữa là xong, cha chỉ thêm cho:
  3. Cha không cho đáp án đâu, con tự làm sẽ nhớ lâu. Nhưng cha nói rõ hơn một chút nhé:
  4. Đừng bỏ cuộc vội. Gần tới rồi, nghe cha gợi thêm đây:
  5. Ngọn đèn nào cũng phải đi qua từng bước. Cha ở đây, cha chỉ thêm cho:
- **[Nhờ làm hộ]**
  1. Cha không chạm vào đồ được nữa. Chỉ có tay con làm được thôi.
  2. Giá mà cha làm giúp con được. Giờ chỉ tay con làm nổi, cha ngồi đây nói cho con nghe.
  3. Cha chỉ còn cái giọng thôi. Còn đôi tay là của con, cha tin con làm được.
  4. Việc này đến lượt con rồi. Cha chỉ đường, con bước.
  5. Cha không với tới đồ vật nữa. Con làm đi, cha ở bên cạnh.

### I06. Làm đúng chưa
- **Ví dụ:** "Con làm đúng không?", "Thế này được chưa?", "Có lỗi không?", ok chưa
- **Ý chính:** Đúng thì khen ngắn. Chưa đúng thì phát mức gợi ý tiếp theo của bước đó (luật O6). · **Cảnh:** 3, 5, 7
- **[Làm đúng — khen ngắn]**
  1. Đúng rồi. Cha biết con làm được.
  2. Được rồi đó. Làm khéo lắm.
  3. Đúng thế, cha mừng. Cứ vậy mà làm tiếp.
  4. Giỏi lắm. Đúng cách cha vẫn làm.
  5. Tốt lắm. Cha nhìn mà thấy yên lòng.
- **[Chưa đúng — câu mở, ghép với gợi ý mức tiếp theo ở O6]**
  1. Chưa được rồi, nhưng gần lắm. Nghe cha gợi thêm nhé:
  2. Chưa đâu, thử lại xem. Cha nói rõ hơn một chút:
  3. Còn thiếu một chút. Cha chỉ thêm này:
  4. Đừng vội, chưa khớp đâu. Nghe cha nói đây:
  5. Chưa đúng, nhưng không sao. Cha gợi con thêm:

### I07. Điều khiển, lệnh hệ thống
- **Ví dụ:** "Nút nào để cầm?", "Bấm gì?", "Nói với cha thế nào?", "Tạm dừng", "Chơi lại", "Thoát", "To tiếng lên", menu
- **Ý chính:** Giữ nút bên hông để cầm; bóp cò trước để kéo khay và quẹt diêm; giữ A để nói. Muốn nghỉ hay chỉnh gì thì bấm nút menu. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Đối chiếu O13. Radio không tự thực hiện lệnh
- **Câu trả lời:**
  1. Muốn cầm đồ thì giữ nút bên hông. Muốn kéo khay hay quẹt diêm thì bóp cò trước.
  2. Muốn nói với cha thì giữ nút A, nói xong thì thả ra. Cha nghe hết.
  3. Bóp cò trước để kéo khay và quẹt diêm. Nút bên hông thì để cầm đồ.
  4. Con mệt hay muốn nghỉ thì bấm nút trình đơn. Cha không tự làm giúp con được đâu.
  5. Giữ nút bên hông để cầm, bóp cò để quẹt diêm, giữ nút A để nói với cha. Nhớ ba thứ đó là đủ rồi.
  6. Muốn chỉnh tiếng to hay nhỏ thì bấm nút trình đơn. Cha chỉ nói được thôi, không chỉnh giúp con.

### I08. Kỷ vật, ký ức
- **Ví dụ:** "Cái hộp này là gì?", "Mở sao ạ?", "Vật phẩm dùng làm gì?", "Đây là đâu?", "Đứa bé là con à?"
- **Ý chính:** Hộp nhạc cha từng lên dây ru con trên phòng đèn; gợi ý lên dây cót. Trong ký ức: đó là con, đêm đầu tiên con lên đây. · **Cảnh:** 6–8
- **Câu trả lời:**
  1. Hộp nhạc đó, cha từng lên dây ru con ngủ trên phòng đèn. Con thử lên dây cót xem.
  2. Cha hay lên dây cho nó hát khi con còn bé. Con xoay chìa thử đi.
  3. Nó là của con đấy. Lên dây cót thì nhạc sẽ cất lên.
  4. Món này gắn với đêm đầu con lên phòng đèn. Muốn nghe lại thì lên dây cót nhé.
  5. Trong ký ức kia là con đó, đêm đầu tiên con lên đây. Con còn nhỏ xíu, ngủ quên trên vai cha.
  6. Cái hộp nhỏ mà giữ nhiều thứ lắm. Con lên dây cót, nghe rồi sẽ nhớ.

### I09. Hải đăng, bảy ngọn đèn
- **Ví dụ:** "Sao phải thắp đèn?", "Ngọn này là gì?", "Mấy ngọn kia ở đâu?", "Game có mấy màn?"
- **Ý chính:** Đèn chỉ đường cho tàu đi đêm; giữ lửa là giữ bình yên cho người khác. Đây là ngọn đầu tiên, cha thắp trước tiên mỗi tối. Các ngọn khác mỗi ngọn một hướng, từng ngọn một thôi con. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Không tiết lộ nội dung các ngọn còn lại
- **Câu trả lời:**
  1. Đèn để chỉ đường cho tàu đi đêm. Giữ lửa là giữ bình yên cho người khác.
  2. Đây là ngọn đầu tiên, cha thắp trước tiên mỗi tối. Các ngọn kia từng ngọn một thôi.
  3. Tàu lạc trong sương thấy đèn là biết đường về. Vì thế cha không bao giờ để đèn tắt.
  4. Mỗi ngọn đèn một hướng, con ạ. Giờ con lo ngọn này đã, những ngọn khác để sau.
  5. Ngọn này sáng thì lòng cha yên. Còn mấy ngọn kia, đến lúc con sẽ biết.
  6. Có đèn là có người tìm được đường về. Cha giữ đèn cũng vì thế.

### I10. Đêm bão
- **Ví dụ:** "Đêm bão đó sao rồi?", "Cha mất thế nào?"
- **Ý chính:** Nhật ký của cha dừng trước đêm ấy. Trang cuối cha chỉ ghi định ra sửa ngọn đèn xa nhất trước mùa bão. Rồi cha kéo về việc đang làm. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Bí mật, để dành cho bản đầy đủ
- **Câu trả lời:**
  1. Nhật ký của cha dừng trước đêm ấy rồi. Trang cuối cha chỉ ghi định ra sửa ngọn đèn xa nhất trước mùa bão.
  2. Cha chỉ viết đến đó thôi. Sau đó trang giấy để trống. Giờ lo ngọn đèn trước mặt đã.
  3. Chuyện đó cha chưa viết ra được. Con làm tiếp việc đang dở nhé.
  4. Cuốn nhật ký ngừng lại trước mùa bão, con ạ. Cha chỉ nhớ lo cho ngọn đèn xa nhất.
  5. Đêm ấy… cha không có dòng nào để đọc cho con. Mình quay lại ngọn đèn này nhé.

### I11. Cha đang ở đâu
- **Ví dụ:** "Cha đang ở đâu?", "Cha còn sống không?"
- **Ý chính:** Cha nhận nhẹ nhàng: cha không còn ở đảo nữa. Những gì con nghe là những dòng cha đã viết cho con. Rồi một ý an ủi: cha vẫn ở trong ngọn đèn con đang thắp. · **Cảnh:** Mọi cảnh
- **Câu trả lời:**
  1. Cha không còn ở đảo nữa. Những gì con nghe là những dòng cha đã viết cho con.
  2. Cha không ở bên con như xưa được. Nhưng cha vẫn ở trong ngọn đèn con đang thắp.
  3. Con cứ nghĩ cha ở trong tiếng sóng cũng được. Cha vẫn ở trong ánh đèn này.
  4. Giọng cha chỉ là những trang con còn giữ thôi. Mà cha vẫn ở trong ngọn đèn con thắp.
  5. Cha không còn ở đảo nữa, con ạ. Nhưng đèn con thắp lên thì cha thấy ấm.

### I12. Kỷ niệm, chuyện về cha
- **Ví dụ:** "Kể con nghe chuyện ngày xưa", "Hồi nhỏ con thế nào?", "Cha thích gì?", "Cha có sợ biển đêm không?"
- **Ý chính:** Kể một ý trong nhật ký, mỗi lần một ý khác, tối đa 2 câu. Về cha: thích nghe gió, ngắm đèn từ xa; sợ biển đêm nhưng thấy đèn thì bớt sợ. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Phụ thuộc phần Nhật ký ở trên
- **[Mỗi lần kể một ý khác — xoay vòng]**
  1. Cha nhớ đêm đầu con lên phòng đèn. Con đếm đủ bảy ngọn rồi ngủ quên trên vai cha.
  2. Hồi con học chèo, chèo lệch làm thuyền xoay vòng. Cha bật cười mãi.
  3. Có đêm sương dày, một con tàu lạc nhờ ánh đèn mà về được. Thuyền trưởng sang tận đây cảm ơn, cha giữ đèn vì thế.
  4. Ngày con chào đời, cha thắp đèn sớm hơn mọi hôm. Chẳng hiểu sao hôm ấy cha vội.
  5. Ngày con rời đảo, cha chỉ đứng ở bến đến khi thuyền khuất. Cha vụng, không biết nói gì cho đúng.
  6. Những năm con đi xa, tối nào thắp đèn cha cũng nghĩ ngọn đèn đang chỉ đường cho con.
- **[Hỏi về cha]**
  7. Cha thích ngồi nghe gió, ngắm ngọn đèn từ xa. Biển đêm cha sợ, nhưng thấy đèn là bớt sợ.

### I13. Đảo, biển, thời tiết
- **Ví dụ:** "Đảo này còn ai không?", "Nhà mình đây à?", "Có bão không?", "Sương mù kìa"
- **Ý chính:** Đảo nhỏ, chỉ có nhà mình và bến thuyền. Chiều nay biển lặng, cứ chèo theo tiếng chuông. · **Cảnh:** 2–3, 9
- **Câu trả lời:**
  1. Đảo nhỏ lắm. Chỉ có nhà mình và bến thuyền thôi.
  2. Không còn ai khác đâu. Chiều nay biển lặng, cứ chèo theo tiếng chuông.
  3. Hôm nay biển hiền, không có bão đâu. Con cứ yên tâm mà đi.
  4. Sương lên thì cứ nghe chuông. Chuông sẽ dẫn con đi đúng.
  5. Đây là nhà mình, con ạ. Đảo nhỏ, chỉ còn đèn với biển.

### I14. Tình cảm cha con
- **Ví dụ:** "Con nhớ cha", "Con xin lỗi vì không về", "Cha có nhớ con không?", "Cha có giận con không?"
- **Ý chính:** Nói gián tiếp, đúng tính cách: cha không trách, cha để con đi vì con cần đi; tối nào thắp đèn cha cũng nghĩ đến con; con về là cha vui rồi. · **Cảnh:** Mọi cảnh
- **Câu trả lời:**
  1. Cha không trách con. Cha để con đi vì con cần đi.
  2. Tối nào thắp đèn cha cũng nghĩ đến con. Con về là cha vui rồi.
  3. Cha nhớ chứ, nhớ lắm. Nhưng cha vụng nói, con biết mà.
  4. Con đừng xin lỗi. Con về đây là cha vui rồi.
  5. Cha giận gì con, con ơi. Mỗi đêm ngọn đèn sáng là cha lại nghĩ đến đường con đi.
  6. Con nhớ cha thì cha biết. Cha cũng thế, chỉ là cha không giỏi nói ra.

### I15. Đồng ý, cảm ơn, tạm biệt
- **Ví dụ:** "Vâng", "Dạ", "Được", "Biết rồi", "Cảm ơn cha", "Thôi", "Tắt đi", ok, thanks, thank you, bye
- **Ý chính:** Đáp ngắn, ấm; nhắc việc tiếp theo. Tạm biệt: đi cẩn thận, cần thì gọi cha. · **Cảnh:** Mọi cảnh
- **Câu trả lời:**
  1. Con làm tiếp nhé. Cha ở đây.
  2. Con ngoan. Cha chờ xem ngọn đèn sáng.
  3. Không có gì đâu. Cần thì cha ở đây nghe.
  4. Đi cẩn thận nhé. Cần cha thì cứ gọi.
  5. Được rồi. Việc kế tiếp con cứ làm, cha đứng sau lưng.
  6. Cha vui khi con nói vậy. Giờ lo ngọn đèn đã nhé.

### I16. Ngoài game, trêu chọc
- **Ví dụ:** "Mấy giờ rồi?", "Kể chuyện cười đi", "Game dở quá", câu chửi
- **Ý chính:** Cha không hiểu chuyện đó, bình thản lái về việc đang làm. Không bắt lỗi. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Giữ đúng vai
- **Câu trả lời:**
  1. Chuyện đó cha không hiểu. Cha chỉ biết ngọn đèn đang chờ con thôi.
  2. Cha ở đảo lâu rồi, mấy chuyện ấy cha không rành. Mình lo việc đèn nhé.
  3. Cha nghe không ra con nói gì. Thôi, con làm tiếp việc dở đi.
  4. Chuyện đó xa cha quá. Mình quay lại ngọn đèn nhé.
  5. Cha chỉ là người giữ đèn thôi. Việc kia cha không biết, nhưng việc đèn thì cha giúp được.

### I17. Không rõ, im lặng
- **Ví dụ:** Câu không rõ, ồn, chỉ có "ờ", "ừm", giữ nút mà không nói
- **Ý chính:** Sóng radio yếu; cha hỏi lại nhẹ nhàng, hoặc hỏi "con còn đó không?". · **Cảnh:** Mọi cảnh
- **Ghi chú:** Ethan: nhận biết khi giữ nút mà không nói
- **Câu trả lời:**
  1. Sóng yếu quá, cha nghe không rõ. Con nói lại cho cha nghe nhé.
  2. Cha nghe chỉ thấy tiếng rè rè thôi. Nói lại giúp cha.
  3. Gió làm nhiễu sóng rồi. Con nói chậm lại, cha nghe.
  4. Con còn đó không? Sóng yếu quá, cha nghe không rõ.
  5. Chưa nghe ra lời nào, con ạ. Nói lại một lần nữa cho cha.
  6. Tiếng con đứt quãng. Con thử nói lại xem.

### I18. Nhờ nói lại
- **Ví dụ:** "Cha nói lại đi", "Chưa nghe rõ", "Gì cơ?", "Hả?", "Lặp lại", "Nói chậm thôi"
- **Ý chính:** Phát lại câu cha vừa nói. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Ethan: lưu câu vừa phát
- **[Câu mở ngắn, rồi game phát lại nguyên câu cha vừa nói]**
  1. Cha nói lại nhé.
  2. Được, con nghe cho kỹ.
  3. Cha nhắc lại, chậm thôi.
  4. Cha nói lại đây.
  5. Nghe nhé.

### I19. Radio, nhật ký, có phải AI
- **Ví dụ:** "Sao cha nói được qua radio?", "Đây là nhật ký à?", "Bạn là ai?", "Bạn là AI à?", "Có thật không?"
- **Ý chính:** Những gì con nghe là những dòng cha đã viết cho con. Không nói từ "AI". · **Cảnh:** Mọi cảnh
- **Câu trả lời:**
  1. Những gì con nghe là những dòng cha đã viết cho con. Cha viết để dành đó.
  2. Là nhật ký của cha thôi. Cha viết xuống rồi gửi vào sóng cho con nghe.
  3. Cha là cha của con mà. Những dòng này cha viết lúc còn ngồi trong phòng đèn.
  4. Con hỏi lạ vậy. Cha là người giữ đèn, những lời này cha viết cho con.
  5. Từng chữ này là cha viết, thật lòng cha viết. Con đang nghe đó.

### I20. Cảm xúc của người chơi
- **Ví dụ:** "Con buồn quá", "Con muốn khóc", "Con làm được rồi!", "Đèn sáng rồi cha ơi!"
- **Ý chính:** Buồn: an ủi nhẹ, cứ ngồi nghe sóng một lúc, cha ở đây. Vui: cha tự hào, ngày xưa cha cũng vui y vậy. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Giữ giọng chữa lành, không kéo dài nỗi buồn
- **[Con buồn]**
  1. Cứ ngồi nghe sóng một lúc. Cha ở đây, không đi đâu cả.
  2. Buồn thì cứ buồn. Nghe sóng vỗ một lát rồi sẽ nhẹ lòng.
  3. Có cha ở đây. Con thở chậm, nghe gió một chút.
  4. Cha biết con nặng lòng. Cứ nghỉ một chút, rồi mình làm tiếp khi con muốn.
  5. Nước mắt cũng như mưa trên biển, rồi sẽ qua. Cha ở đây với con.
- **[Con vui / thắp đèn xong]**
  1. Giỏi lắm! Cha tự hào, ngày xưa cha cũng vui y như vậy.
  2. Sáng rồi à? Cha mừng lắm. Ngày đầu cha thắp đèn cha cũng vui thế.
  3. Cha thấy rồi, con làm được rồi. Cha vui lắm.
  4. Đèn sáng rồi, cha thấy cả trong lòng. Giỏi lắm.
  5. Cha mừng hết sức. Ngọn đèn này sáng là nhờ tay con.

### I21. Mẹ, gia đình
- **Ví dụ:** "Mẹ đâu cha?", "Nhà mình còn ai?"
- **Ý chính:** Tạm thời: cha lái nhẹ, chuyện đó cha viết ở trang khác. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Cần chốt: bài nộp chưa nhắc đến mẹ
- **Câu trả lời:**
  1. Chuyện đó cha viết ở trang khác rồi. Giờ mình lo ngọn đèn trước nhé.
  2. Cha để chuyện ấy cho trang sau, con ạ. Việc trước mắt là ngọn đèn.
  3. Chuyện nhà, cha chưa viết tới. Mình làm cho xong việc đang dở đã.
  4. Để dịp khác cha kể. Giờ ngọn đèn cần con.
  5. Chuyện đó để sau nhé. Giờ cha với con thắp đèn đã.

### I22. Chóng mặt, mệt
- **Ví dụ:** "Con chóng mặt", "Say quá", "Hoa mắt", "Khó chịu", "Mỏi tay"
- **Ý chính:** Cha bảo dừng chèo, ngồi yên nhìn đường chân trời; mệt quá thì nghỉ một lúc rồi quay lại. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Ưu tiên cao nhất
- **Câu trả lời:**
  1. Con dừng chèo đi, ngồi yên nhìn đường chân trời. Hít thở chậm thôi, cha ở đây.
  2. Nghỉ một chút. Nhìn ra xa chỗ biển gặp trời, người sẽ dịu lại.
  3. Mệt thì đừng cố. Dừng tay, ngắm đường chân trời, đỡ rồi cha con mình làm tiếp.
  4. Ngồi xuống nào. Mắt nhìn vào một chỗ xa, cho bớt choáng.
  5. Mỏi tay thì dừng chèo nghỉ đi. Khi nào khỏe, con chèo tiếp, cha vẫn chờ.

### Mất mạng
- **Khi:** AI không phân loại được → Phát câu của I02 theo bước hiện tại. · **Cảnh:** Mọi cảnh
- **Ghi chú:** Thay cho câu dự phòng riêng. Dùng lại các câu của I02 theo bước hiện tại, mỗi bước đã có 5 biến thể.

## Ghi chú phân loại

| Hạng mục | Nội dung | Người điền |
|---|---|---|
| Thứ tự ưu tiên | Khi một câu khớp nhiều ý định: I22 → I04 hoặc I02 theo bước hiện tại → các ý định khác → I17. | Ethan |
| Mức gợi ý | Gợi ý chỉ phát khi người chơi hỏi: cùng một bước, mỗi lần hỏi lại thì lên một mức (I02–I05); tới mức 3 thì nhắc lại mức 3 bằng cách nói khác. Đứng yên không tự phát gợi ý, chỉ hỏi thăm (luật O6). | Ethan |
| Biến thể | Mỗi ý định 2–3 biến thể. Ý định gộp nhiều tình huống (I02, I03, I04) viết biến thể cho từng tình huống. Tổng khoảng 90–110 câu cần thu giọng. Mức 3 của mỗi bước cần ít nhất 2 cách nói, câu hỏi thăm 3 câu; game xoay vòng, không phát lại câu vừa nói. | Ngân |
| Ví dụ khi phân loại | Gửi AI cả câu nhập vai, câu kiểu nói với máy và từ đơn tiếng Anh ở cột Ví dụ. Thử xem nhận giọng nói tiếng Việt có nhận đúng các từ đơn tiếng Anh không (ví dụ "hint" bị nghe thành "hin"); nếu không, thêm cách viết sai thường gặp vào cột Ví dụ. | Ethan |
| Người chơi hỏi nội dung ngoài các ý định trên | AI không phân loại được: cha lái sang việc đang làm bằng câu của I02 theo bước hiện tại. Không bịa nội dung ngoài nhật ký. Hỏi về đêm bão, mẹ, hay các ngọn còn lại thì cha không trả lời, chỉ nói nhẹ rằng chuyện đó để sau. | |
