# Ngôn ngữ của ArcBorn

Từ sảnh, nhấn biểu tượng quả địa cầu ở góc trên bên phải để chọn **English (EN)** hoặc **Tiếng Việt (VI)**. Bấm X hoặc Escape để đóng mà không đổi.

Game dùng trường `code` trong `Language Settings`. Bản lưu mới dùng `en`. Bản lưu đã có `en` hoặc `vi` giữ lựa chọn đó. Khi đọc `es`, `pt`, `fr`, mã trống hoặc mã lạ, game chuyển về `en` trong bộ nhớ và ghi lại ở lần lưu thông thường tiếp theo. Đổi sang ngôn ngữ khác sẽ lưu ngay. Chọn lại ngôn ngữ đang dùng không ghi thêm.

## Bản Việt – Anh

Bảng dịch có 1.832 mục tại lần kiểm tra này. Tên màn và mục tiêu của 10 màn dùng tiếng Anh làm khóa, có bản dịch tiếng Việt. Khi đổi lời nguồn, cập nhật cả nơi hiển thị và bảng dịch. Giữ nguyên ID và thông số gameplay.

Một số nội dung ghép trực tiếp theo dữ liệu trong trận hoặc trang bị. Ví dụ, `AbilityPreview` hiển thị số mũi bắn, sát thương và tỷ lệ thay đổi của 80 kỹ năng. Trong `T(vi, en)`, đối số đầu tiên là tiếng Việt. Trong bảng dịch và tệp nhập, cột tiếng Anh đứng trước tiếng Việt. `MenuEconomyAuthoring.ImportTranslations()` chỉ thêm khóa mới và giữ nguyên mục đã có trong Inspector. Khi sửa khóa hiện có, cập nhật đồng bộ tệp nhập nếu có dòng tương ứng.

## Kiểm tra

- Chạy `LanguageVerification.Verify()` trong Edit Mode. Bộ kiểm tra dùng dữ liệu tạm trong bộ nhớ để thử `en`, `vi`, ba mã cũ, mã lạ, chuỗi rỗng và `null`. Nó kiểm tra cả liên kết nút trên hai prefab menu, số lần lưu, sự kiện đổi ngôn ngữ và lựa chọn khi nạp lại.
- Trong Play Mode với bản lưu thử riêng, mở bảng từ một mã cũ và kiểm tra nút EN có dấu chọn và nhận điều hướng bàn phím hoặc tay cầm. Chuyển EN → VI → EN, thử mở lại, đóng bằng Escape và kiểm tra tên màn, thưởng boss, trang bị và chữ trên thẻ trong trận. Kiểm tra cả giao diện trên điện thoại trước khi phát hành.

## File cần tìm

| Nội dung | Đường dẫn từ gốc dự án |
| --- | --- |
| Bảng dịch chỉnh Inspector | `Assets/The Archer/Scriptables/Resources/Menu Translations.asset` |
| Nguồn nhập bổ sung | `Assets/The Archer/Scriptables/Resources/Menu Translation Additions.txt` |
| Nội dung thẻ theo chỉ số thực tế | `Assets/The Archer/Scripts/UI/Abilities/AbilityPreview*.cs` |
| Font SDF Latin/Vietnamese | `Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset` |
| Font nguồn sẵn có | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` |
| Menu Android chứa nút và hộp thoại | `Assets/The Archer/Prefabs/UI/Menu Pages/MainMenu_Android.prefab` |
| Menu PC liên kết nút với hộp thoại | `Assets/The Archer/Prefabs/UI/Menu Pages/MainMenu_PC.prefab` |
| Hộp thoại của menu PC | `Assets/The Archer/Prefabs/UI/Menu Pages/Popup_Container.prefab` |
| Trang chứa nút của menu PC | `Assets/The Archer/Prefabs/UI/Main Menu/Journey Page/Stages Page.prefab` |
| Scope dịch trên trang/dock | `Assets/The Archer/Scripts/UI/Main Menu/LocalizedMenuScope.cs` |
| Logic hộp thoại | `Assets/The Archer/Scripts/UI/Main Menu/LanguagePicker.cs` |
| Service, save, dữ liệu dịch và fallback | `Assets/The Archer/Scripts/Localization/MenuTranslations.cs` |
| Authoring một lần trong Editor | `Assets/The Archer/Scripts/Editor/LanguageAuthoring.cs` → `Install()` |
| Kiểm tra tự động | `Assets/The Archer/Scripts/Editor/LanguageVerification.cs` → `Verify()` |

Trong Prefab Mode, giữ tên hai GameObject của nút là `en` và `vi`, rồi gán cả hai vào `choices`. Script dùng tên nút để chọn ngôn ngữ, đánh dấu và đặt tiêu điểm. Có thể đổi thứ tự mảng. Chỉnh nhãn hiển thị, màu và kích thước trực tiếp trong prefab. Tệp `UI/Stage/Language Picker.prefab` là mẫu cũ có năm nút. Không chạy installer để cập nhật menu hiện tại.

Khi thêm bản dịch, dùng nguyên chuỗi tiếng Anh làm khóa và điền cột tiếng Việt. Giữ nguyên các tham số như `{0}`. Các cột ES, PT và FR vẫn được lưu và kiểm tra tham số để tiếp tục biên dịch sau này. Nếu thiếu bản dịch, game giữ nguyên câu nguồn. Khi thêm ký tự ngoài bộ chữ hiện có, cập nhật atlas của font trong Editor.

## Kết quả kiểm tra trước đây (20/10/2026)

Các kết quả dưới đây thuộc bản cũ với năm nút, dùng VerificationSession và bản lưu thử riêng. Bộ menu ban đầu đã vượt qua 293 điều kiện; sau mở rộng bảng, kiểm tra bản dịch/năm mã/placeholder/fallback đạt 1.158 điều kiện. Play Mode đã kiểm tra cả năm nút thật sau khi canvas cập nhật, mở lặp, đóng không đổi, khóa/khôi phục dock, chặn mở chồng với Lucky Wheel, đổi về English, cập nhật số màn và nạp lại lựa chọn Vietnamese qua lần Play mới. Các hàng upgrade có thêm 90 kiểm tra tiêu đề/mô tả trực tiếp qua năm ngôn ngữ. Kiểm tra prefab không có missing script; Console lượt Play cuối có 0 lỗi và 0 cảnh báo. Save thật được đối chiếu hash trước/sau để bảo đảm không thay đổi. Chưa kiểm tra build thiết bị.

Trong một lần reload trước đó có lỗi nội bộ Unity Hierarchy (ghi `UserSettings/HierarchyWindow.settings` và assertion main thread); lần biên dịch/Play cuối không tái hiện. Đây không phải lỗi được ghi nhận từ script chọn ngôn ngữ.
