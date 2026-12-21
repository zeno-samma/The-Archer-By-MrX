# ArcBorn · Cài đặt quyền riêng tư và quảng cáo Android

## Cấu hình Android

ArcBorn dùng App ID Android của dự án và hai đơn vị quảng cáo có tặng thưởng riêng cho màn chiến thắng và vòng quay. Editor và Development Build tự dùng mã quảng cáo mẫu của Google. Bản Android tắt Development Build dùng mã đã cấu hình, kể cả khi đưa lên kênh thử nghiệm nội bộ. Hãy đăng ký thiết bị thử nghiệm trước khi kiểm tra quảng cáo trên bản này.

## Thiết lập trước khi phát hành

1. Xác nhận nhóm tuổi và các thị trường trong Play Console. Đối chiếu cấu hình dành cho người chưa đủ tuổi nếu có. Luồng hiện tại dùng ConsentRequestParameters mặc định, chưa xác định tuổi từng người chơi. Google yêu cầu xem xét riêng cấu hình người dùng trẻ cho UMP và quảng cáo. [Hướng dẫn của Google](https://developers.google.com/admob/unity/privacy/gdpr)
2. Xác nhận địa chỉ liên hệ ở mục Hỗ trợ ứng dụng trên Google Play và nội dung chính sách. Bản [HTML Anh–Việt](ArcBorn-Privacy.html) dùng chính nội dung trong `Assets/The Archer/Scriptables/Resources/ArcBorn Privacy.json`. Cập nhật cả hai khi dịch vụ, đối tác, mục đích, kênh liên hệ hoặc cách giữ và xóa dữ liệu thay đổi. Cả hai bản ngôn ngữ đều dùng hộp thư hỗ trợ arcborn.support@gmail.com. Kiểm tra hộp thư và đối chiếu địa chỉ trong Play Console trước khi đăng.
3. Trong Cài đặt → Chính sách bảo mật, nút **Xem trên web** mở [chính sách công khai của ArcBorn](https://zeno-samma.github.io/ArcBorn-Privacy/) theo trường `url` trong JSON. Người chơi vẫn đọc được cả sáu trang mỗi ngôn ngữ khi ngoại tuyến. Dùng cùng địa chỉ cho mục Privacy Policy trong Play Console và thông báo AdMob. Khi cập nhật, kiểm tra trang truy cập được mà không cần đăng nhập và không chặn quốc gia. [Yêu cầu của Google Play](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en)
4. Khi trang ứng dụng đã công khai trên Google Play, liên kết ArcBorn với đúng gói `com.mrx.arcborn` trong AdMob. Trong Privacy & messaging, cấu hình và xuất bản các thông báo áp dụng cho khu vực, ngôn ngữ và đối tác đã chọn. Xác minh ứng dụng được gắn đúng thông báo. [UMP cho Unity](https://developers.google.com/admob/unity/privacy)
5. Đối chiếu ba mã tại các vị trí trong bảng dưới đây. Chạy **Tools → MrX Studio → Release → Check Android ads**. Công cụ kiểm tra định dạng, cùng nhà phát hành và hai mã đơn vị khác nhau. Vẫn cần đối chiếu trong tài khoản AdMob để xác nhận đúng app, loại quảng cáo có thưởng và trạng thái hoạt động.

| Mã | Nơi đặt |
|---|---|
| Android App ID có dấu ~ | Assets → Google Mobile Ads → Settings. Plugin đồng bộ manifest khi build |
| Rewarded Ad Unit cho thắng ải có dấu / | Assets/The Archer/Prefabs/UI/Game/Stage Complete.prefab → Stage Gold Reward Ad → Android Rewarded Ad Unit Id |
| Rewarded Ad Unit cho vòng quay có dấu / | Assets/The Archer/Scriptables/Lucky Rewards/Lucky Wheel.asset → Wheel Event → Android Rewarded Ad Unit Id |

Trong Editor và Development Build, game dùng đơn vị quảng cáo mẫu. Khi kiểm tra thông báo do chính bạn đã tạo, dùng đúng App ID của ArcBorn và đăng ký thiết bị thử nghiệm theo [hướng dẫn Google](https://developers.google.com/admob/unity/test-ads). Chỉ tương tác với quảng cáo thử nghiệm.

## Luồng của người chơi

- Lúc mở sảnh Android, AdPrivacy cập nhật UMP. Chỉ gọi biểu mẫu đồng ý từ sảnh. Nếu chuyển vào trận trong lúc đang chờ, game đợi về sảnh để mở biểu mẫu. Cài đặt chỉ hiện Tùy chọn riêng tư khi UMP yêu cầu.
- Hai vị trí quảng cáo dùng chung kết quả CanRequestAds. Nếu cập nhật lỗi, UMP có thể cho phép bằng lựa chọn trước đó. Khi chưa được phép, game không yêu cầu quảng cáo. Lỗi mạng có thể thử lại ở sảnh. Khi đổi lựa chọn, game hủy quảng cáo chờ của cả hai vị trí và bỏ qua các phản hồi cũ.
- Người chơi có thể nhận thưởng thắng gốc. Điều kiện cấp thưởng nhân đôi và thêm lượt quay vẫn dựa vào callback nhận thưởng của SDK. [Quảng cáo có thưởng cho Unity](https://developers.google.com/admob/unity/rewarded)

## Kiểm tra trên điện thoại trước bản phát hành

| Phép thử | Kết quả cần thấy |
|---|---|
| Cài mới tại khu vực cần biểu mẫu, đồng ý, từ chối, mở lại game | UMP quyết định có được yêu cầu quảng cáo, sảnh vẫn sử dụng được sau khi đóng biểu mẫu |
| Mở lại tùy chọn sau khi đã tải video | Hủy quảng cáo tải trước, không dùng lại kết quả theo lựa chọn cũ |
| Mất mạng lần đầu, kết nối lại, chuyển ứng dụng và trở về | Không treo sảnh hoặc màn thắng. Không tự mở biểu mẫu mới trong lúc chiến đấu |
| Xem hết video, đóng sớm, lỗi tải, đóng cửa sổ rồi mở lại | Chỉ thưởng khi đủ điều kiện và tối đa một lần. Không trừ lượt khi chưa thưởng |
| Đổi tiếng Anh và tiếng Việt, mở lại Cài đặt | Đủ sáu trang mỗi ngôn ngữ, có thể quay về cài đặt. Nút Xem trên web / View online mở đúng trang chính sách công khai |
| Mở bản AAB trên kênh nội bộ | Đúng package, App ID, manifest, quyền quảng cáo và các khai báo trên Play Console |

## Đối chiếu khai báo dữ liệu

Game lưu tiến trình, thiết lập và hạn mức cục bộ. Không thấy tài khoản trực tuyến riêng trong mã hiện tại. Kiểm tra lại bảng Data safety theo SDK chính thức và cấu hình thật. Đối chiếu khả năng thu thập và chia sẻ vị trí gần đúng từ IP, tương tác ứng dụng, chẩn đoán, thông tin hiệu suất, mã thiết bị và mã tài khoản nếu có. Xem xét các mục đích quảng cáo, phân tích, chống gian lận, truyền có mã hóa và quy tắc lưu giữ của từng bên. Xác nhận mục chứa quảng cáo và kiểm tra quyền AD_ID cùng các quyền khác trên manifest cuối. [Công bố dữ liệu SDK Google Mobile Ads](https://developers.google.com/admob/android/privacy/play-data-disclosure) · [Chuẩn bị ứng dụng để xét duyệt](https://support.google.com/googleplay/android-developer/answer/9859455)
