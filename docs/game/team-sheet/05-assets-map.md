# Assets, sounds, map and 2D design (tabs "O8 Asset & âm thanh", "O9 Bản đồ & phác thảo")

Verbatim from the team sheet, snapshot 2026-12-12 (see `README.md`). The project's own asset register (what is
actually imported, licences, budgets) is `../13-assets-list.md`; the 360° video plan is `../15-video-360.md`.

## O8 Asset & âm thanh

### A. Model 3D, môi trường và video 360

In the sheet, orange rows of the 360° video part = models the team must build itself (see Ghi chú).

| Loại | Tên | Cảnh (O7) | Tình trạng | Link nguồn | Giấy phép | Thông số | Ai lo | Ghi chú |
|---|---|---|---|---|---|---|---|---|
| 3D – container | Thuyền gỗ | 1–4 | Done lần 1; Sửa Done lần 2 | Tự gen model. File RowBoat_Quest3.zip <https://drive.google.com/drive/folders/1sKOTGT-08KOm2pN6vlaXOPeuFsM9Cz9r?usp=sharing> File mới: RowBoatEdit1_Quest3.zip | | | Rose | Cố định |
| 3D | Đèn dầu gỗ — 2 instance | 2, 3, 4 | Done | File OilLantern_Quest3.zip | | Chưa đo tam giác | Rose | Cố định |
| 3D – tương tác | Mái chèo — 2 instance (trái, phải) | 2–3 | Done | Chung file RowBoatEdit1_Quest3.zip | | | Rose | Cố định (gắn chốt trên thuyền) |
| 3D – tương tác | Radio cũ | 1–9 (tái dùng; tương tác từ cảnh 2) | Done | File Radio_Quest3.zip | | | Rose | Mang theo (từ cảnh 2) |
| 3D – container | Phòng đèn | 4–8 | Done; Sửa tách model lẻ | File LampRoom_Quest3.zip | | | Rose | Cố định |
| 3D – tương tác | Hộp diêm | 5 | Done | File Matchbox_Quest3.zip | | | Rose | Mang theo |
| 3D – tương tác | Que diêm — số lượng chưa chốt | 5 | Done | File Matchstick_Quest3.zip | | | Rose | Mang theo |
| 3D – tương tác | Gương xoay | 5 | Done | File Mirror_Quest3.zip | | | Rose | Cố định |
| 3D – tương tác | Khung thấu kính | 5–6 | | | | | Rose | Cố định |
| 3D – tương tác | Vòng Fresnel — 3 instance (vòng 1,2,3) | 5 | Done | File FresnelLens_Quest3.zip | | | Rose | Mang theo |
| 3D – tương tác | Sổ tay người gác đèn | 5 | | | | | Rose | Mang theo |
| 3D – tương tác | Hộp nhạc | 6→7, 7 | Done | File MusicBox_Quest3.zip | | | Rose | Mang theo |
| 3D – container | Ngoại cảnh biển | 1, 3, 4, 8, 9 | | | | | Rose | Cố định |
| 3D | 7 ngọn đèn — 7 instance | 1, 8 | | | | | Rose | Cố định |
| 3D | Hải đăng | 3, 9 | Done | File LightHouse_Quest3.zip | | | Rose | Cố định |
| 3D | Bến | 1, 4 | K làm | Có ở file căn nhà | | | Rose | Cố định |
| 3D | Căn nhà (đã có phòng của cha) | 1, 4 | Done | File WoodHouse_Quest3.zip | | | Rose | Cố định |
| 3D | Tàu outro | 9 | Done | File Ship1_Quest3.zip | | | Rose | Cố định |
| 3D | Đá ngầm — số lượng chưa chốt | 3, 9 | Done | File Rock1_Quest3.zip | | | Rose | Cố định |
| 3D – tương tác | Bàn tay VR — 2 instance (trái, phải) | 2, 3, 5, 6→7, 7 | Done | File Hands_Quest3.zip | | | Rose | Mang theo |
| Môi trường | Nước biển (shader toon) | 1–4, 6, 8–9 | K làm | Ethan bảo k cần làm | | Shader toon (không có tam giác) | Ethan | Theo bài đã nộp |
| Môi trường | Bầu trời hoàng hôn | 1–9 | K làm | | | Skybox procedural (không có tam giác) | Rose | |
| Môi trường | Bầu trời buổi tối | 1–9 | K làm | | | Skybox procedural (không có tam giác) | Rose | |
| Video 360 – file & hiển thị | Video intro 360 (intro_360.mp4) | 1 | Chưa làm | Render từ scene Render_Intro360 bằng Unity Recorder (360 View), mã hóa H.265 | Tự làm | 48 s; 3840 × 1920, 30 fps, H.265 ~20 Mbit/s, không có track âm thanh; ~120 MB | Rose | KHÔNG PHẢI MODEL. File video, render sau khi các model của intro bên dưới đã xong. |
| Video 360 – file & hiển thị | Video ký ức của cha (memory_360.mp4) | 8 | Chưa làm | Render từ scene Render_Memory360 bằng Unity Recorder (360 View), mã hóa H.265 | Tự làm | 25 s; cùng định dạng; ~65 MB | Rose | KHÔNG PHẢI MODEL. File video, render sau khi các model của ký ức bên dưới đã xong. |
| Video 360 – file & hiển thị | Render texture RT_Video360 | 1, 8 | Chưa làm | Tự làm (builder) | Tự làm | 3840 × 1920; đích của VideoPlayer | Ethan | KHÔNG PHẢI MODEL. Ethan làm trong Unity. |
| Video 360 – file & hiển thị | Material skybox M_Skybox360 (Panoramic, 360°, mono) | 1, 8 | Chưa làm | Tự làm (builder) | Tự làm | Hiển thị RT_Video360 làm skybox khi video chạy | Ethan | KHÔNG PHẢI MODEL. Ethan làm trong Unity. |
| Video 360 – file & hiển thị | Preset ánh sáng TOD_Afternoon, TOD_Night (có sẵn) | 1, 8 | Đang làm | Có sẵn trong repo | Tự làm | Hoàng hôn cho scene render intro; ban đêm cho scene render ký ức | Rose | KHÔNG PHẢI MODEL. Preset ánh sáng có sẵn trong repo. |
| 3D – video 360 intro | Nhà của cha: hiên, mặt tiền, bến nhà | 1 | Chưa làm | Team tự dựng (low-poly) | Tự làm | Chỉ dùng để render, không vào bản build | Rose | CẦN TỰ DỰNG MODEL. Hiên nhà gỗ, mặt tiền (chỉ phần nhìn thấy từ hiên) và bến gỗ nhỏ có chỗ buộc thuyền. Camera đứng ở hiên, cao 1,2 m, nhìn ra biển. Low-poly, gỗ cũ, ánh hoàng hôn. |
| 3D – video 360 intro | Phòng của cha: bàn, ghế, cửa sổ nhìn ra biển, sàn gỗ | 1 | K làm | Là model căn nhà ở File WoodHouse_Quest3.zip | Tự làm | Chỉ dùng để render | Rose | CẦN TỰ DỰNG MODEL. Phòng nhỏ khoảng 3 × 3 m: bàn gỗ (radio đặt trên bàn, cách camera 0,45 m), ghế, cửa sổ nhìn ra biển thấy 7 hải đăng, sàn ván gỗ. Camera ngồi ở ghế, cao 1,2 m. |
| 3D – video 360 intro | Vết nứt sàn (tùy chọn) + animation | 1 | Done | File FloorCrack_Quest3.zip | Tự làm | Chỉ dùng để render; 0:40–0:44 | Rose | CẦN TỰ DỰNG MODEL + ANIMATION (tùy chọn, làm sau cùng). Vết nứt chạy ngang sàn ván trong 4 giây. Bỏ được nếu thiếu thời gian. |
| 3D – video 360 intro | Tay người con nhấc radio + animation (góc nhìn thứ nhất) | 1 | Chưa làm | Team tự dựng | Tự làm | Chỉ dùng để render; radio cách camera 0,45 m | Rose | CẦN TỰ DỰNG MODEL + ANIMATION. Hai bàn tay và cẳng tay của người con (người lớn), góc nhìn thứ nhất: với tới radio, nhấc lên, bấm nút. Chỉ thấy tay, không cần cả thân. |
| 3D – video 360 intro | 7 ngọn hải đăng tắt (dùng lại model Lighthouse) | 1 | | | Tự làm | Shot 1 trên đường chân trời; shot 2 qua cửa sổ | Rose | DÙNG LẠI MODEL CÓ SẴN, không cần dựng. Chỉ đặt vào scene render. |
| 3D – video 360 intro | Thuyền ở bến nhà (dùng lại model Rowboat) | 1 | | | Tự làm | Shot 1 | Rose | DÙNG LẠI MODEL CÓ SẴN, không cần dựng. Chỉ đặt vào scene render. |
| 3D – video 360 intro | Radio trên bàn (dùng lại model Radio) | 1 | | | Tự làm | Shot 2 | Rose | DÙNG LẠI MODEL CÓ SẴN, không cần dựng. Chỉ đặt vào scene render. |
| 3D – video 360 ký ức | Phòng đèn bản ban đêm (bản sao model Lamp Room) | 8 | | | Tự làm | Chỉ dùng để render; camera đặt ở vị trí ghế đẩu | Rose | DÙNG LẠI MODEL CÓ SẴN (LampRoom), không cần dựng. Chỉ đổi ánh sáng sang ban đêm. |
| 3D – video 360 ký ức | Người cha (tạo dáng, đứng yên) | 8 | Chưa làm | Team tự dựng (low-poly) | Tự làm | Chỉ dùng để render; ngồi ghế thấp, cách camera 0,8 m bên phải | Rose | CẦN TỰ DỰNG MODEL. Người cha 55–65 tuổi, quần áo người gác đèn, dáng ngồi trên ghế thấp, ôm đứa trẻ. Đứng yên, không cần rig hay animation. Low-poly cùng phong cách game. |
| 3D – video 360 ký ức | Đứa trẻ 5 tuổi (tạo dáng, đứng yên) | 8 | Chưa làm | Team tự dựng (low-poly) | Tự làm | Chỉ dùng để render; ngồi trong lòng cha | Rose | CẦN TỰ DỰNG MODEL. Đứa trẻ 5 tuổi, dáng ngủ gục trên vai cha. Đứng yên, không cần rig hay animation. Làm cùng lúc với người cha cho khớp dáng. |
| 3D – video 360 ký ức | Ghế thấp của cha | 8 | Chưa làm | Team tự dựng | Tự làm | Chỉ dùng để render | Rose | CẦN TỰ DỰNG MODEL. Ghế băng gỗ thấp, đủ chỗ cho cha ngồi và hộp nhạc đặt bên cạnh. |
| 3D – video 360 ký ức | Hộp nhạc (dùng lại model MusicBox) | 8 | Đang làm | Có sẵn trong repo | Tự làm | Đặt trên ghế cạnh cha | Rose | DÙNG LẠI MODEL CÓ SẴN, không cần dựng. Đặt trên ghế cạnh cha. |
| 3D – video 360 ký ức | 7 ngọn hải đăng đang sáng (dùng lại model Lighthouse) | 8 | Đang làm | Có sẵn trong repo | Tự làm | Nhìn qua cửa sổ hướng biển | Rose | DÙNG LẠI MODEL CÓ SẴN, không cần dựng. Bật đèn sáng cả 7 ngọn. |

### B. Âm thanh, nhạc và giọng nói

"File đã cut" = the cut file name the team produced.

| Loại | Tên | Cảnh (O7) | Tình trạng | Link nguồn | Giấy phép | Thông số | Ai lo | Ghi chú | File đã cut |
|---|---|---|---|---|---|---|---|---|---|
| Âm thanh | Sóng biển (lặp) | 1–4, 6, 8–9 | Done | <https://freesound.org/people/SamsterBirdies/sounds/578524/> | CC0 | 3:00, lặp được; cần 205–260 s (cảnh 1–4, 6, 8–9) | Ngân | Phát lặp cả file. Dự phòng: <https://opengameart.org/node/11174> (CC0) | song_bien.ogg |
| Âm thanh | Gió (lặp) | 1–3, 4–8 | Done | <https://opengameart.org/content/wind> | CC0 | Ngắn, lặp được; cần 325–480 s (cảnh 1–8) | Ngân | Dùng lại cho gió lùa khe cửa ở phòng đèn (cảnh 4–8) | gio.ogg |
| Âm thanh | Mái chèo khua nước | 2, 3 | Done | <https://bigsoundbank.com/rowing-slowly-s1514.html> | CC0 | 1:07; cần 90–135 s (cảnh 2–3) | Ngân | Cắt 3–4 nhịp khác nhau, mỗi nhịp 1–1,5 giây, phát ngẫu nhiên. Dự phòng: <https://freesound.org/people/juskiddink/sounds/101921/> (CC-BY 4.0) | mai_cheo_1.ogg, mai_cheo_2.ogg, mai_cheo_3.ogg, mai_cheo_4.ogg |
| Âm thanh | Nhiễu sóng radio | 1, 2, 5, 6→7, 9 | Done | <https://opengameart.org/node/140843> | CC0 | Lặp được; cần 225–345 s (cảnh 1, 2, 5, 6→7, 9) | Ngân | Dùng để che độ trễ của radio AI. Dự phòng: <https://freesound.org/people/InspectorJ/sounds/485420> (CC-BY 4.0) | nhieu_radio.ogg |
| Âm thanh | Lửa bấc cháy | 5–7 | Done | <https://opengameart.org/node/16327> | CC0 | Ngắn, lặp được; cần 165–230 s (cảnh 5–7) | Ngân | Giảm âm lượng cho giống lửa bấc nhỏ | lua_bac.ogg |
| Âm thanh | Tiếng khớp khi vòng Fresnel khóa | 5 | Done | <https://kenney.nl/assets/impact-sounds> | CC0 | Gói 130 file, chọn 1 file; 0,2–0,5 s, phát 3 lần (cảnh 5) | Ngân | Chọn 1 tiếng kim loại nhỏ, gọn, 0,2–0,5 giây | khop_fresnel.ogg |
| Âm thanh | Chuông xa dẫn đường | 3 | Done | <https://freesound.org/s/160882> | CC-BY 3.0 (ghi tên bob.burgess) | 0:49, 3 tiếng; cắt 3–5 s; cần 60–90 s (cảnh 3), lặp mỗi 6–8 s, tức khoảng 8–15 tiếng | Ngân | Chọn tiếng thứ 2 (nhẹ hơn), cắt 3–5 giây giữ cả tiếng ngân; trong game phát lại mỗi 6–8 giây | chuong_xa.ogg |
| Âm thanh | Khay gỗ trượt | 5 | Done | <https://freesound.org/people/ImAFoley/sounds/516882> | CC0 | 0:18; cắt 1–1,5 s (cảnh 5) | Ngân | Cùng file với quẹt diêm. Cắt đoạn mở hộp ở đầu file, 1–1,5 giây | khay_go.ogg |
| Âm thanh | Quẹt diêm (xoẹt, không bén lửa) | 5 | Done | <https://freesound.org/people/ImAFoley/sounds/516882> | CC0 | 0:18; 2 lần, ~0,5 s mỗi lần (cảnh 5) | Ngân | Dùng lần quẹt thứ 1 (~0,5 giây) và lần quẹt thứ 2 nhưng cắt bỏ phần lửa bén, chỉ giữ tiếng xoẹt và tóe tia (diêm không cháy). Bỏ tiếng thổi tắt cuối file | quet_diem_hut.ogg, quet_diem_chay.ogg |
| Âm thanh | Mạn thuyền chạm cầu gỗ | 1, 4 | Done | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | Gói 100 file, chọn 1 file; 0,5–1 s; 2 lần (cảnh 1, 4) | Ngân | Cảnh 4: khi thuyền tự cập bến. Cảnh 1: khi nhảy lên thuyền. Chọn 1 file nhóm "wood hit", tiếng trầm và nhẹ, 0,5–1 giây | man_thuyen.ogg |
| Âm thanh | Radio bật "tách" | 1 (khi người con bấm nút radio) | Done | <https://kenney.nl/assets/ui-audio> | CC0 | Gói 50 file, chọn 1 file; 0,2–0,5 s; 1 lần (cảnh 1) | Ngân | Chọn 1 tiếng công tắc, 0,2–0,5 giây | radio_tach.ogg |
| Âm thanh | Gỗ kẽo kẹt (cầu cảng, thân thuyền) | 1, 2 | Done | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | Gói 100 file, chọn 2–3 file; mỗi file 1–2 s; cần 75–95 s (cảnh 1–2) | Ngân | Chọn 2–3 file nhóm "squeaking wood", mỗi file 1–2 giây. Dự phòng: <https://freesound.org/s/177778> (CC-BY 4.0) | go_keu.ogg, go_keu_1.ogg, go_keu_2.ogg |
| Âm thanh | Va đá | 3 | Done | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | Gói 100 file, chọn 1 file; 0,5–1 s; 1 lần (cảnh 3) | Ngân | Có thì tốt. Chọn 1 file nhóm "wood hit", mạnh hơn tiếng cập bến, 0,5–1 giây | va_da.ogg |
| Âm thanh | Cầm và thả vật | Mọi cảnh | Done | <https://kenney.nl/assets/rpg-audio> | CC0 | Gói 50 file, chọn 1 file; 0,3–0,5 s mỗi lần cầm/thả | Ngân | Tiếng vải hoặc da nhẹ, 0,3–0,5 giây (O13: tiếng cầm vật) | cam_tha.ogg |
| Âm thanh | Lên dây cót hộp nhạc | 7 | Done | <https://freesound.org/s/212973> | CC-BY 4.0 (ghi tên PatrickLieberkind) | 0:26; 3 nấc 0,2–0,3 s mỗi nấc; cảnh 7: 30 s | Ngân | Cắt 3 nấc rõ, mỗi nấc 0,2–0,3 giây, phát xen kẽ theo từng lần xoay | len_day_cot_1.ogg, len_day_cot_2.ogg, len_day_cot_3.ogg |
| Âm thanh | Còi tàu xa | 6, 9 | Done | <https://freesound.org/s/157284> | CC-BY 4.0 (ghi tên inchadney) | 2:13; cắt 3–5 s; 2 lần (cảnh 6, 9) | Ngân | Cắt 1 tiếng còi rõ, 3–5 giây, bỏ tiếng máy tàu; để thật nhỏ | coi_tau.ogg |
| Âm thanh | Giọng cha đọc lời thoại (TTS tiếng Việt) | 1–9 (mọi cảnh có lời cha) | Chưa làm | | Phụ thuộc nhà cung cấp | Phụ thuộc O5 dòng 2–4 (chưa điền) | Ethan | Giọng nam 55–65 tuổi, tiếng Việt, trầm, chậm (O5 dòng 4). Chọn nhà cung cấp và giọng sau khi Ethan điền O5 dòng 2–4 và nghe thử trên trang demo. Độ dài từng câu đo sau khi thu, rồi cập nhật cột Thời lượng ở O7. | |
| Nhạc | Nhạc nền intro | 1, 2 | Done | <https://opengameart.org/content/fouler-lhorizon> | CC0 | Cần 75–95 s (cảnh 1: 45–50 s; cảnh 2: 30–45 s) | Ngân | Cắt 75–95 giây đoạn mở đầu nhẹ (cảnh 1–2), nhỏ dần qua cảnh 2. Dự phòng: <https://opengameart.org/content/sunset-plains> (CC0) | nhac_intro_90s.ogg |
| Nhạc | Nhạc khi đèn sáng | 6 | Done | <https://opengameart.org/node/136916> | CC0 | 15–20 s (cảnh 6) | Ngân | Cắt 15–20 giây có cao trào rồi lắng, đúng lúc luồng sáng bật | nhac_den_sang.ogg |
| Nhạc | Nhạc cảnh kết | 9 | Done | <https://opengameart.org/content/fantasy-orchestral-theme> hoặc <https://opengameart.org/content/new-sunrise> | CC0 | 30 s (cảnh 9) | Ngân | Cần 30 giây, kết đúng đỉnh cao trào khi hiện tên game. Giây: Fantasy Orchestral Theme từ khoảng 1:49, hoặc New Sunrise (file thứ nhất "New Sunrise.wav"). | nhac_ket.ogg |
| Nhạc | Giai điệu hộp nhạc | 7, 8 | Done | <https://opengameart.org/node/136996> | CC0 | Gói 4 file, chọn 1 file (lặp được); cần 45 s (cảnh 7: 30 s, cảnh 8: 15 s) | Ngân | Cần 45 giây liên tục (cảnh 7 và 8). Chọn file thứ 2 (musicbox2_cute_tune) hoặc file thứ 4 (musicbox4_happy_polka) | hop_nhac.ogg |
| Nhạc | Nhạc lúc chèo | 3 | Done | <https://opengameart.org/content/barque-sur-le-lac> | CC0 | Cần 60–90 s (cảnh 3), lặp được | Ngân | Cắt 60–90 giây lặp được, đặt nhỏ dưới tiếng sóng. Dự phòng: <https://opengameart.org/node/190290> (CC0, tác giả yêu cầu bình luận tên game) | nhac_cheo.ogg |
| Nhạc – video 360 intro | Nhạc nền intro | 1 | Done | <https://opengameart.org/content/fouler-lhorizon> | CC0 | 48 s, phát tiếp sang cảnh 2 | Ngân | Video intro 360 dài 48 s: lấy 48 s đầu của file gốc, phát tiếp sang cảnh 2 (phần sau theo mục B). | nhac_intro_360_48s.ogg |
| Âm thanh – video 360 intro | Sóng biển (lặp) | 1 | Done | <https://freesound.org/people/SamsterBirdies/sounds/578524/> | CC0 | 48 s | Ngân | Lặp đủ 48 s cho video intro, cùng file với Sóng biển (lặp) ở mục B. | song_bien_360_48s.ogg |
| Âm thanh – video 360 intro | Gió hoàng hôn (lặp) | 1 | Done | <https://opengameart.org/content/wind> | CC0 | 48 s | Ngân | Lặp đủ 48 s cho video intro, cùng file với Gió (lặp) ở mục B. | gio_360_48s.ogg |
| Âm thanh – video 360 intro | Radio bật "tách" | 1 | Done | <https://kenney.nl/assets/ui-audio> | CC0 | Chọn 1 file; tại 0:13 | Ngân | Đặt đúng 0:13 trong video, cùng file với Radio bật "tách" ở mục B. | radio_tach.ogg |
| Âm thanh – video 360 intro | Nhiễu sóng radio | 1 | Done | <https://opengameart.org/node/140843> | CC0 | 0:13–0:15 | Ngân | Đặt 0:13–0:15 trong video, cùng file với Nhiễu sóng radio ở mục B. | nhieu_radio_2s.ogg |
| Giọng nói – video 360 intro | Giọng cha: 3 câu intro (TTS tiếng Việt) | 1 | Chưa làm | TTS tiếng Việt, giọng nam lớn tuổi | Theo điều khoản nhà cung cấp TTS | 0:15–0:38; âm thanh 3D tại radio | Ngân | Đặt 0:15–0:38 trong video, phát ở vị trí radio (âm thanh 3D). Phụ thuộc O5 dòng 2–4, như mục Giọng cha đọc lời thoại. | |
| Âm thanh – video 360 intro | Gỗ nứt (tùy chọn) | 1 | Done | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | Chọn 1 file; 0:40–0:44 | Ngân | Tùy chọn: bỏ nếu thiếu thời gian, cùng với vết nứt sàn ở mục 3D. Đặt 0:40–0:44 trong video. | go_nut_1.ogg, go_nut_2.ogg |
| Âm thanh – video 360 intro | Tiếng "thịch" và gỗ kẽo kẹt khi nhảy lên thuyền | 1 | Done | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | Chọn 2 file; 0:44,5–0:48 | Ngân | Chọn 2 file, đặt 0:44,5–0:48 trong video. Cùng nguồn với Mạn thuyền chạm cầu gỗ ở mục B. | nhay_len_thuyen_1.ogg, nhay_len_thuyen_2.ogg |
| Nhạc – video 360 ký ức | Giai điệu hộp nhạc (lặp) | 8 | Done | <https://opengameart.org/node/136996> | CC0 | 25 s, nối tiếp từ cảnh 7 | Ngân | Video ký ức dài 25 s, nối tiếp từ cảnh 7. Phần nhạc đầy đủ cho cảnh 7 và 8 theo mục B. | hop_nhac_ky_uc_25s.ogg |
| Âm thanh – video 360 ký ức | Biển đêm xa (dùng lại sóng biển) | 8 | Done | <https://freesound.org/people/SamsterBirdies/sounds/578524/> | CC0 | 25 s, nhỏ | Ngân | Video ký ức dài 25 s, phát nhỏ. Cùng file với Sóng biển (lặp) ở mục B, lấy 25 s. | song_bien_ky_uc_25s.ogg |
| Giọng nói – video 360 ký ức | Giọng cha kể chuyện (TTS tiếng Việt) | 8 | Chưa làm | TTS tiếng Việt, giọng nam lớn tuổi | Theo điều khoản nhà cung cấp TTS | 0:01–0:24; âm thanh 3D tại vị trí người cha | Ngân | Đặt 0:01–0:24 trong video ký ức, âm thanh 3D tại vị trí người cha. Phụ thuộc O5 dòng 2–4, như mục Giọng cha kể chuyện. | |

## O9 Bản đồ & phác thảo

| Hạng mục | Mô tả | Kích thước / vị trí | Link ảnh phác thảo | Ai lo | Ghi chú |
|---|---|---|---|---|---|
| Bản đồ vùng biển | Điểm xuất phát, hải đăng 1, đá ngầm, đường chèo gợi ý | Khoảng cách từ bến tới hải đăng: (điền m) | <https://drive.google.com/drive/folders/1Jwf2iGTrfQ08BBSfWKPCntJYmGq5kPQB?usp=sharing> | Rose | 100–130 m để chèo 60–90 giây với tốc độ tối đa 1,3–1,8 m/s |
| Thuyền | Vị trí ngồi, hai mái chèo, chỗ radio đi theo người chơi (trong tầm nhìn) | Radio và mái chèo trong tầm tay khi ngồi | | Rose | Chơi ngồi |
| Hải đăng | Dáng, chiều cao, cửa, bến cập | | | Rose | |
| Phòng đèn | Bố trí đèn (bấc), khung thấu kính xoay được, bàn sửa đèn, gương đón nắng hoàng hôn qua cửa sổ, hộp nhạc ở chân tường dưới cửa sổ (trong bóng tối tới khi đèn sáng) | Mọi vật cần dùng trong tầm tay, người chơi không phải đi lại | | Rose | Đối chiếu O6 |
| Vòng Fresnel | 3 vòng Fresnel: hình dạng, kích thước cầm tay, dấu nhận biết chiều đúng | | | Rose | Đối chiếu O6 bước 4–6 |
| Kỷ vật | Hộp nhạc: hình dáng, chìa lên dây cót bên hông (một trục xoay) | | | Rose | |
| Cảnh intro | Các góc nhìn cố định lúc hoàng hôn: toàn cảnh 7 ngọn đèn ngoài khơi đều tắt; căn phòng của cha, người con cầm radio (góc nhìn người thứ ba); sàn nứt (tùy chọn) | | | Rose | |
| Cảnh kết | Bố cục khi đèn chiếu ra biển, con tàu sắp va đá ngầm thì quay đầu | | | Rose | |
| Bảng màu | Lạnh trước khi thắp đèn, ấm sau khi thắp | Mã màu chính: xanh biển đêm #032141, tím sương #807CA8. Sau khi thắp: vàng đèn #F4C66B, hổ phách #B87936 | | Rose | Dùng chung cho slide và video |

### Thiết kế 2D (Figma)

| Hạng mục | Mô tả | Kích thước / vị trí | Link wireframe | Ai lo | Ghi chú |
|---|---|---|---|---|---|
| Phụ đề lời cha | Kiểu chữ, cỡ chữ, nền mờ phía sau, vị trí treo trong không gian | (điền) | | Rose | Chữ trong VR phải to, nét dày, tương phản cao mới đọc được qua kính; không dính chữ vào mặt người chơi |
| Gợi ý nút bấm | Thẻ guide: icon tay cầm Quest 3 kèm nút cần bấm, hiện khi người chơi lần đầu dùng radio và các vật trong phòng đèn (gương, vòng Fresnel, thấu kính, hộp nhạc...). Không có thẻ cho mái chèo | | | Rose | Chi tiết từng thẻ ở tab guide; đối chiếu O13 phần A |
| Chỉ báo trên radio | Đèn nhỏ báo đang nghe, đang chờ trả lời | | | Rose | Đặt ngay trên đồ vật thay vì bảng giao diện nổi trước mặt |
| Màn tiêu đề và end card | Tên game, tagline, tên team ở đầu và cuối demo | | | Rose | Dùng lại cho video demo |
| Texture kỷ vật và đồ vật | Trang sổ tay người gác đèn (không chứa gợi ý), nhãn radio, dấu chiều trên vòng Fresnel, dòng khắc trên nắp hộp nhạc (nếu có) | | | Rose | Ngân cung cấp chữ cho sổ tay và dòng khắc (nếu có) |
| Ảnh nền ký ức 360° | Ảnh tỉ lệ 2:1 nếu không chụp từ scene | ≤ 4K | | Rose | Chỉ cần nếu không chụp được ảnh 360° từ scene |
| Bộ nhận diện cho slide và video | Template slide, khung tiêu đề trong video, thumbnail | | | Rose | Kaitlyn dùng template để làm slide |
| Sơ đồ cho slide | Core loop; kiến trúc kỹ thuật từ bản nháp của Ethan | | | Rose | |
| Lưu ý thể lệ | Trước giờ G chỉ làm danh sách và wireframe thô; bản thiết kế hoàn chỉnh làm trong 24 giờ. Figma dùng tự do nhưng không dùng tính năng AI của Figma khi BTC chưa duyệt; khai báo công cụ khi nộp | | | | |
