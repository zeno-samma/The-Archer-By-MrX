# The Archer Roguelike — Mô tả dự án và quy tắc phát triển

> Áp dụng cho toàn bộ repository, dành cho người phát triển và trợ lý AI. Hiện trạng bên dưới được đối chiếu với source, scene, prefab, ScriptableObject và các phần liên quan của tài liệu đi kèm vào ngày **18/10/2026**. Mục 3, 4, 5.2, 12 và các số liệu liên quan ở mục 14–19 được đối chiếu lại ngày **28/12/2026**. Đây là kết quả đọc tĩnh, chưa phải xác nhận Play Mode hoặc build thành công.

## 1. Mục đích và cách dùng

Hướng dẫn thao tác menu **Tools → MrX Studio**: [MrX Studio Tools](Docs/MrX%20Studio%20Tools.md). Tài liệu liệt kê từng lệnh, điều kiện Play/Edit, file cấu hình và tác động tới prefab/save.

Tài liệu này là bản đồ để hiểu dự án, chọn đúng nơi thay đổi và giữ các hệ thống liên quan hoạt động nhất quán. Phần **hiện trạng** mô tả source đang có; phần **quy tắc** định hướng công việc tiếp theo. Các điểm bất nhất đã biết không được xem là thiết kế cần giữ nguyên.

- Yêu cầu trực tiếp của người dùng quyết định mục tiêu và phạm vi công việc. Nếu khác tài liệu này, thực hiện theo yêu cầu đó và cập nhật tài liệu khi phù hợp.
- **Đánh giá trước khi làm (từ 28/12/2026).** Sau khi nhận nhiệm vụ, trợ lý AI ước tính lượng token và dung lượng cần dùng, so với phần còn lại rồi báo cáo là đủ hay không. Chỉ thực hiện khi người dùng duyệt. Nếu không được duyệt, giữ nguyên dự án và chờ nhiệm vụ khác. Trước khi được duyệt, chỉ đọc ở mức cần để ước tính. Báo cáo gồm hạn mức 5 giờ và hạn mức tuần của tài khoản, phần ngữ cảnh còn lại của phiên, cùng dung lượng ổ đĩa khi nhiệm vụ cần đến, ví dụ build. Ghi rõ số nào là ước tính. Câu hỏi trả lời được ngay thì trả lời luôn.
- **Dung lượng hình (từ 01/01/2027).** Khi thiết kế, vẽ lại hoặc nhập hình mới, kể cả hình người dùng gửi, trợ lý AI phải báo cáo dung lượng và đề xuất phương án nhẹ nhất mà vẫn đủ nét, cho cả APK và AAB. Chỉ đưa vào dự án khi người dùng duyệt. Áp dụng cho biểu tượng, giao diện, hiệu ứng và hình phủ mô hình 3D.
  - Báo cáo gồm: số hình, cỡ hiển thị lớn nhất trên màn hình, cỡ xuất, kiểu nén, dung lượng trước đóng gói và phần tăng của file tải APK, AAB. Ghi rõ số nào là ước tính. Nếu có bản nhẹ hơn nhưng kém nét, gửi ảnh so sánh.
  - Trước khi vẽ mới, xem có dùng lại, đổi màu hoặc kéo giãn (`Sliced`) được hình đang có không.
  - Cỡ xuất vừa với cỡ hiển thị lớn nhất, không lớn hơn cho chắc. Hình phủ quái, vũ khí, vật phẩm và nền đặt `Max Size` 1024 vì camera trong trận ở xa.
  - Hình cho Android phải nén ASTC. Hình có mipmap phải có cạnh 256, 512 hoặc 1024. Cạnh khác, như 392, không nén được và Unity đóng gói bản chưa nén mà không báo.
  - Mốc tham khảo trước đóng gói, tính cả mipmap: 256 ASTC 5×5 khoảng 0,06 MB, 512 khoảng 0,23 MB, 1024 khoảng 0,9 MB. Hình 1024 ASTC 6×6 khoảng 0,63 MB. Hình 512 chưa nén khoảng 1,4 MB.
  - Sau khi nhập, đọc lại cỡ và định dạng thật trong Unity với nền tảng Android rồi báo kết quả. Lần build sau đối chiếu với số ước tính.
- Với mỗi công việc, cập nhật phần trăm đã hoàn thành và phần trăm còn lại trong quá trình thực hiện, kèm bước đang làm. Khi chưa biết chính xác khối lượng, ghi rõ đây là ước tính và nêu mốc đã kiểm chứng. Chỉ báo 100% khi hoàn thành cả phần kiểm tra và bàn giao theo yêu cầu.
- Trước khi sửa, đọc thay đổi đang có và các file liên quan. Giữ công việc của người dùng; không hoàn tác thay đổi ngoài phạm vi.
- Khi nhiệm vụ đã được duyệt, chủ động hoàn thành các bước cần thiết trong phạm vi đó. Không đặt thêm bước xin xác nhận cho thao tác đọc, sửa hoặc kiểm tra thông thường đã được cho phép.
- Khi thiếu thông tin, kiểm tra source, dữ liệu và reference trước. Chỉ hỏi những điểm thực sự ảnh hưởng đến kết quả mà không thể suy ra hợp lý.
- Giữ thay đổi tập trung; không gộp nâng phiên bản, đổi kiến trúc diện rộng hoặc cân bằng lại toàn game vào một tác vụ nhỏ.
- Khi hiện trạng khác tài liệu, ưu tiên bằng chứng từ source và asset đang được sử dụng. Không suy ra tính năng đã hoạt động chỉ vì có file hoặc tên tương ứng.

## 2. Bản chất và định hướng gameplay

The Archer, phát hành trên Android với tên **ArcBorn**, là game hành động roguelike 3D có tiến trình lâu dài giữa các lượt chơi, phát triển từ template **October Studio**. Namespace chủ đạo là `MrX`. Người chơi điều khiển nhân vật qua các phòng, vượt qua từng đợt quái, chọn ability trong trận, thu thập vật phẩm và cải thiện trang bị/nâng cấp giữa các lượt.

Vòng chơi cốt lõi:

**Chuẩn bị hero/trang bị → chọn stage → di chuyển và né đòn → đứng yên để tự bắn → diệt quái → nhận XP/phần thưởng → chọn ability → chuyển wave/phòng → thắng hoặc thua → trở về menu.**

Nguyên tắc thiết kế khi phát triển:

- Giữ trọng tâm vào quyết định di chuyển, thời điểm dừng để bắn và lựa chọn build trong trận. Nếu đổi cơ chế này, coi đó là thay đổi gameplay rõ ràng và kiểm tra các hệ thống phụ thuộc.
- Đòn đánh nguy hiểm cần có dấu hiệu nhận biết và thời gian phản ứng phù hợp; animation, vùng cảnh báo, collider và thời điểm gây damage phải khớp nhau.
- Ability nên tạo lựa chọn hoặc tương tác có ý nghĩa với hệ stat, projectile, spirit/orb và các hiệu ứng sẵn có.
- Tách sức mạnh tạm thời của lượt chơi khỏi tiến trình lâu dài. Mô tả rõ tài nguyên nào được giữ lại và điều kiện nhận thưởng.
- Ưu tiên cấu hình qua dữ liệu hiện có trước khi thêm điều kiện đặc biệt vào manager hoặc UI.
- Những điều trên là nguyên tắc phát triển; không khẳng định mọi nội dung hiện tại đã được cân bằng theo chúng.

## 3. Nền tảng kỹ thuật và cấu trúc thư mục

### 3.1. Cấu hình đã xác minh

| Thành phần | Hiện trạng | Nguồn đối chiếu |
| --- | --- | --- |
| Unity Editor | `6000.6.2f1` | `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP `17.6.0`, đang được gán trong Graphics Settings | `Packages/manifest.json`, `ProjectSettings/GraphicsSettings.asset` |
| Input | New Input System `1.20.0` | `Packages/manifest.json`, `ProjectSettings/ProjectSettings.asset` |
| Camera | Cinemachine `6.6.0` | `Packages/manifest.json` |
| Navigation | AI Navigation `2.0.14` | `Packages/manifest.json` |
| UI | uGUI và TextMesh Pro; công cụ Editor có dùng UI Toolkit | Source và package hiện có |
| Assembly | Source của game chưa có `.asmdef` riêng. Trong Assets chỉ có `GoogleMobileAds.Editor.asmdef` của SDK quảng cáo | Cấu trúc source hiện tại |
| Android | Gói `com.mrx.arcborn`, IL2CPP, ARM64, API tối thiểu 26, API đích 36 | `ProjectSettings/ProjectSettings.asset` |
| Hồ sơ build | `ArcBorn - Google Play AAB` và `ArcBorn - Development APK` (gói `com.mrx.arcborn.dev`) | `Assets/Settings/Build Profiles` |

URP asset đang được Graphics Settings tham chiếu nằm trong `Assets/The Archer/Scriptables/URP`. Các asset PC/Mobile ở `Assets/Settings` không tự chứng minh chúng là pipeline đang dùng. Chưa xác nhận build target đang active trong Editor.

**Phiên bản phát hành nằm trong hồ sơ build.** Mỗi hồ sơ giữ bản Player Settings riêng, gồm số phiên bản, mã gói và khóa ký. Ngày 30/12/2026, hồ sơ Google Play ghi `1.0.6` (mã 6), còn `ProjectSettings.asset` ghi `1.0.1` (mã 2). Khi phát hành, tăng số trong hồ sơ Google Play. `Assets/Editor/ArcBornAndroidBuild.cs` dừng build khi hồ sơ, loại gói, mã gói hoặc khóa ký không khớp. Không ghi mật khẩu khóa vào dự án.

**Dung lượng APK thử.** Gradle ghi đè lên APK của lần build trước và không thu nhỏ file, nên nội dung giảm thì APK vẫn nặng như cũ. Từ ngày 01/01/2027, `ArcBornAndroidBuild` tự xóa APK tạm `launcher-debug.apk` trong `Library` trước mỗi lần build hồ sơ Development. Nếu Console báo không xóa được file này thì APK mới có thể vẫn nặng. AAB không bị ảnh hưởng.

### 3.2. Bản đồ thư mục

| Đường dẫn | Vai trò |
| --- | --- |
| `Assets/The Archer/Scripts` | Gameplay, UI, các dịch vụ nền tảng và công cụ Editor |
| `Assets/The Archer/Scriptables` | Database, cấu hình stage, hero, item, ability, upgrade, audio và effects |
| `Assets/The Archer/Scenes` | `Main Menu`, `Loading Screen`, `Game` |
| `Assets/The Archer/Prefabs` | Player, hero, weapon, enemy, môi trường, UI và behavior nội dung |
| `Assets/The Archer/Animations` | Animator controller, clip và animation event |
| `Assets/The Archer/Models`, `Materials`, `Shaders`, `Sprites`, `Textures`, `VFX`, `Audio` | Tài nguyên trình bày và hiệu ứng |
| `Assets/The Archer/Scripts/Toolkit` | Save, currency, input, audio, vibration, pool, easing và tiện ích |
| `Assets/The Archer/Scripts/Editor` | Stage Creator, khởi động scene, Pipeline Switcher và các công cụ khác |
| `Assets/The Archer/The Archer Documentation.pdf` | Tài liệu template gốc; cần đối chiếu với bản đã tùy biến |
| `Assets/Maya` | Tranh, thành phần UI và script giao diện bổ sung của ArcBorn |
| `Assets/GoogleMobileAds`, `Assets/Plugins` | SDK quảng cáo và tích hợp nền tảng |
| `Assets/* Playtest` | Công cụ và nội dung thử nghiệm, không tính là nội dung chơi được |
| `Packages`, `ProjectSettings` | Package và cấu hình dự án cần quản lý cùng source |
| `Library`, `Temp`, `Logs`, `obj`, các file project IDE sinh tự động | Dữ liệu phát sinh; không chỉnh trực tiếp để sửa gameplay |
| `UserSettings` | Trạng thái cá nhân của Editor; tránh đưa vào thay đổi tính năng nếu không liên quan |

Source gameplay được chia thành `Abilities`, `Achievements`, `Armory`, `Chest`, `Combat`, `Crafting`, `Development`, `Drop`, `Enemy`, `Experience`, `Gift Codes`, `Localization`, `Login Gift`, `Lucky Rewards`, `Pets`, `Player`, `Progression`, `Projectiles`, `Quests`, `Skill Tree`, `Stage`, `Stats`, `Status Effects`, `UI`, `Upgrades`, cùng `Other`, `Particles`, `Toolkit` và `Editor`.

## 4. Nội dung đang được sử dụng

Các số dưới đây là ảnh chụp tại ngày khảo sát, không phải giới hạn thiết kế. Đếm theo database đang được scene tham chiếu, không theo toàn bộ asset tồn tại trên đĩa.

| Nội dung | Đang đăng ký |
| --- | --- |
| Stage | 10 ải chiến dịch và Thiên Tầng Tháp ở `towerStage` |
| Room / Wave | 145 / 305 trong chiến dịch, 1.720 điểm sinh quái. Tháp có thêm 1 phòng, 3 wave |
| Enemy | 28 mục: 18 thường và 10 boss. ID 17 và 109 đang trống |
| Ability | 80 |
| Rarity ability | Common, Rare, Mystic, Legendary; trọng số hiện tại `50 / 30 / 15 / 5` |
| Item | 390: 10 bộ ải, mỗi bộ ba phẩm. Chín vị trí có 30 món mỗi vị trí, riêng vũ khí có 120 món vì mỗi hero có 30 món riêng |
| Hero | 4: Ranger mở sẵn. Mage, Knight và Guardian khóa, mở bằng 10 thẻ của chính hero đó |
| Permanent upgrade | 9 trong dữ liệu, 7 đang mở. `UpgradesDatabase.IsAvailable` loại HPRecovery và Revive |
| Cây kỹ năng | Mỗi hero một cây 16 ô, 99 điểm. Nhánh Lướt và Bị động dùng chung, nhánh giữa riêng từng hero |
| Chest trong trận | 2 loại trong Chests Database: Good, Evil. Health còn trong enum và source |
| Currency | 6 ID: `gold`, `gem`, `energy`, `silver_chest_key`, `gold_chest_key`, `socket_hammer` |

Thứ tự ải theo `Stage Database.asset`, không theo số trong tên file:

| Ải | Tên trong dữ liệu | Asset trong `Scriptables/Stages` | Room | Wave | Điểm sinh |
| ---: | --- | --- | ---: | ---: | ---: |
| 1 | Dry Well Desert | `Stage Data 003.asset` | 28 | 28 | 121 |
| 2 | Ancient Temple | `Stage Data 002.asset` | 1 | 33 | 155 |
| 3 | Amber Hive Forest | `Stage Data 007 - Haunted House.asset` | 28 | 28 | 121 |
| 4 | Blue Vein Mine | `ArcBorn Campaign/Stage 04.asset` | 1 | 33 | 187 |
| 5 | Ice Mirror Lake | `ArcBorn Campaign/Stage 05.asset` | 28 | 28 | 148 |
| 6 | Square of Masks | `ArcBorn Campaign/Stage 06.asset` | 1 | 33 | 187 |
| 7 | Broken Bridge Outpost | `ArcBorn Campaign/Stage 07.asset` | 28 | 28 | 175 |
| 8 | Ashen Citadel | `ArcBorn Campaign/Stage 08.asset` | 1 | 33 | 215 |
| 9 | Street Without Bells | `ArcBorn Campaign/Stage 09.asset` | 28 | 28 | 175 |
| 10 | Haunted Castle | `ArcBorn Campaign/Stage 10.asset` | 1 | 33 | 236 |

`Armory Database` đăng ký Ranger (`Hero Data 003.asset`), Mage (`Mage.asset`), Knight (`Knight.asset`) và Guardian (`Guardian.asset`). Mage, Knight và Guardian đều có `unlockAccountLevel = -1`, xem mục **Ba hero mới**. Mỗi hero có 30 vũ khí riêng: cung, gậy, kiếm, rìu. Hồ sơ khởi đầu `openStarterProfile` gồm 10 món Common của ải 1, trong đó có Sunwood Bow. Không dùng mô tả hero/stage của tài liệu template gốc để thay thế dữ liệu hiện tại.

Có dữ liệu nhưng chưa mở cho người chơi: Cửa hàng và Forge (`openShowShop`, `openShowForge` đang tắt), Pets (`Pet Dock Item` đang tắt) và Daily Quests (không có nút trên dock Android).

## 5. Kiến trúc và vòng đời

### 5.1. Hai cấp điều phối

| Cấp | Đầu mối | Trách nhiệm |
| --- | --- | --- |
| Xuyên scene | `Scripts/Other/GameController.cs` | Giữ dịch vụ save, currency, input, audio, vibration, armory, upgrades; chuyển scene |
| Trong lượt chơi | `Scripts/Stage/StageController.cs` | Chọn stage, tạo player, khôi phục run, phối hợp room, enemy, projectile, drop, XP, ability, camera và kết quả |
| Trong phòng | `Scripts/Stage/Room/RoomBehavior.cs` | Spawn wave, theo dõi quái/rương, thu drop, chờ chọn ability và mở lối ra |
| Dữ liệu nội dung | Các `*Database`, `*Data`, `*Level` | Cấu hình và reference tới prefab; không thay vai trò của save |

`GameController` tồn tại xuyên scene bằng `DontDestroyOnLoad`. Các manager đăng ký vào `GameController` hoặc `StageController` bằng phương thức `Register...`. Đây là mô hình truy cập dịch vụ qua static hiện hữu; chưa có hệ dependency injection tách rời.

Quy tắc vòng đời:

- Dùng đầu mối đã có; không tự tạo thêm bản sao manager để giải quyết lỗi chưa khởi tạo.
- Kiểm tra nơi đăng ký và thời điểm sử dụng trước khi gọi manager trong `Awake`, `OnEnable` hoặc `Start`. Không dựa vào thứ tự tên file/component.
- Tôn trọng `DefaultExecutionOrder` hiện có. Dùng cơ chế như `StageController.DoAfterRoomLoaded` khi công việc phụ thuộc phòng đã sẵn sàng.
- Static state mới phải có chiến lược reset phù hợp khi bắt đầu Play hoặc tải lại lượt chơi; kiểm tra trường hợp không reload domain.
- Mỗi event, modifier, coroutine và easing phải có chủ sở hữu, nơi khởi tạo và nơi dọn. Đăng ký/hủy đăng ký phải đối xứng, kể cả khi panel mở nhiều lần hoặc object được pool tái sử dụng.
- Hiệu ứng tạo bằng `EasingManager` hoặc các hàm `Do...` chỉ bắt đầu ở khung hình kế tiếp. `EasingManager` nằm riêng trong từng scene, còn danh sách chờ dùng chung nên có thể lọt sang scene sau. Dừng bằng `StopIfExists` trong `OnDisable`, hàm này hủy cả hiệu ứng đang chờ. Không kiểm tra `IsActive` trước khi dừng, vì hiệu ứng đang chờ vẫn trả về `false`.

### 5.2. Khởi động và chuyển scene

Build Settings đăng ký theo thứ tự `Main Menu` (0), `Game` (1), `Loading Screen` (2). `Main Menu` là bootstrap của luồng chuẩn, chứa các dịch vụ dùng chung và dữ liệu menu. `GameController.TryStartNewRun()` kiểm tra điều kiện rồi chuyển qua loading và tải Game; chiều về menu chuyển tiền gameplay sang ví lâu dài và lưu dữ liệu.

`DefaultSceneLoader` trong Editor mặc định đặt scene bắt đầu Play là Main Menu; có toggle tại `Tools/MrX Studio/Default Scene Loader Enabled`. Đọc trạng thái toggle thực tế nếu Play bắt đầu khác scene đang mở.

- Khi đổi scene, cập nhật đồng bộ Build Settings, `Scriptables/Scene Settings.asset` và các reference liên quan.
- Không coi việc mở trực tiếp Game scene là tương đương luồng bootstrap đầy đủ.
- Testing data trong save có thể đưa người chơi vào stage/room/wave thử nghiệm. Kiểm tra dữ liệu này khi hành vi khởi động khác dự kiến.

### 5.3. Stage, room và wave

`StageData` là ScriptableObject. `RoomData` và `WaveData` là dữ liệu serializable nằm bên trong stage, không phải mỗi phòng/đợt quái là một scene riêng. `RoomBuilder` lấy môi trường từ pool và áp transform; `RoomsShuffler` xáo trộn room/wave theo `GroupId`, rồi lưu thứ tự để resume.

Một wave có enemy spawn, chest spawn, XP, reward, âm nhạc và tùy chọn delay. Room quản lý quái sống, kết thúc wave, nhặt drop, chờ UI ability và chuyển sang wave tiếp theo. Cuối phòng sẽ mở exit hoặc tự chuyển nếu cấu hình không có exit; phòng cuối dẫn tới hoàn thành stage.

Hệ số HP/damage enemy hiện tính riêng theo công thức: **hệ số gốc + bước theo phòng × chỉ số phòng + bước theo wave × chỉ số wave**. Không hiểu nhầm đây là phép nhân lũy tiến giữa các phòng. Ở ải 4–10, kết quả còn nhân với bảng hệ số riêng của từng màn, xem mục **Lộ trình độ khó**.

- Giữ cấu trúc spawn, reward, transform, camera confinement và group khi chỉnh stage data.
- Không để wave chờ vô hạn vì enemy/chest đã biến mất nhưng chưa báo kết thúc vòng đời.
- Ác Mộng dùng `Mix Nightmare Rooms` trên Stage Database. Run mới rút phòng chiến đấu từ các stage đã mở, kể cả các stage mở thử bằng DEV. Điều kiện vào Ác Mộng của stage đang chọn vẫn xét riêng. Các phòng đầu ưu tiên mỗi stage nguồn một lần. Mỗi vòng có ba phòng boss, cách nhau 7–9 lượt chạm trán. Một wave chiến đấu trong room nhiều wave được dùng như một phòng riêng trong run trộn.
- `NightmareRoomPlan` lưu nguồn stage, phiên bản bố cục, thứ tự phòng và các mục còn lại trong kho rút. Khi tiếp tục run, khôi phục kế hoạch đã lưu và xác minh bố cục trước khi vào Game. Checkpoint Ác Mộng tạo trước bản thử dùng dữ liệu xáo trộn cũ.
- Cặp boss thử nghiệm là Cactus và Skeleton Warrior. Cả hai dùng chung hệ Ngũ hành của lượt chạm trán. Phòng chờ đủ hai boss và quái phụ. Ác Mộng không dùng rương boss của chiến dịch. Đá cường hóa được ghi nhận ngay khi từng boss bị hạ, kể cả boss đi cùng: 100%, 4–8 viên ở cả 10 ải. Phần rơi thường và XP chờ hoàn tất lượt chạm trán.
- Khi summon enemy, dùng `Room.SpawnAdditionalEnemy` hoặc tích hợp tương đương để room theo dõi đúng số quái.
- Khi đổi thứ tự hoặc số lượng room/wave, kiểm tra dữ liệu shuffle và chỉ số đã lưu trong run cũ.
- Các bố cục ải dùng wave quái thường ở vị trí từng có Evil Chest. Wave đã có quái giữ đội hình và bỏ rương. Save cũ đang ở wave chỉ có rương sẽ chơi đợt quái thay thế nếu phần thưởng wave chưa được ghi nhận. Nhóm xáo trộn, chỉ số room/wave và mốc thưởng 50%/100% HP dùng như trước.

## 6. Player, chiến đấu và AI

`PlayerBehavior` điều phối HP, stat, input, mục tiêu và liên kết hero. Hero/weapon thực tế được tạo theo Armory. `EnemiesDetector` chọn mục tiêu; `HeroBehavior` quản lý Animator; animation event truyền lệnh bắn tới weapon. Weapon thiết lập projectile, các hàng mũi, multishot, bounce, ricochet, piercing, split và status effect.

Player di chuyển trực tiếp trên XZ; hệ navigation vẫn có vai trò ở các thao tác liên quan. Enemy dùng coroutine và animation event, kết hợp `NavigationHandler`/NavMeshAgent; charge và knockback có thể tự thay đổi transform. `EnemyStateBehavior` có tồn tại nhưng không phải hệ AI trung tâm của các enemy chính.

Quy tắc combat:

- Gây sát thương qua `IProjectileTarget.TakeDamage` hoặc đường đi hiện có, không tự trừ healthbar để bỏ qua dodge, invincibility, damage reduction hoặc callback chết.
- Giữ đồng bộ Animator, animation event, weapon và thời điểm tạo đạn. Không phát thêm đạn trong `Update` nếu đường bắn tương ứng đã được event điều khiển.
- Enemy dùng vòng đời spawn → hành vi → nhận damage → defeat → animation kết thúc → tắt object. Không bỏ callback defeat hoặc bước hoàn tất animation.
- Với movement mới, kiểm tra cả NavMesh lẫn những đoạn dịch chuyển transform. Không mặc định mọi tốc độ chạy đều lấy từ NavMeshAgent.
- Khi đổi tầm bắn, kiểm tra đồng thời quãng đường đạn, detector collider, quy tắc chọn mục tiêu và vòng chỉ thị tầm bắn.
- Giá trị `Float`/`Int` có thể random lại mỗi lần đọc. Nếu một attack cần số lượng/thời lượng nhất quán, lấy giá trị một lần vào biến local rồi dùng lại.

## 7. Stat, status effect và object pool

### 7.1. Stat và đơn vị

`MultiplicativeStat` kết hợp initial value, các multiplier và child stat bằng phép nhân. `AdditiveStat` cộng initial value, các adder và child stat. Stat có event và có thể được nhiều hệ thống giữ reference.

- Thêm buff bằng `StatMultiplier`/`StatAdder`, lưu reference và gỡ đúng đối tượng đã thêm. Không thêm modifier trong `Clear` và không thay toàn bộ đối tượng stat đang được hệ khác theo dõi.
- `Value` là chỉ số dùng khi chiến đấu. `StableValue` bỏ các hiệu ứng tạm và dùng cho bảng Lên cấp, thẻ kỹ năng. Hiệu ứng có thời hạn hoặc theo điều kiện phải tạo bằng `StatMultiplier.Temporary()` hoặc `StatAdder.Temporary()`. Ví dụ: Ranger Fury, Combo, Rage, Painful Power, Perfect Stance, Rage Star, trúng độc, suy yếu và làm chậm. Thưởng giữ đến hết lượt dùng `StatMultiplier` thường.
- `StatNumber` làm tròn Sức công và HP khi hiển thị ở kho đồ và bảng Lên cấp. HP làm tròn lên để khớp thanh máu.
- HP/damage cơ sở được tổng hợp từ hero và item; các stat khác có quy tắc cộng/nhân riêng trong `PlayerStatsHandler`. Kiểm tra cách tổng hợp trước khi thêm stat mới.
- Crit/dodge của player dùng phần trăm `0–100`; resistance của status effect dùng tỷ lệ `0–1`.
- `DamageReduction` hiện là hệ số nhân sát thương nhận, không tự diễn giải thành phần trăm giảm damage.
- Phân biệt level nội bộ bắt đầu từ `0` với level hiển thị. Ability/upgrade chưa sở hữu có thể dùng `-1`.

### 7.2. Status effect

Các effect hiện có: Ignite, Freeze, Poison, Shock. `StatusEffect` quản lý mục tiêu và tick damage; `StatusEffectsHandler` trên mục tiêu kiểm tra khả năng áp dụng, resistance, cooldown, duration và hiệu ứng hình ảnh. `IProjectileTarget` thống nhất giao diện target cho player/enemy.

- Apply/remove phải đối xứng; trả animator/navigation/modifier về trạng thái phù hợp khi effect kết thúc, target chết hoặc object trở về pool.
- Không mặc định một effect được stack nhiều lần; kiểm tra quy tắc chặn và cooldown hiện tại.
- Nếu thêm damage type, cập nhật mapping damage, text indicator, resistance, dữ liệu effect và shader/VFX liên quan.

### 7.3. Pool và trạng thái tái sử dụng

Enemy, projectile, drop, particle, audio và môi trường sử dụng các pool hiện hữu. `PoolComponent.GetEntity()` bật GameObject trước khi caller cấu hình dữ liệu lần sử dụng.

- Đăng ký prefab với manager trước khi lấy projectile/particle. Không giả định `GetProjectile` tự tạo pool khi chưa đăng ký.
- `OnEnable` không được giả định target, damage hoặc vị trí mới đã được caller gán.
- Mỗi field mutable mới cần có nơi khởi tạo và reset. Đặc biệt kiểm tra target, target bỏ qua, piercing, ignore obstacles, scale, speed, lifetime, effect list và cờ crit.
- Dùng vòng đời trả về pool đang có; không `Destroy` để trả một object về pool.
- Phân biệt `Hide` có thể có hiệu ứng/delay với `Clear` cần dọn ngay. Không giả định hai đường đi luôn phát cùng callback.
- Dừng hoặc vô hiệu hóa callback trễ của lần dùng trước để chúng không tác động lần dùng mới.
- `ParticleDisablerBehavior` trên prefab hiệu ứng có `Particle Lifetime` (thời gian bật) và `Max Active Copies` (số bản tạo sẵn, cũng là số bản tối đa chạy cùng lúc, 0 là không giới hạn). Khi đủ số bản, hiệu ứng thêm bị bỏ qua, nên nơi gọi `GetParticle` phải chấp nhận kết quả null. `vfx_arrow_hit` đang đặt 0,5 giây và 60 bản. Vũ khí đăng ký sẵn hiệu ứng này khi vào ải.

## 8. Ability, XP, Armory và nâng cấp lâu dài

### 8.1. Tiến trình trong lượt chơi

`AbilitiesManager` tạo behavior từ prefab và lưu type/level vào `AbilitiesSave`. Run mới xóa ability run cũ; resume phục hồi chúng, áp testing preset phù hợp rồi nạp ability của hero/trang bị. Các behavior có thể sửa stat, cấu hình projectile, theo dõi event hoặc điều khiển spirit/orb/meteor.

XP đi qua `ExperienceManager`; khi đủ ngưỡng, UI chờ drop/thông báo cần thiết rồi mở selector. Selector chọn tối đa ba ability cùng rarity, dùng Endgame ability khi thiếu lựa chọn. Prerequisite hiện là **có ít nhất một** ability trong danh sách, không phải có tất cả.

`Run Ability Roll Settings` trong Abilities Database có `exclusiveAbilityGroups`. Mỗi nhóm đang bật khóa các lựa chọn còn lại khi đã nhận một kỹ năng thuộc nhóm. Nhóm Vòng xoay chứa các kỹ năng tạo vòng. Orb Enhancement dùng prerequisite để tăng sức mạnh cho vòng đã có. Khi tiếp tục run, bộ lọc dựa trên kỹ năng đã được phục hồi từ save.

- Giữ quy tắc prerequisite/rarity/repeat/Endgame trừ khi tác vụ yêu cầu thay thiết kế tương ứng.
- Rarity được chọn theo trọng số cấu hình; không hardcode tổng luôn bằng 100.
- Curve XP hiện có 31 ngưỡng; hàm lấy XP clamp vào ngưỡng cuối. Đây không tự động là giới hạn level.
- Khi đổi XP/level, xét việc nhận nhiều level cùng lúc, popup pause và save đang có XPLevel vượt chiều dài cấu hình mới.
- Một wave có thể cho nhiều level, thường gặp ở boss Ác Mộng. `AbilitySelectorBehavior` đếm các lượt chọn còn chờ và mở lần lượt từng bảng. `RoomBehavior` chỉ rời phòng sau lượt chọn cuối. Tấm phủ chuyển phòng trong `GameScreenBehavior` chạy theo thời gian thực để không chặn thao tác khi game đang dừng.
- Ability tức thời cho gold/hồi máu và state tích lũy cần kiểm tra resume để không nhận thưởng lại ngoài ý đồ. Save type/level không tự lưu mọi timer hoặc stack riêng trong behavior.

### 8.2. Tiến trình lâu dài

`UpgradesManager` giữ level nâng cấp lâu dài, tạo behavior khi vào stage và dọn khi thoát. `ArmoryManager` quản lý item/hero mở khóa, level và trang bị. Mỗi trang bị nhặt được tạo một bản riêng ở Lv.1, có chỉ số ngẫu nhiên và mức cường hóa riêng. Túi đầy sẽ giữ món trong hàng chờ.

- Loadout có mười vị trí gồm vũ khí, áo giáp, mũ, giày, nhẫn, dây chuyền, phù, giáp tay, bội và thắt lưng. Chỉ một hero được chọn và loadout phải có weapon hợp lệ. Trang bị phải được tháo vào túi trước khi xóa. Vũ khí sở hữu cuối cùng được bảo vệ.
- Ability gắn với hero/item được lấy ở **level hiện tại**, không tự cộng dồn mọi level trước. Muốn giữ ability qua level sau phải cấu hình tiếp ở level đó.
- Từ cấp tài khoản 40, mỗi vị trí trang bị có năm lỗ khảm và mở sẵn lỗ đầu tiên. Người chơi dùng búa để đục lần lượt các lỗ còn lại. Lỗ và rune thuộc vị trí nên được giữ khi tháo hoặc đổi trang bị. Hiệu ứng rune chỉ hoạt động khi vị trí đó đang có trang bị. Khảm/tháo dùng danh sách `Rune Inventory` chung với tab Rune của Armory. Mỗi rune khai báo vị trí tương thích tại `Target Slot`.
- Cả 10 vị trí dùng 9 hiệu ứng × 6 phẩm chất (90 rune cơ sở, 540 biến thể tính cả cơ sở). Mỗi hiệu ứng tối đa một viên trên mỗi vị trí, sáu viên trên nhân vật và chịu trần chỉ số trong `Rune Balance Settings`. Ghép giữ vị trí viên chính. Không cấp sẵn rune mới. Giữ ID `SecondRing` và rune thêm mũi tên để đọc dữ liệu cũ, không đưa vào nhóm rơi. Kiểm tra bằng `Verify Rune Socket Migration` sau khi thoát Play Mode.
- Vũ khí cần mapping animation theo cặp hero và weapon; thêm prefab/data mà thiếu mapping chưa đủ để dùng được.
- Không xóa permanent upgrade hoặc Armory khi bắt đầu run mới.
- Testing preset có `EnabledInEditor` và `EnabledInBuild` riêng; tránh để cấu hình thử nghiệm cấp ability ngoài ý muốn trong bản phát hành.

## 9. Save, danh tính nội dung và kinh tế

`SaveManager` quản lý `SaveDatabase` gồm các cell serialize. Với phiên bản Unity hiện tại, nhánh lưu file dùng JSON; Editor dùng tên `game_save_editor`, player dùng `game_save`. Source còn hỗ trợ PlayerPrefs và WebGL localStorage. Các nhánh binary dành cho Unity cũ không mô tả cách lưu chính của bản hiện tại.

| Khóa/nhóm save | Trạng thái |
| --- | --- |
| `Stage` | Stage đã chọn, mở khóa, hoàn thành, số lần thử và thông tin liên quan |
| `Continue Playing` | Run đang dở: room/wave, thứ tự shuffle, HP, XP, reroll, revive, item đã nhặt và hồi chiêu của Lướt, Mưa Tên (`runSkills`) |
| `Abilities Save` | Ability type/level của run để phục hồi |
| `Armory` | Hero và trang bị, cấp, món đang đeo, số lỗ đã mở và rune khảm theo từng vị trí trang bị |
| `Upgrades Save` | Level nâng cấp lâu dài |
| `Skill Tree` | Cờ đã mở cây kỹ năng, cấp từng ô theo ID chuỗi (`ranks` của Ranger, `heroes` của các hero khác theo ID hero), cờ đã xem thông báo xong một điều kiện và cờ còn chờ báo mở khóa |
| `Crafting Inventory` | Mảnh riêng theo ItemData ID và bốn nguyên liệu rèn lâu dài |
| `Daily Quests` | Tiến độ nhiệm vụ, ngày reset và cờ nhận thưởng nhiệm vụ/mốc hằng ngày |
| `Daily Achievements` | Tiến độ và cờ nhận thưởng của toàn bộ trang Thành tựu theo ngày UTC |
| `Login Gift` | Số ô quà 7 ngày đã nhận, ngày nhận gần nhất và ngày bảng quà tự mở gần nhất |
| `Gift Codes` | Mã quà đã dùng, nhóm mã, tổng số lần và số lần trong ngày gần nhất |
| Currency ID, ví dụ `gold` | Ví lâu dài |
| Currency ID + `:___GAMEPLAY___` | Ví tạm của lượt chơi |

Quy tắc tương thích dữ liệu:

- Giữ giá trị số đã serialize của enum như `EnemyType`, `AbilityType`, `UpgradeType`, `ItemType`, `StatType`. Không đổi thứ tự hoặc tái sử dụng ID cũ làm thay đổi ý nghĩa dữ liệu.
- Giữ `.meta` đi cùng asset. Phân biệt GUID asset của Unity với ID riêng của stage/item/hero được lưu bên trong dữ liệu.
- Không tái tạo ID chỉ để đổi tên nội dung. Đổi khóa save, ID, enum hoặc schema cần xử lý dữ liệu cũ và mô tả cách migration/reset liên quan.
- Khóa chuỗi hiện được tra qua `GetHashCode`; không giả định đổi tên khóa hoặc đổi cơ chế hash là tương thích ngược.
- Kiểm tra giới hạn level/index từ save trước khi truy cập data. Khi giảm số level hoặc xóa nội dung, xử lý save cũ thay vì để truy cập ngoài mảng.
- Run đang dở cần giữ nhất quán HP, XP, room/wave, shuffle, ability, reroll, item và tiền gameplay. Việc resume không được tự nhân đôi phần thưởng.
- Không xóa save thực tế của người dùng để làm bước kiểm tra mặc định. Dùng dữ liệu thử nghiệm riêng khi cần.
- **Tools → MrX Studio → Lưu data** (`Scripts/Editor/SaveDataWindow.cs`) cất và nạp lại các mốc hồ sơ Editor tại `Documents/ArcBorn Lưu data`. Đây là dữ liệu cân bằng của người dùng, không xóa hoặc sửa. Khi đổi khóa hoặc cấu trúc save, giữ khả năng đọc các bản này.

Quy tắc kinh tế:

- Phân biệt ví lâu dài với ví gameplay; không chuyển tiền giữa hai ví ở nhiều nơi mà thiếu kiểm soát.
- Dùng currency ID và `Price` hiện có. Theo luồng hiện tại, reroll dùng ví gameplay; mua/nâng cấp ở menu dùng ví lâu dài.
- `ApplyGameplayAmounts` chuyển số tạm sang ví lâu dài rồi xóa số tạm. Kiểm tra cả thoát, thất bại, hoàn thành và từ chối tiếp tục run để tránh grant hai lần.
- Item nhặt trong trận được ghi nhận trước và grant ở bước kết thúc phù hợp. Giữ sự nhất quán giữa UI phần thưởng, Armory và save.

## 10. Quy tắc source, asset, UI và rendering

- **Quy tắc UI từ 19/10/2026:** mọi giao diện mới phải được vẽ/lưu bằng uGUI/TMP trong scene hoặc prefab có thể sửa trực tiếp trong Editor. Không dựng GameObject, thêm component UI hay tạo cây giao diện bằng code runtime. Danh sách động chỉ tái sử dụng view đã vẽ hoặc instance từ prefab. Bố cục/font/sprite trong prefab là nguồn chỉnh sửa chính; script chỉ binding dữ liệu, tương tác và tiến độ.

- **Inspector là nguồn cấu hình hiển thị trong cả Edit Mode và Play Mode.** Các thiết lập như bố cục, kích thước, màu, alpha, sprite, font, Outline và hiệu ứng nút phải phản ánh ngay giá trị đang chỉnh trên đối tượng. Giữ các override của scene và prefab instance. Script không được gán đè các giá trị này khi khởi tạo, bật lại UI, làm mới dữ liệu, đổi trạng thái hoặc chạy `OnValidate`.
- Khi giao diện đổi theo dữ liệu hoặc trạng thái, cấu hình sẵn từng biến thể trong prefab. Ví dụ, đặt hình rương đóng và rương mở qua tham chiếu trong Inspector, rồi để script chọn hình tương ứng và bật dấu báo nhận thưởng. Màu và hiệu ứng của từng thành phần do Inspector quyết định. Khi sửa UI, kiểm tra bằng cách đổi một giá trị trực tiếp trong Inspector ở cả hai chế độ và kích hoạt các lần làm mới liên quan.

- **ScriptableObject luôn hiện song song tiếng Anh và tiếng Việt (từ 31/12/2026).** Mỗi ô trong Inspector ghi tên gốc tiếng Anh trước, tiếng Việt sau, ví dụ "Open In Editor · Mở thử trong Unity". Tên tiếng Anh phải khớp tên biến để tìm được trong script. Phần tiếng Việt nói đúng bản chất của ô, kèm đơn vị nếu là số. Lời giải thích khi rê chuột viết bằng tiếng Việt, nêu ý nghĩa của giá trị đặc biệt như `-1` hoặc `0`. Tên biến, class và enum trong code giữ tiếng Anh. Quy tắc áp dụng cho cả lớp con, danh sách và lựa chọn enum bên trong. Khi thêm hoặc sửa ô của một ScriptableObject, hoàn thành luôn phần này.
  - Ô dữ liệu: ghi `[InspectorName("Tên tiếng Việt")]`, chỉ ghi phần tiếng Việt. Thêm `[Tooltip("…")]` khi tên chưa nói hết đơn vị, điều kiện hoặc giá trị đặc biệt. Tên tiếng Anh tự lấy từ tên biến. Tiêu đề nhóm ghi `[Header("English · Tiếng Việt")]`.
  - Lựa chọn enum: ghi đủ cả hai phần, ví dụ `[InspectorName("Ranger · Cung thủ")]`.
  - Lớp con mới: thêm vào danh sách `CustomPropertyDrawer` của `BilingualGroupDrawer`. ScriptableObject mới tự có nhãn, không cần viết Inspector riêng.
  - Inspector riêng: dùng `BilingualFields.Field`, `Label` và `DrawAll` thay cho `PropertyField` và `DrawDefaultInspector`. Nhãn quá dài tự xuống dòng riêng. Các file này nằm ở `Scripts/Editor/Bilingual`.
  - Xong thì chạy **Tools → MrX Studio → Data → Verify Bilingual Fields**. Lệnh liệt kê các ô, lựa chọn và lớp con còn thiếu tên. Lời giải thích phải tự rà.

- Khi yêu cầu ghi **popup mặc định**, dùng **Language Modal** trong [Popup_Container.prefab](Assets/The%20Archer/Prefabs/UI/Menu%20Pages/Popup_Container.prefab) làm mẫu cho khung, lớp nền, thanh tiêu đề và nút đóng. Bố trí nội dung và gắn xử lý tương tác phù hợp với từng popup.

- Theo convention C# hiện có: namespace `MrX` phù hợp hệ thống, PascalCase cho type/member công khai, field serialized theo mẫu file lân cận. Giữ API `virtual`/kế thừa khi nó là điểm mở rộng đang dùng.
- Ưu tiên subclass, prefab variant hoặc asset cấu hình mới khi phù hợp. Không tạo lại một hệ thống đã có để xử lý cùng trách nhiệm.
- Đổi tên field serialized phải giữ khả năng đọc dữ liệu cũ, ví dụ dùng `FormerlySerializedAs` khi phù hợp. Không xóa reference Inspector mà không kiểm tra scene/prefab liên quan.
- Không đưa dependency `UnityEditor` mới vào runtime. Đặt công cụ trong thư mục `Editor` hoặc bọc điều kiện biên dịch đúng phạm vi.
- Không tự nâng Unity/package, thêm package hay đổi pipeline khi tác vụ không cần đến chúng.
- Không sửa trực tiếp file input C# được sinh tự động; tìm đúng `.inputactions` mà lớp runtime sử dụng rồi tái sinh theo workflow hiện có.
- UI gameplay dùng uGUI/TMP. Giữ điều hướng keyboard/gamepad, safe area và trạng thái tương tác khi thêm panel hoặc popup.
- Popup/animation vẫn cần hoạt động khi game pause; dùng unscaled time phù hợp. Phối hợp trạng thái mở page và quyền khôi phục `Time.timeScale`, tránh đóng một popup làm chạy game khi popup khác còn mở.
- Dùng AudioManager, ParticlesManager, EasingManager và các tiện ích hiện có khi phù hợp. Không thêm một bộ quản lý song song cho cùng nhu cầu nhỏ.
- Dự án đang dùng URP; không chạy Pipeline Switcher hoặc convert toàn bộ material chỉ để sửa một hiệu ứng. Giữ tương thích shader/rim/status effect hiện có.
- Physics phụ thuộc tên layer/tag và collision matrix. Tags hiện có `Wall`, `Ground`, `Obstacle`; layers gồm `Player`, `Enemy`, `Player Projectile`, `Enemy Projectile`, `Enemies Detector`, `Player Detector`, `Obstacle`, `Room Exit`, `Drop`, `Ground`, `Chest`, `Weapon Holder`.
- Khi chỉnh collider/môi trường, kiểm tra layer, tag, NavMeshObstacle và hai loại navigation surface hiện có trong Game scene.
- Khi chỉnh YAML bằng tay, xác minh GUID/fileID và asset đích qua `.meta`. Không sửa reference bằng phỏng đoán; không tạo thay đổi định dạng hàng loạt ngoài phạm vi.

## 11. Quy trình thêm hoặc sửa nội dung

| Loại công việc | Các phần cần đồng bộ |
| --- | --- |
| Stage / Room / Wave | `StageData`, Stage Database, prefab môi trường, spawn, reward, group shuffle, camera confinement, music, unlock condition và save cũ |
| Enemy / Boss | Enum ID, subclass `EnemyBehavior`, prefab, Animator/events handler, collider, navigation, status/renderers/healthbar, Enemies Database, drop và dữ liệu wave |
| Ability | Enum ID, data/level, behavior và prefab đúng kiểu, Abilities Database, icon/text, rarity, prerequisite, repeat/Endgame, apply/cleanup và resume |
| Projectile | Lớp nền phù hợp, prefab, registration/pool, target/layer/collision, damage/effect, reset và Hide/Clear |
| Status effect | Enum/mapping, logic tick, target handler, resistance/duration/cooldown, VFX/audio/shader, apply/remove và damage/text type nếu có |
| Item | ID ổn định, ItemData/levels, stat/ability, rarity/icon/price, Armory Database, unlock/drop và UI |
| Hero | ID ổn định, HeroData/levels, mục Giới thiệu ở trang Anh hùng, prefab, Animator/events, model/shader, animation mapping với weapon hỗ trợ, Armory Database và UI |
| Weapon | WeaponData/prefab, projectile registration, animation mapping hero–weapon, spawn point, range, stat và hiệu ứng |
| Permanent upgrade | Enum ID, UpgradeData/levels/price, behavior prefab, Upgrades Database, UI và cleanup khi thoát stage |
| UI / Popup | Controller hiện có, reference, event lifecycle, input navigation, pause/unscaled time, safe area và trình bày dữ liệu |

Dùng `Tools/MrX Studio/Stage Creator` cho authoring stage khi Editor sẵn sàng; công cụ có thể dựng scene tạm và lưu trạng thái authoring. `Tools/MrX Studio/Abilities Tester` hỗ trợ preset và kiểm tra ability. Sau thao tác công cụ, xem diff để phát hiện asset/scene bị đổi ngoài ý muốn.

Một nội dung chỉ hoàn thành khi dữ liệu đã được đăng ký đúng database, prefab có đủ reference và đường đi thực tế tới gameplay/UI đã được kiểm tra theo phạm vi. Có file trên đĩa chưa đồng nghĩa nội dung đã được tích hợp.

## 12. Các tùy biến và điểm cần lưu ý trong bản hiện tại

### 12.1. Tùy biến có chủ đích cần nhận diện

- `Scripts/Drop/DropManager.cs`, `CanDropItem`: luôn trả `true`; comment nêu mục đích cho boss rơi item lặp để farm. Không tự khôi phục khóa rơi một lần của template khi chỉnh loot khác.
- `Scripts/UI/Main Menu/FPSDisplay.cs`: bảng FPS trong trận chỉ hiện trong Editor và bản Development, tự ẩn ở bản phát hành.
- `Scripts/Other/ConsoleTimer.cs`: toàn bộ nội dung đang được chú thích lại và không còn gắn trong Game scene. Dùng `RunTelemetry` khi cần đo phòng/wave.
- `Scripts/Armory/ArmoryManager.cs`, `UnlockItem`: đăng ký listener equip ngay sau mở khóa item.
- `Scripts/UI/Main Menu/MainMenuStagesPageBehavior.cs`: trang stage đã tích hợp hero panel. Ở Ác Mộng, ô rương ải được ẩn vì nút Thưởng boss đã mở cùng bảng.

### 12.2. Bất nhất quan sát được qua đọc source

Các mục sau là đầu mối cần kiểm tra khi tác vụ chạm đến phần liên quan, không phải kết quả xác nhận tác động trong Play Mode. Không coi hành vi lỗi là yêu cầu phải bảo tồn; sửa trong phạm vi tác vụ và mô tả hành vi trước/sau.

| Vị trí | Quan sát |
| --- | --- |
| `Player/EnemiesDetector`, `Armory/WeaponBehavior` | Bán kính detector và vòng chỉ thị cùng theo `ArrowRangeStat`. Lifetime đạn chỉ tính lại theo tầm khi stat này đã có modifier, nên cần thử cả lúc chưa có modifier |
| `Toolkit/Save/SaveManager`, `SaveDatabase` | Khóa save dùng `string.GetHashCode()`. Thử đọc save cũ trước khi nâng Unity hoặc đổi scripting backend |
| `Packages/manifest.json` | `com.coplaydev.unity-mcp` theo nhánh `#main`. Cập nhật package có thể đổi phiên bản, khi đó cần chỉnh phiên bản máy chủ trong cấu hình MCP cho khớp |

Đối chiếu source ngày 28/12/2026 cho thấy các mục khảo sát cũ sau đã được xử lý: tăng rarity trong `AbilitiesManager` và `GoodChestBehavior`, crit nhân dồn giữa nhiều mũi, crit damage lấy nhầm `DamageReduction`, hủy đăng ký event ở `HeroBehavior`, gỡ modifier khi `Clear`, chọn ability ở `HealthChestBehavior`, `SimpleProjectile.ResetOverrides`, delay ở `RoomBehavior.EndWave` và import `UnityEditor` ngoài điều kiện biên dịch.

Danh sách này không thay thế review toàn diện. Đọc lại code hiện tại trước khi xử lý và bỏ mục đã hết hiệu lực.

## 13. Xác minh thay đổi và cách bàn giao

Chọn kiểm tra theo tác động thực tế; không chạy toàn bộ mọi lượt và không tạo test chỉ để lặp lại cách triển khai. Dùng kiểm tra tự động khi có điều kiện và chúng bảo vệ hành vi có ý nghĩa.

| Loại thay đổi | Xác minh phù hợp |
| --- | --- |
| Chỉ tài liệu | Đọc diff, kiểm tra Markdown, đường dẫn, tính đúng của khẳng định; không cần Play Mode hoặc Unity test |
| Script runtime | Kiểm tra compilation/Console; xác minh đường đi chịu ảnh hưởng và vòng đời cleanup |
| Combat / Enemy / Projectile | Spawn lần đầu, tái sử dụng pool, chết giữa đòn, hết wave, pause/resume, revive hoặc thoát màn nếu liên quan |
| Ability / Stat / Upgrade | Áp dụng, tăng/giảm level, gỡ modifier, tương tác build và resume nếu liên quan |
| Save / Progression / Economy | Run mới, save cũ, tiếp tục run, nhận thưởng một lần, tiền tạm/lâu dài và kết thúc run |
| Stage / Prefab / Content | Database/reference, spawn/animation, kết thúc wave/room, exit, NavMesh/camera và lưu/mở lại dữ liệu authoring |
| UI | Chuột/touch/keyboard/gamepad phù hợp, focus, đóng/mở lặp, pause và safe area |
| Rendering | Shader/material/VFX trong URP và hiển thị trên đường đi đã thay đổi |
| Editor tool | Thao tác công cụ, lưu/mở lại và kiểm tra diff của các asset liên quan |

Khi dùng Unity MCP, đọc trạng thái Editor và tài nguyên liên quan trước khi thao tác. Sau sửa script, đợi compilation kết thúc và xem Console; chỉ báo runtime đã được kiểm tra nếu thực sự chạy. Không cần làm phát sinh thay đổi scene/save để xác minh một tác vụ chỉ có tài liệu.

Bàn giao ngắn gọn bằng tiếng Việt: nêu điều đã thay đổi, mục đích, file chính, kiểm tra thực sự đã chạy và giới hạn còn lại có liên quan. Phân biệt kết luận từ source với kết luận từ runtime/build. Cập nhật tài liệu này khi thay đổi kiến trúc, ID/save, đường chạy, quy tắc nội dung hoặc tùy biến làm các mô tả trên không còn đúng.

## 14. Nhiệm vụ hằng ngày — bổ sung ngày 19/10/2026

- `Scripts/Quests` chứa database, save và manager; `Scripts/UI/Main Menu/Quests` chứa page. `GameController` khởi tạo manager sau khi save sẵn sàng; menu đăng ký `MainMenuPageType.DailyQuests = 3`, giữ nguyên các giá trị enum cũ.
- Cấu hình/icon ở `Assets/The Archer/Scriptables/Resources/Daily Quests Database.asset`; prefab chỉnh được tại `Assets/The Archer/Prefabs/UI/Menu Pages/Daily Quests Page.prefab`. Không đổi tên hoặc di chuyển database ra khỏi Resources nếu chưa sửa đường dẫn tải tương ứng.
- Ngày 28/12/2026, dock Android không có nút Daily Quests nên người chơi chưa vào được trang này. Manager vẫn được khởi tạo.
- Menu dùng prefab có sẵn; nếu chưa có prefab thì tạo view từ cấu hình. Dock thay ô hình cuộn giấy `ui_5` bằng tab QUESTS có chức năng; không thêm một hàng dock mới.
- Năm nhiệm vụ mặc định là hoàn thành stage 3 lần, hạ 50 quái, nhặt 3 item, đăng nhập và nâng hero một lần. Source chưa có resource node; không trình bày nó như tài nguyên đã được triển khai. Phần thưởng hiện dùng ví gold lâu dài.
- Hook tiến độ nằm trong `StageController.OnExitReached`, `RoomBehavior.ProcessDefeatedEnemy`, `DropManager.OnDropPickedUp` và setter `HeroSaveData.Level`. Không cộng lại các sự kiện này khi chỉ phục hồi save.
- Ngày reset là 00:00 UTC. Đồng hồ và tiến độ dùng cùng ranh giới ngày; ngày lùi không được mở lại thưởng đã nhận. Ngày lấy từ `TrustedClock`, xem mục **Đồng hồ cho quà theo ngày**.
- Mốc rương mở theo số nhiệm vụ hoàn thành, không đợi nhận thưởng từng nhiệm vụ. Cả thưởng nhiệm vụ và thưởng rương đều nhận một lần trong ngày. Reward được manager đọc từ database, kiểm tra ví trước khi đánh dấu đã nhận.
- GO của nhiệm vụ chiến đấu/nhặt item đưa về trang stage; GO nâng hero mở Armory với tab Heroes. CLAIM chuyển thành CLAIMED và khóa nút sau khi nhận. Cấu hình và save dùng ID chuỗi ổn định; đổi ID sẽ tạo danh tính nhiệm vụ mới.
- Nền sheet, hàng nhiệm vụ và vùng phụ dùng `ui_slot` với `Image.Type.Sliced`. Placeholder art thay được trong database; cần rebuild prefab để cập nhật các reference/typography đã được tạo trong hierarchy.
- `Tools/MrX Studio/Daily Quests/Build Editable Page Prefab` dựng lại prefab. Lệnh này thay hierarchy prefab theo builder; không chạy nếu cần giữ chỉnh tay chưa đưa lại vào builder. `Run Logic Checks` kiểm tra bằng save và ví tạm, không ghi dữ liệu người chơi.

## 15. Thành tựu — bổ sung ngày 19/10/2026

- `Scripts/Achievements` chứa database, save và manager. Trang nằm trong `Scripts/UI/Main Menu/Achievements`; dữ liệu và prefab chỉnh được tại `Resources/Achievements Database.asset` và `Prefabs/UI/Menu Pages/Achievements Page.prefab`. Giữ tên/đường dẫn Resources nếu chưa sửa nơi tải.
- `GameController` tạo manager xuyên scene; đối chiếu tiến trình cũ sau khi các manager hoàn tất Start. Trang và tab được đặt trực tiếp bằng prefab trong Main Menu scene; enum `MainMenuPageType.Achievements = 4`. Không còn tự cài trang/tab bằng code runtime.
- Có 48 định nghĩa mặc định chia đều Adventure, Battle, Collection, Upgrade. Tiến trình gồm tổng/loại stage hoàn thành, phòng hoàn thành, quái/boss hạ, item nhặt/loại sở hữu, rương mở, level hero/item và permanent upgrade. Nội dung dùng cơ chế có thật trong source; phần thưởng hiện là gold lâu dài.
- `Achievements` giữ lịch sử để duy trì mở khóa dài hạn như Pets. `Daily Achievements` lưu tiến độ mới và cờ nhận của từng mốc, reset lúc 00:00 UTC. Tiến độ lịch sử không cấp lại thưởng. ID định nghĩa và giá trị enum vẫn ổn định.
- Chỉ nhận thưởng khi đủ mục tiêu, ID tồn tại, ví hợp lệ và số dư không tràn. Đánh dấu trước callback ví, chặn lời gọi lồng nhau và lưu sau khi cộng vàng. Nhận lại không cấp thêm thưởng; mức hoàn thành đếm mục tiêu đạt được, không phụ thuộc đã nhận thưởng hay chưa.
- Hook đặt ở hoàn thành stage, callback defeat được room theo dõi, nhặt item, mở khóa item, setter level hero/item, mua permanent upgrade và animation mở rương. Rương reset cờ chống lặp mỗi Spawn. `ContinuePlayingSave.achievementRoomWatermark` tránh cộng phòng lần nữa khi resume tại phòng đã hoàn thành; reset khi Disable run. Các lần hạ quái/mở rương thực tế trong phần wave phải chơi lại được tính là hành động mới.
- Save cũ chỉ được bổ sung mức tối thiểu từ stage đã hoàn thành, item sở hữu và level nâng cấp còn trong save. Đối chiếu nhiều lần không cộng thêm, không giảm tổng đã ghi. Không suy đoán số quái, phòng, rương hay item drop trong lịch sử chưa được lưu.
- Manager cập nhật theo sự kiện, cache chỉ số theo metric/category và tra ID bằng dictionary/hash set. Gộp ghi tiến trình tối đa một lần mỗi hai giây khi đang phát sinh sự kiện, nhận thưởng lưu ngay; manager tự tắt khi không còn ghi chờ. Dữ liệu vẫn tham gia cơ chế lưu chung khi mất focus/thoát ứng dụng.
- Trang dùng pool bằng số hàng của nhóm lớn nhất (mặc định 12) thay vì tạo 48 hàng. Chỉ cập nhật nội dung khi dirty; không tạo lại UI khi đổi nhóm. Nhóm mới mở xếp thưởng nhận được trước, chưa đạt tiếp theo, đã nhận cuối cùng. Giữ nguyên vị trí hàng trong lúc nhận thưởng để nhấp đúp không vô tình nhận hàng khác. Bàn phím/gamepad có điều hướng rõ ràng, tự cuộn tới hàng nhận thưởng được chọn.
- Sheet, hàng, ô nhóm và nền phụ dùng `ui_slot` Sliced với material dùng chung `Resources/Achievements Slot.mat` (shader UI/Default, bù sắc ấm của sprite gốc để đạt tông trắng/xanh). Hình minh họa/icon là tài nguyên sẵn có có thể thay trong database hoặc prefab. `Tools/MrX Studio/Achievements/Create Database If Missing` chỉ tạo khi chưa tồn tại. `Build Editable Page Prefab` thay hierarchy theo builder, vì vậy cần đưa chỉnh sửa tay quan trọng trở lại builder trước khi dựng lại. Thay số định nghĩa, category hoặc reference art cần dựng lại prefab tương ứng.
- `Tools/MrX Studio/Achievements/Run Logic Checks` và `AchievementsVerification.VerifyLiveButtons()` dùng save/ví tạm; không xóa hoặc cấp vàng vào dữ liệu người chơi để kiểm thử. Xác minh runtime và build player là hai mức kiểm tra riêng.
- Mỗi tab có một hàng `Daily Achievement Row.prefab` ở trên danh sách. Tiến độ và đồng hồ của `Daily Achievements` dùng mốc 00:00 UTC. Ngày lưu đi trước ngày thật, do save cũ theo UTC+7 hoặc do chỉnh đồng hồ, được quy về ngày hiện tại và giữ tiến độ cùng cờ nhận đến mốc reset. Các điều kiện lần lượt là chơi đến màn kết quả của một ải Cơ bản (20 ngọc), hạ 500 quái (40 ngọc), xem đủ ba quảng cáo thưởng (150 ngọc) và nâng cấp trang bị một lần trong Forge (30 ngọc). Mỗi thưởng nhận một lần trong ngày. Khi tiếp tục wave, bộ đếm nhiệm vụ ngày bỏ qua số quái đã được tính trước đó trong wave.

### Thông báo trên thanh menu

- Dấu đỏ Thành tựu theo dõi cả quà theo mốc và quà ngày chưa nhận. Hero tính số thẻ của các hero đã mở và chưa tối đa cấp. Hai dấu này chỉ hiện khi tab tương ứng đã mở khóa.
- Save `Armory` lưu riêng `hasNewEquipment` và `hasNewRunes`. Save cũ mặc định đã xem cả hai. Trang bị và rune cấp sẵn lúc tạo hồ sơ không bật dấu đỏ. Mở danh sách nào thì xóa cờ của danh sách đó sau khi hiển thị. Chấm trên tab Trang bị chính vẫn nhấp nháy nếu danh sách còn lại có đồ mới.
- Dấu đỏ của tab Nâng cấp hiện khi cây kỹ năng đã mở và còn điểm đủ để nâng ít nhất một ô.
- Có thể chỉnh từng chấm trong `MainMenu_Android.prefab` và nhịp nháy `noticeBlinkInterval` trên `MainMenuDockBehavior`.

## 16. Nâng level và ghép trang bị — cập nhật ngày 19/10/2026

- Trang `UI/Main Menu/Forge/ForgePageBehavior` đăng ký qua ô búa `ui_4` trên dock, enum mới `MainMenuPageType.Forge = 5`. `Resources/Forge Page Database.asset` giữ reference art/Armory và `Resources/Forge Page.prefab` là giao diện chỉnh được. Menu tự cài trang khi chạy, không cần lưu lại Main Menu scene.
- Nâng level vẫn nằm ở popup Stage/Armory, dùng nguyên `ItemData.ItemLevels`: giá, stat, rarity và ability chỉnh trực tiếp trong Inspector. `Armory/EquipmentForge.cs` xử lý mua level qua `ArmoryManager.Forge`; tên API được giữ để tương thích nhưng không còn là cơ chế của trang Forge. Không chuyển mốc level vào công thức rèn.
- `TryUpgrade(id, expectedLevel)` kiểm tra sở hữu, index save, MAX, giá và ví lâu dài, từ chối yêu cầu cũ/lồng nhau. `CurrencySave.TryWithdrawAndCommit` commit số dư/level nhất quán rồi phát sự kiện, lưu ngay sau mua; popup có chặn nhấp liên tiếp bằng unscaled time. Save level cũ và equip state được giữ.
- Trang Forge dùng `Scripts/Crafting/EquipmentCrafting` để mở khóa trang bị chưa sở hữu ở index level 0 (Lv.1). Mỗi ItemData có phần `Crafting` độc lập trong Inspector: bật/tắt, số mảnh riêng theo ID của chính món đó và material costs. Mọi item đang đăng ký đã bật công thức, yêu cầu 0 mảnh, dùng Wood/Iron/Leather với ba mức 6/3/1, 10/4/1 và 16/6/2. Trang Forge đang ẩn bằng `openShowForge`. Món đã sở hữu hiển thị OWNED và không thể rèn bản trùng hoặc tăng level qua Forge.
- Save `Crafting Inventory` lưu kho lâu dài, key `fragment:<ItemData.Id>` và `material:iron/crystal/scroll/leather`, bộ đếm long chống tràn. Không đổi ID hoặc enum đã serialize. Ghép kiểm tra đầy đủ mọi điều kiện trước khi trừ, commit cả chi phí/sở hữu trước callback, không tự equip. Save ngay sau rèn, chống lặp/lồng nhau; item mới vẫn đi qua UnlockItem để gắn listener và ghi thành tựu sở hữu.
- `ArmoryManager` tạo CraftingManager sau InitItems/InitHeroes. Manager nhận sự kiện nhặt đồ/ghép, gộp ghi kho tối đa một lần mỗi hai giây khi có tiến độ, tự tắt khi idle. Kho tham gia cơ chế save chung khi mất focus/thoát. Nguyên liệu đã nhặt được giữ khi thua/bỏ run; loot chưa nhặt không được cấp. Không chuyển chúng lần nữa qua GrantPickedUpItems hoặc ví gameplay.
- `Resources/Crafting Database.asset` cấu hình bốn material/icon và profile loot quái thường, boss, rương. Mặc định thử nghiệm: quái thường 12% rơi một đơn vị, boss/rương 100% rơi 2–4; mỗi lần rơi là một stack. Đây là cấu hình ban đầu, chưa phải cân bằng cuối. Fragment target chỉ chọn món chưa sở hữu có công thức hợp lệ; hết target thì rơi nguyên liệu. Đồ nguyên chiếc và phần thưởng ability của rương hiện có vẫn được giữ.
- Hook quái nằm trong nhánh aliveEnemies.Remove thành công của RoomBehavior và tôn trọng UseDrop. Hook rương nằm trong animation mở hoàn tất, dùng cờ chống lặp/reset mỗi Spawn. DropType.CraftingResource = 5 được nối cuối enum, prefab `Resources/Crafting Drop.prefab` dùng pool riêng trong DropManager. Gọi DropCrafting với payload, không cấu hình loại này vào EnemyData.Drops/gọi generic Drop. Payload/cờ pickup/callback spawn trễ được dọn khi tắt object; HideAllDrop đã đổi sang duyệt ngược để dọn đủ.
- Forge hiển thị công thức gồm cả món chưa sở hữu, số mảnh, ô vật liệu, stat đầu ra từ ItemLevels[0] và trạng thái FORGE/OWNED. Không dùng giá vàng hoặc preview level kế tiếp ở trang này. Weapon hiển thị ATK/CRIT/ATK Speed theo dữ liệu/default thực tế; không tạo chỉ số Power giả. UI uGUI/TMP dùng ui_slot Sliced, material pastel dùng chung, bảy hàng stat tái sử dụng, dirty/event updates, tắt component khi ẩn, điều hướng gamepad và khóa dock cho Settings.
- `Tools/MrX Studio/Forge/Install Crafting Assets` chỉ tạo cấu hình/prefab còn thiếu. `Enable Default Recipes For Registered Items` là thao tác authoring tường minh để bật công thức mặc định cho các item chưa bật; không chạy tự động khi vào game. `Build Editable Page Prefab` thay hierarchy theo builder: đưa chỉnh tay cần giữ trở lại builder trước khi chạy. Đổi icon/hình đe trong database cần dựng lại prefab.
- Kiểm tra: `Run Crafting Checks` cho công thức/kho/ghép; `Run Level Upgrade Checks` cho đường nâng level cũ. `CraftingVerification.VerifyLiveButtons/VerifyLiveLoot` dùng save, kho và pool tạm để thử UI/loot/rương; không cấp tài nguyên hay xóa save người chơi. Hướng dẫn authoring và giới hạn kiểm tra ở `Docs/Crafting.md`.


## 17. UI prefab và Armory/Upgrades — cập nhật 19/10/2026

- Các mục UI tự dựng hoặc rebuild theo builder ở phần 14–16 mô tả cách triển khai trước đây. Quy trình hiện tại ưu tiên prefab chỉnh trực tiếp; xem `Docs/Menu UI Prefabs.md`. Không rebuild để cập nhật chỉnh tay.
- Năm trang và dock nằm trong `Assets/The Archer/Prefabs/UI/Menu Pages`. Scene Main Menu tham chiếu instance trực tiếp trong danh sách pages/dockItems. Không còn runtime Install/fallback dựng UI. Ba prefab chuyển từ Resources giữ nguyên GUID. Canvas asset bật để xem trong Prefab Mode; visibility runtime được MainMenuScreenBehavior thiết lập.
- Upgrades dùng UpgradeDashboardPage và PermanentUpgradeService: giữ 9 UpgradeData/ID/mốc giá, trong đó 7 nhánh đang mở; chọn hàng xem trước hiệu ứng và chỉ số sau một cấp; kiểm tra ví, giá, stale level, maximum và reentry trước khi mua, lưu ngay sau commit. Không thêm upgrade không tồn tại trong database.
- ArmoryStatsSnapshot sử dụng overload PlayerStatsHandler.Init(heroLevel, itemLevels) dùng chung với gameplay, rồi áp 9 permanent upgrades theo đơn vị behavior hiện có. Đây là chỉ số loadout giữa các lượt, chưa áp ability/buff trong trận. Crit/dodge theo 0–100; DamageReduction là hệ số nhận damage. Không thay công thức crit damage cũ ngoài phạm vi.
- ArmorySave bổ sung sức chứa mặc định 40 và pendingEquipment; không đổi ID/key cũ. Túi tính toàn bộ ItemData đã sở hữu gồm đồ đang mặc. Mua thêm 10 ô bằng vàng, giá Inspector mặc định 100, giới hạn mặc định 200 tại Resources/Armory Dashboard Database. Save cũ quá 40 giữ nguyên đồ. Trang bị nhận khi đầy được lưu chờ, rèn chặn trước khi tiêu tài nguyên.
- Armory dùng ô inventory đã vẽ trong prefab, tái sử dụng theo vùng cuộn; hộp thoại và footer hero cũng có sẵn trong prefab. Compact stats của HeroPanel chỉ tắt riêng tại Armory để tránh hiển thị đồng thời hai bộ số khác cách tổng hợp; Stage giữ thiết lập cũ.
- Kiểm tra authoring/logic ở Editor/ArmoryUpgradeVerification; kiểm tra live dùng ví/save thử và khôi phục dịch vụ thật. Không xóa hoặc cấp tài nguyên vào save thật để kiểm tra.


## 18. Vòng quay, rương gem — bổ sung 19/10/2026

- Currency mới `gem` được nối sau `gold` trong Currencies Database, dùng manager/save/indicator cũ, không đổi gold/default currency. Gem mới mặc định 0, không tự cấp tiền để test.
- Scripts/Lucky Rewards có LuckyRewardTable, LuckyRewardsService và delivery sang currency/Armory/kho crafting. Các bảng tại Scriptables/Lucky Rewards; tất cả quà/quantity/weights chỉnh Inspector. Vòng quay dùng video có thưởng, tối đa 3 lượt/ngày, mùa 7 ngày kết thúc sáng thứ Hai, đều theo 00:00 UTC. Rương ở sảnh là Warrior (50 gem hoặc chìa bạc) và Glory (250 gem hoặc chìa vàng) qua `EquipmentChestService`. `Gem Chest.asset` là cấu hình cũ. Weight chuẩn hóa theo tổng, không hardcode 100. Equipment quantity 1. Mỗi món vào túi thành một bản riêng, túi đầy dùng pendingEquipment.
- Stage Lucky Rewards prefab đặt trực tiếp vào Stage Page. Popup, row và wheel slice đều là prefab trong Prefabs/UI/Lucky Rewards; runtime chỉ binding và instance prefab view khi tăng reward entries, không dựng component/UI. Hai ảnh đính kèm đã import Sprite. Wheel sector/icon chia đều theo số quà đang bật; weight chỉ quyết định chọn thưởng và phần trăm bên phải. Kim dừng đúng midpoint ô của prize đã chọn, không suy xác suất từ diện tích ô.
- Save `Lucky Rewards` giữ sequence/receipt ID và giá trị. Trừ gem và cấp/lưu quà trước animation. Chưa xác nhận receipt thì không mua tiếp. Đóng/thoát giữa animation, mở lại chỉ hiển thị receipt, Continue không grant lại. Không đồng nhất receipt với hàng đợi grant; quà đã được cấp. Giữ save key/ID.
- Service từ chối cấu hình/ví/quà không hợp lệ, overflow và số dư thiếu trước thanh toán; có guard reentry. Popup khóa dock, hỗ trợ Cancel và unscaled animation. Chỉ là kinh tế offline theo save hiện có, không phải giao dịch máy chủ.
- Docs/Lucky Rewards.md ghi cách chỉnh/clone và các giới hạn. Editor/LuckyRewardsVerification dùng ví/save tạm; không sửa hoặc xóa dữ liệu người chơi để kiểm tra.

## 19. Công cụ DEV và Stage preview — bổ sung 19/10/2026

- Prefabs/UI/Stage/Developer Tools.prefab chứa bảng cấp Gold/Gem và trang bị từ Armory Database, không dựng UI bằng runtime code. Scriptables/Developer Tools Settings.asset có công tắc chung, quyền dùng ở development/release và các mức tiền. Ngày 28/12/2026, `toolsEnabled`, `alphaTest`, `resetMobileProfileOnStartup` và quyền dùng ở cả development lẫn release đều tắt; `open` bật nên game đọc `openStarterProfile` và nhóm `openShow…`. Tắt Tools Enabled hoặc GameObject để bỏ công cụ khỏi màn hình.
- DeveloperGrantService kiểm tra quyền mỗi lần cấp, số lượng dương, currency gold/gem, ItemData đã đăng ký, overflow và reentry. Dùng LuckyRewardDelivery để cấp từng món và đưa vào hàng chờ khi túi đầy. Lưu ngay với save key hiện có. DEV thao tác thật ghi vào hồ sơ, còn kiểm tra dùng dữ liệu riêng.
- Stage Page.prefab là variant của trang Stage cũ, giữ nested Hero Panel/Stage Panel và được scene tham chiếu trực tiếp. HeroPreviewBehavior có AspectRatioFitter tùy chọn: ảnh tĩnh đúng aspect trước Play, render texture vuông khi chạy. StageHeroIdentity cập nhật tên/cấp qua event. Ảnh mẫu từ StageDatabase[0] có sẵn trong prefab và được ẩn khi selector khởi tạo icon thật.
- Hướng dẫn tại Docs/Developer Tools and Stage Preview.md. Không chạy công cụ thiết lập ban đầu để ghi đè chỉnh sửa Prefab Mode. Các popup bật sorting override cho Canvas lồng sẵn khi mở để chắn đúng UI phía sau.
- ArmoryHeroPanel.EnsureInitialized khởi tạo pool/spacing một lần từ Start hoặc Init, để Stage.Start không phụ thuộc thứ tự Start của panel. MainMenuStageSelector cleanup chịu được trường hợp Init chưa chạy.

## 20. Thương hiệu công cụ và namespace — cập nhật 19/10/2026

- Namespace gốc hiện là `MrX`; menu phát triển và Create Asset là `MrX Studio`. Dùng các tên này khi thêm source/công cụ. Các cửa sổ Stage Creator, Abilities Tester, Pipeline Switcher và Readme có tiêu đề MrX Studio. `Tools/MrX Studio/Tools Guide` mở hướng dẫn ở Docs.
- Cập nhật đồng bộ type metadata của scene/prefab/ScriptableObject, managed references điều kiện mở Stage, reflection và custom shader editor. Input Asset.cs được sinh lại từ `.inputactions` bằng importer với namespace `MrX.Input`, không sửa tay file sinh tự động.
- Các điều kiện mở Stage giữ `MovedFrom` cho namespace gốc để nhận asset cũ. Giữ GUID/.meta, ID nội dung, enum, save keys và cấu hình định danh ứng dụng/vị trí save. Không tìm/thay chuỗi lịch sử hoặc khóa tương thích để xóa dấu vết tên cũ.
- Shader đang hoạt động dùng nhánh `MrX/...`, hai shader nhân vật được đổi tên file qua AssetDatabase và giữ GUID. Gói `.unitypackage`, credit và AssetOrigin gốc giữ làm tài liệu/nguồn nhập cũ; không import lại gói cũ chỉ để áp dụng đổi namespace. Không chạy Pipeline Switcher để thực hiện đổi tên.

## Loot boss và inventory — cập nhật 19/10/2026

Mục này thay thế mô tả profile loot và bốn nguyên liệu trước đây ở mục 16. Hướng dẫn chi tiết: [Crafting](Docs/Crafting.md). Báo cáo kiểm tra: [Verification](Docs/Verification%202026-10-19.md).

- Quái nhỏ và rương ability không còn phát item/mảnh/nguyên liệu. EnemyBehavior bỏ qua generic Item/CraftingResource; CraftingManager.DropLoot là API legacy không phát thưởng.
- Boss có UseDrop tạo một Boss Loot Chest dùng pool. Bảng BossChestRewards trên override stage ưu tiên hơn EnemyData, sau cùng fallback Crafting Database. Chỉ Equipment/Fragments; trọng số và số lượng chỉnh Inspector. Claim có receipt theo run token/phòng/wave/spawn, chặn nhận lặp và phục hồi thưởng chưa nhận ở menu.
- Vật liệu đang bật là Iron (ID 0), Leather (ID 3), Wood (ID 4 mới). ID Crystal/Scroll và số dư cũ được giữ nhưng không dùng trong cấu hình hiện tại. Công thức cũ chuyển chi phí Crystal + Scroll thành Wood; không đổi ItemLevels, ID hoặc save sở hữu.
- Lucky Wheel/Gem Chest đang cấu hình currency và ba nguyên liệu; không có item/mảnh đang bật. Mỗi mảnh theo item ID hoặc vật liệu là một stack trong Armory ALL, hiển thị số lượng và xem chi tiết khi bấm. Chỉ equipment chiếm sức chứa túi.
- Ô trống dùng ui_inventory_empty.png từ ảnh người dùng; icon trắng đầy đủ, không vũ khí mờ/text cộng đè. Forge có ba material view được lưu trong prefab. Không tạo UI runtime.
- Công cụ chuyển cấu hình: Tools/MrX Studio/Loot/Install Loot and Inventory Assets. Chỉ dùng authoring tường minh ở Edit Mode, xem diff sau khi chạy.
- Kiểm tra 19/10 đã sửa rarity increment, crit damage bị nhân dồn giữa nhiều mũi, đăng ký event hero khi hủy, cleanup modifier upgrade/Trifecta, chọn ability Health Chest khi ít lựa chọn, reset projectile pool, callback drop trễ và nhiều yêu cầu save liên tiếp. Mục 12.2 đã được đối chiếu lại ngày 28/12/2026; xem báo cáo xác minh cho đợt sửa 19/10.

## Kết toán phần thưởng — cập nhật 19/10/2026 sau kiểm tra run

Mục này thay thế mô tả cấp/lưu ngay khi tạo/nhặt rương boss ở phần cập nhật loot trước. Hướng dẫn và đường dẫn đầy đủ: [Run Rewards and Save](Docs/Run%20Rewards%20and%20Save.md).

- Quản lý tỉ lệ rơi trang bị theo từng boss trong từng room/wave tại **Stage Creator → Enemy Overrides Behavior → Drop Overrides → Item → Chance**. Mỗi boss trong stage đăng ký phải có cấu hình Item riêng trên spawn để có thể cân bằng một phòng độc lập. Khi sửa tỉ lệ, giữ cấu hình tương ứng của layout dùng để tiếp tục lượt cũ. Bảng `BossChestRewards` và các dòng Item trong `EnemyData` phục vụ dữ liệu chưa có cấu hình tại spawn. Tổng `Chance` dưới 100 để phần còn lại là xác suất không rơi.
- Boss receipt tách collected (đã nhặt) và claimed (đã kết toán). Nhặt chỉ xếp thưởng và thông báo; cuối run cấp cùng tiền, gộp vật phẩm/mảnh trên màn thắng/thua và lưu một lần. Cờ claimed cũ không được grant lại.
- SaveManager gom yêu cầu ghi thường trong Game scene đến FinalizeRunRewards; checkpoint lúc mất focus/đóng app vẫn giữ để resume, chưa kết toán loot. Nhiệm vụ/thành tựu vẫn cập nhật RAM khi giết quái.
- Kết quả dùng Run Loot Reward Card.prefab; không tạo graphic runtime. Gem Wallet.prefab được đặt trong Armory/Upgrades/Forge/Daily Quests/Achievements; Stage giữ ví gem đã có.

## Ngôn ngữ menu — 20/10/2026

Stage có Language Picker prefab, save riêng Language Settings. `MenuLanguage.Codes` hiện chỉ mở `en` và `vi`; bảng dịch còn trường es/pt/fr nhưng người chơi không chọn được. Bảng Menu Translations trong Resources giữ nội dung; font Latin/Vietnamese SDF đóng tĩnh từ font có sẵn. LocalizedMenuScope trên các trang/dock chỉ binding nhãn và giữ dữ liệu động, không tạo UI runtime. Phạm vi hiện tại là Stage và nhãn menu chung; nội dung chưa có bản dịch giữ tiếng Anh. Xem Docs/Menu Languages.md.

## Năng lượng, đổi gem và bản dịch mở rộng — 20/10/2026

- Currency `energy` được thêm sau gold/gem, không thay ID cũ. MenuEconomyService dùng ví hiện có và save `Energy Recovery` để hồi theo giờ thực UTC, kể cả offline, dừng tại trần và không tích trữ hồi khi đầy. Hồ sơ cũ được khởi tạo đầy một lần. Cấu hình tại Resources/Menu Economy Settings.
- GameController.TryStartNewRun kiểm tra stage mở khóa, số năng lượng và guard chuyển màn trước khi tăng attempts/chuyển scene/lưu. Resume và đường testing Editor trực tiếp không tính phí lần nữa. StageData.energyCost chỉnh Inspector từng stage và Stage Creator; cả 10 ải và Tháp đang đặt 0.
- Menu Economy.prefab đặt trong sáu trang; các ví cũ được ẩn có giữ reference. Nút + sau gold/energy mở bảng xác nhận dùng gem, chặn số âm/overflow/thiếu tiền, đầy năng lượng và callback reentry. Bố cục/sprite/font chỉnh prefab; runtime chỉ binding.
- Menu Translations mở rộng cho Upgrades/Achievements/Forge và các tên trang bị đang dùng. Normalize khoảng trắng xử lý mô tả nhiều dòng; template nhiều placeholder ưu tiên mẫu cụ thể, giữ số liệu động. Nguồn nhập mới Menu Translation Additions.txt không ghi đè bản dịch Inspector đã sửa.
- Xem Docs/Energy and Gem Exchange.md và Editor/MenuEconomyVerification.cs. Kiểm tra dùng save/đồng hồ/ví riêng; không cấp tài nguyên vào save thật.

## Menu ngang/dọc, Quest và hạn mức — cập nhật 20/10/2026

- Sáu trang và dock có ResponsiveMenuLayout lưu profile ngang/dọc trong prefab; ResponsiveMenuSurface chỉ chọn profile và fit đồng nhất vào safe area bằng UnityEngine.Device.Screen để hỗ trợ Device Simulator. Ngang 3840×2160, dọc 1080×2160; không dựng UI runtime. Preview/Capture trong Inspector hỗ trợ chỉnh trực tiếp; giữ profile khi chạy lại installer.
- UI/ScrollWheel đã nối InputSystemUIInputModule, viewport nhận raycast. Inventory 6 cột ngang/4 cột dọc, tiếp tục tái sử dụng view. Touch drag vẫn giữ.
- Menu chọn ải cao nhất đã mở mỗi lần tải scene (`SelectHighestUnlockedEntry`). Khi có run dở tiếp tục được, menu chọn ải của run đó. ContinuePlayingSave.stageContentId giữ stage của run và migration từ lựa chọn cũ; StageController khôi phục index gameplay để DropManager vẫn đọc đúng stage.
- Mua năng lượng đang tắt: `dailyEnergyPurchaseLimit = 0` ẩn nút mua và chặn giao dịch. Đặt số lớn hơn 0 để mở lại; hạn mức reset 00:00 UTC và chỉ thành công mới tính lượt. Save Energy Recovery giữ purchaseDay/energyPurchases; gold không giới hạn theo quota này.
- Bảng dịch gồm cả Quest. Xem Docs/Responsive Menu and Daily Updates.md để sửa profile, cấu hình và tra đường dẫn.

## Trang Anh hùng — 29/12/2026

- Giao diện nằm tại `Character_List/Maya portraits` trong `MainMenu_Android.prefab`, script `HeroShowcase` chỉ gán dữ liệu. Hai mũi tên lướt vòng qua mọi hero trong Armory Database theo thứ tự đăng ký. Lướt không đổi hero đang dùng, chỉ nút chọn dưới cùng mới đổi và lưu. Prefab vẽ sẵn 10 chấm vị trí.
- Nút dưới cùng có ba biến thể trong `Hero choice`: `In use`, `Choose`, `Locked`. Khi túi đầy, nút chọn bị khóa và hiện lý do. Nút Nâng cấp mở thẳng bảng nâng cấp. Chạm ảnh hero để mở trang chi tiết.
- Độ khó, số vạch, ưu điểm và nhược điểm nhập tại **Giới thiệu ở trang Anh hùng** trên từng HeroData, gồm tiếng Việt và tiếng Anh, tối đa ba dòng mỗi bên. Chúng chỉ để hiển thị. Khi đổi chỉ số hoặc thêm hero, sửa lại các dòng này cho khớp. Con số cạnh vạch và phần chênh lệch luôn đọc từ `HeroLevel`, so với hero đang dùng ở cùng cấp của hero đang xem.
- Hero có hai kỹ năng riêng dùng cụm `Hero skills` gồm hai dòng, hero một kỹ năng dùng `Hero skill`. Script chỉ bật đúng cụm. Khi kỹ năng thứ hai chưa mở, hàng `Skill 2` bật `Icon locked` và `Cost locked` thay cho biểu tượng và dòng nội lực.
- Mép dưới của nút chọn đặt ở 13% chiều cao màn hình để thanh menu không che trên máy tính bảng.

## Lực chiến — 31/12/2026

- Lực chiến cho người chơi biết mình mạnh tới đâu, và dự kiến dùng cho bảng xếp hạng sau này. Con số chỉ để hiển thị, không tác động ngược lên sát thương, độ khó hoặc phần thưởng.
- Trọng số và năm bậc nằm ở `Scriptables/Resources/Combat Power Database.asset`. `CombatPower` là nơi duy nhất tính số, từ `ArmoryStatsSnapshot` của hero đang dùng. Công thức: sức đánh mỗi giây + 2 × độ trâu + chính xác + 20 × né tránh + 4 × kháng trung bình + 20 × cấp hero + 10 × điểm kỹ năng đã dùng. Sức đánh và độ trâu dùng chung phép tính với `PcEnemyCombatStats.CalculateCampaignEquipmentScale`.
- Bậc Bạc, Vàng, Bạch Kim ứng với sức cần có ở ba mốc chặn 3-3, 6-3, 9-3. Khi đổi trang bị, cường hóa, rune hoặc lộ trình độ khó, đo lại và sửa ba mốc này. Người chơi có thể tụt bậc nếu tăng mốc.
- `CombatPowerBadge` là ô nhỏ ở sảnh (`Stage Character HUD/Combat Power`) và trang Trang bị (`Hero Panel/Combat Power`). Trang đưa chỉ số đã tính sẵn vào `Show`, ô không tự tính theo khung hình. Ô ở trang Trang bị hiện thêm số tăng giảm, số này gộp lại khi còn bảng đang mở. Chạm ô để mở `Popup_Container/Combat Power Popup`.
- Bảng chi tiết vẽ sẵn năm hàng `Combat Power Tier Row.prefab`, mỗi hàng có đủ ba trạng thái: đã qua, đang ở, chưa tới. Thêm bậc thì thêm hàng trong prefab. Năm huy hiệu nằm ở `Sprites/UI/Combat Power`.

## Ba hero mới: Pháp sư, Hiệp sĩ, Hộ pháp — 30/12/2026

- Thiết kế, chỉ số mục tiêu và số đo nằm ở [Thiết kế hero](Docs/Thiet%20ke%20hero.md). Từ ngày 31/12/2026, theo yêu cầu của người dùng, chỉ Ranger mở sẵn. Ba hero kia có `unlockAccountLevel = -1`, `unlockCards = 10` và khóa cả trong Editor. Tiến trình sức mạnh mới kiểm tra với Ranger. Hồ sơ đang dùng hero bị khóa tự về Ranger với cây cung cũ, giữ nguyên cấp, thẻ và vũ khí của hero đó. Thẻ ngẫu nhiên từ thưởng qua ải, thưởng sao và vòng quay chỉ chia cho các hero đang mở.
- **Mở hero bằng thẻ.** Gom đủ `unlockCards` thẻ của đúng hero đó thì nút Mở khóa ở trang Anh hùng sáng lên và tab có dấu đỏ. `ArmoryManager.TryUnlockHeroWithCards` trừ số thẻ này, thẻ dư giữ lại để nâng cấp. Save giữ cờ riêng `unlockedWithCards`, không dùng `isUlocked` vì hồ sơ cũ đã có cờ này từ lúc chơi thử. Đặt `unlockCards` về 0 thì không mở được bằng thẻ và hero đã mở bằng thẻ cũng khóa lại.
- **Nguồn thẻ của hero khóa do người dùng tự thiết kế, hiện chưa có.** Người thử kín nhận thẻ bằng mã quà, xem mục **Giftcode**. Riêng hai bố cục cũ của Ancient Temple, chỉ dùng để tiếp tục lượt dở, còn ghi 1–3 thẻ Mage. Nguồn mới phải ghi rõ tên hero: `heroShardDrop` trên boss trong Stage Creator, hoặc `LuckyRewardKind.HeroShard` kèm `heroShard` trong code. `GetHeroCardTargets` và `CanGrantHeroCards` cho phép hero khóa nhận thẻ ở hai đường này. Trước khi phát hành phải có nguồn, nếu chưa có thì đặt `unlockCards` về 0 để trang Anh hùng không hứa điều chưa làm được.
- Mở một hero theo cấp tài khoản: đặt `unlockAccountLevel` từ 1 trở lên. Chỉ chơi thử trong Unity Editor: bật `openInEditor`, bản build vẫn khóa. Trong Editor, hero mở thử có cấp bằng hero cao cấp nhất đang sở hữu.
- Trang dữ liệu hero hiện nhãn hai thứ tiếng như mọi ScriptableObject khác. Khi thêm ô mới, làm theo quy tắc ở mục 10.
- `hideWhileLocked` trên HeroData che hero khi còn khóa: ảnh và biểu tượng kỹ năng thành bóng đen, tên, cấp, chỉ số và kỹ năng hiện `???`, không mở được trang chi tiết. Hero mở khóa thì tự hiện lại. Bóng đen là các đối tượng `Character silhouette` và `Icon silhouette` trong `MainMenu_Android.prefab`, chỉnh màu và viền tại đó.
- **Đòn thường** nằm ở `StrikeWeaponBehavior` trên prefab vũ khí: mỗi đòn có hệ số sát thương, góc trúng, lực đẩy và hồi máu. Có `spellPrefab` thì đòn rơi xuống đầu quái và không trượt. Có `bladePrefab` thì đòn phóng lưỡi đao về trước. Để trống cả hai là chém tại chỗ. Sự kiện `Strike` trong hoạt ảnh quyết định đòn nào và lúc nào trúng. Sát thương đi qua `HeroStrikes.Hit`. Tham số `Attack Step` trong Animator nhớ nhát kế tiếp trong 2 giây, nên nhích chân hoặc dùng kỹ năng không làm chuỗi đòn bắt đầu lại.
- **Lưỡi đao (từ 31/12/2026).** Mỗi nhát của Hiệp sĩ và Hộ pháp phóng một `BladeWave` về hướng nhìn, xuyên quái và dừng ở tường. Tầm bay bằng `attackRange` của hero cộng `bladeOvershoot`. `bladeSize` của từng nhát bằng 0 là không phóng. Chỉ nhát có góc 360 mới đánh thêm quanh người, và mỗi quái chỉ trúng một lần mỗi nhát. Lao kiếm dùng `Knight Dash Blade` chỉ để hiện vùng trúng, sát thương vẫn tính theo bán kính trong asset kỹ năng.
- Hiệu ứng hero lấy từ `Sprites/Sprites VFX` nằm ở `VFX/Heroes`, vật liệu ở `Materials/VFX/Hero FX`. Đổi hiệu ứng thì sửa prefab, giữ `Max Active Copies`. Ảnh trong kho chia nhiều ô nên phóng to sẽ mờ. Hiệu ứng lớn cần bản phóng nét riêng, mỗi ô khoảng 512 điểm ảnh, như `FX_Hit_RongYanJuRen_002_HD` của Thiên thạch, và cỡ tối đa cho Android phải đủ giữ nguyên bản đó. Sao choáng `vfx_hero_stun` gắn ở `Stun Effect` trên `Run Rage HUD.prefab` và dùng cho mọi kỹ năng gây choáng của ba hero này. Boss không bị choáng.
- Vũ khí cận chiến gắn vào `Right Weapon Parent` với cán dọc theo +Y. Vũ khí một lưỡi như rìu phải có lưỡi hướng về **−X** thì mới bổ bằng lưỡi, nếu mô hình ngược thì xoay đối tượng `Model` trong prefab vũ khí.
- Mọi khối mô hình trên người hero phải có tỉ lệ quanh ×1 trong prefab, kể cả khiên. Hiệu ứng cháy, độc, băng và điện bám vào từng khối và lấy tỉ lệ của khối đó. Khiên từng để ×100 nên lửa phình to che cả sân. Khi mô hình nhập vào quá nhỏ, tăng `Scale Factor` trong phần nhập FBX, không phóng to đối tượng trong prefab.
- **Hai kỹ năng riêng** là asset `HeroKitSkillData` trong `Scriptables/Armory/Heroes/Skills`, chạy bằng `HeroKitController` trên `Run Rage HUD.prefab`. Kỹ năng thứ nhất dùng nút Cuồng Nộ, có từ đầu. Kỹ năng thứ hai dùng nút Mưa Tên và **chỉ mở cùng bảng Nâng cấp kỹ năng (từ 01/01/2027)**, không tốn điểm. Điều kiện nằm ở `SkillTree.IsSecondSkillOpen`, trận đấu, nút Tự động và trang Anh hùng đều đọc từ đây. Mô tả đọc số từ asset qua các ô `{0}`–`{10}`, không ghi cứng số. Hồi chiêu và thời gian tăng sức mạnh được lưu khi rời trận giữa chừng.
- Mỗi hero giữ một vũ khí riêng qua `starterWeapon`. `ItemSaveData.reservedHeroId` nhớ vũ khí của hero trước, nên khi đổi về Ranger game đeo lại đúng cây cung cũ. Chín vị trí còn lại đang dùng chung cho mọi hero.
- **Vũ khí theo hero (từ 31/12/2026).** Mỗi bộ ải có một cung, một gậy, một kiếm và một rìu cùng phẩm, cùng cấp. Bảng thưởng boss chỉ ghi cây cung, `ArmoryManager.ForEquippedHero` đổi sang vũ khí cùng bộ của hero đang dùng. Khi thêm nguồn phát trang bị mới, gọi hàm này. Khi đếm món trong bộ, dùng `IsSetPieceEquipped`, không so ID với danh sách của bộ. Thứ tự sức đánh một mục tiêu người dùng chốt: Cung thủ > Hộ pháp > Hiệp sĩ > Pháp sư. Bảng số và cách đo: [Thiết kế hero](Docs/Thiet%20ke%20hero.md#vũ-khí-của-ba-hero-31122026).
- `blockedAbilities` trên HeroData loại các thẻ chỉ có nghĩa với mũi tên. Khi thêm thẻ mới tác động lên đạn, bổ sung vào danh sách của ba hero này.
- **Sáu thẻ mũi tên có bản riêng (từ 31/12/2026):** thêm mũi trước, bắn ra sau, bắn chéo, nảy, tách và bắn nhiều lượt. Tên, mô tả và biểu tượng nằm ở `Thẻ kỹ năng bản riêng` (`abilityVariants`) trên HeroData, `AbilityData.Title`, `Description`, `Icon` tự lấy bản của hero đang chọn. Cách hoạt động nằm ở `StrikeWeaponBehavior`, chữ và bảng số ở `AbilityPreview` qua `ByWeapon`. Khi thêm một thẻ kiểu này, làm đủ ba phần.
- Các thẻ dùng chung như Bắn nhanh, Bắn tỉa, Cận chiến, bốn thẻ hệ và bốn thẻ tăng hệ giữ cách hoạt động, chỉ đổi chữ qua `ByWeapon`. Tên và hình riêng của chúng cũng nằm ở `abilityVariants`, mục để trống thì dùng bản gốc của thẻ. Cỡ đạn, góc tản và tốc độ đạn không có tác dụng với `StrikeWeaponBehavior`, nên không ghi các chỉ số này trên thẻ của ba hero.
- Số trên thẻ dùng chung với Cung thủ. Cân bằng riêng từng hero bằng `sidePower`, `bouncePower`, `shardPower` trên prefab vũ khí, bảng số trên thẻ tự nhân theo. Chỉ đòn chính mới nảy và văng mảnh. Lưỡi đao phụ bỏ qua quái nằm trên đường bay của lưỡi trước, nếu bỏ quy tắc này thì thẻ bắn chéo mạnh gấp đôi khi đứng sát.
- `Barbarian.fbx` vẫn nhập kiểu Humanoid. Hộ pháp dùng avatar Generic riêng là `Guardian Avatar.asset` để chạy chung hoạt ảnh với hai hero kia.
- Mỗi hero có nhánh cây kỹ năng riêng và điểm riêng, xem mục **Lướt và cây kỹ năng**.
- Boss phải chịu được người chơi đứng sát. Trong coroutine, mọi vòng lặp chờ tới đích cần nghỉ ít nhất một khung hình, kể cả khi đã ở đích. Boss Golem từng làm đứng cả game vì thiếu bước này.

## Lướt và cây kỹ năng — 29/12/2026

- **Lướt** có sẵn cho mọi hero, tốn thể lực và có hồi chiêu riêng. Hướng lướt theo cần điều khiển, khi thả cần thì theo hướng nhân vật đang nhìn. `PlayerBehavior.TryDash` tự dừng ở tường và vật cản. Lướt không làm nhân vật kiệt sức vì cần đủ thể lực mới dùng được.
- **Mưa Tên** học trong cây, tốn nội lực. Tên trút xuống chỗ quái đang ngắm thành 5 đợt trong 2 giây, làm chậm quái thường và ghim chân ở đợt đầu. Boss chỉ nhận sát thương. Sát thương đi qua `EnemyBehavior.TakeDamage`, làm chậm qua `EnemyBehavior.Slow`, ghim chân qua `EnemyBehavior.Stun`. Hero tầm xa không dùng kỹ năng buộc phải áp sát quái.
- `RunSkillController` trong `Run Rage HUD.prefab` điều khiển cả hai nút. `HeroSkillController` gọi `Begin` và `End`. Nút Mưa Tên chỉ hiện khi đã học. Hiệu ứng nằm ở `Prefabs/Player/Arrow Rain Zone.prefab`.
- **Nút Tự động (từ 31/12/2026)** nằm góc dưới bên phải, đối tượng `Auto Card` trong `Run Rage HUD.prefab`. `AutoSkillController` tự dùng kỹ năng của hero đang chơi, mỗi lần một chiêu và cách nhau ít nhất `spacing` giây, tính cả chiêu bấm tay. Lướt không bao giờ tự chạy, giữ nguyên điều này khi thêm kỹ năng. Mốc hồi máu `healBelow` và `spacing` chỉnh trong Inspector. Lựa chọn bật/tắt lưu ở khóa `Auto Skills` qua `AutoSkillSettings`, mặc định tắt. Nút luôn ghi trạng thái đang bật hoặc đang tắt. Sau mỗi lần bấm, khung `Note` hiện vài giây và kể đúng các kỹ năng sẽ tự dùng của hero, thời gian hiện chỉnh trong Inspector.
- Kỹ năng hero mới phải có tên trong ghi chú của nút Tự động (`AutoSkillController.ShowNote`) và khai báo lúc nào đáng tự dùng: `HeroKitController.HasUseFor` với kỹ năng `HeroKitSkillData`, `HeroSkillController.TryAutoCast` với kỹ năng khác. Cuồng Nộ chỉ tự dùng khi đứng yên. Lao kiếm chỉ tự dùng khi có quái trên đường lao, theo cần điều khiển nếu đang chạy. Khi máu thấp, nội lực được giữ lại cho Hồi phục.
- Trang Nâng cấp chuyển thành **Nâng cấp kỹ năng** khi tài khoản đạt cấp 50 và cả 7 nâng cấp vĩnh viễn đang mở đều tối đa. Khi đã mở thì giữ mở. Chỉ số của các nâng cấp vĩnh viễn vẫn có tác dụng.
- **Mỗi hero một cây (từ 31/12/2026).** `SkillTreeDatabase.GetNodes(hero)` ghép ô chung với các ô riêng trong `Hero Branches`. Ô riêng thay đúng chỗ ô chung có ID ghi ở `Cell`, nên bố cục và tổng 99 điểm giữ nguyên. Mỗi hero có đủ điểm theo cấp tài khoản, học và đặt lại riêng. Trang và lượt chơi luôn dùng cây của hero đang chọn qua `SkillTree.Hero`.
- `HeroKitController` đọc hiệu ứng `Kit…` một lần khi vào trận. `SkillTreeNode.Skill` chọn kỹ năng nhận hiệu ứng. Hiệu ứng mới phải nối thêm số vào cuối `SkillNodeEffect`, rồi thêm nhãn và cách hiện số trong `SkillTreePanel`.
- `SkillTree.Goal` là nguồn duy nhất của hai điều kiện, số lần nâng và số vàng còn thiếu. Thẻ mục tiêu `Skill goal` trên trang Nâng cấp, bảng điều kiện khi xem trước và bảng thông báo đều đọc từ đây qua `SkillGoalView`. Khi chưa mở, chạm thẻ để xem cả cây, chưa học được ô nào.
- `SkillTreeNoticePopup` (đối tượng `Skill Tree Notice` trong `Popup_Container`) tự kiểm tra ở sảnh khi không có bảng nào khác đang mở. Nó báo một lần khi xong điều kiện đầu tiên và một lần khi cây mở. Thông báo chỉ tính là đã xem khi người chơi đóng bảng. Hồ sơ đã mở cây từ trước không nhận thông báo.
- Điểm kỹ năng đọc từ `PcCharacterBaseStats` theo cấp tài khoản: 2 điểm mỗi cấp, tính từ cấp 50. Cấp 2–49 đang đặt 0 điểm để sức mạnh không tăng vọt lúc mở cây. Giữ cấp bắt đầu bằng cấp mở cây trong Skill Tree Database. Save chỉ giữ cấp của từng ô, còn điểm đã dùng luôn tính lại từ dữ liệu. Mỗi lần đặt lại tốn 10.000 vàng ở ví lâu dài, trả đủ điểm và chỉ áp dụng cho hero đang dùng. Giá nằm ở `Reset Price` trong Skill Tree Database, đặt 0 là miễn phí. `SkillTree.QuoteReset` cho biết có đặt lại được không và còn thiếu bao nhiêu vàng. Khi vào game, `SkillTree.RefundOverspentPoints` trả lại toàn bộ điểm cho hồ sơ đã dùng nhiều hơn số được nhận, không thu vàng.
- Mọi con số, tên, mô tả và ảnh nằm ở `Scriptables/Resources/Skill Tree Database.asset`. Ô tiếp theo mở khi ô trước đã tối đa. Giữ nguyên ID ô như `dash_swift` hoặc `impact_unlock` và giá trị số của `SkillNodeEffect`. Đổi số cấp hoặc giá điểm sẽ đổi số điểm đã dùng của hồ sơ cũ.
- Sửa giao diện tại `Prefabs/UI/Menu Pages/Skill Tree Panel.prefab` và `Skill Tree Node.prefab`. Mỗi trạng thái có khung riêng: đã học, có thể học, đang khóa.
- **Nội lực theo cấp (từ 31/12/2026).** Mỗi lần dùng tốn mức gốc cộng `Nội lực thêm mỗi cấp` cho từng cấp trong cây có tác dụng lên kỹ năng đó. `SkillTree.GetManaCost` là nguồn duy nhất, không đọc thẳng `ManaCost` để trừ hoặc hiển thị. Tác dụng mới trong `SkillNodeEffect` phải khai báo trong `SkillTree.RaisesManaCost`. Mức gốc của kỹ năng có từ đầu không vượt 100. Riêng ô học Mưa Tên không cộng thêm. Bảng số: [Thiết kế hero](Docs/Thiet%20ke%20hero.md#nội-lực).
- Mục tiêu cân bằng: cả cây tăng tổng sát thương không quá 12%. Khi sửa số ở nhánh Mưa Tên, ô Thuần thục hoặc Sát chiêu, đo lại vì Cuồng Nộ của Ranger cũng được cộng. Bảng số và kết quả đo nằm ở [Skill Tree](Docs/Skill%20Tree.md).

## Lộ trình độ khó — 30/12/2026

- Người dùng đặt ba mốc chặn **3-3, 6-3, 9-3** và chốt chặn cuối là **cả ải 10**. Sau 3-3 và 6-3, các màn X-1, X-2 kế tiếp dễ thở để người chơi thấy mình mạnh lên. Trong mỗi ải, X-1, X-2, X-3 vẫn khó dần. Sau 9-3 không có quãng nghỉ, mọi chỉ số ở ải 10 đều vượt trội. Ải 1–3 giữ nguyên.
- Mỗi StageData có mục **Lộ trình độ khó X-1, X-2, X-3** trong Inspector và Stage Creator, kiểu `StageDifficultyTuning`. Mỗi màn có hệ số máu quái, máu boss, sát thương quái, sát thương boss, cùng điểm đánh trúng và phòng thủ cộng thêm. Hệ số boss và quái độc lập với nhau. Mặc định ×1.
- **Sức đánh chuẩn** (`expectedAttackPower`) là sát thương mỗi giây khi mặc đúng bộ cho màn X-3. Máu quái và boss chỉ bù thêm khi người chơi vượt mức này. Giá trị 0 dùng công thức chung trong `PcEnemyCombatStats.CalculateCampaignEquipmentScale`.
- Ác Mộng và Thiên Tầng Tháp không dùng bảng này. Khi sửa công thức, giữ nhánh Ác Mộng đi qua `GetAuthoredEnemyMultipliers`.
- Khi thêm hoặc đổi trang bị, cường hóa, rune, nâng cấp, đo lại sức đánh ở ba mốc. Kích hoạt ngũ hành của cung cộng thêm 100 công mỗi cấp cường hóa nên ảnh hưởng rất lớn.
- Bảng số, cách đo và giới hạn: [Cân bằng ArcBorn](Docs/Can%20bang%20ArcBorn.md#lộ-trình-độ-khó-ba-mốc-chặn).

## Thanh tiến trình đến boss — 29/12/2026

- Thanh nằm phía trên màn hình trong trận, chỉ đường tới boss gần nhất. Mỗi ô là một **đợt** ở ải một phòng (2, 4, 6, 8, 10), là một **phòng** ở ải 28 phòng (1, 3, 5, 7, 9) và Ác Mộng. Thiên Tầng Tháp và Dấu bánh xe không dùng thanh này.
- `StageController.TryGetRunProgress` là nơi duy nhất quyết định lượt chơi đếm theo gì, đang ở đâu và boss ở đâu. Vị trí boss được tìm theo dữ liệu quái, không ghi cứng số 28 hoặc 33. Ở Ác Mộng, số phòng tính trong vòng hiện tại, và hạ xong một boss thì thanh chuyển sang boss kế tiếp.
- `WaveTrackView` (prefab `Prefabs/UI/Game/Wave Track.prefab`, đặt cạnh Wave Panel trong Game scene) luôn hiện khi đang đánh, ẩn khi chọn kỹ năng, khi boss ra và khi có kết quả. Phần vàng chạy theo số quái đã hạ và không chạy lùi khi có quái được gọi thêm. Thanh chỉ có ô số và hình boss, không ghi chữ, theo yêu cầu của người dùng để đỡ che màn hình. Số bằng chữ nằm ở bảng tạm dừng và màn thua.
- Trên bảng tạm dừng, chữ ghi vị trí trong cả ải hoặc cả vòng, còn thanh dài tính từ boss trước đến boss gần nhất.
- Khi thua, vị trí được giữ ở `ResultProgress` vì chỉ số trong save đã bị xóa lúc kết toán. Màn thua của Ác Mộng vẫn dùng cách ghi riêng.
- Hoạt cảnh hiện rồi ẩn của `WavePanelBehavior` chỉ còn chạy ở lượt không dùng thanh này.
- Cách sửa giao diện: [Menu UI Prefabs](Docs/Menu%20UI%20Prefabs.md).

## Đồng hồ cho quà theo ngày — 01/01/2027

- **Mọi mốc đặt lại theo thời gian đều là 00:00 UTC, tức 07:00 sáng giờ Việt Nam (từ 01/01/2027).** `DailyResetClock` là nơi duy nhất quyết định lúc nào sang ngày mới. Tính năng mới phải gọi `DailyResetClock.GetDay`, `TimeUntilReset` hoặc `Advance`, không thêm ô chọn múi giờ và không tự cộng giờ. Khi ghi giờ cho người chơi, viết "00:00 UTC" hoặc dùng đồng hồ đếm ngược.
- Bản 1.0.8 trở về trước đặt lại nhiều tính năng theo UTC+7, nên save cũ có thể đi trước một ngày. `Advance`, `AlignWith` và `LoginGiftSave.GetState` đã xử lý trường hợp này, không bỏ.
- `Scripts/Other/TrustedClock.cs` là nguồn ngày giờ duy nhất của mọi phần thưởng theo ngày: trang Thành tựu, Thiên Tầng Tháp, vòng quay, quà 7 ngày, giftcode, quảng cáo nhân đôi thưởng ải, Daily Quests và Cửa hàng. Tính năng theo ngày mới phải dùng `TrustedClock.UtcNow`, không dùng `DateTime.UtcNow`.
- Giờ lấy từ tiêu đề `Date` của máy chủ Google lúc vào game, sau đó đếm theo thời gian máy đã bật. Chỉnh ngày trên điện thoại không có tác dụng. Giờ đã xác nhận còn dùng được khi mất mạng cho tới khi khởi động lại điện thoại, lưu ở `PlayerPrefs` với khóa `Trusted Clock`. Trong Unity Editor phải lấy lại mỗi lần Play.
- Khi chưa xác nhận, `IsConfirmed` là `false` và `UtcNow` trả về một ngày trước mọi ngày thật, nên không tính năng nào mở được ngày mới. Ngày đang dở vẫn làm và nhận quà bình thường. Tháp và vòng quay báo cần mạng. Game tự thử lại, lâu nhất 60 giây một lần.
- Save có ngày ở tương lai là do từng chỉnh đồng hồ. `DailyResetClock.Advance` và các hàm `AlignWith` đưa ngày đó về hôm nay, giữ nguyên phần đã nhận và không cấp lại.
- Hồi năng lượng vẫn theo đồng hồ của máy vì vào ải đang tốn 0 năng lượng. Khi đặt lại giá năng lượng, chuyển `MenuEconomyService` sang `TrustedClock`.
- Kiểm tra: `DailyQuestsVerification` và `LuckyRewardsVerification`.

## Quà đăng nhập 7 ngày — 01/01/2027

- Mỗi ngày vào game nhận một ô, sang ngày lúc 00:00 UTC. Bỏ lỡ một ngày không mất chuỗi, lần vào sau nhận ô kế tiếp. Mỗi người chơi nhận cả chuỗi một lần, kể cả người chơi cũ. Nhận đủ thì nút ở sảnh tự ẩn.
- Quà và luật nằm ở `Scriptables/Resources/Login Gift Database.asset`. Mỗi ô vẽ sẵn hai món, bảng vẽ sẵn bảy ô. Thêm ngày sẽ mở lại nút cho người đã nhận đủ. Tắt ô `Open` để ẩn cả tính năng mà vẫn giữ tiến độ.
- Ngày 3, 5, 7 phát trang bị Hiếm của bộ ải 1: Sunstep Helm, Jade Rays Pendant và Jadecarved Bow. Mục đích là giúp người chơi cày ải không may vẫn có ba món đồ tốt. Vũ khí đổi theo hero đang dùng qua `ArmoryManager.ForEquippedHero`. Mỗi món có chỉ số ngẫu nhiên, túi đầy thì vào hàng chờ. Đổi món tại ô `Item` của ngày đó.
- Ngày có trang bị chỉ để một món vì hình chiếm cả ô. Phần này là đối tượng `Equipment` trong prefab ô ngày và ô ngày 7. Khung, màu chữ phẩm chất lấy từ `itemRarities` trong Armory Database.
- `LoginGift` là nơi duy nhất quyết định trạng thái và phát quà. Ngày chỉ được đánh dấu khi mọi món đều phát được, sau đó lưu ngay. Thẻ hero chia qua `StageStarRewards.TryRollHeroCards` cho các hero đã mở. Khi mọi hero đã mở đều tối đa cấp, thẻ đổi thành ngọc theo `Gems Per Unusable Card`, và bảng quà cũng hiện ngọc.
- `LoginGiftPopup` nằm ở `Popup_Container/Login Gift Popup` trong `MainMenu_Android.prefab`, điều khiển cả nút `Stage Lucky Rewards/Login Gift`. Bảng tự mở một lần mỗi ngày khi sảnh trống, sau hướng dẫn Dấu bánh xe. Ô ngày 1–6 dùng `Login Gift Day Card.prefab`, ô ngày 7 vẽ riêng trong bảng. Mỗi trạng thái có đối tượng riêng, màu và khung chỉnh trong Inspector.
- Chưa xác nhận được giờ thì bảng báo cần mạng và không phát quà.
- Kiểm tra: **Tools → MrX Studio → Login Gift → Run Logic Checks**.

## Giftcode — 01/01/2027

- Người chơi nhập mã ở **Cài đặt → Nhập mã quà**. Mã và luật nằm ở `Scriptables/Resources/Gift Code Database.asset`: thời gian dùng, số lần mỗi người, làm mới theo ngày, nhóm mã, cấp tài khoản, phiên bản game, tối đa sáu món quà và lời nhắn hai thứ tiếng. Tắt ô `Open` để ẩn nút. Đầu Inspector liệt kê tình trạng từng mã và các lỗi nhập liệu.
- Ngày bắt đầu và hết hạn nhập theo giờ UTC, 00:00 UTC là 07:00 sáng Việt Nam. Người chơi thấy giờ theo múi giờ trên máy của họ.
- `GiftCodeRedeemer` là nơi duy nhất kiểm tra mã và phát quà. Mỗi lần bấm nhận đều hỏi lại giờ trên mạng qua `TrustedClock.CheckNow`, không có mạng thì không nhận được. Nút Nhận quà tự khóa khi mất mạng và tự mở khi có lại (`GiftCodePanel.WatchNetwork`): mất sóng thì khóa ngay, Wi-Fi không có internet thì phát hiện trong khoảng 10 giây. Mã chỉ bị tính là đã dùng khi mọi món đều phát được. Gõ sai nhiều lần phải chờ.
- **Vũ khí trong mã quà.** Ô `Match Equipped Hero` bật thì vũ khí đổi sang loại của hero đang dùng, giống rương boss. Tắt thì phát đúng món đã chọn, kể cả vũ khí của hero khác.
- **Mã thử kín `THUHERO7K`** phát 10 thẻ cho mỗi hero Pháp sư, Hiệp sĩ, Hộ pháp, kèm gậy, kiếm, rìu Thường của ải 1 (Sunwood), cùng bậc với cây cung mặc định của Cung thủ theo yêu cầu của người dùng. Mỗi người dùng một lần, hết hạn 00:00 UTC ngày 01/02/2027. Bản thử kín và bản mở dùng chung một bản build, nên ai biết mã đều nhập được. Trước khi mở rộng rãi, tắt mã hoặc chỉnh ngày hết hạn. Hero đã mở bằng thẻ vẫn mở sau khi mã hết hạn.
- Mã nằm trong bản game, không có máy chủ. Thêm hoặc sửa mã phải phát hành bản mới. Người chơi xóa dữ liệu thì nhập lại được, và người mở gói cài đặt có thể đọc được mã. Không dùng cho quà có giá trị lớn.
- Giao diện là `Popup_Setting/Gift Code Panel` trong `MainMenu_Android.prefab`, script `GiftCodePanel`. Mỗi trạng thái nhắc, đang kiểm tra và báo lỗi có chữ riêng để chỉnh màu trong Inspector.
- Kiểm tra: **Tools → MrX Studio → Gift Code → Run Logic Checks**.

## Hướng dẫn đầu game Dấu bánh xe

- `GameController.Start` gọi `WheelTrackTrial.BeginIfNeeded` sau khi đọc hồ sơ. `SaveManager` chỉ khởi tạo trạng thái Pending trong ô lưu `Wheel Track Trial` khi tạo hồ sơ mới. Hồ sơ cũ thiếu ô này và hồ sơ giữ tùy chọn sau Reset Data được miễn hướng dẫn. Giữ giá trị Exempt = 0, Won = 1, Skipped = 2, Pending = 3.
- `WheelTrackLayout` tạo bản sao tạm của phòng sa mạc đầu tiên với ba đợt. Đây là lượt miễn năng lượng, không ghi tiến trình 1-1. Thoát ứng dụng giữa lượt sẽ bắt đầu lại hướng dẫn. Thua có thể thử lại. Thắng ghi trạng thái Won và 100 vàng vào cùng bản lưu. Xác nhận bỏ qua ghi Skipped và không nhận vàng.
- Chỉnh giao diện tại `Assets/The Archer/Prefabs/UI/Resources/Onboarding/Dau banh xe.prefab`. Tranh đôi `Assets/The Archer/Sprites/Onboarding/Ryuen.png` dùng ASTC 5×5 trên Android, chất lượng 100, không mipmap. Giữ cả hai nửa của tranh và các tham chiếu trong prefab. Khi đổi lời thoại, đồng bộ bản tiếng Anh trong `WheelTrackTrial`.
- **Giảm hiệu ứng bật sẵn (từ 31/12/2026).** Người dùng yêu cầu trải nghiệm đầu tiên phải luôn mượt. Hồ sơ mới bắt đầu với Giảm hiệu ứng. Hồ sơ cũ được chuyển đúng một lần ở lần mở game đầu tiên sau khi cập nhật, sau đó game giữ lựa chọn của người chơi, kể cả sau Reset Data. Mốc chuyển là `defaultVersion` trong `GraphicsEffectsSettings`. Chỉ tăng `CurrentDefault` khi muốn đưa mọi người chơi về mặc định thêm một lần nữa.
- Hình ảnh mới phải xem được ở chế độ giảm hiệu ứng, vì đây là hình đa số người chơi thấy. Đạn, vùng nguy hiểm và cảnh báo đòn đánh không được biến mất ở chế độ này.
- Sau khi thắng, bảng gợi ý giảm hiệu ứng chỉ hiện nếu người chơi đã tự bật hiệu ứng đầy đủ và có 16 trong 20 mẫu nửa giây dưới 25 FPS khi chiến đấu. Bỏ qua khoảng dừng, tải cảnh và mất tiêu điểm.
- Dùng **Tools → MrX Studio → Trial → Dấu bánh xe** trong scene Main Menu để kiểm tra với hồ sơ thử riêng. Sau khi dừng Play, kiểm tra nhật ký xác nhận dữ liệu gốc không thay đổi.
