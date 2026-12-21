# Phần thưởng trong run, save cuối run và tiền gem trên menu

Cập nhật 19/10/2026. Các đường dẫn dưới đây tính từ gốc dự án `The-Archer-By-MrX`.

## Người chơi nhận thưởng khi nào?

- Giết boss tạo rương. Nhặt rương hiện thông báo tên món/mảnh và số lượng trên màn chơi như hệ thống cũ.
- Trong run, vật phẩm chỉ vào danh sách **đã nhặt, chờ tổng kết**; không mở khóa trang bị hoặc cộng mảnh vào kho lâu dài ngay lúc đó.
- Khi thắng, chết hẳn hoặc chọn bỏ trận qua Pause, hệ thống gộp phần thưởng, cấp gold/trang bị/mảnh và ghi save cùng trạng thái kết thúc run. Màn kết quả hiện tiền và các món đã nhặt; cùng loại mảnh được gộp số lượng.
- Tiếp tục từ màn kết quả hoặc gọi kết thúc lặp không cấp lại thưởng. Hồi sinh chưa được xem là kết thúc run.
- Rương chưa nhặt không được tính thưởng. Túi đầy dùng hàng chờ trang bị hiện có; thẻ kết quả ghi Bag pending. Mỗi món đã nhặt được giữ thành một bản riêng với chỉ số và cường hóa riêng.

### Vàng theo room và wave trong chiến dịch

Mỗi đợt chiến đấu hoàn tất cộng vàng vào ví trong trận. Đợt boss cuối được tính trong tổng của ải. Vàng còn lại sau khi tiêu trong trận được chuyển vào ví lâu dài khi kết toán.

| Ải | Số đợt | Vàng đợt thường | Vàng đợt boss cuối | Tổng vàng gốc |
| --- | ---: | ---: | ---: | ---: |
| 1 | 28 | 10–37 | 160 | 825 |
| 2 | 33 | 13–37 | 180 | 975 |
| 3 | 28 | 17–47 | 192 | 1.050 |
| 4 | 33 | 17–48 | 220 | 1.250 |
| 5 | 28 | 22–61 | 245 | 1.350 |
| 6 | 33 | 22–62 | 270 | 1.600 |
| 7 | 28 | 28–77 | 300 | 1.700 |
| 8 | 33 | 27–76 | 340 | 2.025 |
| 9 | 28 | 35–97 | 375 | 2.150 |
| 10 | 33 | 34–93 | 425 | 2.550 |

Tổng vàng gốc dùng chung cho Cơ bản, Trung bình và Khó, trước rune, reroll và thưởng ngoài đợt. Ác Mộng lấy vàng từ đợt nguồn được chọn, nên tổng thay đổi theo lượt chơi. Trong **Stage Creator → Room → Wave**, sửa dòng **Gold** của phần **Rewards** để chỉnh vàng của từng đợt.

### Thưởng mỗi lần thắng run

| Độ khó | Tổng thẻ hero | Búa đục lỗ | Rune thường ngẫu nhiên |
| --- | ---: | ---: | ---: |
| Cơ bản | 40 | 3 | 1 |
| Trung bình | 60 | 5 | 2 |
| Khó | 80 | 7 | 3 |

Chỉnh bảng tại `Scriptables/Stages/Stage Database.asset`, mục **Rewards for winning a run**. Mỗi thẻ được quay riêng trong danh sách hero đã mở khóa. Mỗi rune được quay riêng từ danh mục Rune Inventory và có thuộc tính. Phần thưởng được kết toán cùng chiến lợi phẩm của run và xuất hiện trên màn chiến thắng. Các lượt thua, bỏ trận, thử Stage Creator và Nightmare chạy vô hạn không cấp phần thưởng thắng run.

Màn chiến thắng ở **Cơ bản, Trung bình và Khó** cho phép xem quảng cáo để nhân đôi XP và phần thưởng trong bảng tổng kết, kể cả thưởng thắng ải và Huyền Tinh, trong giới hạn kho và tiến trình hiện có. **Ác Mộng** chỉ nhận phần thưởng gốc và ẩn nút xem quảng cáo cùng bộ đếm lượt.

Xem [Thiết lập AdMob và quyền riêng tư](AdMob%20and%20Privacy.md) để kiểm tra UMP và tách hai vị trí quảng cáo.

**Kiểm tra trên Android.** Số lượt còn lại là hạn mức trong game. Trạng thái sẵn sàng của video do AdMob trả về. Editor và Development Build dùng đơn vị quảng cáo mẫu của Google. Khi tắt Development Build, kể cả trên kênh nội bộ, game dùng mã riêng cho màn chiến thắng trong `Stage Complete.prefab` và vòng quay trong `Lucky Wheel.asset`. Đăng ký điện thoại làm thiết bị thử nghiệm trước khi thử quảng cáo ở chế độ này. [Hướng dẫn kiểm tra quảng cáo của Google](https://developers.google.com/admob/unity/test-ads)

Khi nút báo **Chưa có quảng cáo**, lọc Android Logcat theo `[ArcBorn][Rewarded:StageVictory]` hoặc `[ArcBorn][Rewarded:LuckyWheel]`. Log lỗi cho biết phản hồi SDK hoặc thời điểm yêu cầu quá hạn. Màn chiến thắng thử tải lại từ trong trận. Hạn mức chỉ giảm khi đã cấp thưởng.

## Sao hoàn thành ải

- Basic, Intermediate và Hard lưu kỷ lục sao riêng. Vượt ải được 1 sao, kết thúc với ít nhất 50% HP được 2 sao và đầy HP được 3 sao. Kỷ lục sao cao nhất được giữ khi chơi lại. Nightmare tiếp tục dùng kỷ lục wave và số quái.
- Trang chọn ải hiển thị rương 1 cho Cơ bản, rương 2 cho Trung bình và rương 3 cho Khó. Mỗi rương mở sau khi thắng đúng độ khó, kể cả với lượt thắng đã lưu từ trước, và chỉ được nhận một lần. Mỗi thẻ hero được quay riêng trong danh sách hero đã mở khóa. Chỉnh phần thưởng trong Inspector của asset `StageData`.
- Ba ải đang dùng đều có mốc thưởng. Lấy mốc Cơ bản của Secrets Pyramid làm gốc, Ancient Temple tăng khoảng 15% và Haunted House tăng khoảng 30%. Mốc Trung bình và Khó tăng lần lượt khoảng 25% và 60% so với Cơ bản của cùng ải, sau khi làm tròn. Ở Khó, rương 1 và 2 mỗi rương thêm một chìa bạc cho Rương Chiến Binh. Rương 3 thêm một chìa vàng cho Rương Vinh Quang.
- Búa nhận từ phần thưởng sao được lưu trong ví lâu dài. Trong Armory, bấm lỗ khóa kế tiếp ở ô trang bị của hero để xem số búa cần và xác nhận mở lỗ.

## Ghi save và tiếp tục run

SaveManager gom các yêu cầu ghi thường trong màn chơi: tiến độ nhiệm vụ/thành tựu, tự lưu và pickup không ghi file riêng theo từng quái. Dữ liệu vẫn cập nhật trong bộ nhớ để tổng kết cuối run.

Cơ chế checkpoint khi ứng dụng mất focus trên thiết bị hoặc đóng ứng dụng được giữ nhằm tiếp tục run: checkpoint lưu trạng thái chờ, không biến loot thành đồ đã nhận. Nạp lại menu không tự trả thưởng của run chưa xong. Run được tiếp tục rồi kết thúc mới nhận. Đây khác với ghi file liên tục trong lúc chiến đấu.

Save cũ đã có cờ `claimed` từ phiên bản cấp ngay được giữ nguyên, không phát thưởng lần nữa. Không cần xóa save để dùng bản mới.

### Tiếp tục phòng và nhận thưởng

- Nếu wave đã hết quái, game khôi phục những rương boss còn trên sàn bằng kết quả đã quay. Trang bị và thẻ hero vẫn cần được nhặt để đưa vào phần thưởng cuối run. Wave đang đánh dở tiếp tục theo cơ chế chơi lại wave.
- Rương sự kiện được theo dõi theo vị trí trong danh sách `Chest Spawns` của wave. Rương Evil đang chờ quyết định sẽ xuất hiện lại. Rương Hồi máu chưa mở trong bố cục cũ xuất hiện dưới dạng rương Evil. Khi người chơi đã quyết định, lựa chọn được lưu cùng hiệu ứng đã áp dụng. Wave đã trả thưởng lượt chỉ tiếp tục các bước còn lại, ví dụ nhặt rương trên sàn.
- Game kiểm tra ID stage, phiên bản layout và thứ tự room/wave trước khi tải checkpoint. Layout cũ còn được đăng ký vẫn có thể chơi tiếp. Nếu layout hoặc vị trí đã lưu không còn hợp lệ, game kết toán vật phẩm đã nhặt, tiền trong run và XP hồ sơ một lần rồi trả quyền chọn trận cho người chơi.

### Bảo vệ file save JSON

- File chính vẫn là `game_save` trên thiết bị và `game_save_editor` trong Editor. Mỗi lần lưu có thay đổi ghi và đồng bộ file `.tmp` trước khi thay file chính. File `.bak` giữ ảnh chụp hợp lệ trước đó khi có. Một lần lưu trùng nội dung giữ nguyên bản dự phòng.
- Khi khởi động, game thử file chính rồi đến `.bak`. Các file tạm được bỏ qua. Sau khi đọc từ bản dự phòng, lần lưu tiếp theo thay file chính bằng dữ liệu đã khôi phục và giữ bản dự phòng hợp lệ.
- Khi hồ sơ đã tồn tại nhưng không thể đọc an toàn, game tạm ngừng khởi động trước khi khởi tạo ví và trang bị. Nếu file chính đang bị khóa, bản dự phòng có thể cũ hơn nên game chờ mở lại file chính. Nút **Thử lại** đọc lại hai file. Nếu cả hai cùng biến mất trong lúc thử lại, game vẫn chờ để tránh tạo nhầm tài khoản mới. Chỉ cài đặt mới không có cả hai file ngay lần đọc đầu tiên mới được tạo hồ sơ trống.
- Khi ghi thất bại, game tạm dừng và hiện thông báo. Người chơi cần giữ ứng dụng mở, kiểm tra dung lượng rồi nhấn **Thử lại**. Game ghi trạng thái hiện có trong bộ nhớ, giữ ví và các vật phẩm đã cấp, kể cả ở điểm lưu giữa trận. Trên điện thoại, game cũng thử ghi lại khi trở về từ nền. Nếu hệ điều hành đóng ứng dụng trước khi ghi thành công, chỉ dữ liệu đã ghi thành công trên đĩa mới có thể được khôi phục.
- Hộp thoại trong prefab `Resources/Save Recovery` dùng ngôn ngữ hệ thống lúc chưa đọc được hồ sơ, sau đó dùng ngôn ngữ trong game. Hỗ trợ tiếng Việt và tiếng Anh. Không có nút xóa hoặc tạo lại hồ sơ trên hộp thoại này.
- Chạy **Tools → MrX Studio → Save → Run File Protection Checks** trong Edit Mode. Các ca kiểm tra dùng file riêng dưới `Temp/Verification`.

## Chỉnh tỉ lệ rơi trong từng phòng boss

Mở **Tools → MrX Studio → Stage Creator**, chọn stage, room và wave, rồi chọn boss trong Hierarchy. Trong Inspector, mở **Enemy Overrides Behavior → Drop Overrides**, chọn loại **Item** và chỉnh **Chance**. Lưu thay đổi của wave trong Stage Creator.

- Mỗi boss của ba stage đang dùng có danh sách Item riêng tại spawn. Cấu hình này áp dụng cho đúng room và wave đang chỉnh, kể cả khi cùng prefab boss được dùng ở phòng khác.
- Các dòng Item ở đây được đọc trực tiếp khi boss chết. Không sao chép lại sang bảng khác và không tự chia thành 70% trang bị / 30% mảnh.
- Cộng Chance dương của các dòng Item theo HP Zone của người chơi. Tổng dưới 100 chừa phần xác suất không rơi rương. Ví dụ 15 và 20 cho 15% món thứ nhất, 20% món thứ hai và 65% không rơi. Tổng từ 100 trở lên cho tối đa một rương, chọn theo tỉ lệ tương đối giữa các dòng. Các dòng cùng ItemData cộng xác suất cho món đó.
- Chance 0 bỏ qua dòng. Để tắt rơi trang bị ở một boss, giữ danh sách Item và đặt Chance bằng 0 ở mọi HP Zone. Trong cùng lượt, lần tiếp tục chơi giữ kết quả đã quay của boss, kể cả lượt quay không rơi rương.
- Không có pool Item trong override thì dùng các dòng Item của EnemyData; chỉ khi không có pool Item cũ mới dùng BossChestRewards đã thêm trước đây cho trang bị/mảnh.
- Khi dùng BossChestRewards dự phòng: ưu tiên bảng trên override, rồi bảng EnemyData, cuối cùng Crafting Database. Trường **Drop Chance** quyết định xác suất có rương. Các trọng số trong bảng quyết định phần thưởng khi rương đã rơi. Mục **Chances per boss** hiển thị xác suất thực của từng dòng và trường hợp không rơi.

## Bản đồ file

| Chức năng | File chính |
| --- | --- |
| Trì hoãn ghi khi chơi, ghi tổng kết | `Assets/The Archer/Scripts/Toolkit/Save/SaveManager.cs` |
| Thắng/chết, kết toán một lần | `Assets/The Archer/Scripts/Stage/StageController.cs` → `FinalizeRunRewards()` |
| Thu tiền, về menu sau kết quả | `Assets/The Archer/Scripts/Other/GameController.cs` |
| Chọn thưởng theo pool từng boss | `Assets/The Archer/Scripts/Enemy/EnemyBehavior.cs` → `Drop()` |
| HP Zone, Chance trong stage | `Assets/The Archer/Scripts/Enemy/Data/EnemyDropData.cs` |
| Receipt: đã chọn / đã nhặt / đã cấp | `Assets/The Archer/Scripts/Lucky Rewards/BossChestService.cs` |
| Pickup vật lý, chặn callback lặp | `Assets/The Archer/Scripts/Drop/Behaviors/BossChestDropBehavior.cs` |
| Thông báo, gộp danh sách kết quả | `Assets/The Archer/Scripts/Drop/DropManager.cs` |
| Thông báo nhặt tên/icon/số lượng | `Assets/The Archer/Scripts/UI/Text Indicators/ItemTextIndicatorBehavior.cs` |
| Màn thắng / thua | `Assets/The Archer/Scripts/UI/StageCompleteScreen.cs`, `StageFailedScreen.cs` |
| Thẻ item/mảnh/vàng bồi thường | `Assets/The Archer/Scripts/UI/SmallItemRewardCard.cs` |
| Gắn ví gem vào giao diện menu | `Assets/The Archer/Scripts/UI/Main Menu/MenuWalletView.cs` |
| Dựng prefab trong Editor | `Assets/The Archer/Scripts/Editor/RunSettlementAuthoring.cs` → `Install()` |
| Kiểm tra mới | `Assets/The Archer/Scripts/Editor/RunSettlementVerification.cs` |

## Sửa giao diện trong Prefab Mode

| Prefab | Sửa gì |
| --- | --- |
| `Assets/The Archer/Prefabs/UI/Game/Run Loot Reward Card.prefab` | Icon, tên, số lượng, viền và nhãn loại thưởng |
| `Assets/The Archer/Prefabs/UI/Game/Stage Complete.prefab` | Bố cục màn thắng, rewardsGrid, nút Continue |
| `Assets/The Archer/Prefabs/UI/Game/Stage Failed.prefab` | Bố cục màn thua, rewardsGrid, nút Continue |
| `Assets/The Archer/Prefabs/UI/Menu Pages/Gem Wallet.prefab` | Nền, icon, số gem; dùng chung cho năm tab thêm mới |
| `Assets/The Archer/Prefabs/UI/Menu Pages/* Page.prefab` | Vị trí instance Gem Wallet trên Armory, Upgrades, Forge, Daily Quests, Achievements |
| `Assets/The Archer/Prefabs/UI/Stage/Stage Page.prefab` | Ví gem Stage đã có từ trước |

Các thẻ thưởng dùng instance từ prefab. Mọi graphic, text và bố cục đều có sẵn trong prefab; không dựng cây UI bằng code runtime.

Hàm `RunSettlementAuthoring.Install()` là authoring tường minh ở Edit Mode, có ghi prefab. Sửa giao diện hằng ngày trong Prefab Mode; không chạy lại installer nếu cần giữ chỉnh tay. Bố cục dựng một lần qua Unity MCP và lưu vào asset.

## Cách kiểm tra lại

Dùng `VerificationSession.Begin()` ở Edit Mode để tạo hồ sơ thử riêng trước Play; dừng Play rồi `VerificationSession.End()` để đối chiếu hash save thật.

- `RunSettlementVerification.Verify()` kiểm tra chọn thưởng, rate cũ, khôi phục rương boss, pickup và kết toán một lần.
- `ChestCheckpointVerification.Verify()` kiểm tra lưu quyết định rương, đổi wave và đổi chu kỳ Nightmare. `RunResumeLayoutVerification.Verify()` kiểm tra layout cũ và checkpoint có chỉ số room/wave sai.
- Trong Game scene với hồ sơ thử mới: `BeginLive()` → chờ vài frame → `VerifyNoWrites()` → `FinishLive(true)` cho thắng hoặc `FinishLive(false)` cho thua.
- Kiểm tra thêm túi đầy, resume, nút Continue và ví gem khi chuyển tab. Không chạy hàm cấp tài nguyên thử trên hồ sơ thật.

Kết quả đã chạy được ghi ở cuối tài liệu; có file không đồng nghĩa mọi tổ hợp gameplay đều đã được kiểm tra.

Khi từ chối tiếp tục một checkpoint ở menu, các món đã nhặt của run đó được kết toán an toàn một lần cùng tiền theo hành vi kết thúc phiên cũ; không cấp rương chưa nhặt. Trường hợp giới hạn ví/số lượng hoặc dữ liệu không cho cấp ngay, receipt của run đã kết thúc được giữ Pending delivery để thử lại khi khởi động; không làm mất thưởng hoặc trả thưởng sớm của run chưa kết thúc.

## Kết quả đã xác minh

Ngày 30/11/2026, Unity 6000.6.2f1 chạy đạt 82 ca tự động cho kết toán thưởng, checkpoint rương và xác thực layout. Thêm 11 ca Play Mode trên hồ sơ riêng đạt, gồm tải lại checkpoint từ đĩa sau khi chốt rương Evil, chỉ nhặt rương thẻ hero một lần và xử lý checkpoint sai phiên bản tại menu. Mã C# biên dịch được với cấu hình Editor và Android. Chưa chạy trên điện thoại.

30 kiểm tra độc lập của kết toán run đạt; cùng các suite liên quan và gameplay regression là 230 kiểm tra đạt. Đã thử Play cho thắng, thua, kill/pickup thật, restore checkpoint, túi đầy, callback lặp và từ chối resume. Ví gem trên năm tab mới cập nhật đúng cùng ví lâu dài. Console lượt cuối không có error/warning; save thật giữ nguyên hash. Chưa kiểm tra build thiết bị/profiler. Xem chi tiết tại [Verification](Verification%202026-10-19.md).

Các bộ lọc và bố cục card/name/amount được xác minh bằng Game View; tên và số lượng có vị trí riêng, không còn đè lên nhau. Các biến thể tên dài/cân bằng giá và rate có thể tiếp tục chỉnh trong prefab/data nêu ở trên.

