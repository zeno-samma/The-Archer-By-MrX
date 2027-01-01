# Lướt và cây kỹ năng

Mọi con số nằm trong một asset: `Assets/The Archer/Scriptables/Resources/Skill Tree Database.asset`. Mở asset, sửa trong Inspector, rồi chạy lại Play để thấy kết quả.

## Mỗi hero một cây

Trang Nâng cấp kỹ năng luôn hiện cây của hero đang dùng, tên hero nằm trên tiêu đề. Đổi hero ở trang Anh hùng thì cây đổi theo.

- **Dùng chung:** nhánh Lướt và nhánh Bị động, trừ hai ô Hộ thân và Sát chiêu.
- **Riêng từng hero:** nhánh giữa (5 ô, 33 điểm) và hai ô Hộ thân, Sát chiêu. Cung thủ giữ Mưa Tên.
- **Điểm riêng:** mỗi hero có đủ số điểm theo cấp tài khoản, học và đặt lại độc lập. Điểm đã cộng trước ngày 31/12/2026 thuộc về Cung thủ.

Dữ liệu nằm ở mục `Hero Branches` của asset. Mỗi ô riêng khai báo `Cell` là ID của ô chung mà nó thay chỗ. Giữ nguyên số cấp và giá điểm của ô chung để mọi cây đều cần 99 điểm. `Skill` chọn kỹ năng nhận hiệu ứng: thứ nhất, thứ hai hoặc cả hai.

Muốn thêm hero mới: thêm một mục trong `Hero Branches`, gán hero, đặt tên nhánh và 7 ô. Hero chưa có mục riêng dùng cây chung và không có các ô Mưa Tên.

## Khi nào mở

Trang Nâng cấp chuyển thành **Nâng cấp kỹ năng** khi tài khoản đạt cấp 50 (`Required Account Level`) và cả 7 nâng cấp vĩnh viễn đang mở đều tối đa. Khi đã mở thì giữ mở. Các nâng cấp vĩnh viễn vẫn có tác dụng.

Lúc này Pháp sư, Hiệp sĩ và Hộ pháp dùng được luôn kỹ năng thứ hai, không tốn điểm. Cung thủ học Mưa Tên bằng điểm như cũ.

Người chơi thấy mục tiêu này từ đầu:

- **Thẻ mục tiêu** trên trang Nâng cấp ghi hai điều kiện, tiến độ và việc cần làm tiếp. Số lần nâng đếm trên 35, tức 7 chỉ số × 5 cấp.
- **Xem trước:** chạm thẻ để xem cả cây và đọc từng ô. Chưa mở thì không học được ô nào.
- **Thông báo một lần** ở sảnh khi xong điều kiện đầu tiên, dù là đạt cấp 50 hay nâng tối đa.
- **Bảng mở khóa** hiện khi đủ cả hai điều kiện. Sau đó tab Nâng cấp có chấm đỏ khi còn điểm đủ để nâng một ô.

Hai thông báo chỉ tính là đã xem khi người chơi đóng bảng. Hồ sơ đã mở cây trước ngày 30/12/2026 không nhận thông báo.

## Điểm kỹ năng

Từ cấp 50, mỗi cấp tài khoản cho 2 điểm, tính cả cấp 50. Cấp 2–49 không cho điểm, nên lúc mở cây người chơi bắt đầu gần như từ đầu.

| Cấp tài khoản | 50 | 51 | 55 | 60 | 70 | 99 | 100 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Tổng điểm | 2 | 4 | 12 | 22 | 42 | 100 | 102 |

Cả cây của một hero cần 99 điểm. Cấp tài khoản cao nhất trong game là 100. Mỗi lần đặt lại điểm tốn 10.000 vàng và chỉ trả điểm của hero đang dùng. Sửa giá ở ô **Giá mỗi lần đặt lại điểm** trong Skill Tree Database, đặt 0 là miễn phí. Nút trên trang và bảng thông báo mở cây đều đọc giá này. Khi không còn đủ điểm cho ô nào, trang ghi cấp kế tiếp sẽ cho điểm, ví dụ "Lên cấp 51: +2 điểm".

Chỉnh tại `Scriptables/Combat/PC Character Base Stats.asset`, phần **Điểm kỹ năng sau khi đạt cấp mở cây**:

- **Bắt đầu cộng từ cấp**: giữ bằng `Required Account Level` của cây. Bảng sẽ cảnh báo khi hai số khác nhau.
- **Điểm kỹ năng mỗi cấp**: dùng cho cấp bắt đầu và mọi cấp sau đó.
- Ô **Điểm kỹ năng mỗi cấp** ở phần thưởng phía trên chỉ áp dụng cho các cấp trước cấp bắt đầu.
- **Riêng cấp này** đặt số điểm riêng cho một cấp và được ưu tiên hơn hai ô trên.

Khi vào game, hồ sơ đã dùng nhiều điểm hơn số được nhận sẽ được trả lại toàn bộ điểm để cộng lại. Cây vẫn mở.

## Lướt

| | Lúc đầu | Khi nâng hết |
| --- | ---: | ---: |
| Cự ly | 5 m | 6,5 m |
| Hồi chiêu | 5 giây | 3,5 giây |
| Thể lực | 150 | 120 |

Mọi hero có Lướt ngay từ đầu, không cần mở cây.

## Mưa Tên

Bấm nút, tên trút xuống chỗ con quái đang ngắm trong 2 giây, chia 5 đợt. Dùng được khi đang chạy.

| | Lúc học | Khi nâng hết nhánh | Thêm Thuần thục và Sát chiêu |
| --- | ---: | ---: | ---: |
| Sát thương cả 5 đợt | 1 lần Sức công | 1,5 lần | 1,65 lần |
| Hồi chiêu | 21 giây | 19 giây | 18 giây |
| Bán kính | 2,5 m | 3,5 m | 3,5 m |
| Ghim chân quái thường | không | 0,8 giây | 0,8 giây |

Tốn 150 nội lực lúc mới học, mỗi cấp nâng cộng thêm 4, tối đa 254. Quái thường trong vùng bị chậm 30%, đợt đầu ghim đứng yên nếu đã học Ghim chân. Boss chỉ nhận sát thương.

Tâm vùng lệch 1 m về phía người chơi (`Lead Distance`) để quái đang lao tới phải đi hết vùng tên. Vùng tên dừng ngay khi sang phòng khác.

Khi đổi số đợt hoặc nhịp trong asset, sửa cả các lần Burst của `Arrows` và `Dust` trong `Prefabs/Player/Arrow Rain Zone.prefab` để tên rơi khớp lúc gây sát thương.

## Các ô

Ô sau mở khi ô trước đã tối đa. Năm ID `impact_...` có từ kỹ năng Xung Kích cũ, được giữ lại để điểm đã cộng không mất.

| ID | Ô | Cấp × điểm | Mỗi cấp | Cần trước |
| --- | --- | --- | --- | --- |
| `dash_swift` | Lướt nhanh | 5 × 1 | −0,3 giây hồi chiêu | |
| `dash_stride` | Sải xa | 4 × 1 | +0,375 m | Lướt nhanh |
| `dash_light` | Nhẹ gót | 3 × 2 | −10 thể lực | Lướt nhanh |
| `dash_phantom` | Thân ảo | 2 × 3 | +0,075 giây miễn sát thương | Sải xa |
| `dash_momentum` | Đà tấn công | 2 × 4 | +15% phát bắn đầu sau khi lướt | Nhẹ gót |
| `impact_unlock` | Mưa Tên | 1 × 3 | Mở kỹ năng | |
| `impact_wide` | Lan rộng | 4 × 1 | +0,25 m | Mưa Tên |
| `impact_power` | Uy lực | 5 × 2 | +0,1 lần Sức công | Mưa Tên |
| `impact_haste` | Hồi nhanh | 4 × 2 | −0,5 giây hồi chiêu | Uy lực |
| `impact_stun` | Ghim chân | 2 × 4 | +0,4 giây ghim chân | Lan rộng |
| `passive_endurance` | Dẻo dai | 4 × 1 | +25 thể lực tối đa | |
| `passive_focus` | Tập trung | 3 × 2 | +8% hồi nội lực | |
| `passive_wind` | Hồi sức | 4 × 1 | +10% hồi thể lực | Dẻo dai |
| `passive_mastery` | Thuần thục | 5 × 2 | −1% hồi chiêu của hero và Mưa Tên | Tập trung |
| `passive_guard` | Hộ thân | 1 × 3 | −10% sát thương nhận trong 2 giây sau Mưa Tên | Hồi sức |
| `passive_finisher` | Sát chiêu | 5 × 2 | +2% sát thương kỹ năng | Thuần thục |

### Ô riêng của ba hero

`Thay ô` là `Cell` trong asset.

| ID | Ô | Thay ô | Cấp × điểm | Mỗi cấp |
| --- | --- | --- | --- | --- |
| `mage_chain` | Sét lan | `impact_unlock` | 1 × 3 | Thiên lôi đánh thêm 2 quái |
| `mage_blast` | Vùng nổ | `impact_wide` | 4 × 1 | Thiên thạch rộng thêm 0,1 m |
| `mage_power` | Uy lực phép | `impact_power` | 5 × 2 | +1,5% sát thương Thiên lôi |
| `mage_haste` | Hồi nhanh | `impact_haste` | 4 × 2 | −0,1 giây hồi Thiên thạch |
| `mage_paralyse` | Tê liệt | `impact_stun` | 2 × 4 | Thiên lôi làm choáng quái thường 0,3 giây |
| `mage_finisher` | Sát chiêu | `passive_finisher` | 5 × 2 | +1,5% sát thương Thiên thạch |
| `knight_ward` | Khiên bền | `impact_unlock` | 1 × 3 | Khiên hộ thể lâu thêm 0,5 giây |
| `knight_quake` | Chấn động | `impact_wide` | 4 × 1 | Cú đập khiên rộng thêm 0,1 m |
| `knight_edge` | Kiếm sắc | `impact_power` | 5 × 2 | +1,5% sát thương Lao kiếm |
| `knight_haste` | Hồi nhanh | `impact_haste` | 4 × 2 | −0,25 giây hồi Khiên hộ thể |
| `knight_daze` | Choáng váng | `impact_stun` | 2 × 4 | Cú đập khiên choáng thêm 0,3 giây |
| `knight_finisher` | Sát chiêu | `passive_finisher` | 5 × 2 | +1,5% sát thương cú đập khiên |
| `guardian_echo` | Vang lâu | `impact_unlock` | 1 × 3 | Tiếng hét kéo dài thêm 1 giây |
| `guardian_reach` | Vang xa | `impact_wide` | 4 × 1 | Tiếng hét rộng thêm 0,25 m |
| `guardian_wrath` | Sát khí | `impact_power` | 5 × 2 | Tiếng hét tăng thêm 1% Sức công |
| `guardian_haste` | Hồi nhanh | `impact_haste` | 4 × 2 | −0,5 giây hồi Hồi phục |
| `guardian_mend` | Đại hồi phục | `impact_stun` | 2 × 4 | Hồi phục trả thêm 1,5% máu tối đa |
| `guardian_finisher` | Sát chiêu | `passive_finisher` | 5 × 2 | +2% sát thương Tiếng hét |

Ô Hộ thân (`mage_guard`, `knight_guard`, `guardian_guard`) giảm 10% sát thương nhận trong 2 giây sau khi dùng một kỹ năng riêng. Với Khiên hộ thể, 2 giây này tính từ lúc khiên hết. Choáng không tác dụng lên boss.

Với Cuồng Nộ của Ranger, Sát chiêu chỉ nhân phần tăng công của chiêu (10%). Cuồng Nộ đã bắn khoảng 5 mũi mỗi giây, nên cộng thẳng vào toàn bộ sát thương sẽ làm Ranger mạnh vượt mức.

## Cân bằng

Mục tiêu là cả cây tăng tổng sát thương không quá 12%, tương đương gần hai ải tăng máu quái. Chỉ số quái và boss giữ nguyên.

Kết quả đo ngày 29/12/2026 với Ranger cấp 63, Sức công 1.403, bản phân điểm mạnh nhất về sát thương (59 trên 62 điểm):

| Ải | Boss | Đợt đông quái |
| --- | ---: | ---: |
| 1 | +7% | +10% |
| 5 | +10% | +11% |
| 10 | +8% | +7% |

Trung bình sáu cảnh là khoảng +9%, trong đó Mưa Tên chiếm 3–8% và Cuồng Nộ khoảng 3%. Mỗi cảnh đo 32–34 giây với 5–6 lần Mưa Tên. Trong lúc đo, Mưa Tên được dùng dày hơn bình thường để có đủ mẫu, rồi quy về hồi chiêu thật 18 giây. Phần Cuồng Nộ được tính từ nhịp bắn đo được. Người chơi trong phép đo đứng yên và không chết, nên số có thể lệch vài điểm phần trăm. Chưa đo cả một lượt chơi thật.

Khi đổi số ở nhánh Mưa Tên, Thuần thục hoặc Sát chiêu, hãy đo lại.

Từ ngày 31/12/2026, mỗi cấp có tác dụng lên kỹ năng nào thì kỹ năng đó tốn thêm 4 nội lực. Bảng mức tốn và tác động khi thiếu nội lực nằm ở [Thiết kế hero](Thiet%20ke%20hero.md#nội-lực). Các số đo ở mục này chỉ đúng khi đủ nội lực.

Ba hero còn lại, tính ngày 31/12/2026 khi học hết cây:

| Hero | Boss | 3 quái | 5 quái | 7 quái |
| --- | ---: | ---: | ---: | ---: |
| Pháp sư | +6% | +9% | +12% | +20% |
| Hiệp sĩ | +6% | +8% | +11% | +13% |
| Hộ pháp | +9% | +9% | +9% | +10% |

Đây là kết quả tính từ chỉ số cơ bản, giả định quái rải đều quanh người chơi và kỹ năng được dùng ngay khi hồi xong. Chỉ số, số mục tiêu, bán kính, choáng và thời gian hiệu lực đã được kiểm tra trong trận thử. Chưa đo tổng sát thương qua cả một lượt chơi. Pháp sư vượt mức 12% khi có từ 7 quái vì cả hai kỹ năng đều đánh lan. Nếu thấy quá mạnh ở các đợt đông, giảm `mage_chain` từ 2 xuống 1.

## Sửa giao diện

- Trang: `Prefabs/UI/Menu Pages/Skill Tree Panel.prefab`. Từng ô: `Skill Tree Node.prefab`.
- Hai nút trong trận: `Dash Card` và `Arrow Rain Card` trong `Prefabs/UI/Game/Run Rage HUD.prefab`.
- Vệt lướt: `Dash Trail` trong `Prefabs/Player/Player Behavior.prefab`.
- Vùng tên rơi: `Prefabs/Player/Arrow Rain Zone.prefab`. `Ring` luôn hiện, `Arrows` ẩn khi bật giảm hiệu ứng.
- Ảnh: `Sprites/UI/Skill Tree`.

Phần mục tiêu mở khóa:

| Phần | Nơi sửa |
| --- | --- |
| Thẻ mục tiêu | `MainMenu_Android.prefab` → `Upgrades Page/Main Frame/Skill goal` |
| Bảng điều kiện khi xem trước | `Skill Tree Panel.prefab` → `Preview banner` |
| Bảng thông báo | `MainMenu_Android.prefab` → `Popup_Container/Skill Tree Notice/Panel`, gồm `Halfway` và `Unlocked` |
| Chấm đỏ | `MainMenu_Android.prefab` → `Upgrades Dock Item/Skill Point Notice` |

Mỗi điều kiện có hai dạng vẽ sẵn là `In progress` và `Done`. Bật `Panel` để sửa bảng thông báo rồi tắt lại trước khi lưu. Lời văn nằm trong `SkillTreeGoal.cs`, `SkillGoalView.cs` và `SkillTreeNoticePopup.cs`, gồm tiếng Việt và tiếng Anh.

## Khi thêm hoặc đổi ô

Giữ nguyên ID của ô cũ vì save lưu cấp theo ID. ID mới phải khác mọi ID đã dùng. Khi giảm số cấp, save cũ được giới hạn về cấp tối đa mới. Khi tăng giá điểm, hồ sơ dùng quá số điểm đang có sẽ được trả lại toàn bộ điểm ở lần vào game sau.
