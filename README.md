# The Seven Lights: A Keeper's Story

Game VR một người chơi cho **Meta Quest 3 / 3S** (chạy thẳng trên kính, không cần PC). Người con nhận chiếc radio của
cha, chèo thuyền ra hải đăng, giải câu đố thắp đèn và mở lại một ký ức của cha. Bản demo là Chương 1, chơi từ đầu đến
cuối trong khoảng 6–8 phút, chơi ngồi.

- Nền tảng: Quest 3 / 3S standalone (Android), 72 Hz
- Engine: Unity 6000.3.29f1 (6.3 LTS), URP 17.3, OpenXR 1.16.1, Meta XR Core SDK + Interaction SDK 210.0.0
- Radio: bản demo dùng lời cha thu sẵn, **không cần mạng và không cần API key**

---

## 1. Cài và chạy file APK (cách nhanh nhất)

### Cần chuẩn bị

| Thứ cần có | Ghi chú |
|---|---|
| Kính Meta Quest 3 hoặc 3S, pin trên 50 % | Hai tay cầm đã ghép đôi |
| File `TheSevenLights-AKeepersStory.apk` | File nộp kèm bài, hoặc tự build theo mục 3 (`Builds/android/TheSevenLights-AKeepersStory.apk`) |
| Máy tính (Windows / macOS / Linux) có `adb` | Cài [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools); kiểm tra bằng `adb version` |
| Cáp USB-C truyền dữ liệu | Cáp chỉ sạc sẽ không hiện thiết bị |
| Tài khoản Meta đã bật nhà phát triển | Làm một lần, xem bước 1 |

### Bước 1 — Bật chế độ nhà phát triển (chỉ làm một lần)

1. Đăng nhập tài khoản Meta trên trang <https://developers.meta.com/horizon/> và tạo (hoặc tham gia) một tổ chức
   nhà phát triển.
2. Mở ứng dụng **Meta Horizon** trên điện thoại đã ghép với kính → **Thiết bị (Devices)** → chọn kính →
   **Cài đặt kính (Headset settings)** → **Chế độ nhà phát triển (Developer mode)** → bật.
3. Khởi động lại kính.

### Bước 2 — Cho phép máy tính gỡ lỗi qua USB

1. Đeo kính, cắm cáp USB-C nối kính với máy tính.
2. Trong kính hiện hộp thoại **Allow USB debugging?** → chọn **Always allow from this computer** → **OK**.
3. Trên máy tính kiểm tra:

   ```bash
   adb devices
   ```

   Kết quả đúng: một dòng số serial kèm chữ `device`. Nếu là `unauthorized`, đeo kính lên và chấp nhận lại hộp thoại;
   nếu không có dòng nào, đổi cáp hoặc cổng USB.

### Bước 3 — Cài APK

```bash
adb install -r TheSevenLights-AKeepersStory.apk
```

Chờ đến khi in ra `Success` (file khoảng 249 MiB, mất 30–60 giây). `-r` cho phép cài đè lên bản cũ.

> Nếu báo `INSTALL_FAILED_UPDATE_INCOMPATIBLE` (bản cũ ký bằng khóa khác), gỡ bản cũ rồi cài lại:
>
> ```bash
> adb uninstall com.UnityTechnologies.com.unity.template.urpblank
> adb install TheSevenLights-AKeepersStory.apk
> ```

### Bước 4 — Mở game

- **Trong kính:** **Thư viện ứng dụng (Library)** → bộ lọc ở góc trên bên phải → **Nguồn không xác định (Unknown
  Sources)** → **The Seven Lights: A Keeper's Story**.
- **Hoặc từ máy tính:**

  ```bash
  adb shell monkey -p com.UnityTechnologies.com.unity.template.urpblank -c android.intent.category.LAUNCHER 1
  ```

Có thể rút cáp sau khi cài; game không cần máy tính hay mạng để chạy.

### Trước khi chơi

- Ngồi trên ghế không có tay vịn, đủ chỗ dang hai tay sang hai bên để chèo; chọn ranh giới **Đứng yên (Stationary)**.
- Đeo kính, nhìn thẳng ra trước rồi **giữ nút Meta** trên tay cầm phải để căn lại hướng nhìn.
- Game chạy liền một mạch từ đoạn mở đầu đến đoạn kết, không có màn hình menu chính.

---

## 2. Cách chơi

| Việc | Thao tác trên tay cầm Quest 3 |
|---|---|
| Cầm / thả đồ vật (mái chèo, radio, hộp diêm, gương, mảnh thấu kính, khung đèn, hộp nhạc, sổ tay) | Giữ **Grip** (nút bên hông) để cầm, nhả để thả. Đồ vật trong tầm tay sáng lên và rung nhẹ |
| Chèo thuyền | Giữ **Grip** cả hai tay trên hai cán chèo, đẩy cán về phía trước rồi kéo về như chèo thật. Đẩy mạnh tay phải → mũi thuyền rẽ trái, và ngược lại |
| Lùi / phanh thuyền | Giữ **Trigger** (cò) trong khi chèo |
| Thao tác nhỏ (kéo ngăn hộp diêm, lấy và quẹt diêm, vặn chìa hộp nhạc, lật trang sổ) | **Trigger** |
| Hỏi cha qua radio (xin gợi ý) | Giữ **A**, thả ra để gửi. Không cần cầm radio trên tay |
| Đi bộ trên bến | Cần analog **trái** (chỉ sau khi lên bờ) |
| Bước lên bến / xuống thuyền | Bấm **A** khi tay cầm vừa rung báo có thể bước |

Diễn tiến Chương 1: đoạn mở đầu (xem, không cần thao tác) → lên thuyền, cha hướng dẫn chèo → chèo tới hải đăng thứ
nhất → cập bến, vào phòng đèn → câu đố thắp đèn (quẹt diêm không lên lửa; xoay gương để tia nắng chạm bấc; lắp 3 mảnh
thấu kính; xoay thấu kính về phía biển) → đèn sáng, hộp nhạc lộ ra → vặn chìa hộp nhạc → ký ức 360° → đoạn kết.

Bị kẹt ở bước nào thì giữ **A** để hỏi cha; cha gợi ý từ nhẹ đến rõ dần.

---

## 3. Mở project và tự build APK

### Cần chuẩn bị

1. **Unity Hub** và **Unity 6000.3.29f1** đúng bản này (Hub → Installs → Install Editor → Archive nếu không có trong
   danh sách), kèm module **Android Build Support** với cả **OpenJDK** và **Android SDK & NDK Tools**.
2. **Git**. Máy cần mạng ở lần mở đầu tiên để Unity tải package (Meta XR lấy từ registry
   `https://npm.developer.oculus.com`, đã khai báo trong `Packages/manifest.json`).

### Lấy mã nguồn và mở project

```bash
git clone git@git.bssgroup.vn:bss-group-hackaithon-2026/hackathon-the-kernels/the-seven-lights.git
```

Unity Hub → **Add** → **Add project from disk** → chọn thư mục vừa clone → mở bằng 6000.3.29f1. Lần mở đầu tiên Unity
import toàn bộ asset, mất 10–30 phút tùy máy. Nếu Meta XR hỏi về Project Setup Tool, không cần sửa gì: project đã
được thiết lập sẵn.

### Build APK

1. **File → Build Profiles** → chọn **Android** → **Switch Platform** (bỏ qua nếu Android đã là nền tảng hiện tại;
   lần chuyển đầu mất vài phút).
2. Kiểm tra danh sách scene đã bật đủ 6 scene, `Persistent` đứng đầu: `Persistent`, `Intro`, `LampRoom`,
   `Memory360`, `RowingPool`, `Sea1` (đều nằm trong `Assets/_Game/Scenes/`).
3. Bấm **Build**, lưu ra `Builds/android/TheSevenLights-AKeepersStory.apk` (thư mục `Builds/` không đưa lên git). Hoặc **Build And Run**
   khi kính đang cắm cáp để Unity tự cài và mở game.
4. Cài lên kính theo mục 1, bước 3–4.

### Chạy thử trong Unity Editor

Mở `Assets/_Game/Scenes/Persistent.unity` rồi bấm **Play**: game tự nạp đoạn mở đầu và chạy cả chương. Cần một trong
hai cách hiển thị VR:

- **Windows + Quest qua Meta Horizon Link** (cáp hoặc Air Link): bật Link trong kính trước khi bấm Play.
- **Không có kính (Windows hoặc macOS):** **Meta → Meta XR Simulator → Activate**, rồi bấm Play.

Mở thẳng một scene khác (ví dụ `Sea1` hoặc `LampRoom`) cùng với `Persistent` thì game chạy tiếp từ phần đó của chương.

### Quay video cả chương mà không cần chơi

Khi Unity Editor đang mở project (không ở Play mode) và máy có `ffmpeg`:

```
tools/video/record-chapter.sh            # mặc định 1920x1080, 30 fps, góc nhìn dọc 80°
tools/video/record-chapter.sh --size 1280x720 --fps 60 --fov 90
```

Script chạy kịch bản tự chơi cả chương (`Chapter1ScenarioTests`: người chơi giả lập chèo thuyền và giải câu đố), ghi
hình từ vị trí đầu người chơi kèm âm thanh của game, rồi ghép thành `Builds/video/chapter1-<ngày giờ>/chapter1.mp4`.
Kết thúc bằng dòng `VIDEO OK <file>`. Lưu ý: hình ảnh do Editor trên máy tính vẽ (không phải GPU của kính), chạy lâu
hơn thời lượng chương vì mỗi khung hình được vẽ và nén riêng, và các thao tác câu đố là giả lập nên không thấy bàn tay
cầm đồ vật.

---

## 4. Xử lý sự cố

| Hiện tượng | Cách xử lý |
|---|---|
| `adb devices` không thấy kính | Đổi cáp USB-C có truyền dữ liệu; đeo kính và chấp nhận **Allow USB debugging**; kiểm tra Developer mode đã bật |
| Không thấy game trong Thư viện | Chọn bộ lọc **Nguồn không xác định (Unknown Sources)** |
| Thế giới bị lệch, mái chèo nằm sai chỗ so với tay | Ngồi thẳng, nhìn ra trước, giữ nút **Meta** để căn lại |
| Màn hình đen vài giây giữa các phần | Bình thường: chuyển cảnh luôn mờ dần qua màu đen để không chóng mặt |
| Unity báo lỗi package Meta XR khi mở project | Kiểm tra mạng tới `npm.developer.oculus.com`, rồi **Window → Package Manager → Refresh** |
| Gỡ game | `adb uninstall com.UnityTechnologies.com.unity.template.urpblank`, hoặc trong kính: Thư viện → ⋯ → Gỡ cài đặt |

---

## 5. Thư mục chính

| Đường dẫn | Nội dung |
|---|---|
| `Assets/_Game/` | Toàn bộ mã nguồn, scene, prefab, dữ liệu của game |
| `Assets/_Game/Tests/` | Kiểm thử EditMode và PlayMode (Unity Test Runner) |
| `Art/` | File nguồn Blender và texture trước khi đưa vào Unity |
| `docs/game/` | Tài liệu thiết kế game; mục lục ở `docs/game/README.md` |
| `tools/` | Script hỗ trợ (âm thanh, art, kịch bản kiểm thử) |
