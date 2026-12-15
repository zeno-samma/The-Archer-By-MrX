# Quy trình làm map 2D cho ArcBorn

Mẫu dùng phòng 1 của **Stage 2 · Ancient Temple**. Cảnh tĩnh gồm một ảnh trên một Quad, tương đương 2 tam giác. Stage Creator quản lý bố cục phòng, collider, vị trí xuất hiện và wave theo quy trình hiện tại.

Mẫu Photoshop lưu riêng tại `ArtSource/Maps/Maya 2D Map Template.psd` trong thư mục thiết kế ngoài dự án · [Prefab Maya trong Unity](../Assets/The%20Archer/Prefabs/Prop/Temple/Maya%20Painted%20Floor.prefab)

## 1. Lấy mốc từ phòng trước khi vẽ

1. Trong Stage Creator, chọn phòng và xác định mặt phẳng sàn, mép trong của tường, lối vào, lối ra và vùng camera nhìn thấy. Kích thước của sân là phần nhân vật có thể đi tới. Hãy đo bằng collider của phòng.
2. Nếu dùng lại bố cục Maya, tạo bản sao PSD và dùng các mốc có sẵn. Nếu đổi bố cục, cập nhật các mốc theo collider và camera của phòng mới trước khi vẽ.
3. Vẽ tường và cổng đúng mốc. Để phần giữa thoáng, giữ hoa văn sàn có độ tương phản thấp để dễ thấy quái, đạn và vùng cảnh báo. Vẽ cây, đá, phế tích và bóng tĩnh vào phần tranh quanh sân.

## 2. Chỉnh lớp trong Photoshop

| Nhóm hoặc lớp | Cách dùng |
| --- | --- |
| **MỐC CĂN** | Bật khi căn ảnh. Xanh lá đánh dấu vùng sàn và mép trong của tường, vàng đánh dấu khung ảnh gốc, xanh lam đánh dấu một khung hình mẫu trên Oppo 720 × 1604. |
| **TRANH XUẤT / 01 - Hậu cảnh ngoài sân** | Chỉnh phần cảnh bên ngoài khung ảnh gốc. |
| **TRANH XUẤT / 02 - Sân đã căn collider** | Lớp sân đang dùng, khóa sẵn để tránh dịch nhầm. Mở khóa khi chủ động thay thiết kế sân. |
| **TRANH XUẤT / 03 - Lớp vẽ thêm** | Thêm chi tiết hoặc dùng làm lớp chỉnh sửa riêng. |
| **THAM CHIẾU** | Bật để đối chiếu ảnh 1024 × 1536 ban đầu. Ảnh này được đặt đúng tâm và khóa sẵn. |

Giữ PSD nguồn trong thư mục thiết kế ngoài dự án. Chỉ đưa tài nguyên đã xuất và tệp `.meta` đi kèm vào Unity. Khi xuất, chỉ bật nhóm **TRANH XUẤT**, rồi lưu PNG màu **sRGB**, phủ kín canvas và giữ đủ cả bốn mép. Đặt PNG, material và prefab theo tên map trong thư mục môi trường tương ứng dưới `Assets/The Archer/Prefabs/Prop`.

### Mở rộng mép mà giữ được vị trí tường

Trong Photoshop, tăng **Canvas Size** quanh ảnh đã căn. Việc này tạo thêm chỗ vẽ bên ngoài và giữ vị trí tương đối của các chi tiết trong ảnh sân. Khi dùng ảnh do AI vẽ phần mở rộng, đặt ảnh đó ở lớp hậu cảnh rồi ghép lại lớp sân đã căn.

Nếu ảnh nguồn của hậu cảnh nhỏ hơn nhiều so với dải cần phủ, hãy vẽ theo từng vùng có chồng mép rồi ghép lại. So độ nét ở mức 100%, nhất là ở mép dưới gần camera. Độ chi tiết của bản xuất phụ thuộc vào số pixel thật trong từng vùng ảnh nguồn.

| Mốc của mẫu Maya | Kích thước hoặc vị trí |
| --- | --- |
| Canvas xuất | 2400 × 3456 px |
| Khung ảnh gốc trong canvas | 1024 × 1536 px, góc trên trái tại (688, 960) |
| Kích thước khung ảnh gốc trên mặt đất | 16,2 × 38,2 đơn vị Unity |
| Kích thước toàn bộ Quad | 37,96875 × 85,95 đơn vị Unity |
| Tâm Quad so với prefab | (0, 0,006, 0) |

Với Quad xoay `X = 90°`, chiều ngang ảnh tương ứng với **Local Scale X** và chiều dọc ảnh tương ứng với **Local Scale Y**. Nếu canvas mới mở rộng đều hai phía trên mỗi trục:

- `Scale X mới = Scale X cũ × (rộng canvas mới / rộng canvas cũ)`
- `Scale Y mới = Scale Y cũ × (cao canvas mới / cao canvas cũ)`

Giữ tâm Quad nếu mở rộng đối xứng. Nếu mở lệch, dùng hệ số đơn vị Unity trên mỗi pixel của ảnh cũ. Dịch tâm Quad theo chiều X bằng nửa phần chênh giữa mép phải và trái. Dịch theo chiều Z bằng nửa phần chênh giữa mép trên và dưới. Công thức này dùng cho prefab đặt đúng hướng như mẫu Maya, với đầu ảnh hướng về `+Z`.

## 3. Gắn vào Unity và lưu phòng

1. Nhân bản **Maya Painted Floor.prefab** và **Maya Painted Floor.mat** cho map mới. Mở material, giữ shader **Universal Render Pipeline/Unlit**, màu trắng, rồi gán PNG vào **Base Map**. Gán material mới vào Mesh Renderer của Quad trong prefab.
2. Trong Inspector của PNG, chọn **Texture Type · Default**, **sRGB** bật, **Wrap Mode · Clamp**, **Mip Maps** bật và **Read/Write** tắt. Với Android, dùng **ASTC 6×6** như mẫu. PNG mẫu dùng **Max Size 4096** để giữ đủ độ phân giải của ảnh 2400 × 3456. Chọn giới hạn thấp hơn cho map khác nếu qua kiểm tra hình ảnh trên máy đích.
3. Trong **Tools → MrX Studio → Stage Creator**, mở đúng phòng rồi kéo prefab nền vào scene **Room Creator**. Đặt Quad nằm sát sàn. Mẫu có sàn ở `Y = 0`, ảnh ở `Y = 0.006`. Dùng prefab nền cùng các collider và điểm tương tác của phòng.
4. Tắt **Mesh Renderer** của các mesh trang trí đã được thay bằng tranh. Giữ các GameObject chứa collider hoặc NavMeshObstacle ở trạng thái hoạt động. Tắt ảnh nền cũ nếu ảnh đó còn nằm trên Canvas.
5. Bấm **Test Room**. Stage Creator lưu lại danh sách prefab từ scene **Room Creator** khi chạy thử. Đặt prefab trong scene đang chỉnh để lần lưu tiếp theo mang nền mới vào phòng.

## 4. Kiểm tra trước khi nhân bản sang phòng khác

- Quan sát cả bốn góc khung hình khi vào phòng và khi Ranger di chuyển đến hai đầu sân. So trên Oppo 720 × 1604 và khung rộng nhất mà game hỗ trợ.
- Đi sát chân tường, thử cổng và lối ra. Kiểm tra quái có xuất hiện, tìm đường và tiến đến khu vực giao chiến.
- Kiểm tra tranh nền, đạn và vùng cảnh báo xuất hiện đúng thứ tự. Đối chiếu một lần trong **Edit Mode** và một lần qua **Test Room**.
- Đo thời gian khung hình, lượt vẽ và bộ nhớ texture trên điện thoại. Để so hai phiên bản, dùng cùng điện thoại, mức đồ họa, phòng và wave. Ghi kết quả cùng tên PNG và phiên bản prefab để lần sửa sau có mốc đối chiếu.

## 5. Bản đồ chiến dịch 10 màn

Bộ PNG và prefab nằm trong [ArcBorn Campaign](../Assets/The%20Archer/Prefabs/Prop/ArcBorn%20Campaign). Mỗi màn dùng một Quad URP Unlit và dùng chung prefab collider. Trong Stage Creator, chỉnh vị trí ảnh qua Transform của Quad con trong prefab Painted Arena. Tường và điểm sinh quái nằm trên sân 13 × 26 đơn vị Unity. Ảnh tràn mép giữ độ phân giải 1024 × 1536, dùng sRGB và ASTC 6×6 trên Android. Tắt **Generate Mip Maps** cho bộ ảnh này để Unity nhập đúng định dạng ASTC. Các ảnh cũng có Sprite Full Rect để Stage Creator hiển thị hình thu nhỏ.

Màn lẻ gồm 28 phòng. Màn chẵn là một sân sinh tồn với 33 wave. Boss xuất hiện ở lượt cuối. Trong bản Open, hai mũi tên Phiêu Lưu duyệt 1-1, 1-2, 1-3 rồi 2-1 khi 1-4 còn ẩn. Sau khi vượt 1-3, người chơi có thể bắt đầu 2-1 và chọn thêm 1-4 giữa 1-3 và 2-1. Bốn số ải trong mỗi màn lần lượt là Cơ bản, Trung, Khó và Ác Mộng. Vượt mức Khó để mở màn kế tiếp. Có thể dùng mũi tên để xem trước các màn còn khóa đến Màn 10.

Ở cùng độ khó, hệ số quái đầu màn tăng khoảng 5% HP và 3,5% sát thương mỗi màn. Ở cuối màn, mức tăng tương ứng là 1,6% và 1,7%. Stage Creator lưu hệ số gốc cùng bước tăng theo phòng hoặc wave để hai kiểu màn dùng chung tiến trình. Hệ số này nhân thêm lên chỉ số đã quy đổi từ [mốc Kiếm Thế và cấp tài khoản](PC%20PvE%20Trial.md#cấp-quái-trong-chiến-dịch).

Chỉnh **Boss HP** và **Boss Damage** trên trang dữ liệu màn trong Stage Creator để cân boss theo chỉ số gốc của từng loại. Dùng **Nightmare Boss HP** và **Nightmare Boss Damage** để chỉnh riêng hệ số boss Ác Mộng. Giá trị 0 dùng chung hệ số boss của các độ khó còn lại.
