# The Seven Lights · Kiểm tra gameplay trên Meta Quest 3

**18/12/2026 · Unity 6000.3.29f1 · Android ARM64 · 72 Hz**

**Có thể thử chơi trên Quest 3. Chưa đủ bằng chứng để kết luận hết say VR hay hết mờ.** Cả bảy hạng mục đã được kiểm tra. Đợt này tìm thêm lỗi ở góc cầu tàu, hoạt ảnh bàn tay trên Android, vật thể nổi, nhóm mức chi tiết (LOD) và điều khiển khi tạm dừng. APK chơi thường đã cài trên kính. Chọn **Boat motion = None** để loại bỏ nghiêng và nhấp nhô do thuyền truyền vào góc nhìn. Thử **Boat vignette = Low** nếu muốn giảm chuyển động ở rìa mắt lúc xoay nhanh. Giữ nguyên thiết lập đã lưu của người chơi.

| Hạng mục | Kết quả chính | Cần kiểm tra thêm khi đeo |
|---|---|---|
| Start và Continue | Start dạy lại Grip, Continue giữ tiến trình đang tạm dừng. Save giữ nguyên | Chơi lại sau credits và đổi nhánh ngay giữa bài học |
| Va chạm | 336 lượt mở rộng, thêm 78 lượt hồi quy. Lùi ra được ở tất cả lượt cần lùi | Sóng và góc hẹp khi hai mái không đồng bộ |
| Độ nét | 1680 × 1760 mỗi mắt, MSAA 4× trên Quest. Chưa xác nhận bộ lọc hoạt động liên tục | So sánh chữ, vật xa, rìa mắt và lúc đeo lại |
| Cầm đồ | Tầm với riêng 18 cm. Hai tay thử ở 17 cm | Che controller, chọn đúng vật sát radio và can dầu |
| Quẹt diêm | Mở khay, lấy que, quẹt, lửa ngắn và yêu cầu rung đúng tay. Gương thắp bấc | Tỉ lệ quẹt thành công, nghe tiếng và cảm nhận rung |
| Chèo | Quãng trôi Easy sau khi thả tay tăng 16,5%. Realistic giữ vận tốc tương đương ngày 12/12 | Ghi nhịp tay thật nếu vẫn thấy chậm |
| Ổn định | 48 lượt rẽ dưới 30°/s. Chế độ None ghi nhận độ nghiêng và nhấp nhô do game bằng 0 | Thử liên tục khi đeo, đặc biệt khi rẽ, va chạm và thức lại |

## Phạm vi và cách đọc số liệu

- Git HEAD `e4e4c29`. Khi bắt đầu đã có thay đổi chưa commit ở 49 tệp được Git theo dõi, thẻ G00 mới và [báo cáo lượt trước](quest3-gameplay-2026-12-18.md). Giữ nguyên phần đã đúng. So sánh từ mã cũ đến bản hiện tại được ghi rõ bên dưới. Các số trước sửa lực cản, damping và tầm với lấy từ báo cáo và log cũ. Lỗi góc tường được tái hiện độc lập ngay trong lượt này.
- Đường dẫn mã và scene dưới đây tính từ `Assets/_Game/`. Prefab và scene được lưu qua Unity, kèm thay đổi tương ứng ở builder. Không đổi gói SDK, mã ứng dụng, tần số màn hình, cấu trúc save hay ma trận va chạm toàn cục.
- **Code và dữ liệu** gồm lịch sử Git, thiết lập URP, cấu hình XR, prefab, scene, luồng sự kiện, collider và các công thức vật lý.
- **Unity Editor** dùng prefab thật, input mô phỏng và bước vật lý 1/72 giây. Trong bảng va chạm, gia tốc là mức giảm tốc độ lớn nhất lấy trên cửa sổ 0,1 giây. Tốc độ quay là trị tuyệt đối quanh trục đứng. Chuyển động đầu người chơi được tách khỏi chuyển động do game tạo ra.
- **Quest 3 thật** chạy các APK đo tạm thời với thao tác có kịch bản và APK chơi bình thường. Kịch bản chuyển qua intro và vào phòng đèn bằng tín hiệu chương. Nó không chứng minh người đeo có thể tự hoàn thành hành trình. Kính có những lần tự ngủ. Các khoảng này được loại khi tính tốc độ chèo ổn định và giữ lại trong log để phân tích lúc lấy lại focus.

## 1. Start và Continue

**Nguyên nhân.** Nút Start đã xóa lịch sử thẻ hướng dẫn trong RAM. Đường chuyển từ StartScreen sang Intro qua sự kiện chương có thể bỏ qua thao tác đó. Lời thoại đầu giả định đã cầm mái chèo, trong khi BoatRig yêu cầu giữ Grip cả hai tay. Không thấy cờ hoàn thành tutorial trên đĩa làm bỏ qua bài học.

**Hiện tại.** Giữ bản sửa có sẵn cho cả hai đường Start. Tutorial mới bắt đầu ở Grip. Thẻ G00 hiện 6 giây, tiếp đến chèo thẳng, quay, lời xác nhận và hướng dẫn radio. Controls từ 9 lên 10 hàng. Continue đóng menu và tiếp tục trạng thái đang tạm dừng. Restart Checkpoint giữ thẻ đã học. New Journey bắt đầu lại. Dự án hiện chưa có nút đọc checkpoint từ đĩa ở màn hình chính. Không thêm bộ ghi save hay cơ chế di chuyển dữ liệu.

**Kiểm tra và chi phí.** Test menu mô phỏng thẻ đã học, đi qua ray trỏ và sự kiện, kiểm tra Continue cùng số lần ghi thiết lập. Trên kính, bản đo ghi `tutorial=Grip` rồi `Done`. Mã băm của `save.json` giữ nguyên qua các lần cài. `settings.json` đổi giữa hai phiên kết nối. Mỗi lượt cài đè được so với trạng thái ngay trước đó. Không ghi khôi phục cấu hình cũ. Chi phí thêm một thẻ và một dòng UI.

**Tệp.** `Scripts/UI/PauseMenuView.cs`, `Scripts/Story/{SeaJourneyDirector,SeaLineIds}.cs`, `Editor/Builders/MenuBuilder.cs`, `Data/UI/GuideCards.asset`, `Data/UI/GuideCards/G00.asset` và metadata, `Prefabs/UI/PauseMenu.prefab`, `Tests/PlayMode/UI/PauseMenuFlowTests.cs`, `Tests/PlayMode/Story/Chapter1ScenarioTests.cs`.

## 2. Thân thuyền, mái chèo và cảnh biển

**Nguyên nhân.** Một số vật thể chỉ có mesh hiển thị. Đáy hộp va chạm của mặt cầu cũ cao hơn mặt nước 44 cm. Tám điểm dò và hộp bao trục thế giới cho kết quả kém với bờ đá lõm. Mái chèo có thể chạm trước thân. Bản đang có đã thêm collider và quét theo hướng di chuyển nhưng chỉ chọn một pháp tuyến khi nhiều mặt cùng cản. Ở góc vuông, cánh chèo và mũi cần hãm theo hai hướng khác nhau. Bài thử tái hiện giảm tốc 4,192 m/s² và quay 9,94°/s.

**Kiểm kê.** Sea1 là cảnh có hành trình chèo tự do. RowingPool dùng để thử vật lý. Khảo sát trong Editor đếm 61 → 64 collider đặc trong World. Có 60 collider va chạm với cả thân và mái, gồm đủ 45 collider trong dải mặt nước. Bốn mặt còn lại dành riêng cho bàn tay trong nhà. Đối chiếu thêm 51 nhóm mesh đại diện ở cao độ −0,6 đến +1,1 m, bỏ qua các bản LOD thay thế. Danh sách tọa độ và kích thước từng phần nằm trong `sea1-audit.txt` trước khi thêm ba mặt dưới ván và `sea1-world-final.txt` sau khi lưu. Thân vật lý rộng 1,40 m, dài xấp xỉ 3,36 m. Mesh hiển thị rộng 1,40 m, dài 3,415 m.

| Nhóm | Phần được bảo vệ |
|---|---|
| Thân và hai mái | Mesh lồi của thân, capsule cán, hộp lưỡi, khớp chốt. Đèn mũi thuyền và phụ kiện nhỏ dựa vào thân. |
| Bờ, đá và đảo | Island, Lighthouse, IslandBoulders, IslandRim, IslandApron, Reef, SeaRocks A/B/C, KeeperHomeIsland, Keeper_LayeredRock, ArchScree, BasaltHeadland, TidalArch và Sea1SandPocket. |
| Bến và gỗ | Jetty và HomeJetty gồm mặt cầu, 6 cọc mỗi cầu, khung và phao. Có cầu nối, bậc lên bờ, KeeperQuaySteps, HamletTimber, HamletSkiffs và nền nhà. |
| Vật nổi | Phao dùng capsule bán kính 0,64 m, cao 1,50 m. Thuyền buồm dùng bán kính 0,94 m, dài 6,16 m. Cả hai có Rigidbody kinematic. |
| Giới hạn | Lớp đá trang trí, nẹp, dây thừng, lan can và phụ kiện dựa vào phần chịu lực bên dưới. Sóng, cây, động vật và ba lớp chân trời không có vật cản riêng. Các chi tiết nhỏ nhô ra có thể giao nhau nếu đi ngoài tuyến. |

**Thay đổi.** Giữ 12 mesh collider bổ sung và hai vật nổi. Tâm Y mặt cầu 0,50 → 0,16 m, chiều cao 0,12 → 0,80 m, đáy xuống −0,24 m, đỉnh vẫn +0,56 m. Default 0, Boat 6, Oar 7, Props 8, HandSurface 9. Mặt bổ sung chỉ tương tác với Boat và Oar. Bumper dò Default và Props (mask 257). Thân và mái chèo tiếp tục dùng Continuous Speculative và nội suy, tối đa hai bước vật lý mỗi khung hình.

Lượt này tính phần hãm còn thiếu theo từng pháp tuyến, tránh cộng hai lần cùng một mặt. Giữ bán kính dò 3,5 m, khoảng đệm 5 cm, ngưỡng bắt đầu 2,2 và trần mục tiêu 2,8 → 2,5 m/s², tính cả lực cản nước và lực từ mái. Với vật nổi, tính vận tốc tương đối tại điểm chạm. Trước đây vị trí trôi cập nhật theo khung hình, dùng lại đồng hồ sóng mỗi 600 giây và có thể nhảy khoảng 3,21 m. Nay dùng thời gian liên tục cho độ trôi, di chuyển Rigidbody trong FixedUpdate và nội suy khi vẽ. Giữ chuyển động mặt nước.

**Vì sao thử cả lúc đang quạt mái.** Qua phao và qua cầu tàu có hai kiểu giật khác nhau.

- Nếu giữ nhịp chèo mạnh khi gần cầu, bản có hãm theo lực cản thân vẫn còn lực từ mái. Ở đường xuất phát cách đầu cầu 6,6 m và lệch 0,35 m, hai mái còn đẩy tới 1,43 m/s². Thuyền vẫn còn 0,773 m/s ngay trước khi va vào cầu. Đỉnh giảm tốc trên 0,1 giây là 9,33 m/s². Lượt đối chứng có tính lực đẩy từ bước trước giảm còn 2,53 m/s². Bảng cuối dùng lại prefab sau khi đổi vật liệu.
- Mái mắc phao ở giữa nhịp có thể lệch mục tiêu tay trên 40 cm. Khớp 600 N vẫn kéo vào vật cứng và kéo giật khi vừa thoát. 28 lượt chuẩn trên nước phẳng, hai tay, Normal và Hard ở hai bên phao cách 5,5 m trước khi xử lý khớp cho đỉnh quay 38,59°/s và giảm tốc 5,245 m/s². Bộ giới hạn phải can thiệp 736 bước. Thử chỉ đổi bề mặt và tăng cản quay nhưng vẫn giữ toàn lực tay trong 40 lượt khó vẫn cho đỉnh quay 31,80°/s, giảm tốc 3,947 m/s² và gia tốc 2,791 m/s².

**Bề mặt va chạm.** Cả 5 collider trên thân, cán và lưỡi từng dùng [ma sát mặc định của Unity 6.3](https://docs.unity3d.com/6000.3/Documentation/Manual/class-PhysicsMaterial.html) với hệ số 0,6. Tạo một vật liệu dùng chung cho gỗ ướt. Ma sát tĩnh và động đều 0,08, độ nảy 0, hai cách kết hợp dùng `Minimum`. Vật cản và lớp khác không bị đổi vật liệu. Thông số này dành cho cảm giác điều khiển của game, chưa đo trên gỗ thật.

**Cách xử lý.** Mái chạm vật cứng hạ trần lực tại khớp tay từ 600 xuống 60 N. Mái còn tự do vẫn nhận đủ lực. Giữ trạng thái tiếp xúc 0,12 giây qua khe hở nhỏ giữa các bề mặt. Khớp phục hồi lực khi tay cầm theo kịp trong phạm vi 30 mm. Khi bị cản, dùng lại mức cản quay hỗ trợ chèo thẳng. Không thay lực đẩy khi chèo tự do. Hệ thống hãm ước lượng gia tốc từ thay đổi vận tốc của bước trước sau khi trừ lực hãm đã biết, kể cả lúc hãm vừa ngắt. Tính giới hạn theo cả pháp tuyến và hướng thuyền đang đi. Khi mái vẫn đẩy tới, lực hãm riêng có thể cao hơn mục tiêu giảm tốc tổng.

**Khe dưới ván.** Khi lặp lại theo thứ tự khác, một lượt chèo thường cách đầu cầu 6,6 m và lệch phải 2,7 m vẫn mắc. Mái luồn qua khoảng trống dưới ván và tì vào mặt sau cọc. Trong 5 giây chèo lùi, thuyền còn trôi tới 0,123 m. Đã thêm ba hộp va chạm liên tục dọc theo ba đoạn ván. Chiều rộng bằng mặt ván 1,38 m, cao 1,4 m hướng xuống dưới, chỉ nhận Boat và Oar. Giữ mesh gốc, đường đi bộ và lối cập bến. Lặp lại cùng thứ tự với ba hộp, thuyền lùi được 2,15 m. Trên 336 đường chạy, đổi lại đỉnh quay tăng từ 19,97 lên 25,66°/s và đỉnh giảm tốc từ 2,887 lên 2,957 m/s². Phải thử lại trên kính với các góc xiên và sóng thật. Không suy rộng giá trị dưới ngưỡng từ 336 lượt thành bảo đảm cho mọi quỹ đạo.

**Bài thử mở rộng.** Trên prefab đã lưu, thử 336 tổ hợp trong cảnh Sea1 với nước phẳng. Gồm phao và đầu cầu sát lối đi gỗ, 4 khoảng cách 4,5 / 5,5 / 6,6 / 8,1 m, hai bên, 7 khoảng lệch từ 0,35 đến 2,95 m và 3 kiểu chèo. Có 257 lượt tiến chưa quá điểm thử 0,5 m hoặc còn chậm hơn 0,35 m/s nên chuyển sang chèo lùi, giữ nguyên đà và góc mái. Cả 257 lượt lùi trên 0,9 m. 79 lượt còn lại tiếp tục qua bên cạnh. Không có bước chạm giới hạn tốc độ hay quay. Trong 28 trường hợp tương ứng với phép đo phao ban đầu, đỉnh quay giảm còn 17,97°/s và đỉnh giảm tốc 2,580 m/s². Phép đo sau sửa bao gồm cả pha lùi khi cần.

| Kiểu chèo | Số lượt | Vận tốc đỉnh | Gia tốc đỉnh | Giảm tốc đỉnh | Quay đỉnh | Số lượt lùi và khoảng lùi nhỏ nhất |
|---|---:|---:|---:|---:|---:|---:|
| Easy | 112 | 2,18 m/s | 1,332 m/s² | 2,957 m/s² | 16,00°/s | 69 lượt, 3,05 m trong 7,2 s |
| Realistic thường | 112 | 1,43 m/s | 0,968 m/s² | 2,606 m/s² | 22,98°/s | 96 lượt, 1,28 m trong 5 s |
| Realistic mạnh | 112 | 2,24 m/s | 1,392 m/s² | 2,881 m/s² | 25,66°/s | 92 lượt, 2,10 m trong 5 s |

Đây là các giá trị lớn nhất theo từng cột. Ngưỡng 3 m/s² xét trên 0,1 giây. Xung tức thời trong một bước vật lý có thể cao hơn. `Sea1Stress.cs.txt` là bản chụp mã thử mở rộng. Dữ liệu từng lượt ở `buoy-waterline.txt` và kiểm tra các điều kiện trên log trong `stress-check.txt`. Bộ hồi quy trong dự án giữ 78 đường tiếp cận gồm các góc đã từng gây lỗi.

| Bài thử Editor | Đầu vào | Giảm tốc m/s² | Quay °/s |
|---|---|---:|---:|
| Mũi, đuôi gặp tường mesh dày 2 cm | 2,5 m/s | 2,218 và 2,193 | 0,01 |
| Hai mạn | 0,8 rồi 2,5 m/s | 0,431 rồi 2,226–2,227 | 0,27 rồi 0,84 |
| Chéo ±35° và ±135° | 2,5 m/s | 2,148 đến 2,170 | ≤0,91 |
| Trượt dọc tường cả hai phía | 1,5 m/s vào tường và 2 m/s dọc tường | 1,133 | 0,54 |
| Góc vuông trái và phải | 2,5 m/s | 4,192 → 2,241 | 9,94 → 0,64 |
| Vật cản kinematic tiến lại | 0,18 m/s về phía thuyền | 2,201 | 0,18 |
| Sea1 Jetty và HomeJetty | Mũi và đuôi, 2,5 m/s | 2,226 và 2,220 | 0,13 và 0,01 |
| Sea1 Reef và SeaRocks A | Hai mạn, 2,5 m/s | 2,217 và 2,199 | 0,58 và 0,66 |
| Sea1 SeaRocks B và C | ±35°, 2,5 m/s | 2,033 và 2,218 | 0,43 và 0,52 |
| Sea1 phao và thuyền buồm | Mũi, 2,5 m/s, vật ở vị trí đầu bài | 2,221 và 2,194 | 0,00 và 0,41 |

Hai lượt trượt dọc tường đi được 6,545 và 6,544 m trong 7 giây. Bài thử đầu với cụm C đã đặt thuyền bên trong đá của đảo lân cận. Đo cao độ xác nhận lỗi dàn cảnh. Test hiện kiểm tra điểm xuất phát ở nước trống, đúng tên vật thể và thử từ phía có thể tiếp cận. Ở cầu trong Sea1, chèo mạnh tiếp 6 giây làm thuyền dịch chuyển 64 mm, sau đó tự chèo lùi 2,525 m trong 4 giây. Test riêng đi được 8,74 m bằng mái và đà trôi rồi cập bến ở 0,80 m/s.

**Chi phí và giới hạn.** Số lần quét tối đa vẫn là ba mỗi bước khi ở gần vật cản. Phần tổng hợp mới dùng phép toán vectơ, không tạo mảng mỗi khung hình. Mesh collider tăng chi phí bộ nhớ và tiếp xúc. Chưa đo CPU khi kẹt giữa nhiều cọc trên kính. Kiểm kê toàn cảnh không đồng nghĩa đã đâm thử từng tam giác.

**Tệp.** `Scripts/Boat/{BoatBumper,BoatTuning}.cs`, `Scripts/Rowing/{OarBody,OarRig,RowingScenarios}.cs`, `Data/Tuning/{BoatTuning,WetWood}.asset`, `Prefabs/BoatRig.prefab`, `Scripts/Water/ReferenceCoastFloat.cs`, `Editor/Builders/{BoatBuilder,Quest3ArtBuilder,ReferenceCoastBuilder}.cs`, `Prefabs/Art/{Jetty,Jetty_Home}.prefab`, `Scenes/Sea1.unity`, `Tests/EditMode/{Art/ReferenceCoastSceneTests,Boat/BoatRigGeometryTests,Environment/Sea1WorldTests,Water/WaterSourceTests}.cs`, `Tests/PlayMode/{Rowing/RowingScenarioTests,Story/Sea1BareBoatHintTests}.cs`.

## 3. Độ nét và nhịp khung hình

**Nguyên nhân có bằng chứng.** Low giảm tỷ lệ dựng mỗi mắt xuống 0,8. Bản cũ chưa yêu cầu tăng nét từ compositor. Một số renderer đăng ký cả nhóm LOD cha và con. Đây là lỗi cấu hình đã xác nhận. Chưa thể kết luận nguyên nhân quang học của cảm giác mờ. Bản đo trên kính thực tế chạy Medium và tỷ lệ 1,0.

| Thiết lập | Trước → hiện tại |
|---|---|
| Đường dựng hình | Mobile URP, HDR tắt, render scale 1,0, MSAA 4× giữ nguyên |
| Kích thước mắt | Low / Medium / High giữ 0,8 / 1,0 / 1,0. Auto chọn Medium. LOD bias 0,7 / 1 / 1,5 |
| Tăng nét | OVRManager None (0) → Normal (8192) từ lượt trước. Không thêm pass toàn màn hình |
| Mip và lọc | Giới hạn mip 0, streaming tắt, anisotropy theo texture. Các mẫu gỗ kiểm tra dùng trilinear và 4× hoặc 8× |
| Dynamic resolution, FFR, post | Camera và Android không tự giảm độ phân giải. Extension Meta có mặt. Unity FFR tắt. Trên thiết bị ghi `Fov=0`. Không tìm thấy pass làm nhòe toàn ảnh |
| LOD và đổi mức | Mỗi renderer của nhà, thuyền, hộp diêm, đèn dầu và đá chỉ thuộc một nhóm điều khiển. Đổi mức thực tế khi màn hình đã đen, mờ dần 0,2 giây mỗi chiều. Không gán lại tỷ lệ mắt nếu giá trị giữ nguyên |

**Kiểm tra.** Unity trên Quest báo 1680 × 1760 mỗi mắt, scale 1, MSAA 4 ở Sea1 và LampRoom. 104 khoảng VrApi theo cảnh ở các lượt B, C, D đều có `ShrpLCnt=1`. Trong 29 khoảng ở E và khi mở lại bản chơi thường, log không in trường này. Chưa thể suy ra độ nét trên võng mạc từ cấu hình hoặc từ một trường log. Không dùng số 0 × 0 khi thiết bị chưa có đích dựng hình lúc mới khởi động. Ảnh chụp từ compositor bản thường xác nhận bảng điều khiển và các lựa chọn ở cả hai mắt. Ảnh này không đo được độ nét qua thấu kính.

**Hiệu năng và rủi ro.** Giữ nguyên số pixel và MSAA do chưa có bằng chứng dư ngân sách GPU. Lỗi nhiều nhóm điều khiển renderer đã hết trong build Android. Cảnh báo `FoveatedRenderingInfo struct size mismatch` xuất hiện khi XR lấy lại focus. Thiết bị vẫn báo Fov 0. Chưa chứng minh cảnh báo này gây mờ. Không nâng SDK hoặc ép foveation. Cần so sánh rung cạnh, halos, chữ nhỏ và viền vật thể khi người đeo quay đầu.

**Tệp.** `Editor/Builders/{RigBuilder,Quest3ArtBuilder,MenuBuilder}.cs`, `Prefabs/XRRig.prefab`, `Prefabs/Art/{WoodHouse,Ship1,Matchbox,Rowboat_Visual,RowBoatEdit1,OilLantern,Rock1}.prefab`, `Scenes/{LampRoom,Persistent}.unity`, `Scripts/Core/Settings/SettingsService.cs`, `Tests/EditMode/{Art/Quest3ArtPrefabTests,EditorTools/RenderQualityTests}.cs`. Đối chiếu `Assets/Settings/Mobile_RPAsset.asset`, `Mobile_Renderer.asset` và `Assets/XR/Settings/OpenXR Package Settings.asset` mà không thay đổi các asset này.

**Tải hình học Sea1.** Chạy `tools/scenarios/sea1-graphics-budget.sh` với cả 19 góc nhìn đã lưu trên Meta XR Simulator, cấu hình Mobile. Ước tính từ 74.967 tam giác tại S2_Jetty đến 279.823 tại S1_Start. Góc sát sóng S14_SwellSkim đạt 276.257, góc ngồi S32_Seated đạt 273.411. Mặt nước có 35.967 tam giác. Các giá trị đều dưới mục tiêu của chương là 750.000, riêng nước 40.000. Xem `sea1-graphics-budget.tsv`. Công cụ tính mỗi renderer trong phạm vi một trong hai mắt một lần theo LOD dự kiến, bỏ qua Canvas, không trừ vật bị che. Các góc cố định không phải tất cả vị trí của thuyền. Số này không đo lượt vẽ, số pixel tô chồng hoặc chi phí xử lý đổ bóng trên Quest.

## 4. Nhặt hộp diêm và nhật ký

**Nguyên nhân.** Hộp bao theo trục thế giới dễ chọn nhầm can dầu. Hộp va chạm radio chồng lên sách khoảng 12 mm, từng đẩy sách lệch khoảng 13 mm khi cầm. Trong menu, nút Trigger vẫn có thể đi vào luồng cầm đồ hoặc lật trang.

**Hiện tại.** Giữ tìm điểm gần nhất trên hộp theo hướng vật thể. Riêng hộp diêm và sách có tầm với 15 → 18 cm tính từ lòng bàn tay tới vùng cầm. Vị trí X hộp diêm trên bàn 10 → 17 cm. Lùi hộp va chạm radio 47 mm để trùng phần nhìn thấy. Giữ Grip 0,55 để nhấn, 0,35 để nhả. Giữ tư thế cầm theo điểm tiếp xúc và quét khi di chuyển. Lượt này ngừng dò, lấy, di chuyển đồ và lật trang trong lúc pause. Giữ trạng thái nút đã nhấn khi mất tracking để khi tay trở lại, người chơi phải nhả rồi nhấn lại mới lấy đồ hoặc lật trang. Khi một tay giữ hộp, cập nhật tay đó trước tay kéo khay, kể cả khi đổi bên.

**Bằng chứng và chi phí.** Hai kịch bản đổi tay đã tái hiện lỗi tự lấy đồ khi tracking trở lại. Sau sửa, cả 3 bài `HeldLampRoomTests` đều qua. PlayMode thử cả hai tay từ vị trí cao hơn điểm cầm 17 cm, kiểm tra đúng vật, dịch chuyển lúc nhặt dưới 3 mm, nhấc 12 cm với sai số dưới 3 mm rồi nhả. Kịch bản trên Quest lấy được sách bằng tay phải và hộp bằng tay trái, sau đó đổi tay cầm sách sang trái và hộp sang phải trong lượt D và E. Không tăng bán kính chung và không thêm Rigidbody cho đồ trên bàn. Cần thử thật sự che khuất controller, cỡ bàn tay, lật sách cạnh radio và cầm sát mép bàn.

**Tệp.** `Scripts/Puzzle/{Grabbable,HandGrabber,LogbookController}.cs`, `Editor/Builders/{LampRoomBuilder,LampRoomDecorBuilder}.cs`, `Scenes/LampRoom.unity`, `Tests/PlayMode/Story/HeldLampRoomTests.cs`.

## 5. Rút và quẹt diêm

**Nguyên nhân.** Hành trình khay 60 mm từng nhân với tỷ lệ 0,052 của vật cha, thực tế chỉ trượt 3,12 mm. Que diêm đi theo vỏ. Dò tại một điểm mỗi khung hình và dùng tốc độ theo thế giới bỏ sót cử chỉ nhanh, có thể đánh lửa khi cả hai tay di chuyển cùng nhau. Các đoạn chạm rời nhau từng có thể cộng dồn.

**Hiện tại.** PuzzleTuning v6 → v7. Khay đi 40 mm theo vỏ đang di chuyển, mở ở 95% (38 mm). Que đi cùng khay. Khi khay mở, Trigger có thể chọn que. Điểm đầu que cách tâm 27,5 → 23 mm. Dò đoạn chuyển động tương đối dọc hai cạnh dài 52 mm, theo cả hai hướng. Khoảng cũ 20 mm chuyển thành dải từ −3 đến +12 mm theo pháp tuyến và ±14 mm ngang dải quẹt. Cần tiến ròng ít nhất 12 mm với tốc độ dọc từ 0,30 m/s và chuyển động chủ yếu dọc cạnh.

Lượt này loại bỏ việc nối hai lần chạm rời, quẹt khi hộp tự trở về, quẹt qua khoảng pause và sai số do thứ tự cập nhật hai tay. Một lượt hợp lệ tạo đốm lửa ấm ở đầu que tối đa 1 giây, tắt khi nhả, kèm tiếng quẹt và yêu cầu rung 0,3 trong 40 ms. **Diêm ẩm theo kịch bản.** Muốn thắp bấc phải dùng gương. Giữ cơ chế này để không bỏ qua câu đố.

**Bằng chứng và chi phí.** EditMode có trường hợp nhanh vượt qua cạnh giữa hai khung, chạm ngắn, sai hướng, quá chậm và trùng lặp. PlayMode thử cả hai cách đổi tay, kiểm tra cùng di chuyển không mở khay, yêu cầu rung đúng tay và hiệu ứng tắt khi nhả. Quest ghi nhận `tray=True`, `match=Match`, `strikes=1 sparks=True wick=False`. Ở lượt E, khi quẹt bằng tay trái, tín hiệu rung là 0,30 trong 40 ms, đỉnh bên phải bằng 0. Hiệu ứng sáng đã tắt tại lần đo sau 4 giây. Nguồn âm thanh chung đã phát trước khi quẹt, nên riêng cờ `sound=True` trên kính không chứng minh tiếng quẹt. Đã bổ sung test chờ hết tiếng kéo khay rồi kiểm tra nguồn từ im lặng sang phát ngay sau khi quẹt. Cả 3 bài PlayMode đều qua, xem `audio-isolated.json`. Dùng lại một mesh unlit, không thêm nguồn sáng động. Chưa đo tỷ lệ thành công của người dùng, độ lớn âm thanh hay cảm giác rung thực.

**Tệp.** Ngoài phần 4 còn có `Scripts/Puzzle/{LampPuzzle,LampPuzzleController,PuzzleTuning,StrikeDetector}.cs`, `Data/Tuning/PuzzleTuning.asset`, `Tests/EditMode/Puzzle/PuzzleMathTests.cs`.

## 6. Lực chèo và quãng đường

**Lịch sử.** Đối chiếu logic lực cản ở `42b3acd`, theo dõi tay ở `14d9518`, yêu cầu Grip ở `2328532`, tùy chọn giữ mái ở `99e4f97` và mã trên `e4e4c29`. Điều kiện lướt Easy cũ phụ thuộc vào ít nhất một tay còn kiểm soát mái. Thả cả hai tay khôi phục lực cản dọc đầy đủ. Chưa tìm thấy bằng chứng lực đẩy mỗi nhịp giảm khi vẫn giữ hai tay.

**Hiện tại.** Giữ thay đổi đã có trong `OarRig`. Hệ số lực cản dọc khi Easy thả cả hai mái và không phanh 1,0 → 0,65. Khi chủ động phanh hoặc dùng Realistic vẫn là 1,0. Không thay đổi thời gian tăng lực 0,1 giây, trần lực 115 N, khối lượng 155 kg, trần tốc độ 2,5 m/s và quay 30°/s. Không thêm bộ lọc làm trễ đầu vào.

**So sánh.** Nước phẳng, cùng BoatRig 72 Hz, hai tay, 10 chu kỳ dài 0,55 m, mỗi chu kỳ đẩy 1 giây và hồi 1 giây, sau đó trôi 4 giây. Cột trước dùng kết quả trước khi sửa điều kiện lướt từ lượt kiểm tra trước. Cột hiện tại đo lại ở lượt này.

| Easy | Trước | Hiện tại |
|---|---:|---:|
| Chu kỳ đầu | 1,133 m | 1,133 m |
| Quãng đường 10 chu kỳ | 32,747 m | 32,747 m |
| Bình quân mỗi chu kỳ, kể cả tăng tốc | 3,275 m | 3,275 m |
| Tốc độ cuối chu kỳ thứ 10 | 1,731 m/s | 1,731 m/s |
| Gia tốc đỉnh trên 0,1 giây | 1,306 m/s² | 1,306 m/s² |
| Trôi khi thả cả hai tay | 4,355 m | 5,073 m (+16,5%) |
| Tốc độ sau 4 giây thả tay | 0,634 m/s | 0,899 m/s |
| Giảm tốc đỉnh khi thả tay | 0,815 m/s² | 0,671 m/s² |
| Trôi khi giữ tay | 5,069 m | 5,069 m |

Mức tăng 16,5% chỉ áp dụng cho đoạn trôi sau khi buông tay. Với Realistic, vận tốc hành trình trong Editor 1,256–1,260 m/s, gia tốc đỉnh nhịp thường 0,769 m/s². Nhịp mạnh đạt tối đa 2,305 m/s. Chênh tốc độ giữa bước 72 và 144 Hz là 0,68%. Trong Easy, phanh từ 1,590 về 0,1 m/s mất 2,444 giây với mức giảm tốc đỉnh 1,986 m/s². Trên Quest trong lượt B, ba khoảng chèo không bị gián đoạn dài tổng cộng 18,01 giây đi được 22,33 m, tương đương khoảng 1,24 m/s theo độ dời. Đây là quỹ đạo lập trình sẵn với sóng Sea1.

**Riêng Realistic trên kính đang dùng.** So với bảng đo RowBoatEdit1 ngày 12/12 trong `docs/game/02-gameplay.md`, chưa tái hiện được mất lực khi dùng cùng kiểu nhịp. Đây là so sánh với kết quả đã lưu trong Git, chưa chạy lại gói cũ trên kính. Không thể dùng cải thiện ở Easy để kết luận đã khắc phục cảm giác chậm trong Realistic.

| Cùng kịch bản trên nước phẳng | RowBoatEdit1 ngày 12/12 | Editor ngày 18/12 |
|---|---:|---:|
| Tăng vận tốc từ nghỉ sau 1 nhịp hai mái | 0,648 m/s | 0,648 m/s |
| Vận tốc trung bình từng chu kỳ từ nhịp 9 | 1,256–1,259 m/s | 1,256–1,260 m/s |
| Quãng tiến mỗi nhịp ổn định, tính từ tốc độ trung bình × 2 giây | 2,512–2,518 m | 2,512–2,520 m |
| Đỉnh chèo mạnh trong 60 giây | 2,305 m/s | 2,305 m/s |
| Thả trôi từ 1,5 m/s đến 0,75 rồi 0,1 m/s | 2,806 và 10,986 giây | 2,806 và 10,986 giây |

Thân thuyền đời cũ hơn từng đạt khoảng 1,28 m/s khi chèo thường và 2,34 m/s ở đỉnh mạnh. So với mốc đó, mức chênh hiện tại khoảng 1,5–1,9%. Khác thân và khác ngày đo. Để kiểm tra phản hồi cụ thể của người chơi, cần ghi lại nhịp tay, khoảng di chuyển và thời gian giữ Grip giữa hai bản ở cùng cấu hình. Không cộng thêm lực bù cho mọi chế độ.

**Tệp và chi phí.** `Scripts/Rowing/OarRig.cs`, `Tests/PlayMode/Rowing/{EasyRowingTests,RowingScenarioTests}.cs`. Điều kiện cản dùng dữ liệu đã có. Bài đo vật lý riêng trong Editor ghi 0,176 ms/bước và 0 byte GC qua 600 bước. Số này không đại diện cho toàn bộ game hay CPU Quest. Tầm tay, tốc độ đổi nhịp, mất tracking và phanh thực vẫn cần kiểm tra riêng.

## 7. Ổn định và giảm khó chịu trong VR

**Nguyên nhân.** Mặc định None đã giữ ngang đường chân trời. Dao động thân thuyền, lực giật khi va chạm, xoay ngoài ý muốn và nhịp khung hình vẫn có thể gây khó chịu. Subtle trước đây truyền nhiều chuyển động hơn. Khi đổi cảnh và căn lại cùng lúc, hai hiệu ứng tối màn hình có thể ghi đè nhau hoặc căn lại khi màn hình mới tối một phần.

| Thiết lập | Trước → hiện tại |
|---|---|
| BoatTuning | v4 → v5 → v6. Damping cơ bản pitch/yaw/roll 300/320/300 → 375/320/375. `BoatBody.Step` tăng riêng cản yaw từ 320 lên 640 N·m·s/rad theo tốc độ từ 25,5 đến 30°/s |
| None (mặc định) | Giữ 0° nghiêng do thuyền, 0 mm nhấp nhô |
| Subtle | 25% → 12,5% góc nghiêng, giới hạn 2° → 1° mỗi trục. Nhấp nhô 100% → 50%, giới hạn ±30 → ±15 mm |
| Boat vignette | Có giá trị lưu nhưng thiếu điều khiển khi chèo → lựa chọn Off / Low / High trong Settings. Giữ Off mặc định theo thiết kế. Tùy chọn đi bộ riêng, mặc định Low |
| Vùng nhìn khi bật | Tăng dần khi vượt 2 m/s hoặc 20°/s, tối đa ở 2,5 m/s hoặc 30°/s. Từ 0 đến 100% mất ít nhất 0,2 giây, nhả hết 0,4 giây. Low giữ rõ tâm đến 30° và tối ở 45°. High dùng 22° và 36° |
| Fade và recenter | Tách lớp đổi cảnh, cắt cảnh, căn lại và chất lượng. Căn lại khi đã tối hoàn toàn. Xóa nghiêng còn sót khi rời ghế và bỏ vignette khi pause |

Giữ XR rig bám vị trí ngang và hướng của thân thuyền đã nội suy trong LateUpdate. Không lọc chuyển động đầu, thêm rung camera hay trễ xoay. Vignette chỉ xét chuyển động thuyền. Dùng lại vòng lưới và tắt renderer khi không cần. Thay đổi chất lượng khi đang pause dùng thời gian thực, không phụ thuộc timeScale.

**Bằng chứng.** Roll vật lý đỉnh khi chèo thường từ 0,111° về 0,103°. Thời gian ổn định từ 10° tăng 0,583 → 0,722 giây, vẫn dưới ngưỡng 3 giây. Thuyền đứng trên sóng đạt đỉnh 0,025 m/s, 1,26°/s và trôi ròng 0,002 m/s. Quay tại chỗ trên nước phẳng có đỉnh 28,986 → 26,841°/s và trung bình trong pha đẩy 21,027 → 20,597°/s. Một mái vẫn quay khoảng 17,1° mỗi nhịp. Trên Quest, thiết lập None ghi nhận độ nghiêng do game và thay đổi độ cao gốc XR bằng 0 ở độ chính xác ghi log khi đứng yên, chèo, xoay và trôi. Trước sửa, opacity sau khi căn lại trong lúc chuyển cảnh chỉ còn 0,931. Nay khung đầu của tư thế mới giữ ở 1,0. Khung đầu sau khi đổi bộ đệm mắt cũng được giữ đen. Cả 10 bài `RigFollowerTests` đều qua. Kết quả không đo được mức khó chịu của người chơi.

**Tệp.** `Scripts/Boat/{BoatBody,BoatTuning,BoatSettingsApplier,RigFollower,RigPoseMath}.cs`, `Data/Tuning/BoatTuning.asset`, `Scripts/Core/Comfort/ComfortVignette.cs`, `Scripts/Core/Flow/{GameFlow,ScreenFader}.cs`, `Scripts/Core/Settings/SettingsService.cs`, `Scripts/UI/{MenuControlId,PauseMenuView,SettingsEdits}.cs`, `Editor/Builders/MenuBuilder.cs`, `Prefabs/UI/PauseMenu.prefab`, `Scenes/Persistent.unity`, `Tests/EditMode/Boat/RigPoseMathTests.cs`, `Tests/PlayMode/{Boat/RigFollowerTests,Story/Sea1BareBoatHintTests,UI/PauseMenuFlowTests}.cs`.

### Kiểm tra quay gấp sau nhịp chèo

Một lần đo trên kính bị ngắt quãng báo 30,18°/s và `BoatLimits` đã can thiệp. Bộ giới hạn kiểm tra vận tốc trước khi Unity áp lực của bước vật lý mới. Lúc đảo chiều một mái khi thuyền còn đà, mô-men từ hai mái có thể đẩy vận tốc quay vượt 30°/s trước bước tiếp theo. Bài thử quay từ trạng thái nghỉ không bắt được trường hợp này. Bổ sung lực cản xoay tăng dần vào hệ số của thân thuyền. Không tác động tới bộ lọc đầu vào, vị trí camera hay lực cản dọc.

Bài thử dùng đúng nguồn nước Sea1. Mỗi loạt gồm 8 thời điểm bắt đầu rẽ cách nhau 0,25 giây cho mỗi bên. Trước khi lấy số, đã loại bỏ thử nghiệm để vùng giảm sóng đứng yên vì khi chạy vật lý bằng tay, `LateUpdate` không theo thuyền. Bài thử hiện đặt lại tâm vùng này theo từng bước vật lý.

| Bắt đầu rẽ sau | Vượt 30°/s trước → sau | Đỉnh °/s trước → sau | Đổi hướng trung bình sau 6 giây | Tốc độ đỉnh đoạn vào cua |
|---|---:|---:|---:|---:|
| Chèo thường 6–7,75 giây | 4/16 → 0/16 | 30,307 → 27,201 | 67,22 → 65,70° | 1,394 m/s cả hai |
| Chèo mạnh 6–7,75 giây | 16/16 → 0/16 | 31,593 → 28,484 | 70,16 → 67,94° | 2,156 m/s cả hai |
| Chèo mạnh 16–17,75 giây | Chỉ thử sau sửa, 0/16 | 28,659 | 68,51° | 2,335 m/s |

Trong 32 lượt ghép cặp, số bước phải ép vận tốc về trần giảm từ 337 xuống 0. Độ xoay trong 6 giây giảm 2,3% và 3,2%. Cả 48 lượt mới đều rẽ đúng bên, không can thiệp giới hạn và mức giảm tốc khi rẽ tối đa 1,223 m/s². Chi phí thêm một phép nội suy và nhân mỗi bước. Ở tốc độ xoay dưới 25,5°/s hệ số cũ giữ nguyên.

## Lỗi phát hiện thêm trên hành trình

- **Tay trên Android.** Bản đo đầu tiên báo `Non-Legacy animations cannot be sampled outside the Editor without an Animator` khi lấy tư thế tay trong intro, chèo và phòng đèn. Kiểm tra Unity thấy cả bốn gốc tay thiếu Animator. Builder nay tạo thành phần này trên gốc, không chạy tự động. Cập nhật prefab XR và scene Intro. Bản đo sau sửa chạy qua cả ba cảnh mà không còn lỗi. Kiểm tra ngón tay thật và tư thế ôm radio vẫn cần người đeo. Tệp gồm `Editor/Builders/PlayerRowingVisualBuilder.cs`, `Prefabs/XRRig.prefab`, `Scenes/Intro.unity`, `Tests/EditMode/Art/Quest3ArtPrefabTests.cs` và `Tests/PlayMode/Story/IntroHandsTests.cs`.
- **Radio sau khi pause.** Nút A có thể đi vào thu hoặc gửi khi menu đang mở. Nay hủy đoạn đang thu, giữ yêu cầu đã gửi trong thời gian pause menu, đợi nhả nút rồi mới nhận lần nhấn mới. Kiểm tra không dùng microphone thật hoặc gửi giọng nói. Tệp gồm `Scripts/Radio/{FatherRadio,PushToTalkGate}.cs`, `Tests/EditMode/Radio/RadioVoicePipelineTests.cs`, `Tests/PlayMode/Story/Sea1BareBoatHintTests.cs`.
- **Từ ghế lên bờ.** Đã đối chiếu `Shore/WalkBody`, `Boat/RigFollower` và `Core/Settings/GameSettings` trong `Scripts`. Scene Persistent đang giữ `stickWalking = 0`, cài đặt v1 giữ `TurnMode.None`. Game không thêm di chuyển hoặc xoay bằng stick. Ở tư thế đứng, rig theo hướng ngang của thân và giới hạn tốc độ bám theo thay đổi độ cao mặt đất ở 0,6 m/s với độ trễ tối đa 0,35 m. Cần kiểm tra riêng lúc người chơi vừa đổi tư thế thật vừa chuyển cảnh.
- **Tài liệu thiết kế.** Đã đối chiếu và giữ cập nhật tại `docs/game/{01-concept,02-gameplay,03-content,05-audio,06-ui-ux,07-comfort,09-performance,13-assets-list}.md`.

## Bằng chứng trên Quest 3

**Cách chạy.** Các APK đo chạy trên Quest 3 đặt yên, không có người đeo hoặc cử động tay thật. Dùng `RowingScenarioRunner` để chèo Realistic, `InputGateway.SimulateHand` để lấy đồ và phát tín hiệu kết thúc intro và cập bến. Đường đi qua toàn bộ câu chuyện được thử riêng trong Editor. Bản chơi thông thường chỉ dùng để kiểm tra mở ứng dụng và lấy lại focus trên kính.

**Cách đọc số đo.** Chỉ lấy cửa sổ có kích thước mắt hợp lệ, có ít nhất một khoảng VrApi đủ một giây và thời gian game lệch đồng hồ thực tối đa 0,05 giây. Thiết bị thường tự ngủ sau khoảng 15 giây vì không có người đeo. Không vô hiệu hóa cảm biến đeo hay thay đổi cấu hình nghỉ của kính. Nhiều đoạn bị ngắt khi ngủ đã bị loại, nhưng đoạn ngay sau khi thức dậy vẫn có thể lọt qua bộ lọc. Mỗi mẫu VrApi dùng `App` cho thời gian GPU của ứng dụng theo [định nghĩa của Meta](https://developers.meta.com/vr/documentation/unity/ts-logcat-stats/). `GPU%` cho biết mức sử dụng GPU. Phân vị của các mẫu một giây không cho biết khung riêng lẻ chậm nhất.

**Lượt B.** Bản đo này có trước các thay đổi cuối về lấy lại tracking, giữ thêm khung tối, sửa LOD của đèn dầu và đá, cũng như xử lý xoay khi chèo mạnh. Bảng loại menu, intro và các đoạn chèo 0, 3, 5 bị ngắt. Cột `long` đếm khung Unity trên 20,83 ms. Unity và compositor đo tại các điểm khác nhau.

| Cảnh | Khung Unity / giây | long | Đỉnh khung Unity | Số mẫu VrApi | FPS / mục tiêu 72 | Stale / Tear |
|---|---:|---:|---:|---:|---:|---:|
| Đứng yên ngoài biển | 576 / 8,00 | 0 | 16,77 ms | 7 | 69–73 | 7 / 0 |
| Chèo thẳng, ba đoạn | 1.297 / 18,01 | 0 | 15,11 ms | 15 | 72–73 | 4 / 1 |
| Xoay | 433 / 6,01 | 0 | 15,51 ms | 5 | 72–73 | 0 / 0 |
| Thả trôi | 432 / 6,00 | 0 | 15,30 ms | 5 | 72–73 | 3 / 0 |
| Vào phòng đèn | 503 / 7,02 | 1 | 26,62 ms | 6 | 34–73 | 5 / 1 |
| Sau khi quẹt diêm | 360 / 5,00 | 0 | 15,04 ms | 4 | 72–73 | 0 / 0 |

Mẫu 34/72 xảy ra ngay sau khi thiết bị thức dậy và vào phòng đèn. Các mẫu cuối phòng đạt 72–73/72. Lượt C có 10 khoảng xoay trái và phải đạt 72–73/72, không có khung cũ hoặc xé hình. Khi vừa thức dậy trong lúc chèo mạnh có một mẫu 42/72. Thiếu mốc kết thúc sau quẹt diêm ở lượt C, nên không tính đoạn đó.

**Lượt D.** Bật vignette Low trong RAM. Vòng tối đạt hệ số 0,554 khi chèo mạnh và 0,874 trong cú rẽ phải. Đỉnh khi rẽ phải là 28,74°/s, không có lần giới hạn nào. Khi chèo tiếp sau rẽ lại xuất hiện đỉnh 32,92°/s và đến cuối lượt quay trái bộ đếm ghi 33 lần. Lượt này không ghi vị trí, nên chưa thể gán chắc vật đã va chạm. Kết quả dẫn đến bài thử phao và cọc trong mục 2. Bỏ số thống kê `over12.5` của lượt D vì mã đo cũ so sánh giây với ngưỡng mili giây.

**Lượt E, mã gameplay cuối.** Giữ thiết lập Subtle trên kính và chỉ bật Low cho vignette của thuyền trong RAM. Thuyền đi từ tutorial Grip đến Done sau 23 nhịp ghi nhận. Trong đoạn chèo ngay sau khi quay phải, đỉnh quay 32,92 → 9,76°/s. Tâm thuyền tới gần tâm phao nhất 1,503 m theo mặt ngang. Ở đoạn quay trái là 1,453 m. Không có lần can thiệp giới hạn nào trong toàn bộ đường chạy. Dữ liệu D thiếu tọa độ và hai lượt có thời điểm ngủ khác nhau nên đây là đối chiếu theo cùng kịch bản, không phải cùng một va chạm vật lý.

Chèo mạnh đi 13,00 m trong 7,25 giây, đỉnh 2,28 m/s. Hai lượt rẽ đạt 28,74 và 25,89°/s. Độ nghiêng dọc tối đa của rig 0,0682°, ngang 0,2386° và độ cao thay đổi nhiều nhất 2,90 mm so với vị trí nghỉ. Vignette Low đạt hệ số 0,555 khi chèo mạnh, 0,874 lúc rẽ phải và 0,589 lúc rẽ trái. Hiệu ứng về 0 khi thả trôi. Các số tư thế bao gồm đoạn có ngủ và thức, nên chỉ là đỉnh ghi nhận được. Không ghi tư thế đầu qua thấu kính.

| Cảnh trong E | Khung Unity / giây | long | Đỉnh khung Unity | Số mẫu VrApi | FPS / mục tiêu 72 | Stale / Tear |
|---|---:|---:|---:|---:|---:|---:|
| Đứng yên ngoài biển | 359 / 5,02 | 1 | 25,28 ms | 4 | 68–73 | 10 / 0 |
| Chèo thẳng lần đầu | 432 / 6,01 | 1 | 29,98 ms | 5 | 71–73 | 2 / 0 |
| Chèo mạnh | 522 / 7,25 | 0 | 16,60 ms | 6 | 72–73 | 0 / 0 |
| Chèo sau rẽ, gần phao | 468 / 6,50 | 0 | 16,18 ms | 6 | 72–73 | 0 / 0 |
| Thả trôi | 432 / 6,00 | 0 | 16,22 ms | 5 | 72–73 | 0 / 0 |
| Sau khi quẹt diêm | 288 / 4,00 | 0 | 16,10 ms | 3 | 72 | 0 / 0 |

Không tính menu, intro, đoạn chèo thứ hai, cả hai lượt rẽ và thời gian mới vào phòng đèn trong bảng FPS của lượt E. Các lượt rẽ bị ngắt, có khung tới 642 ms. Trong những đoạn liền mạch trên, giá trị GPU ứng dụng cao nhất đọc qua OVRPlugin là 10,729 ms. Các lần đọc có thể lặp lại cùng một mẫu. CPU của ứng dụng báo tới 14,163 ms khi vừa vào biển. Không dùng phân vị của các lần đọc này để suy ra thời gian từng khung.

| Bản đo | Số khoảng VrApi | App trung bình / p95 / cao nhất (ms) | Khung cũ / xé hình |
|---|---:|---:|---:|
| B | 42 | 8,82 / 10,52 / 10,54 | 19 / 2 |
| C | 33 | 9,75 / 10,30 / 11,46 | 25 / 1 |
| D | 29 | 9,58 / 10,28 / 10,29 | 4 / 0 |
| E | 29 | 9,81 / 10,72 / 10,73 | 12 / 0 |

Không thể kết luận đã giữ 72 Hz liên tục hoặc đạt tiêu chuẩn GPU 12,5 ms mỗi khung của dự án. Các đường chèo, thời gian thức và thời điểm chuyển cảnh khác nhau. Không dùng các lượt này để quy mức tăng giảm GPU cho từng thay đổi.

## Bản chơi thường và dữ liệu trên kính

**APK đã cài.** `TheSevenLights-Quest3.apk`, Android ARM64, 0.1.0 (1), 259.757.569 byte, khoảng 247,72 MiB. Build dùng cấu hình release của dự án và chứng chỉ Android Debug, chữ ký v2 hợp lệ. Đây là bản thử nội bộ. Không thay gói ứng dụng, chứng chỉ hay cấu hình phát hành cửa hàng. Đã xác nhận APK không có mã đo thử trong metadata IL2CPP. Bài kiểm tra âm thanh bổ sung chỉ thuộc assembly test của Editor. SHA-256 ở ổ đĩa và trên kính đều là `7cdea28a9e2671a6ea4df36262ecf2d16a3b7e79f538066a63bdb4c992461684`.

**Dữ liệu.** Cài đè bằng `adb install -r`, không gỡ ứng dụng. 9 lần đọc mã băm đều giữ nguyên `save.json` (bắt đầu bằng `b73a4635`). `settings.json` đổi từ `a3fdad60` sang `539daec2` giữa hai phiên USB, không xác định được nguồn thay đổi. Sau khi kết nối lại, bản thường tạm, bản đo E, bản thường cuối và thao tác ngủ rồi thức đều giữ nguyên giá trị mới. Khi chụp menu, kính đang ở Realistic, Boat motion Subtle, Boat vignette Off và Walking vignette Low. Để giảm dao động tối đa, đề xuất thử None và Boat vignette Low. Bộ đo không ghi đè lựa chọn của người chơi.

**Mở lại ứng dụng.** Mở từ trạng thái nguội thành công. Sau khi kính tự ngủ rồi thức, XR lấy lại focus, menu hiển thị ở cả hai mắt. Hai mẫu đầu sau khi thức báo 35 và 43 FPS, 13 mẫu sau báo 72–73 cho mục tiêu 72. Trong 15 mẫu có 9 khung cũ và 2 lần xé hình. Có cảnh báo định dạng dữ liệu foveation và một dòng lỗi giao dịch khung hình OpenXR lúc khôi phục. Chưa có bằng chứng giữ nhịp liên tục ngay khi đeo lại. Không có lỗi C# hay crash trong log đã lọc.

**Cảnh báo hình ảnh.** Build còn một cảnh báo SSAO. Đã đối chiếu `ProjectSettings/QualitySettings.asset`, Android mặc định dùng Mobile ở chỉ số 0. Chỉ thấy SSAO trong renderer PC. Không sửa đường dựng hình PC theo cảnh báo này. Đối với tăng nét, log đã có `ShrpLCnt=1` ngay cả trước lúc OVRManager khởi tạo trong một lượt. Các cờ ghi đè bộ lọc và độ phân giải của hệ thống kiểm tra được đều trống. Đã chuẩn bị so sánh bật/tắt cùng góc nhìn nhưng bỏ qua trước khi cài do không còn đủ log để xác nhận kính chưa được dùng lại. Không khẳng định nguyên nhân mờ đã hết. [Tài liệu Meta về lọc lớp hiển thị](https://developers.meta.com/vr/documentation/unity/unity-ovroverlay/) cũng lưu ý chi phí GPU của bộ lọc. Không ép tăng scale hay dùng bộ lọc Quality.

## Đối chiếu và chạy lại

**Kết quả chung.** `VERIFY OK`. Meta XR Simulator qua 7 kiểm tra hiển thị và 12 kiểm tra tay, mái chèo và phản hồi rung. Ở RowingPool, Simulator báo 1680 × 1760, scale 1, pipeline MSAA 4× và bộ đệm mắt 1×. Số MSAA 4× của thiết bị thật ở mục 3 lấy từ chính Quest 3.

**Unity Editor.** Biên dịch sạch, kiểm tra tài liệu đạt, 0 lỗi console ở bước tiền kiểm. EditMode qua 1.107 bài. PlayMode chạy 572,2 giây, 138 bài đạt, 0 lỗi, 1 bài không kết luận. `InputGatewayNoXrTests.NoXrDevice_HandsUntracked_NoErrors_SimulationStillWorks` cần chạy khi không có XR, trong khi Meta XR Simulator đang hoạt động. Không tắt XR hoặc nới điều kiện của test. Bộ PlayMode bao gồm 32 bài vật lý chèo, 14 bài menu, 10 bài bám rig và 3 bài cầm đồ ở phòng đèn. Lint còn một cảnh báo tên tệp có sẵn do `LampRoomDecorBuilder.cs` chứa một phần của lớp `LampRoomBuilder`. Kiểm tra khoảng trắng của C#, tài liệu đã theo dõi và asset cấu hình đạt. Unity tự sinh 21 dòng có khoảng trắng ở trường trống trong PauseMenu, XRRig và Intro. Hai tệp metadata mới của WetWood và G00 cũng có ba trường trống do Unity ghi ở mỗi tệp. Không chỉnh YAML bằng tay.

**Bộ hồi quy phao và cầu.** 78 đường thử lại trong lần chạy PlayMode cuối đạt đỉnh 2,05 m/s, tăng tốc 1,376 m/s², giảm tốc 2,958 m/s² và quay 25,66°/s, không có lần ép giới hạn. 66 lượt cần lùi, lùi ít nhất 1,64 m. Đây là lượt chạy khác với phép đo mở rộng 336 đường. Đỉnh giảm tốc của cả hai bộ sát mốc 3 m/s², nên ưu tiên thử chéo cọc, vừa kéo vừa xoay và quạt mái lệch nhau khi có người đeo.

**Hành trình trong PlayMode.** Bài `Chapter1_OneRun_StatesInOrderAndDurationsInBands` chạy ở tốc độ thời gian thật, tổng 398,9 giây từ intro qua credits về Start. Intro 20,6 giây, lên thuyền và học 19,5 giây, đi biển gồm rẽ sai và theo tiếng chuông 116,8 giây, vào bến 0,55 m/s. Thứ tự thẻ đã thấy là G00, G01, G04. Người chơi giả lập hỏi radio, chờ gợi ý, mở khay, lấy que, quẹt diêm, dùng gương, lắp ba vòng rồi chỉnh thấu kính. Câu đố mất 152,7 giây. Các đoạn thắp đèn, kỷ vật, hồi ức, kết và credits đều nằm trong khoảng thời gian kiểm thử. Bài trọn chương dùng tín hiệu và phương thức mô phỏng một số thao tác. Việc tự cầm đồ được thử riêng qua `InputGateway`.

Các tệp nằm trong `Builds/android/quest3-review-1218/`. Gói `evidence.zip` có báo cáo, danh sách tệp và SHA-256 trong `changes.tsv`, kết quả Unity, kiểm kê collider, các phép đo theo cảnh, ảnh menu hai mắt, mã băm thiết bị và mã đo ở dạng văn bản. Tệp `gameplay-samples.txt` và `gameplay-intervals.txt` là lượt B. C, D, E có chữ cái tương ứng trong tên tệp. Không đóng gói nội dung save, thiết lập cá nhân, APK đo hay log toàn hệ thống.

Để kiểm tra lại số đo đã lưu, giải nén rồi chạy `python3 verify-evidence.py` tại thư mục đó. Lệnh chỉ kiểm tra các bản ghi. Để chạy lại trong Unity, mở dự án bằng đúng phiên bản Editor, bật Meta XR Simulator, rồi từ thư mục dự án chạy `../unity-vr-kit/skills/unity-verify/scripts/verify.sh --playmode`. Bài 336 lượt là kiểm tra mở rộng một lần, không nằm trong lệnh này. Dự án giữ 78 lượt để bắt hồi quy.

Trong `changes.tsv`, 20 tệp đã sửa trước giữ cùng nội dung, 29 tệp đã sửa trước được chỉnh thêm, 3 tệp chưa được Git theo dõi có từ đầu. Nhóm `new-to-review` gồm 35 đường dẫn mới xuất hiện trong danh sách thay đổi của lượt này, bao gồm cả tệp cũ được chỉnh lần đầu và tệp mới. Xác định phần chênh bằng trạng thái Git và bản diff lưu trước khi làm. Không commit.

## Checklist nghiệm thu bằng người đeo Quest 3

Ghi mã APK, tay thuận, cách đeo, mức đồ họa và cài đặt comfort trước khi thử. Dừng nếu thấy khó chịu. Giữ không gian trống quanh hai tay và ưu tiên thử ngồi.

- [ ] Bắt đầu với **Boat motion = None**. Thử **Boat vignette = Low** trước, tăng lên High khi quay nếu cần. So sánh với Off, không đổi nhịp chèo hoặc tư thế đồng thời.
- [ ] Hoàn tất tutorial, quay lại menu và Start thêm hai lần. Kiểm tra Grip hai tay, chèo thẳng, quay và radio. Pause giữa mỗi chặng rồi Continue. Thử cả Restart Checkpoint và New Journey với dữ liệu có sẵn.
- [ ] Đứng yên trên sóng, nhìn chân trời, xoay đầu và nghiêng người. Chèo, quay tại chỗ, thả trôi, phanh, lùi, recenter, tháo kính rồi đeo lại. Không được giật, nghiêng dư, chuyển cảnh lộ hoặc đen màn hình. So sánh với Subtle. Kiểm tra cả lên bờ và vào phòng đèn.
- [ ] Tiếp cận hai bến, khe cọc, phao, sàn, bậc, cầu nối, đá A/B/C, rạn, đảo, vòm, làng gỗ, xuồng và thuyền buồm. Dùng mũi, đuôi, hai mạn và góc xiên. Thử thả trôi, vận tốc hành trình và gần trần. Giữ chèo ở góc hẹp rồi tự chèo lùi. Ghi điểm vướng, xuyên, bật, xoay giật và va chạm vô hình.
- [ ] Chèo 10 chu kỳ cùng biên độ theo nhịp 1 giây đẩy, 1 giây hồi. Đo thời gian, quãng đường và 4 giây trôi khi giữ so với thả Grip. Thử Easy, Realistic, phanh Trigger, đổi bên chèo, bắt lại mái và cập bến.
- [ ] So cùng góc nhìn giữa bản cũ và mới với cùng độ vừa của kính. Đọc menu, G00, chữ trong sách, xem đầu diêm, đường cầu, tháp xa và dây buồm ở tâm lẫn ngoại vi. Kiểm tra rung cạnh, viền sáng và độ rõ khi quay đầu. Thử Medium, High, Low và đổi mức trong pause.
- [ ] Mỗi tay lấy sách và hộp 10 lần từ trên, trước, cạnh và sát radio/can dầu. Kiểm tra đúng vật, chuyển động lúc cầm, xoay, nhả, lật trang, che controller rồi đưa lại vào tầm nhìn. Giữ Grip hoặc Trigger xuyên qua pause. Kiểm tra A không tự hỏi radio.
- [ ] Đổi tay giữ hộp, mở khay, nhả Trigger rồi lấy que. Quẹt hai phía, hai hướng, ghi tỷ lệ thành công mỗi 10 lượt. Thử chạm nhẹ, rung, kéo chậm, đưa hai tay cùng nhau và quẹt hụt. Kiểm tra một lần phát lửa, tiếng quẹt, rung đúng tay, tắt lửa và lời gợi ý về gương.
- [ ] Hoàn tất giải đố, hồi ức, credits và quay lại Start. Đo ít nhất 15 phút với kính đang đeo, không cắm nguồn. Theo dõi khung hình trễ, nhiệt, CPU và GPU thực ở bến đông vật thể, khi va chạm, trong phòng đèn và khi đổi cảnh. Mục tiêu của dự án là 72 Hz và GPU ứng dụng ≤12,5 ms.
