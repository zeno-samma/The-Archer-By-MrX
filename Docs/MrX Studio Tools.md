# MrX Studio — Hướng dẫn bộ công cụ The Archer

Mở **Tools → ArcBorn - Bảng công cụ** để tìm và chạy lệnh. Dùng **Ghim** để giữ lệnh ở đầu danh sách. Chọn **Đã ghim** để chỉ xem các mục yêu thích, hoặc **Đã dùng** và sắp xếp theo **Lượt dùng** để xem những lệnh bạn gọi thường nhất. Mỗi dòng có đường dẫn giúp phân biệt các lệnh trùng tên.

Bảng đếm mỗi lần bạn gọi một lệnh từ menu Tools, phím tắt gắn với lệnh hoặc nút **Chạy**. Một lần gọi vẫn được tính nếu sau đó bạn hủy trong hộp thoại riêng của lệnh. Mở bảng, tìm kiếm, ghim và các lần công cụ tự gọi hàm bên trong đều không tăng số lượt. Tỷ lệ của từng lệnh được tính trên tổng lượt gọi của tất cả lệnh hiện có, kể cả khi bạn đang lọc. Dấu **—** nghĩa là chưa có lượt nào. Số liệu bắt đầu khi cài bộ đếm và được lưu riêng trên máy trong UserSettings/ArcBornToolUsage.asset.

Các đường dẫn cũ vẫn dùng được. **Tools → MrX Studio → Tools Guide** mở tài liệu này. **Readme** cũng có nút mở hướng dẫn. Lệnh màu xám thường phụ thuộc vào chế độ Play/Edit hoặc đối tượng đang chọn. Danh sách chi tiết dưới đây được đối chiếu từ 19/10/2026. Bảng trong Unity đọc trực tiếp các lệnh hiện có.

**Đặt lại dữ liệu trong game** nằm ở Cài đặt bên cạnh nút thoát. Chọn **Hủy** để quay lại. Chọn **Xóa tiến trình** để xóa tiến trình trên máy, bao gồm tiền, vật phẩm, trang bị và lượt chơi dở. Game sẽ đóng. Mở lại để bắt đầu từ đầu với ngôn ngữ, âm thanh, rung, điều khiển và hiệu ứng đã chọn. Nếu game chưa thể đặt lại, hãy đóng thông báo rồi thử lại.

## 1. Chọn công cụ theo công việc

| Muốn làm gì | Công cụ nên dùng |
| --- | --- |
| Thử mua, quay, mở rương, nâng cấp bằng tiền | Nút **DEV** trên Stage, chọn mức rồi cấp Gold/Gems |
| Cấp một trang bị để thử | **DEV → EQUIPMENT**, chọn món rồi **+ 1 ITEM** |
| Chỉnh bố cục một trang menu | Mở prefab trong `Assets/The Archer/Prefabs/UI/Menu Pages` hoặc `UI/Stage`, chỉnh trong Prefab Mode |
| Đổi chủ đề Maya hoặc trở lại giao diện thường | **Giao diện sự kiện → Mặc định / Noel / Tết Nguyên đán / Halloween** |
| Chỉnh nhiệm vụ, thưởng, ngày reset | **Daily Quests → Select Database** |
| Chỉnh quà đăng nhập 7 ngày | Inspector của `Scriptables/Resources/Login Gift Database.asset`. Kiểm tra lại bằng **Login Gift → Run Logic Checks** |
| Thêm, sửa hoặc tắt giftcode | Inspector của `Scriptables/Resources/Gift Code Database.asset`. Kiểm tra lại bằng **Gift Code → Run Logic Checks** |
| Chỉnh phần quà/xác suất vòng quay và rương | Inspector của `Scriptables/Lucky Rewards/Lucky Wheel.asset` hoặc `Gem Chest.asset` |
| Chỉnh mốc level và giá trang bị | Inspector của ItemData trong `Scriptables/Armory/Items` |
| Ước tính thời gian nâng trang bị và đối chiếu độ khó boss | **Progression Balance** |
| Chỉnh mảnh và ba nguyên liệu ghép | Mục Crafting trên từng ItemData; rương boss ở `Scriptables/Boss Chest Rewards` |
| Chỉnh stage, phòng, wave, spawn | **Stage Creator** |
| Thử ability trong trận | **Abilities Tester** |
| Phát thử sprite sheet và kiểm tra từng khung VFX | **VFX Sheet Preview** |
| Giữ một mốc tiến trình để cân bằng và quay lại sau | **Lưu data** |
| Tìm ô dữ liệu còn thiếu tên tiếng Việt | **Data → Verify Bilingual Fields** |
| Kiểm tra logic sau thay đổi | Các lệnh **Run ... Checks** hoặc **UI → Verify Bag Stats and Upgrades** khi không Play |

Các đường dẫn rút gọn trong tài liệu đều nằm dưới `Assets/The Archer`, trừ thư mục `Docs` ở gốc repository.

### Giao diện sự kiện

Trong Edit Mode, lưu các thay đổi và đóng Prefab Mode của `MainMenu_Android`. Chọn **Tools → MrX Studio → Giao diện sự kiện** rồi chọn chủ đề. Dùng **Mặc định** để trở về Maya thường. Chủ đề chỉ đổi khi người thiết kế chọn lệnh, giữ nguyên sau khi đóng Unity và được đưa vào bản build tiếp theo.

Lệnh cập nhật hình trên `MainMenu_Android.prefab` và trường `journeyMap` của `Stage Data 003.asset`. Khi chuyển sang hoặc rời Noel, lệnh còn thay nền và logo của `Loading Screen.unity`. Tên ứng dụng, biểu tượng ứng dụng, tính năng của hồ sơ Open và phần thưởng giữ nguyên. Nếu công cụ báo ảnh tùy chỉnh, hãy kiểm tra tham chiếu trong Inspector trước khi đổi chủ đề.

### VFX Sheet Preview

Mở **Tools → MrX Studio → VFX Sheet Preview**. Tìm ảnh trong `Sprites/Sprites VFX` ở cột bên trái hoặc kéo ảnh khác vào ô trên cùng. Bạn cũng có thể nhấp phải vào ảnh trong Project và chọn **MrX Studio → Xem thử VFX**. Nếu vừa chép thêm ảnh từ ngoài Unity, bấm **Đọc lại** để cập nhật danh sách.

- Sheet có lưới dựng sẵn sẽ phát ngay khi chọn. Ví dụ `FX_Hit_BingCi` dùng 4 cột × 4 hàng, `FX_Hit_ChuanShuoYouXia` dùng 3 × 3 và `FX_Hit_GeBuLin` dùng 3 × 2. Với sheet khác, nhập số cột và hàng ở dòng **Lưới**. Nếu ảnh đã được cắt trong Sprite Editor, dùng **Dùng sprite đã cắt** để phát theo các vùng đã có.
- Chỉnh **FPS**, bật **Lặp**, kéo thanh **Khung phát** hoặc nhấp một ô trên ảnh bên phải. Mở **Khoảng khung và mép ô** khi cần bỏ khung trống ở đầu hoặc cuối, đảo thứ tự phát hoặc căn mép giữa các ô. Các thiết lập được nhớ riêng cho từng ảnh trong Unity Editor.
- Đổi nền **Bàn cờ**, **Tối** hay **Sáng** để thấy viền và vùng mờ. Bấm **Xem ở Scene** để xem animation có nền môi trường đang mở. Có thể đặt tại vật thể đang chọn và chỉnh **Cỡ**. Hình xem trong Scene hướng theo góc camera để so kích thước và màu với môi trường. Xem thử hoạt động ngay trong Edit Mode mà không sửa ảnh nguồn, prefab, scene hay dữ liệu chơi.
- Bấm **Xóa ảnh** trên thanh trên cùng để chuyển ảnh đang chọn trong `Sprites VFX` vào Thùng rác sau khi xác nhận. Danh sách cập nhật và tự chuyển sang ảnh kế bên trong kết quả đang lọc.

### Progression Balance

Mở **Tools → MrX Studio → Progression Balance**, chọn ải và độ khó, ví dụ **Secrets Pyramid → Basic**. Ngay khi có một lượt thắng đầy đủ trong telemetry, bảng dùng vàng ròng, ngọc ròng, XP tài khoản và phút gameplay của lượt đó. Khi có thêm lượt thắng, bảng dùng trung bình. Bảng đọc chi phí từ ItemData và Upgrades Database để tính số lượt, giờ, ngày theo số phút chơi mỗi ngày. Mốc toàn kho lấy cấp 1 cho từng món.

Sau playtest, bảng đọc lại khi mở cửa sổ hoặc khi trở về Edit Mode. Nút **Đọc lại** cũng nạp thay đổi từ thư mục CSV đang chọn. **Tính cả lượt thua** lấy trung bình trên mọi lượt đã chốt thưởng của đúng ải và độ khó. Khi thiếu dữ liệu, bảng vẫn hiện chi phí và yêu cầu mở khóa. Bảng boss đối chiếu hệ số hiện tại với số lần qua wave, thời gian clear và sát thương người chơi chịu. Có thể bật mẫu Stage Trial và lọc theo đúng món trang bị lẫn cấp đã chọn. Dự báo kinh tế dùng lượt thường được chơi từ đầu.

Unity Editor ghi số liệu vào thư mục dữ liệu của game. Để thu số liệu trên điện thoại, bật **Development Build** và chọn **Managed Code Variant** là **Instrumented**, **Checked** hoặc **Debug**. Với **Release**, mã thống kê bị loại khi biên dịch. Nếu tắt **Development Build**, game cũng ngừng ghi kể cả khi còn mã đo hiệu suất. Bản phát hành Android bỏ phần ghi CSV, thống kê đội hình theo đợt và theo dõi thay đổi HP phục vụ báo cáo. Đồng hồ boss, DPS ở màn kết quả, lưu tiến trình và cảnh báo lỗi vẫn hoạt động. Các tệp CSV có sẵn từ lần thử trước được giữ nguyên.

- Hai tệp `run_summary_v2.csv` và `boss_wave_v1.csv` dùng cho bảng cân bằng. Khi một lượt có trên cả hai phiên bản, bảng ưu tiên v2. V1 vẫn dùng cho vàng, ngọc, XP và thời gian. Mốc hero cần v2 để đo số thẻ thực nhận theo từng hero.
- `room_telemetry.csv` và `wave_telemetry.csv` ghi từng phòng và đợt. Khi thử bằng hồ sơ cô lập trong Editor, cả bốn tệp đều nằm trong thư mục Verification của phiên đó. Chọn thư mục CSV lấy từ thiết bị để nạp dữ liệu của thiết bị.

Thời gian theo giá nâng cấp giả định trang bị đã sở hữu. Chờ rơi đồ, kết quả rương, Rune và các thành tựu có điều kiện riêng cần đánh giá bằng dữ liệu tương ứng. Bảng cảnh báo những chỉ tiêu thành tựu vượt giới hạn nội dung đang đăng ký.

### Tổng chi phí và thưởng trong Inspector

| Asset | Thông tin hiển thị |
| --- | --- |
| `Scriptables/Stages/Stage Database.asset` và từng Stage Data | Thưởng Gold, Gem và XP trong trận lấy từ wave đã cấu hình. Với các lượt thắng đầy đủ có trong telemetry cục bộ, Inspector hiện thêm trung bình Gold, Gem, XP tài khoản và thời gian. Từng Stage Data hiện tối đa 5 lượt thắng gần nhất. |
| `Scriptables/Armory/Armory Database.asset` và từng Item Data | Tổng giá nâng từ cấp 1 đến tối đa. Thêm Item Data vào `Items` để Inspector tự thêm dòng và tính lại tổng. Đổi giá hoặc cấp trên Item Data cũng cập nhật bảng. Bảng tổng hợp có thêm chi phí mở khóa, nâng cấp và số thẻ của từng hero. |
| `Scriptables/Armory/Heroes/Hero Data 003.asset` và `Mage.asset` | Giá mở khóa ban đầu và tổng số vàng, thẻ cần để lên tối đa cho từng hero. |
| `Scriptables/Upgrades/Upgrades Database.asset` và từng Upgrade Data | Chi phí từng nâng cấp vĩnh viễn và tổng chi phí thực trả từ cấp khởi đầu. |
| `Scriptables/Resources/Armory Dashboard Database.asset` | Sức chứa đầu và cuối, số lần mua và tổng giá mở rộng túi. |
| `Scriptables/Resources/Account Progression.asset`, `Crafting Database.asset` và `Rune Inventory.asset` | XP tài khoản cần để đạt tối đa và mở trang. Phần rèn hiện tổng mảnh và nguyên liệu theo danh sách công thức đang dùng. Rune hiện cách mở lỗ theo vị trí trang bị và chi phí đục lỗ. |
| `Scriptables/Resources/Daily Quests Database.asset` và `Achievements Database.asset` | Tổng thưởng hằng ngày và thưởng thành tựu một lần theo cấu hình. |
| `Scriptables/Lucky Rewards/Lucky Wheel.asset`, `Warrior Chest.asset`, `Glory Chest.asset` và `Scriptables/Pets/ArcBornPet.asset` | Giá lượt quay, vàng thưởng mốc vòng quay, giá mở rương, loại chìa và chi phí hồi phục Pet. |

Trong Stage Data, bấm **Reload Telemetry · Đọc lại nhật ký chơi** sau lượt test. Mục dự báo trong **Progression Balance** lấy số vàng mỗi lượt và thời gian chơi để quy đổi chi phí thành số lượt và giờ chơi. Hero cần đồng thời đủ vàng và thẻ dành riêng cho hero đó.

Trong `Scriptables/Armory/Heroes/Mage.asset`, chỉnh **Unlock Account Level · Cấp tài khoản mở hero**. Giá trị `-1` tạm khóa Mage trên mọi tài khoản, kể cả save cũ. Nhập một số dương để tự mở khi đạt cấp đó. Giá trị `0` dùng lại quy tắc sở hữu và mở khóa mặc định. Hero khởi đầu luôn khả dụng. Khi Mage đang chọn bị khóa, hệ thống chuyển về Ranger và giữ nguyên cấp cùng thẻ Mage.

Thẻ ngẫu nhiên từ thưởng qua ải, rương sao và vòng quay chỉ dành cho hero đã mở, còn cấp để nâng, kể cả hero đang nghỉ. Nếu boss chỉ định hero đã tối đa hoặc đang khóa, hệ thống chọn ngẫu nhiên một hero hợp lệ và giữ số thẻ của lần rơi. Khi mọi hero đã mở đều tối đa, các phần thưởng khác vẫn được nhận. Thẻ đã tích lũy không bị đổi hoặc xóa.

### Tên song song Anh · Việt trong Inspector

Mọi bảng dữ liệu của game hiện tên gốc tiếng Anh trước, tiếng Việt sau, ví dụ **Energy Cost · Năng lượng mỗi lượt chơi**. Phần tiếng Anh khớp tên biến nên dùng để tìm trong script. Những ô mà tên chưa nói hết có thêm lời giải thích tiếng Việt khi rê chuột vào nhãn, gồm ý nghĩa của các giá trị đặc biệt như `-1` hoặc `0`. Khi cửa sổ hẹp, nhãn dài nằm trên một dòng riêng, ô nhập nằm ngay bên dưới.

Lệnh **Tools → MrX Studio → Data → Verify Bilingual Fields** chỉ đọc source và ghi kết quả ra Console, không đổi dữ liệu. Chạy sau khi thêm ô, lựa chọn hoặc lớp dữ liệu mới.

## 2. Các lệnh nhanh ở đầu menu

| Lệnh | Điều kiện và cách dùng | Tác động |
| --- | --- | --- |
| **Get Currencies (1K)** | Đang Play, chọn một lần | Cộng **1.000 cho từng currency đã đăng ký**, gồm gold và gem. Ở menu cấp vào ví lâu dài; khi StageController đang loaded cấp vào ví gameplay. Không phải chỉ cấp gold. |
| **Get Currencies (10K)** | Đang Play, chọn một lần | Tương tự trên, mỗi loại cộng 10.000. Muốn chọn riêng Gold/Gem hoặc item thì dùng DEV. |
| **Open All Stages** | Đang Play | Mở khóa tất cả stage trong Stage Database, sau đó tự thoát Play. Không đánh dấu đã hoàn thành tất cả stage. |
| **Lưu data** | Lưu: ở menu khi Play hoặc đã thoát Play. Nạp lại: đã thoát Play | Lưu một bản hồ sơ kèm cấp tài khoản, cấp hero và ghi chú. **Nạp lại** thay hồ sơ trong Unity bằng bản đã chọn, sau khi tự cất hồ sơ hiện tại. |
| **Delete Save File** | Đã thoát Play | Sau khi bạn xác nhận, Unity xóa bản lưu và PlayerPrefs của dự án trong Editor. Sao lưu hồ sơ cần giữ trước khi dùng. |

Các lệnh cấp tiền/mở stage làm thay đổi tiến trình đang dùng. Lệnh cấp tiền nhanh không tự gọi Save ngay tại chỗ; dựa vào luồng save chung. Nút DEV lưu sau mỗi lần cấp và kiểm tra số lượng/tràn số nên phù hợp hơn khi cần cấp chính xác.

### Lưu data

Mở **Tools → MrX Studio → Lưu data**. Phần trên cho biết hồ sơ hiện tại đang ở cấp nào, đã qua đến ải nào, còn bao nhiêu thẻ hero, vàng và ngọc.

1. Nhập **Ghi chú** nếu cần, ví dụ `trước 5-1`. Dòng **Tên bản lưu** cho xem trước tên, ví dụ `Cấp 58 · Ranger 5 · trước 5-1`.
2. Bấm **Lưu data**. Bản mới hiện ở đầu danh sách, kèm ngày giờ lưu.
3. Để quay về một mốc, thoát Play rồi bấm **Nạp lại** ở bản đó.

- Trong trận, công cụ tạm khóa nút lưu. Về menu rồi bấm **Làm mới**.
- Khi chơi thử bằng hồ sơ riêng, công cụ không lưu và không nạp để tránh lẫn dữ liệu.
- Các bản lưu nằm ở `Documents/ArcBorn Lưu data`, ngoài dự án. **Delete Save File** không xóa chúng. Bấm **Mở thư mục** để xóa hoặc chép sang máy khác.
- Mỗi bản chứa toàn bộ file hồ sơ của game. PlayerPrefs của Editor không nằm trong bản lưu.

## 3. Achievements — thành tựu

| Lệnh | Cách dùng và kết quả |
| --- | --- |
| **Create Database If Missing** | Khi không Play. Tạo `Resources/Achievements Database.asset` nếu chưa có, gồm bộ định nghĩa ban đầu; nếu đã có thì chỉ chọn asset. Không ghi đè database đã cân bằng. |
| **Build Editable Page Prefab** | Khi không Play, database hợp lệ. Dựng và **ghi lại** `Prefabs/UI/Menu Pages/Achievements Page.prefab` từ builder. Chỉ dùng khi chủ động dựng lại bố cục; chỉnh giao diện hằng ngày bằng Prefab Mode. |
| **Run Logic Checks** | Khi không Play. Thử tiến độ, mốc nhận và nhận thưởng bằng dữ liệu kiểm tra riêng; xem Console. |

Để đổi danh mục, chỉ tiêu, icon và quà: chọn `Resources/Achievements Database.asset` trong Project. Giữ ID của thành tựu đã phát hành để save nhận đúng tiến trình.

## 4. Armory — trang bị, túi và stat

**Create Dashboard Settings If Missing** tạo `Resources/Armory Dashboard Database.asset` nếu thiếu; nếu đã có thì chọn asset đó. Chạy khi không Play. Trong Inspector có ảnh ô trống, font/màu, sức chứa ban đầu, số ô tăng thêm, giá vàng và giới hạn túi.

Để chỉnh giao diện, mở `Prefabs/UI/Menu Pages/Armory Page.prefab`. Để chỉnh số liệu trang bị, mở ItemData trong `Scriptables/Armory/Items`: các level/stat/price cũ vẫn là nguồn dữ liệu nâng cấp. Rèn tại Forge là ghép món chưa sở hữu từ mảnh và nguyên liệu; nâng level đồ đang có tại Stage/Armory.

Rương Chiến Binh và Rương Vinh Quang trả đúng một rune ngẫu nhiên mỗi lượt. Mở ×10 nhận tổng cộng 10 rune, kể cả khi trùng loại. Bậc Common và Uncommon cho Rune Standard. Bậc Rare trở lên cho Rune Good. Chỉnh loại và xác suất trong từng asset rương. Bảo hiểm tối đa 10 lượt, ngưỡng Rare+ ở Rương Chiến Binh và Mystic+ ở Rương Vinh Quang. Mỗi chìa thay cho một lượt của rương tương ứng.

Vòng Quay May Mắn có 3 lượt qua quảng cáo mỗi ngày. Các mốc trong mùa gồm 3 lượt nhận 800 vàng, 7 lượt nhận 5 thẻ của một hero ngẫu nhiên, 12 lượt nhận 70 ngọc và 18 lượt nhận 5 Chìa Vàng mở Rương Vinh Quang.

Để cấp sẵn một bản rune, bật **Is Unlocked By Default** trong Inspector của Rune Data đã đăng ký ở `Scriptables/Resources/Rune Inventory.asset`. Khi nạp Armory, người chơi sẽ nhận một bản nếu chưa sở hữu rune đó. Túi chỉ hiện các bản còn rời. Lỗ khảm và rune đi theo vị trí trang bị khi thay hoặc tháo món đang đeo. Ô trống giữ rune đã khảm và chỉ kích hoạt lại hiệu ứng khi được lắp trang bị.

Khi chuyển dữ liệu lưu cũ, mỗi vị trí giữ số lỗ lớn nhất đã mở trong các món cùng loại. Rune của món đang đeo được giữ đúng lỗ trước. Rune tương thích từ các món còn lại được chuyển vào lỗ đã mở còn trống. Các bản dư trở về túi rune.

Thử việc đầy túi bằng hồ sơ test hoặc DEV; trang bị mới nhận khi đầy túi được lưu chờ, không tự bỏ. Mặc định túi 40 ô, mở thêm 10 ô bằng gold theo giá Inspector. Có thể xóa trang bị đang ở trong túi, trừ vũ khí sở hữu cuối cùng. Rune của vị trí trang bị vẫn được giữ.

## 5. Daily Quests — nhiệm vụ hằng ngày

| Lệnh | Cách dùng và kết quả |
| --- | --- |
| **Select Database** | Chọn `Resources/Daily Quests Database.asset` trong Inspector để chỉnh nhiệm vụ, mục tiêu, quà, các mốc thưởng và cấu hình reset. |
| **Build Editable Page Prefab** | Khi không Play, database hợp lệ. Ghi lại `Prefabs/UI/Menu Pages/Daily Quests Page.prefab` từ builder; có thể thay chỉnh sửa bố cục thủ công. |
| **Run Logic Checks** | Khi không Play. Kiểm tra tiến độ, reset và nhận thưởng một lần bằng save riêng; xem Console. |

Sau khi đổi dữ liệu, mở trang trong Play để xem số liệu thật. Muốn chỉnh kích thước, vị trí, hình nền hoặc nút thì sửa prefab, không dựng lại trang để thử từng thay đổi nhỏ. Giữ ID nhiệm vụ/mốc thưởng đang được save sử dụng.

## 6. Forge — ghép và nâng cấp trang bị

| Lệnh | Cách dùng và kết quả |
| --- | --- |
| **Create Database If Missing** | Tạo/chọn `Resources/Forge Page Database.asset`: reference Armory, sprite nền/nút, icon, font và material giao diện. Không thay ItemLevels. |
| **Build Editable Page Prefab** | Khi không Play, database có đủ reference. Ghi lại `Prefabs/UI/Menu Pages/Forge Page.prefab` từ builder; dùng Prefab Mode cho chỉnh sửa thường ngày. |
| **Install Crafting Assets** | Tạo cấu hình kho/loot crafting và prefab drop còn thiếu. Nếu database/drop đã có thì tái sử dụng. Không tự bật lại công thức của toàn bộ item. |
| **Enable Default Recipes For Registered Items** | Thao tác cân bằng có chủ đích: bật công thức cho các item đăng ký chưa bật. Mặc định 30 mảnh riêng và Iron/Wood/Leather lần lượt 10/5/2. Các công thức đã bật được giữ. Không chạy lệnh này để sửa một món riêng. |
| **Run Crafting Checks** | Khi không Play. Thử kho, công thức, điều kiện ghép, trạng thái sở hữu và phần tiêu tài nguyên bằng dữ liệu riêng. |
| **Run Level Upgrade Checks** | Khi không Play. Thử đường nâng level trang bị cũ, giá, giới hạn và tính nhất quán giao dịch. |

Xem [hướng dẫn crafting](Crafting.md). Muốn thay số nguyên liệu, mở từng ItemData và chỉnh mục **Crafting**; muốn thay xác suất rơi, chỉnh `Resources/Crafting Database.asset`. Hình và tên nguyên liệu có thể dùng tạm; không đổi enum/ID chỉ để thay icon.

## 7. Migration — chuyển dữ liệu giá cũ

**Migrate from Cost to Price** chỉ khả dụng khi không Play. Nó chuyển dữ liệu Cost kiểu cũ sang Price có currency cho HeroData, ItemData, UpgradeData và điều kiện mua Stage. Currency mặc định lấy từ Currencies Database, fallback là gold.

Đây là công cụ chuyển cấu trúc dữ liệu, không phải tăng giá hay reset level. Dùng khi nhập dữ liệu template cũ còn Cost; kiểm tra diff các asset sau khi chạy. Dự án hiện tại đã dùng Price nên không cần chạy mỗi lần sửa item. Cơ chế tự kiểm tra một lần theo EditorPrefs vẫn giữ nguyên sau đổi namespace.

## 8. UI — cài prefab và kiểm tra stat/túi/upgrades

| Lệnh | Cách dùng và kết quả |
| --- | --- |
| **Install Authored Menu Prefabs** | Mở scene **Main Menu**, thoát Play. Gắn các trang prefab đã vẽ, reference điều hướng và dock còn thiếu. Có thể thay trang cũ và lưu scene/prefab. Đây là lệnh tích hợp ban đầu, không dùng để refresh dữ liệu sau mỗi lần chỉnh Inspector. |
| **Verify Bag Stats and Upgrades** | Khi không Play. Kiểm tra sức chứa/mở rộng túi, snapshot stat và nâng cấp lâu dài bằng dữ liệu kiểm tra riêng; xem Console. |

Các prefab đang dùng là nguồn bố cục chính. Không tạo UI gameplay bằng `new GameObject`/`AddComponent` trong runtime. Có thể instance prefab hàng/ô đã author khi dữ liệu cần thêm; controller chỉ gán dữ liệu, sự kiện và trạng thái.

Xem [hướng dẫn prefab menu](Menu%20UI%20Prefabs.md).

## 9. Lucky Rewards — vòng quay và rương gem

| Lệnh | Cách dùng và kết quả |
| --- | --- |
| **Install Missing Assets and Stage Shortcuts** | Mở **Main Menu**, thoát Play. Tạo table/prefab còn thiếu, đăng ký gem nếu thiếu, gắn hai nút vào Stage và sửa indicator Gem theo currency gem. Tái sử dụng asset có sẵn; không phải lệnh rebuild bố cục popup đã chỉnh tay. |
| **Run Isolated Checks** | Khi không Play. Thử xác suất, biên random, thanh toán, receipt, các loại quà, đồ trùng và túi đầy bằng ví/save riêng. |

Chỉnh trong `Scriptables/Lucky Rewards/Lucky Wheel.asset` và `Gem Chest.asset`: giá gem, thời gian hiệu ứng, prize, loại quà, min/max và weight. Phần trăm bằng weight chia tổng weight đang bật. Các ô vòng quay **đều nhau để trình bày**; tỉ lệ thật ở bảng bên phải và quyết định kết quả theo trọng số. Icon/title có thể đổi mà không đổi ID prize/table.

Giá thử nghiệm hiện tại là 10 gem/vòng quay và 30 gem/rương, có thể đổi Inspector. Dùng DEV cấp gem rồi thử nút thật. Quà đã cấp/lưu trước animation; mở lại kết quả không cấp lần nữa. Xem [hướng dẫn Lucky Rewards](Lucky%20Rewards.md).

## 10. Stage — công cụ DEV và hình xem trước

**Install Developer Tools and Editor Preview** yêu cầu mở **Main Menu** và không Play. Lệnh thiết lập Developer Tools prefab/settings nếu thiếu, cập nhật tên mẫu nhân vật, aspect ảnh tĩnh và preview màn đầu. Stage Page được lưu thành variant riêng để không sửa Hero Panel dùng chung của Armory. Đây là thiết lập ban đầu; dùng `Prefabs/UI/Stage/Stage Page.prefab` cho chỉnh tay về sau.

Trong Play Mode, nút **DEV** trên trang Stage mở bảng cấp vàng, ngọc và búa đục lỗ. Bấm tên nhóm trang bị, thẻ tướng hoặc rune để đổi nhóm, rồi dùng mũi tên chọn phần thưởng cụ thể. **AMOUNT** áp dụng cho tài nguyên, thẻ tướng và rune. Mỗi lần cấp trang bị nhận một món. Các lần cấp này ghi vào hồ sơ thật ngay.

Trong `Scriptables/Developer Tools Settings.asset`, **Alpha Test** điều khiển bộ khởi đầu và tiến độ Alpha. **Tools Enabled** cấp quyền mở nút DEV, cùng với tùy chọn cho loại build tương ứng. Xem [hướng dẫn DEV/Stage](Developer%20Tools%20and%20Stage%20Preview.md).

## 11. Abilities Tester — Shift+A

Mở **Abilities Tester** hoặc nhấn **Shift+A**. Chọn Testing Database đang dùng và preset cần thử. Cấu hình ability/level trong preset, bật **Enabled In Editor** khi muốn áp vào lượt test. Giữ **Enabled In Build** tắt cho preset chỉ dành thử nghiệm.

Chạy qua Main Menu để các manager được khởi tạo, vào stage và kiểm tra ability/stat/hiệu ứng. Khi dùng các thao tác test trong cửa sổ, chú ý preset đang được chọn và chế độ áp dụng của source hiện hành. Thay preset có thể ảnh hưởng build nếu bật cờ dành cho build; không cần đổi script để thử một danh sách ability khác.

## 12. Default Scene Loader Enabled

Đây là công tắc có dấu tích. Bật: nút Play dùng Main Menu làm scene khởi động theo Scene Settings, kể cả khi bạn đang xem scene khác. Điều này cấp đầy đủ Save, Armory, Currency và các dịch vụ xuyên scene.

Tắt: Play bắt đầu từ scene đang mở. Dùng cho nội dung thử độc lập đã có bootstrap phù hợp. Cửa sổ xác nhận khi tắt là hành vi hiện có của công cụ; không phải yêu cầu hỏi lại mỗi lần Play. Trạng thái được lưu qua EditorPrefs.

## 13. Pipeline Switcher

Mở cửa sổ **Pipeline Switcher** để xem luồng chuyển Built-in sang URP của template. Các nút có thể cài package URP, import gói shader và chuyển material toàn dự án. Dự án hiện đã dùng URP; không chạy chuyển pipeline để sửa UI, nhân vật hay một material riêng.

Đổi namespace không cần chuyển pipeline. Shader đang dùng đã mang tên `MrX/Character`, `MrX/Character URP` và `MrX/Particles/...`; reference material vẫn theo GUID. Gói `.unitypackage` template cũ là tài nguyên gốc lưu trữ, chưa được đóng lại dưới thương hiệu mới; nếu chủ động import lại gói cũ thì phải kiểm tra namespace/shader và diff trước khi tiếp tục.

## 14. Stage Creator — Shift+S

Mở **Stage Creator** hoặc nhấn **Shift+S**. Chọn Stage Database, stage rồi room/wave cần sửa. Công cụ dùng scene authoring tạm để xem môi trường, vị trí enemy/chest/prop và thông số wave; không phải mỗi room là một scene trong game.

Quy trình: chọn stage → room/wave → chỉnh prefab/transform/thông số spawn/reward → lưu bằng thao tác Save của công cụ → mở lại để đối chiếu → test từ luồng bootstrap. Giữ ID, group shuffle, unlock conditions và prefab reference. Chức năng test có thể ghi vị trí stage/room/wave thử vào save; nhớ kiểm tra testing data nếu lượt chơi bắt đầu khác dự kiến.

Khi cửa sổ yêu cầu Default Scene Loader, kiểm tra công tắc ở mục 12. Sau chỉnh nội dung, kiểm tra hoàn tất wave/room, exit, camera và NavMesh phù hợp; xem diff để nhận ra scene/asset ngoài ý muốn.

Trong **Edit Mode**, chọn stage ở danh sách và cuộn đến mục **Nightmare**. Bật **Endless** để lặp bố cục stage sau phòng cuối hoặc tắt để kết thúc ở phòng cuối. **Enemy HP Step** và **Enemy Damage Step** cộng thêm theo tỷ lệ chỉ số Hard khi vào Nightmare và sau mỗi vòng, đến giới hạn hiển thị trong tooltip.

Để chơi thử, giữ **Main Menu** và **Game** cùng mở, chọn **Start at Difficulty → Nightmare** rồi bấm **Play Difficulty Trial**. Bản thử dùng hồ sơ riêng, mở sẵn điều kiện của độ khó và sử dụng kho phòng trộn. Khi chỉ định một wave Ngũ hành cụ thể, bản thử chạy đúng phòng và wave đã chọn. Trong **Play Mode**, Stage Creator hiển thị cấu hình ở chế độ chỉ đọc. Khi đang chơi Endless, cửa sổ hiển thị vòng, phòng và số wave tính từ đầu lượt.

Quái thường và boss nhận một hệ ngẫu nhiên khi xuất hiện. Ô màu ở bên phải thanh máu cho biết hệ của chúng. Trong **Wave Settings**, tùy chọn **Ngũ Hành** lưu hệ của boss đầu tiên vào checkpoint và hiện bảng xem trước trận ở độ khó Hard. Để thử Skeleton Warrior, mở **Main Menu** trong Edit Mode, chọn **Tools → MrX Studio → Play Ngũ Hành Trial**. Chọn một Ấn dưới chân hero trong **Armory**, sau đó bấm **Start** tại **Haunted House · Hard** để vào thẳng wave boss. Ấn có hiệu lực suốt lượt chơi. Bên tấn công gây thêm 50% sát thương nếu khắc hệ mục tiêu và gây ít hơn 25% nếu bị hệ mục tiêu khắc. Hiệu ứng riêng của kỹ năng vẫn hoạt động. Bản thử dùng hồ sơ riêng.

## 15. Tools Guide và Readme

**Tools Guide** mở file Markdown này bằng ứng dụng mặc định của máy. **Readme** mở cửa sổ có tiêu đề MrX Studio, nút mở hướng dẫn dự án và phần tài liệu template gốc bên dưới. Link hướng dẫn mẫu, email và nguồn asset cũ chỉ là tài liệu tham khảo gốc.

## 16. Namespace MrX và tương thích dữ liệu

Đã chuyển namespace C#, tên type dạng chuỗi/reflection, UnityEvent/type metadata và managed reference Stage từ `OctoberStudio` sang `MrX`; menu Editor và Create Asset dùng **MrX Studio**. Lớp Input được sinh lại từ Input Actions với `wrapperCodeNamespace = MrX.Input`.

GUID script/asset, ItemData/Stage IDs, enum đã serialize, tên save và currency `gold`/`gem` giữ nguyên. Các điều kiện mở Stage có `MovedFrom` để Unity nhận diện type cũ khi nhập lại asset chưa chuyển. Không xóa save để áp dụng đổi namespace.

Tên thư mục `Assets/The Archer`, company/application identifiers và vị trí save hiện có được giữ để tránh tách hồ sơ người chơi. Các đoạn nhắc tác giả gốc, AssetOrigin của gói mua, EditorPrefs cũ và chuỗi `MovedFrom` là dấu vết nguồn/tương thích; chúng không phải namespace hay menu đang hoạt động.

Việc đổi tên không tự bảo đảm các save binary từ Unity cũ có assembly/type name sẽ đọc được; dự án Unity 6000.6 hiện dùng JSON. Nếu cần hỗ trợ dữ liệu binary từ một bản phát hành cũ, phải làm migration riêng và kiểm tra bằng dữ liệu của bản đó.

## 17. Đối chiếu sau chuyển tên

Ngày 19/10/2026 đã biên dịch trong Unity, đối chiếu 577 script theo GUID/type cũ, kiểm tra 569 prefab và cả ba scene Main Menu/Loading Screen/Game không có missing script. Bốn Stage đọc được điều kiện mở khóa; 275 material và bốn shader MrX hợp lệ. Menu đăng ký 29 lệnh MrX Studio, các tên lệnh có trong hướng dẫn này.

171 kiểm tra logic hiện có đạt bằng dữ liệu riêng. Play Mode nạp được JSON save ở vị trí cũ, Input dùng `MrX.Input.InputAsset`; các nút DEV, vòng quay và rương được thử bằng service/save riêng. Chưa kiểm tra bản build thiết bị hoặc toàn bộ nội dung combat.


## Loot — rương boss và ô túi

**Install Loot and Inventory Assets** (Edit Mode) chuyển cấu hình sang ba nguyên liệu Iron/Wood/Leather, tạo bảng boss/prefab rương, cập nhật icon và ô inventory/Forge/Lucky trong prefab. Có ghi asset và prefab; không dùng lệnh này để chỉ đổi một tỉ lệ. Bảng boss đã tồn tại được giữ nguyên. Đọc [Crafting](Crafting.md) để biết ưu tiên override và cách chỉnh từng trường thưởng.

Sau cập nhật loot có thêm lệnh này ngoài 29 lệnh của lần khảo sát namespace trước. Chỉnh bảng thưởng boss ở `Scriptables/Boss Chest Rewards`; Inspector có phần **Normalized chances**. Thưởng nguyên liệu chỉnh tại hai bảng Lucky Rewards. Quái nhỏ không phát các vật phẩm này.

## Kết toán run và ví gem

Bản đồ đường dẫn source/prefab và quy trình mới ở [Run Rewards and Save](Run%20Rewards%20and%20Save.md). Chỉnh rate từng boss trong Stage Creator như trước; không cần chạy Loot Install hoặc đổi Boss Chest Rewards để cập nhật Drop Overrides. Việc ghi thường trong combat được gom đến màn kết quả. Gem Wallet là prefab dùng lại trên năm tab ngoài Stage.
