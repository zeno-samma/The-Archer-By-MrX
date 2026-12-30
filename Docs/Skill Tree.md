# Lướt và cây kỹ năng

Mọi con số nằm trong một asset: `Assets/The Archer/Scriptables/Resources/Skill Tree Database.asset`. Mở asset, sửa trong Inspector, rồi chạy lại Play để thấy kết quả.

## Khi nào mở

Trang Nâng cấp chuyển thành **Nâng cấp kỹ năng** khi tài khoản đạt cấp 50 (`Required Account Level`) và cả 7 nâng cấp vĩnh viễn đang mở đều tối đa. Khi đã mở thì giữ mở. Các nâng cấp vĩnh viễn vẫn có tác dụng.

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

Cả cây cần 99 điểm. Cấp tài khoản cao nhất trong game là 100. Đặt lại điểm miễn phí. Khi không còn đủ điểm cho ô nào, trang ghi cấp kế tiếp sẽ cho điểm, ví dụ "Lên cấp 51: +2 điểm".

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

Tốn 100 nội lực. Quái thường trong vùng bị chậm 30%, đợt đầu ghim đứng yên nếu đã học Ghim chân. Boss chỉ nhận sát thương.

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

Khi đổi số ở nhánh Mưa Tên, Thuần thục hoặc Sát chiêu, hãy đo lại. Mage chưa mở nên chưa đo.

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
