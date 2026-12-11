# Công cụ DEV và giao diện Stage

## Sử dụng

Trong Play Mode, mở trang **Hành trình** rồi bấm **DEV**. Tab **Tài nguyên** có các mức 100, 1.000 và 10.000 để chọn nhanh. Bấm ô số lượng để duyệt các mức khác đã cấu hình. Số lượng được dùng chung cho vàng, ngọc, búa, XP, thẻ hero và rune.

Trong tab **Vật phẩm**, chọn trực tiếp **Trang bị**, **Thẻ hero** hoặc **Rune**. Gõ một phần tên để lọc, dùng hai mũi tên để chuyển giữa kết quả rồi bấm **Cấp**. Trang bị cấp từng món. Nút X hoặc Cancel đóng bảng.

Thao tác trên bảng thật lưu vào hồ sơ người chơi ngay. Vàng, ngọc và búa vào ví lâu dài, còn rune xuất hiện trong túi Armory. Danh sách rune lấy từ Rune Inventory và cho chọn đúng loại cần thử. Trang bị đi qua đường cấp thưởng đang có: mỗi món là một bản riêng ở Lv.1. Túi đầy lưu vào hàng chờ để nhận khi có chỗ.

**Tài nguyên → Đặt lại hồ sơ** có bước xác nhận. Khi xác nhận, game đặt lại tiến trình, lượt đang dở, kỷ lục, các mở khóa DEV và PlayerPrefs của hồ sơ cục bộ. Game đóng để phiên hiện tại không ghi lại dữ liệu cũ. Khi mở lại, hồ sơ dùng dữ liệu khởi đầu của dự án. Trong Unity Editor, nút này kết thúc Play Mode.

## Bật/tắt và build

Trong tab **Màn chơi**, tích từng stage hoặc bấm **Mở tất cả** để mở mọi độ khó mà các stage đã đăng ký hỗ trợ. **Bỏ chọn tất cả** gỡ quyền mở từ DEV. Các stage đã mở tham gia kho phòng Ác Mộng khi bắt đầu lượt mới, kể cả stage mở thử. Khi tắt Alpha Test, lượt mở bằng DEV lưu kỷ lục thử riêng theo stage bắt đầu và hiện nhãn **DEV**.

Chọn `Assets/The Archer/Scriptables/Developer Tools Settings.asset` trong Inspector:

- **Alpha Test** áp dụng bộ khởi đầu Alpha và ghi hồ sơ, phần thưởng, sao, thành tựu và kỷ lục như bản phát hành. Chỉ độ khó đã thực sự vượt được đánh dấu hoàn thành.
- **Open · Phát hành mở** chọn bộ khởi đầu và ba tùy chọn Cửa hàng, Thiên Tầng Tháp, Lò Rèn dành riêng cho Open. Bộ trang bị và tài nguyên Open được cấp một lần cho mỗi hồ sơ, độc lập với Alpha. Nếu bật cả hai ô, Open được ưu tiên và các ải mở theo tiến độ.
- **Đặt lại hồ sơ khi mở bản mobile (Reset Mobile Profile)** đặt lại tiến trình và tùy chọn game khi người chơi mở lần đầu một bản Android hoặc iOS có tích ô. Game tự lưu tiến trình mới từ lần mở đó. Tùy chọn mặc định tắt. Bỏ tích ô trước khi đóng gói bản cập nhật cần giữ hồ sơ đang có. Máy người chơi nhận cấu hình khi cài hoặc cập nhật bản build.
- **Bộ khởi đầu Alpha Test** được áp dụng một lần cho mỗi hồ sơ khi mở game. Cấp hero đang chọn và số dư tài nguyên được nâng đến mức tối thiểu đã nhập. Trang bị khởi đầu được thêm vào túi hoặc hàng chờ nếu túi đầy. Khi bật **Alpha Test** cùng **Mở khóa toàn bộ độ khó**, mọi ải đã cấu hình hiện ngay trên Phiêu Lưu và có thể bắt đầu, kể cả Ác Mộng. Popup Thưởng boss cũng hiện các tab Ác Mộng tương ứng.
- **Tools Enabled** cấp quyền mở nút DEV trong Editor. Khi đóng gói, bật thêm tùy chọn tương ứng với loại build để dùng bảng DEV.
- **Allow In Development Builds** cho phép DEV trong Development Build khi **Tools Enabled** đang bật.
- **Allow In Release Builds** cho phép DEV trong build phát hành khi **Tools Enabled** đang bật. Mặc định tắt.
- **Tính năng Main Menu** có ô riêng cho Cửa hàng, Thiên Tầng Tháp và Lò Rèn. Bỏ tích sẽ ẩn lối vào và dock tự xếp lại các nút còn hiển thị. Nhóm tương ứng với chế độ đã chọn áp dụng cho bản build và cập nhật trong Play Mode khi đổi ở Inspector. Điều kiện vào tháp vẫn được kiểm tra khi tháp hiện.
- **Currency Amounts**: các mức số lượng để bấm luân phiên, dùng chung cho vàng, ngọc, búa, thẻ tướng và rune.
- **Armory**: database trang bị dùng để chọn và kiểm tra ID.

Để chỉ dùng bộ khởi đầu trong bản Alpha, bật **Alpha Test** và để **Tools Enabled** tắt.

## Chỉnh giao diện

Giao diện DEV của Main Menu nằm trong `Assets/The Archer/Prefabs/UI/Menu Pages/Popup_Container.prefab`. Bản prefab độc lập nằm trong `Assets/The Archer/Prefabs/UI/Stage/Developer Tools.prefab`. Có thể mở Prefab Mode để sửa. Runtime chỉ gán dữ liệu và sự kiện lên UI đã có.

`Stage Page.prefab` trong cùng thư mục là variant của Stage page cũ, lưu trực tiếp trong Main Menu scene. Nó giữ lại Hero Panel và Stage Panel lồng sẵn; không sửa prefab Hero Panel chung của Armory. Trong Editor, tên mặc định là Ranger Lv.1, ảnh nhân vật tĩnh giữ đúng tỉ lệ 256×512, ảnh Stage lấy từ phần tử đầu Stage Database. Các giá trị này chỉ là mẫu xem trước. Khi Play, tên/level cập nhật theo hero đang chọn và event level; hình 3D dùng render texture vuông; ảnh Stage theo màn được chọn. Ảnh mẫu Stage được tắt trước khi selector tạo icon thật để không có hai lớp hình.

`Tools/MrX Studio/Stage/Install Developer Tools and Editor Preview` là công cụ thiết lập ban đầu; dùng Prefab Mode cho các chỉnh sửa hằng ngày, không chạy lại để ghi đè bố cục đã chỉnh tay.

## Kiểm tra bản cập nhật rune và búa

- Biên dịch C# với cấu hình Unity Editor và Android.
- 11 tình huống kiểm tra cấp búa, rune và thẻ tướng đạt với bộ kiểm tra độc lập. Chưa thao tác giao diện mới trong Unity Play Mode.

## Kiểm tra các bản trước

- 36 kiểm tra giao dịch/chọn thưởng/delivery và 10 kiểm tra công cụ DEV đạt trong Editor bằng dữ liệu tách riêng.
- Play Mode: nút chọn mức tiền, Gold/Gem/item, chuyển món, khóa dock và tắt/ẩn khi bảng đang mở; kiểm tra bằng service/save riêng.
- Vòng quay: kiểm tra bấm đúp, đóng/mở, kết quả lưu; tám ô đều nhau, icon cách đều, không phần trăm trên vòng, đúng góc trúng và animation khi timeScale=0.
- Quan sát Stage trước Play và popup vòng quay/DEV trong Game View. Chưa chạy bản build thiết bị.
- Đóng/mở lại scene xác nhận tên/cấp, tỉ lệ ảnh và ảnh mẫu Stage được lưu. Kiểm tra raycast xác nhận popup vòng quay chặn nút DEV phía sau; Canvas popup có sorting riêng khi mở.
- Đã sửa phụ thuộc thứ tự Start giữa Stage và ArmoryHeroPanel: pool/khung stat khởi tạo một lần trước Init, không chờ Start riêng của panel. Lần Play mới xác nhận selector sẵn sàng, bốn ô trang bị, ảnh mẫu tắt và ảnh 3D vuông; Console không lỗi lúc khởi động/thoát Play.

Ảnh đối chiếu nằm trong `Docs/Images/Stage Editor Preview.png`, `Lucky Wheel Equal Sectors.png` và `Developer Tools.png`.
