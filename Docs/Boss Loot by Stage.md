# Tỷ lệ thưởng boss theo ải

Trong **Phiêu lưu**, nút **!** mở bảng của ải và độ khó đang chọn. Bốn tab trong bảng cho phép xem trước cả độ khó chưa mở. Tỷ lệ dưới đây tính trên mỗi lần hạ boss có quyền rơi đồ. Nhặt rương trong trận để ghi nhận vật phẩm.

## Chiến dịch 10 ải

Mỗi boss có một bộ ngoại hình gồm 10 món. Cả 10 món ở mỗi bậc từ Common đến Mythic dùng icon từ bộ thiết kế đã duyệt. Các icon nằm trong `Sprites/UI/Items/Equipment Sets/ArcBorn Rarity Variants`, chia theo ải và bậc. Mỗi cấp có một `EquipmentSetData`, với 10 `ItemData` hoặc `WeaponData` đăng ký trong Armory Database. Các bộ mới dùng thông số Sunstone của cấp và loại món tương ứng. Bộ Gai Sa Mạc của ải 1 dùng chính các món Sunstone đã có.

| Độ khó | Hai cấp trong lượt quay trang bị | Tỷ trọng khi đã trúng trang bị |
| --- | --- | ---: |
| Cơ bản | Common / Uncommon | 80% / 20% |
| Trung bình | Rare / Mystic | 85% / 15% |
| Khó | Legendary / Mythic | 90% / 10% |

Mười món trong cùng một cấp có tỷ trọng bằng nhau. Các tỷ trọng trên dùng bên trong lượt quay trang bị. Tổng tỷ lệ trang bị mỗi boss vẫn là 1%, riêng ải 7 là 30%. Bảng rơi riêng của ải 7 trong Ác Mộng dùng Legendary và Mythic. Các ải còn lại tiếp tục dùng đường rơi Ác Mộng hiện có.

Các bảng `Stage NN Boss Rewards.asset` nằm trong **Scriptables → Stages → ArcBorn Campaign**. Dữ liệu các bộ của ải 2–10 nằm trong **Scriptables → Armory → Items → Equipment Sets → ArcBorn Bosses**.

## Tham chiếu bố cục cũ

## Trang bị theo độ khó

**Ải 1 · Kim tự tháp bí ẩn · Sunstone Common**

Tất cả trang bị ải 1 yêu cầu cấp tài khoản 1.

| Boss | Cơ bản | Trung bình | Khó |
| --- | --- | --- | --- |
| 1 · Xương Rồng Khổng Lồ | Giày Đường Nắng · 1% | Bội Đá Nắng · 1% | Giáp Da Nắng · 1% |
| 2 · Mặt Nạ Bí Ẩn | Phù Ấn Nắng · 1% | Thắt Lưng Da Nắng · 1% | Dây Chuyền Dấu Nắng · 1% |
| 3 · Slime Băng | Giáp Tay Da Nắng · 1% | Nhẫn Ấn Đất · 1% | Mũ Mào Đất · 0,5%<br>Cung Gỗ Nắng · 0,5% |

**Ải 2 · Đền cổ · Sunstone Uncommon**

| Boss | Cơ bản | Trung bình | Khó |
| --- | --- | --- | --- |
| 1 · Vật Tổ Nguyền Rủa | Giày Đai Ngọc (cấp 11) · 1% | Bội Mầm Ngọc (cấp 14) · 1% | Giáp Khóa Ngọc (cấp 17) · 1% |
| 2 · Ong Chúa | Phù Mầm Ngọc (cấp 12) · 1% | Thắt Lưng Mầm Ngọc (cấp 15) · 1% | Dây Chuyền Hạt Ngọc (cấp 18) · 1% |
| 3 · Golem Cổ Đại | Giáp Tay Mầm Ngọc (cấp 13) · 1% | Nhẫn Mầm Ngọc (cấp 16) · 1% | Mũ Đinh Ngọc (cấp 19) · 0,5%<br>Cung Mầm Ngọc (cấp 20) · 0,5% |

**Ải 3 · Nhà ma ám · Sunstone Rare**

| Boss | Cơ bản | Trung bình | Khó |
| --- | --- | --- | --- |
| 1 · Chiến Binh Xương | Hộ Cước Đá Nắng (cấp 21) · 1% | Bội Giác Nắng (cấp 24) · 1% | Giáp Đá Mặt Trời (cấp 27) · 1% |
| 2 · Sát Thủ Xương | Phù Giác Nắng (cấp 22) · 1% | Thắt Lưng Giác Nắng (cấp 25) · 1% | Dây Chuyền Tia Ngọc (cấp 28) · 1% |
| 3 · Pháp Sư Xương | Giáp Tay Giác Nắng (cấp 23) · 1% | Nhẫn Giác Nắng (cấp 26) · 1% | Mũ Bậc Thềm Nắng (cấp 29) · 0,5%<br>Cung Chạm Ngọc (cấp 30) · 0,5% |

Ở Cơ bản, Trung bình và Khó, mỗi boss có **1%** nhận một món trang bị, **25%** nhận Huyền Tinh cấp 1 và **74%** chỉ nhận phần thưởng bảo đảm. Ba kết quả dùng chung một lượt quay. Ở boss 3 mức Khó, hai món trang bị chia đều 1%.

## Số lượng Huyền Tinh cấp 1

Khi trúng Huyền Tinh, số lượng được quay đều từ mức tối thiểu đến tối đa, tính cả hai đầu. Nút **!** hiển thị khoảng số lượng ngay trên dòng Huyền Tinh.

| Ải | Cơ bản | Trung bình | Khó | Ác Mộng |
| --- | ---: | ---: | ---: | ---: |
| 1 | 1–2 | 1–3 | 1–4 | 1–2 |
| 2 | 2–3 | 2–4 | 2–5 | 2–3 |
| 3 | 3–4 | 4–5 | 5–6 | 3–4 |

Ở Ác Mộng, mỗi boss có cơ hội **25%** theo ải đã chọn khi vào lượt chơi. Nếu bảng trang bị của boss vượt 75%, tỷ lệ từng món giảm theo cùng tỷ lệ để chừa 25% cho Huyền Tinh. Trong phòng hai boss, lượt quay Huyền Tinh của boss phụ được tính riêng sau khi dọn phòng.

## Thưởng chắc chắn

Mỗi boss cho **1 búa đục lỗ**, **1 rune ngẫu nhiên** và **1 / 2 / 3 thẻ hero** theo Cơ bản / Trung bình / Khó. Cơ hội nhận một rune là **100%**, kể cả khi hụt trang bị. Rune được quay từ các rune thuộc đúng bậc của độ khó.

| Độ khó | Rune nhận từ mỗi boss | Xác suất mỗi loại |
| --- | --- | ---: |
| Cơ bản | 1 Rune Thường ngẫu nhiên | 1/66 |
| Trung bình | 1 Rune Tốt ngẫu nhiên | 1/6 |
| Khó | 1 Rune Hiếm ngẫu nhiên | 1/60 |

Bảng dưới ghi vàng và XP gốc của bố cục cũ có ba boss mỗi ải. Chiến dịch 10 ải dùng [bảng vàng theo room và wave](Run%20Rewards%20and%20Save.md#vàng-theo-room-và-wave-trong-chiến-dịch).

| Ải · boss | Phòng / đợt | XP | Vàng | Thẻ |
| --- | --- | ---: | ---: | --- |
| 1 · 1 | 10 / 1 | 76 | 60 | Cung thủ |
| 1 · 2 | 19 / 1 | 85 | 110 | Cung thủ |
| 1 · 3 | 28 / 1 | 94 | 160 | Cung thủ |
| 2 · 1 | 1 / 11 | 83 | 75 | Cung thủ |
| 2 · 2 | 1 / 22 | 96 | 105 | Cung thủ |
| 2 · 3 | 1 / 33 | 109 | 180 | Pháp sư |
| 3 · 1 | 10 / 1 | 76 | 72 | Cung thủ |
| 3 · 2 | 19 / 1 | 85 | 132 | Cung thủ |
| 3 · 3 | 28 / 1 | 94 | 192 | Cung thủ |

Phòng và đợt được đánh số từ 1 theo thứ tự trong asset nguồn. Đội hình boss Ác Mộng thay đổi theo lượt chơi và dùng bảng rơi đồ riêng.

## Chỉnh bảng trong Unity

1. Trong **Stage Creator**, mở ải, phòng và đợt tương ứng. Chọn boss rồi mở **Enemy Overrides Behavior → Boss Chest Rewards**.
2. Trong asset **Boss Chest Rewards**, đặt **Tỷ lệ rơi trang bị (%)**, **Tỷ lệ rơi Huyền Tinh cấp 1 (%)** và **Số lượng Huyền Tinh cấp 1** trong mỗi độ khó. Mỗi món nhận phần tỷ lệ trang bị theo trọng số của nó trong độ khó đang xét.
3. Dùng **Quay rune theo bậc độ khó** để chọn rune ngẫu nhiên. Dùng **Bonus Hammers** và cấu hình rơi thẻ của boss để chỉnh búa và thẻ. Sửa XP và vàng trong cấu hình đợt quái. Nút **!** hiển thị các phần thưởng này.
4. Với Ác Mộng, chỉnh **Huyền Tinh mỗi boss Ác Mộng** trong phần thiết lập Ác Mộng của ải ở Stage Creator.

- [Dữ liệu ải 1](../Assets/The%20Archer/Scriptables/Stages/Stage%20Data%20003.asset)
- [Dữ liệu ải 2](../Assets/The%20Archer/Scriptables/Stages/Stage%20Data%20002.asset)
- [Dữ liệu ải 3](../Assets/The%20Archer/Scriptables/Stages/Stage%20Data%20007%20-%20Haunted%20House.asset)
