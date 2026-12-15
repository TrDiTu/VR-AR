# AR Vật lý 11

Ứng dụng thực tế tăng cường (AR) cho chương **Dao động**, Vật lý 11. Học sinh hướng camera điện thoại vào hình minh họa trong sách giáo khoa, ứng dụng sẽ hiện mô hình thí nghiệm 3D chuyển động, video bài giảng và số liệu trực tiếp ngay trên trang sách. Ứng dụng cũng có chế độ học **không cần sách** với mô hình 3D xoay được và mô phỏng 2D chỉnh được thông số.

- **Nền tảng:** Android (ARM64, Android 11 / API 30 trở lên), chỉ màn hình dọc
- **Package:** `vn.eightxedu.vatly11.ar`
- **Engine:** Unity 6000.3.21f1, URP, Vuforia Engine 11.4.4

## Tính năng

### Quét sách (AR)
- Nhận diện 6 trang sách (database Vuforia `TestVatLy11`) rồi hiện mô hình 3D và video lên đúng trang.
- Tên bài hiện ở thanh trên. Thanh dưới có các nút **Xem lại** video, **Thuyết minh**, và **📈 Số liệu**.
- Khi camera rời trang, video tạm dừng. Khi nhìn lại trang, video phát tiếp từ chỗ đã dừng.
- Bảng **số liệu trực tiếp**: li độ, vận tốc, gia tốc, chu kỳ… kèm đồ thị theo thời gian và nút chạy lại thí nghiệm.
- Tắt/bật tiếng (trạng thái được lưu lại). Có hướng dẫn khi chưa nhận ra trang, và hướng dẫn cấp lại quyền camera nếu người dùng từ chối.

### Xem không cần sách
- Danh sách 6 bài học. Mỗi bài có tối đa 3 chế độ: **Mô hình 3D**, **Mô phỏng 2D**, **Video**.
- **Mô hình 3D:** kéo để xoay, chụm hai ngón để phóng to, chạm đúp để về góc nhìn ban đầu. Mô hình tự nằm vào phần màn hình không bị giao diện che.
- **Mô phỏng 2D:** mỗi bài có một mô phỏng chỉnh được bằng 3–4 thanh trượt. Hình vẽ, đồ thị theo thời gian và 4 số liệu cập nhật ngay. Có nút tạm dừng, chạy lại và phát chậm ×¼.

  | Mô phỏng | Thanh trượt | Số liệu |
  |---|---|---|
  | Con lắc lò xo | khối lượng *m*, độ cứng *k*, biên độ *A*, pha ban đầu *φ* | *T*, *f*, *v<sub>max</sub>*, cơ năng *W*; đồ thị *x(t)* |
  | Con lắc đơn (g = 9,8 m/s²) | chiều dài *l*, khối lượng *m*, biên độ góc *α₀*, pha ban đầu *φ* | *T*, *f*, *v<sub>max</sub>*, cơ năng *W*; đồ thị *α(t)*. Kéo *m* thì *T* không đổi, chỉ *W* thay đổi |
  | Dao động tắt dần (lò xo trong chất lỏng) | *m*, *k*, hệ số cản *β* | *T*, thời gian, biên độ hiện tại, phần trăm cơ năng còn lại; đồ thị *x(t)* |
  | Chuyển động tròn đều và hình chiếu | bán kính = biên độ *A*, tốc độ góc *ω*, pha ban đầu *φ* | *T*, *v<sub>max</sub>*, li độ *x*, pha *ωt + φ*; đồ thị *x(t)* |

### Các bài học

| Trang sách (image target) | Bài | Mô hình 3D | Mô phỏng 2D | Video |
|---|---|:-:|:-:|:-:|
| `trang7_daodongdieuhoa` | Dao động điều hòa | Con lắc lò xo treo | Lò xo | ✓ |
| `lienhedaodongdieuhoa` | Dao động điều hòa và chuyển động tròn đều | | Chuyển động tròn | ✓ |
| `thinghiem` | Thí nghiệm: hình chiếu của chuyển động tròn | Bộ thí nghiệm hình chiếu | Chuyển động tròn | |
| `conlacloxo` | Con lắc lò xo | | Lò xo | ✓ |
| `conlacdon` | Con lắc đơn | Con lắc đơn | Con lắc đơn | ✓ |
| `daodongtatdan` | Dao động tắt dần | Con lắc ghi đồ thị trên bảng chạy | Tắt dần | ✓ |

Tất cả các mô hình đều tính chuyển động bằng **nghiệm giải tích**, không dùng engine vật lý. Ví dụ: *x = A·cos(ωt)* với *ω = √(k/m)*. Dao động tắt dần dùng *α = α₀·e^(−βt)·(cos ω_d t + β/ω_d·sin ω_d t)*.

## Cài đặt môi trường

1. Cài **Unity 6000.3.21f1** kèm module **Android Build Support** (gồm OpenJDK và Android SDK & NDK).
2. Thêm **Vuforia Engine 11.4.4**. Gói này không có trong repo (xem phần [Cài Vuforia Engine](#cài-vuforia-engine) ngay bên dưới).
3. Mở project bằng Unity Hub. Lần đầu mở, Unity cần một lúc để import.

### Cài Vuforia Engine

Vuforia Engine là SDK thương mại của PTC. Điều khoản của Vuforia không cho phép đăng lại bộ SDK ở nơi công khai, nên repo này **không chứa** gói Vuforia. Mỗi người cần tự tải bằng tài khoản Vuforia của mình. Tạo tài khoản thì miễn phí.

`Packages/manifest.json` đang trỏ tới đúng file `Packages/com.ptc.vuforia.engine-11.4.4.tgz`, nên **phải dùng đúng phiên bản 11.4.4** và giữ nguyên tên file.

**Bước 1: Tải gói**

1. Đăng nhập (hoặc tạo tài khoản) tại [Vuforia Developer Portal](https://developer.vuforia.com/).
2. Vào mục **Downloads → SDK**, tìm **Vuforia Engine 11.4.4 for Unity**. Nếu trang chính chỉ có phiên bản mới hơn, tìm 11.4.4 trong phần các phiên bản cũ.
3. Tải file `add-vuforia-package-11-4-4.unitypackage`. Tên file có thể khác một chút, nhưng phải là bản 11.4.4.

**Bước 2: Đưa gói vào project.** Chọn một trong hai cách.

- **Cách A, dùng gói cài đặt của Vuforia (khuyên dùng):**
  1. Mở project bằng Unity. Nếu Unity báo lỗi không tìm thấy `com.ptc.vuforia.engine` hoặc đề nghị vào Safe Mode, chọn **Ignore** hoặc **Continue** để vào Editor.
  2. Chọn **Assets → Import Package → Custom Package…** rồi chọn file `.unitypackage` vừa tải. Bấm **Import**.
  3. Gói cài đặt sẽ đặt `com.ptc.vuforia.engine-11.4.4.tgz` vào thư mục `Packages/`. Nếu Unity hỏi có cập nhật Vuforia không, chọn đồng ý.
  4. Sau khi import xong, có thể xóa thư mục `Assets/Editor/Migration/` mà gói cài đặt để lại. Thư mục này đã được bỏ qua trong `.gitignore`, nên dù không xóa cũng không bị commit.

- **Cách B, chép file thủ công:** nếu đã có sẵn file `com.ptc.vuforia.engine-11.4.4.tgz` (chẳng hạn lấy từ `Assets/Editor/Migration/` sau khi import gói ở máy khác), chép nó vào thư mục `Packages/` **trước khi** mở project.

**Bước 3: Kiểm tra**

- Mở **Window → Package Manager**. Mục **Vuforia Engine AR** phải hiện phiên bản **11.4.4**.
- Thư mục `Packages/` phải có file `com.ptc.vuforia.engine-11.4.4.tgz`, khoảng 130 MB. **Đừng commit file này.** Nó nặng hơn giới hạn 100 MB mỗi file của GitHub, và điều khoản của Vuforia không cho đăng công khai.

**License key.** Project đã có sẵn license key trong `Assets/Resources/VuforiaConfiguration.asset`. Nếu ứng dụng báo lỗi giấy phép (màn hình AR hiện "Giấy phép Vuforia không hợp lệ"), hãy tạo key mới miễn phí (loại Basic) tại **Develop → License Manager** trên Developer Portal. Sau đó chọn `ARCamera` trong scene `Main`, bấm **Open Vuforia Engine configuration** và dán key vào ô **App License Key**.

### Lưu ý khi dùng Linux
- **Video:** Unity Editor trên Linux không import được video H.264 (`.mp4`). Vì vậy các video trong `Assets/Video/` đều ở dạng **WebM VP8**. Nếu thêm video mới, hãy chuyển đổi trước khi đưa vào project:
  ```bash
  ffmpeg -i input.mp4 -an -vf "scale=-2:720,fps=30,format=yuv420p" \
         -c:v libvpx -b:v 2M -crf 8 -auto-alt-ref 0 -g 30 output.webm
  ```
  Trong Import Settings của video, **tắt Transcode**.
- **NDK của Unity Hub:** nếu build báo lỗi không tìm thấy `clang++`, nghĩa là các symlink trong NDK bị hỏng (chúng trỏ tới thư mục `android-ndk-r27c` không tồn tại). Sửa bằng lệnh:
  ```bash
  cd ~/Unity/Hub/Editor/6000.3.21f1/Editor/Data/PlaybackEngines/AndroidPlayer/NDK
  ln -s . android-ndk-r27c
  ```
- **Lỗi `DllNotFoundException: VuforiaEngine.dll`** trong Editor là bình thường: Vuforia không chạy trong Editor trên Linux. Muốn thử phần AR thì phải build ra điện thoại. Chế độ xem không cần sách (scene `Viewer`) thì chạy được ngay trong Play mode.

## Build Android

1. **File → Build Profiles**, chọn profile **Android** (`Assets/Settings/Build Profiles/Android™.asset`) rồi bấm **Switch Platform**.
2. Kiểm tra danh sách scene theo đúng thứ tự: `Menu`, `Main`, `Viewer`.
3. Bấm **Build** (hoặc **Build And Run** nếu điện thoại đang cắm qua USB và đã bật USB debugging).

Cài APK qua adb:
```bash
adb install -r Builds/Android/VR-AR.apk
```

## Cấu trúc project

```
Assets/
├── Scenes/            Menu (màn hình bắt đầu), Main (AR quét sách), Viewer (xem không cần sách)
├── Scripts/
│   ├── AR/            ARSessionController (trạng thái AR, video, thuyết minh, tắt tiếng, quyền camera),
│   │                  ARLesson (gắn trên mỗi trang sách), VuforiaInitWatcher
│   ├── Lessons/       LessonCatalog: danh mục bài học dùng chung cho cả hai chế độ
│   ├── Simulation/    SimulationReadout: đọc số liệu từ 4 mô hình để hiển thị
│   ├── Sim2D/         Mô phỏng 2D: Sim2DSimulation (thanh trượt, số liệu, đồ thị) và hình vẽ
│   │                  Spring2DGraphic, Pendulum2DGraphic, Circle2DGraphic
│   ├── UI/            ARHudView, MenuView, SimulationPanelView, LineGraph, SafeAreaFitter, UITheme…
│   └── Viewer/        ViewerController, OrbitCameraController
├── Assets/            Mã nguồn các mô hình: TextbookSpring, TextbookPendulum,
│                      DampedPendulumLab, HarmonicProjection (Runtime + Editor builder)
├── *Model/            Prefab và vật liệu của mô hình (sinh ra từ các builder)
├── UI/                Sprite, font Noto Sans, texture, vật liệu, LessonCatalog.asset
│   └── Editor/        ARUIBuilder (dựng UI cho các scene), ModelDressing (giá thí nghiệm, bóng đổ)
├── Video/             Video bài giảng (WebM VP8)
└── StreamingAssets/Vuforia/   Database image target
```

## Dựng lại giao diện và mô hình

Giao diện và phần trang trí mô hình đều được **dựng bằng code**, không chỉnh tay trong scene. Muốn đổi bố cục, màu sắc hay nội dung, hãy sửa code rồi chạy lại các lệnh trong menu **Tools → AR UI**:

| Lệnh | Tác dụng |
|---|---|
| **Rebuild All** | Dựng lại toàn bộ: giá thí nghiệm và bóng đổ, danh mục bài học, scene Menu, Main, Viewer, danh sách scene build, thông tin app |
| Rebuild Menu Scene / Rebuild AR Scene / Rebuild Viewer Scene | Chỉ dựng lại một scene |
| Dress Models (stands + shadows) | Chỉ thêm giá thí nghiệm, thước đo và bóng đổ cho các prefab mô hình |

Chạy không cần mở Editor (Editor phải đang đóng):
```bash
~/Unity/Hub/Editor/6000.3.21f1/Editor/Unity -batchmode -quit -projectPath . \
    -executeMethod ARUIBuilder.RebuildViewerFromCommandLine   # hoặc RebuildAllFromCommandLine
```

- **Bảng màu và kích thước chung:** `Assets/Scripts/UI/UITheme.cs`.
- **Tiêu đề bài, mô hình và video của từng trang:** bảng `Lessons` trong `Assets/UI/Editor/ARUIBuilder.cs`.
- **Các mô hình thí nghiệm** có builder riêng trong menu **Tools** (Textbook Spring, Textbook Pendulum, Damped Pendulum Lab, Harmonic Projection). Mỗi lần chạy, builder tạo prefab mới trong một **thư mục mới** (ví dụ `SimplePendulumModel 1`) và không ghi đè bản đang dùng. Nếu muốn thay bản đang dùng, hãy chép prefab mới đè lên thư mục cũ, rồi chạy **Dress Models** và **Rebuild All**.

## Thêm hoặc sửa một bài học

1. Thêm image target mới vào database Vuforia rồi đặt vào `Assets/StreamingAssets/Vuforia/`. Trong scene `Main`, tạo ImageTarget mới, gắn mô hình, video (`VideoPlayer`) và audio (`AudioSource`) làm con của nó.
2. Thêm một dòng vào bảng `Lessons` trong `ARUIBuilder.cs`: tên GameObject của target, tiêu đề, đường dẫn prefab mô hình, video, và loại mô phỏng 2D (`Sim2DKind`: `Spring`, `Pendulum`, `Damped`, `Circle`, hoặc bỏ trống nếu không có).
3. Chạy **Tools → AR UI → Rebuild All**.

## Việc còn dở

- Audio thuyết minh đang dùng tạm `Assets/Audio/placeholder.mp3` cho tất cả các bài.
- App vẫn dùng icon mặc định của Unity.
