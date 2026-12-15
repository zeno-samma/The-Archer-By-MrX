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

- Trong Unity, mở **Tools → MrX Studio → Combat → Tra cứu tăng trưởng quái và boss** để xem dữ liệu từ `Enemy_Boss_KiemThe_Unity.zip` cùng 16 boss thế giới cấp 55, 75 và 95. Chọn NPC, hệ và cấp 1–150 để so sánh với cấp sinh và xem chênh lệch khi lên cấp.
- Bảng tra cứu giữ riêng sinh lực, hồi sinh lực, đánh trúng, phòng thủ, sát thương tối thiểu/tối đa và ba nhóm năm kênh kháng/ngoại công/nội công. Giá trị lấy từ hai tệp roster và growth của gói bàn giao. Bảng JSON và bảng ghép NPC đặt trong `Scriptables/Combat`.
- `PcPlayerTables.Parse` đọc hai bảng TSV gốc, gồm cả XP vượt giới hạn số nguyên 32-bit. Các cấp chưa xuất ra trong bản thử có thể được cung cấp bằng bảng đầy đủ. Công thức chia điểm tiềm năng theo tỷ trọng dùng phép làm tròn xuống của Lua.
- `Tools/PcCombat/import_npcs.py` đọc tĩnh `npc.txt` và các bảng Lua được hỗ trợ. Có thể chạy `python Tools/PcCombat/import_npcs.py "<gameserver>" --npc-id 668 --output "Assets/The Archer/Scriptables/Resources/Pc Combat NPCs.json"`. Sau khi nhập, đối chiếu cấp, hệ, ID kỹ năng và tên prefab trên profile Unity.
- `PcSkillTableImporter.Read` đọc `skillsetting.ini`, `skill.txt` và các đường cong thuộc tính hỗ trợ từ hai bảng Lua. Chọn ID kỹ năng cần dịch khi thêm mẫu. Nội suy dùng cùng cách chọn đoạn, ngoại suy và làm tròn xuống của `calc.lua`.

## Cấp quái trong chiến dịch

Màn 1–10 lấy chỉ số nền quái ở các mốc Kiếm Thế 10, 20, 30, 40, 50, 60, 70, 80, 90 và 100. Khi bắt đầu lượt, game chốt cấp tài khoản rồi cộng 20 cấp cho quái thường và 40 cấp cho boss ở mọi độ khó. Checkpoint giữ cấp tài khoản đã chốt khi quay lại lượt.

| Cấp tài khoản | Quái thường | Boss |
| ---: | ---: | ---: |
| 1 | 21 | 41 |
| 30 | 50 | 70 |
| 100 | 120 | 140 |

**PC Enemy Base Stats** dùng các hồ sơ boss thế giới từ `npc.txt` và `boss_schedule.ini`. Mỗi boss ArcBorn giữ tên, hành vi và hệ trong trận. Bảng dưới đây ghi NPC dùng làm nguồn chỉ số.

| Màn | Mốc quái | Boss ArcBorn | NPC tham chiếu |
| --- | ---: | --- | --- |
| 1 | 10 | Mighty Cactus | Thác Bạt Sơn Uyên, 55 |
| 2 | 20 | Cursed Totem | Hình Bổ Đầu, 55 |
| 3 | 30 | Queen Wasp | Vân Tuyết Sơn, 55 |
| 4 | 40 | Ancient Golem | Vạn Lão Điên, 55 |
| 5 | 50 | Ice Slime | Hương Ngọc Tiên, 75 |
| 6 | 60 | Mysterious Mask | Triệu Ứng Tiên, 75 |
| 7 | 70 | Skeleton Minion Captain | Thần Thương Phương Vãn, 75 |
| 8 | 80 | Skeleton Warrior | Trần Vô Mệnh, 95 |
| 9 | 90 | Skeleton Rogue | Giả Dật Sơn, 95 |
| 10 | 100 | Skeleton Mage | Nhu Tiểu Thúy, 95 |

Unity quy đổi HP và ATK từ hai nguồn gồm mốc nền của màn hoặc boss và cấp khi vào lượt. Đường quy đổi giữ mức cao nhất đã đạt để những đoạn sát thương giảm trong bảng nguồn không làm boss cấp cao yếu đi. Đánh trúng, phòng thủ, kháng và tỷ lệ hồi sinh lực được tra ở cấp khi vào lượt theo hồ sơ nguồn.

Mỗi màn có hệ số máu và sát thương riêng trong Stage Data. Khi vào lượt mới, game chốt thêm hệ số dựa trên sức tấn công và sức chịu đòn của bộ trang bị khởi hành, bao gồm sức mạnh nhân vật, rune và nâng cấp lâu dài. Phần tăng này có trần riêng cho máu quái, máu boss và sát thương. Checkpoint lưu các hệ số cho lần chơi tiếp. Checkpoint cũ dùng hệ số trang bị mặc định.

Trong **Stage Creator**, mục **Mốc cấp quái Kiếm Thế** chỉnh cấp nền của màn. Mục xem trước cho chọn cấp tài khoản, hệ và độ khó, đồng thời hiện cấp quái và boss tương ứng.
