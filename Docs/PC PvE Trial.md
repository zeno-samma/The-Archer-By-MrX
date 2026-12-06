# Đối chiếu chiến đấu PvE từ dữ liệu PC

Trong Unity, chọn **Tools → MrX Studio → Combat → Play PC PvE Trial**. Bản thử dùng hồ sơ riêng và vào thẳng một phòng, một wave, một quái. Dừng Play Mode để quay lại hồ sơ đang dùng. Ranger dùng Signature Bow và bắn thường khi đứng yên. Đòn tiếp xúc của quái đi qua hệ thống nhận sát thương của Unity.

## Dữ liệu đã nhập

| Nguồn PC | Dữ liệu dùng trong Unity |
| --- | --- |
| `attrib_level.txt`, `attrib_route.txt` | 10 dòng cấp đầu và đủ 37 tổ hợp môn phái/nhánh. Bài thử dùng cấp 1, môn phái/nhánh `0/0`, với 50 điểm cho mỗi thuộc tính. Bảng gốc có 100 sinh lực, 50 nội lực và 500 thể lực trước quy đổi. |
| `npc.txt`, `basesetting.lua`, `calc.lua` | NPC **668 Sói Hoang**, cấp 10, hệ trung tính. Nội suy cho 250 sinh lực, đánh trúng 70, phòng thủ 5, vật công cơ sở 20, cặp `MinDamage/MaxDamage` 1–10 và kháng 65 ở mỗi kênh Vật/Độc/Băng/Hỏa/Lôi. Lua chọn kỹ năng 308 cấp 2. Prefab Spike của Unity dùng để thể hiện đối thủ này trong phòng thử. |
| `skill.txt`, `normalattack.lua`, `npcskill.lua` | Đòn thường **9** của hero và **308** của NPC. Cả hai là đòn vật lý có kiểm tra đánh trúng. `physicsenhance_p` bằng 0. Tầm nguồn lần lượt 520 và 80 theo đơn vị PC. Phòng thử dùng tầm và va chạm đã được thiết lập cho cung và Spike trong Unity. |
| `skillsetting.ini`, `magicdesc.lua` | Dùng giới hạn đánh trúng 5–95% và sát thương chí mạng 180% từ `[Mix]`. Dữ liệu nhập giữ các giá trị phòng thủ, xuyên kháng và hằng số chí mạng ở đơn vị nguồn để đối chiếu. |

## Kết quả dự kiến trong phòng thử

| Chỉ số | Ranger | NPC 668 |
| --- | ---: | ---: |
| Sinh lực tối đa | 200 | 250 |
| Sát thương vật lý cơ sở | 50 | 20 |
| Điểm đánh trúng | 100 | 70 |
| Điểm phòng thủ | 50 | 5 |
| Xác suất trúng theo mô hình thử | 95% | 58,33% |

Unity tính chỉ số hero bằng cách cộng giá trị cơ sở với thuộc tính nhân hệ số của nhánh. Ví dụ, sinh lực là `100 + 50 × 2 = 200`. Đây là phép quy đổi của bài thử. Lua PC gọi các hàm `KPlayer` để thực hiện bước này và không cung cấp thân hàm trong các bảng đã gửi.

Unity tính tỷ lệ trúng thử bằng `100 × đánh trúng / (đánh trúng + phòng thủ mục tiêu)`, sau đó chặn về khoảng 5–95%. Trong phòng thử, tỷ lệ chí mạng vẫn lấy từ chỉ số Unity và chí mạng nhân sát thương với 1,8. Đòn trượt không gây sát thương hoặc áp hiệu ứng của mũi tên. Đòn trúng dùng luồng trừ máu, né, bất tử, phản ứng trúng đòn và chết hiện có.

## Phạm vi và đối chiếu tiếp với GameServer

`PcPveProfile` chọn bảng nguồn, NPC, cấp và prefab Unity. `StageData` dùng cấu hình PC khi được gán profile. Phòng thử hiện chỉ có hai đòn vật lý cơ bản. Các giá trị kháng và `MinDamage/MaxDamage` của NPC được lưu riêng với `PhysicalDamageBase`. Phòng thử dùng `PhysicalDamageBase` và chưa gộp hai nhóm giá trị này khi trừ máu.

Các bảng và Lua cho biết ID, hệ số, ngưỡng, cách nội suy và ý nghĩa trường dữ liệu. Phần ghép sát thương gốc, tỷ lệ chí mạng từ điểm PC, kháng và xuyên kháng, cùng các hiệu ứng kỹ năng con vẫn cần công thức native hoặc log đòn mẫu từ GameServer. `script/player/player.lua` có công thức hiển thị giảm sát thương với đối thủ đồng cấp, hữu ích để đối chiếu giao diện. Bài hiện tại dùng hero cấp 1 và NPC cấp 10. Nội lực và thể lực tiếp tục dùng mức tối đa của hệ thống Unity trong phòng thử.

## Kết quả Play Mode

Lượt kiểm tra qua menu đã kết thúc trận với một quái bị hạ, hero gây tổng cộng 250 sát thương và còn 180,3/200 sinh lực. Hồ sơ thử được dọn khi dừng Play Mode và mã kiểm tra hồ sơ gốc giữ nguyên.

## Đọc lại dữ liệu nguồn

- Trong Unity, mở **Tools → MrX Studio → Combat → Tra cứu tăng trưởng quái và boss** để xem 9 boss và 18 quái từ gói `Enemy_Boss_KiemThe_Unity.zip`. Chọn NPC, hệ và cấp 1–150 để so sánh với cấp sinh và xem chênh lệch lên cấp kế. Bậc boss xếp theo sinh lực nền tại cấp sinh. Bậc quái thường chia thành 9 cặp theo cấp sinh.
- Bảng tra cứu giữ riêng sinh lực, hồi sinh lực, đánh trúng, phòng thủ, sát thương tối thiểu/tối đa và ba nhóm năm kênh kháng/ngoại công/nội công. Giá trị lấy từ hai tệp roster và growth của gói bàn giao. Bảng JSON và bảng ghép NPC đặt trong `Scriptables/Combat`.
- `PcPlayerTables.Parse` đọc hai bảng TSV gốc, gồm cả XP vượt giới hạn số nguyên 32-bit. Các cấp chưa xuất ra trong bản thử có thể được cung cấp bằng bảng đầy đủ. Công thức chia điểm tiềm năng theo tỷ trọng dùng phép làm tròn xuống của Lua.
- `Tools/PcCombat/import_npcs.py` đọc tĩnh `npc.txt` và các bảng Lua được hỗ trợ. Có thể chạy `python Tools/PcCombat/import_npcs.py "<gameserver>" --npc-id 668 --output "Assets/The Archer/Scriptables/Resources/Pc Combat NPCs.json"`. Sau khi nhập, đối chiếu cấp, hệ, ID kỹ năng và tên prefab trên profile Unity.
- `PcSkillTableImporter.Read` đọc `skillsetting.ini`, `skill.txt` và các đường cong thuộc tính hỗ trợ từ hai bảng Lua. Chọn ID kỹ năng cần dịch khi thêm mẫu. Nội suy dùng cùng cách chọn đoạn, ngoại suy và làm tròn xuống của `calc.lua`.

## Cấp quái trong chiến dịch

Kim tự tháp bí ẩn, Đền cổ và Nhà ma ám lấy cấp tài khoản lúc bắt đầu lượt chơi làm cấp của quái và boss. Checkpoint giữ cấp này khi tiếp tục. Các bố cục lịch sử và Thiên Tầng Tháp dùng cấu hình của riêng chúng.

Trong **PC Enemy Base Stats**, nhóm **Dữ liệu NPC theo cấp tài khoản** chứa bảng nguồn, danh sách ghép 27 quái và boss, cùng HP và ATK nền cấp 1. Boss được ghép theo thứ tự gặp trong ba ải. Quái thường dùng thứ tự HP prefab để ghép với chín cặp NPC nguồn.

Unity quy đổi mức tăng HP và ATK từ bảng PC sang nền ArcBorn. Các đường giảm hoặc bằng phẳng của boss dùng mức cao nhất đã đạt và mức tăng tối thiểu theo quái thường. Đánh trúng, phòng thủ, kháng và tỷ lệ hồi sinh lực dùng số nguồn của cấp đã chọn qua công thức chiến đấu ArcBorn.

Trong **Stage Creator**, bật **Theo cấp tài khoản** để chỉnh **Sinh lực cộng thêm** và **ATK cộng thêm**. Game tính chỉ số từ cấp và bậc, áp hệ số phòng, đợt, độ khó và boss, rồi cộng điểm của ải và điểm riêng của quái ở đợt đó. Chế độ cấp cố định vẫn dùng cách ghi đè của trường cũ. Mục xem trước cho phép chọn cấp, hệ và độ khó.
