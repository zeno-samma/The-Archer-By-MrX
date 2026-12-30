# Thiết kế ba hero: Hiệp sĩ, Hộ pháp, Pháp sư

> Người dùng duyệt thiết kế và duyệt đưa vào game ngày 30/12/2026. **Pháp sư đang mở cho người chơi. Từ ngày 31/12/2026, Hiệp sĩ và Hộ pháp mở trong Unity Editor để chơi thử. Trong bản build, hai hero này vẫn khóa và bị che thành bóng đen.** Mở lại bằng cách đặt `unlockAccountLevel` từ 1 trở lên, hoặc bật `openInEditor` để chỉ chơi thử trong Editor. Các bảng chỉ số bên dưới là mục tiêu ở cấp 59 với bộ trang bị riêng sau này. Số đang chạy trong game nằm ở mục [Bản chơi thử](#bản-chơi-thử).

![Thẻ chỉ số ba hero](Images/Heroes/Hero-chi-so.png)

## Bản chơi thử

Số đo ngày 30/12/2026 bằng hồ sơ thử cấp 59 đang mặc đồ ải 4, đánh boss Golem ở 4-1, dùng kỹ năng ngay khi hồi xong.

| | Cung thủ | Pháp sư | Hiệp sĩ | Hộ pháp |
| --- | ---: | ---: | ---: | ---: |
| Vũ khí | cung ải 4 đã cường hóa +1 | Gậy Tàn Lửa | Kiếm Thệ Ước | Rìu Hộ Vệ |
| Sức công | 1.365 | 1.145 | 1.299 | 1.090 |
| Máu | 1.416 | 1.104 | 2.366 | 2.030 |
| Sát thương mỗi giây lên boss, đã quy về cùng hệ ngũ hành | khoảng 3.400 | 2.840 | 2.130 | 2.290 |
| So với Cung thủ | 100% | 83% | 62% | 66% |

- Mỗi số lấy từ một đến ba lượt đo 14 giây. Thẻ kỹ năng đầu trận là ngẫu nhiên, nên chênh 10–15% giữa hai lượt là bình thường. Số của Hộ pháp chỉ tính từ lúc áp sát boss.
- Ba vũ khí thử nằm ở `Scriptables/Armory/Items/Hero Weapons`, chưa cường hóa và không rơi trong trận. Mỗi cây có thêm công cố định (240 / 358 / 286) để ngang cây cung đang mặc. Kiếm và rìu có thêm điểm đánh trúng (327 / 211) vì boss né 49% đòn của Hiệp sĩ khi thiếu dòng này. **Số này chỉ dùng để chơi thử, phải làm lại khi có trang bị riêng.**
- Bốn nhát của Hộ pháp tăng từ 100 / 100 / 90 / 140% lên **150 / 150 / 135 / 210%**, Tiếng hét từ 150% lên **250%**. Cận chiến mất nhiều thời gian áp sát hơn phép tính trên giấy.
- Chuỗi bốn nhát được nhớ trong 2 giây, nên nhích chân hoặc dùng kỹ năng giữa chừng không bắt đầu lại từ nhát một.

## Vai của từng hero

- **Pháp sư:** đánh xa nội công, sát thương lan, chí mạng cao. Đòn không trượt vì phép giáng thẳng xuống đầu quái. Thủ thấp, đánh chậm, chạy chậm.
- **Hiệp sĩ:** cận chiến ngoại công, trâu nhất.
- **Hộ pháp:** cận chiến ngoại công, công thủ đều, tự tăng sức mạnh và hồi máu. Sát thương gốc thấp nhất.
- Mỗi hero sẽ có bộ trang bị riêng, không dùng chung vũ khí với Cung thủ.

## Chỉ số ở cấp 59

| | Cung thủ | Pháp sư | Hiệp sĩ | Hộ pháp |
| --- | ---: | ---: | ---: | ---: |
| Tiềm năng mỗi cấp (Sức / Thân / Ngoại / Nội) | 6 / 2 / 2 / 0 | 0 / 0 / 1 / 9 | 4 / 1 / 5 / 0 | 4 / 2 / 4 / 0 |
| Máu từ cấp và tiềm năng | 930 | 640 | 1.800 | 1.510 |
| Máu cộng từ cấp hero | 146 | 138 | 180 | 150 |
| Máu cần có từ trang bị riêng | 273 | 272 | 450 | 230 |
| **Máu tổng** | **1.349** | **1.050** | **2.430** | **1.890** |
| Công từ cấp và tiềm năng | 398 ngoại | 572 nội | 282 ngoại | 282 ngoại |
| Công cộng từ cấp hero | 42 | 46 | 98 | 53 |
| Công cần có từ trang bị riêng | 316 | 212 | 340 | 270 |
| **Sức công tổng** | **756** | **830** | **720** | **605** |
| Đòn mỗi giây | 1,96 | 1,35 | 1,7 | 1,8 |
| Chí mạng gốc | 6% | 18% | 5% | 6% |
| Tốc chạy | 5,8 | 5,2 | 5,5 | 5,8 |
| Tầm đánh | 40 | 30 | 2,7 | 2,7 |
| Hệ số sát thương nhận (`DamageReduction`) | 1 | 1 | 0,8 | 0,9 |
| Điểm đánh trúng gốc | 332 | không dùng | 216 | 332 |
| Phòng thủ gốc | 166 | 50 | 108 | 166 |

Máu, công, đánh trúng và phòng thủ theo tiềm năng lấy từ `PcCharacterBaseStats.GetGameplayBase`. Hai dòng "cần có từ trang bị riêng" là mục tiêu khi làm bộ đồ cho từng hero.

## Kỹ năng

| Hero | Kỹ năng | Hồi chiêu | Nội lực | Tác dụng |
| --- | --- | ---: | ---: | --- |
| Pháp sư | Đánh thường: Lửa giáng | – | – | 100% sức công, trúng ngay, lan 1,5 m. Đòn thứ 4 gấp đôi |
| | Thiên lôi | 8 giây | 35 | Sét đánh 6 quái gần nhất, mỗi tia 400% |
| | Thiên thạch | 16 giây | 65 | Nổ bán kính 3,5 m, 800%, thêm 35% chí mạng |
| Hiệp sĩ | Đánh thường: 4 nhát | – | – | 90%, 90%, 110%, 130%. Nhát cuối xoáy quanh người |
| | Lao kiếm | 6 giây | 25 | Lướt 5 m xuyên hàng quái, 350% |
| | Khiên hộ thể | 14 giây | 60 | Chặn mọi đòn 4 giây, rồi đập khiên 300% và choáng 1,5 giây |
| Hộ pháp | Đánh thường: 4 nhát | – | – | 150%, 150%, 135% kèm hất, 210% bổ đất. Nhát thứ 4 trúng quái hồi 1% máu |
| | Tiếng hét | 14 giây | 60 | Hất văng quái, 250%. Tăng 30% công, 30% tốc đánh, 20% thủ trong 8 giây |
| | Hồi phục | 20 giây | 80 | Hồi 15% máu tối đa |

Kỹ năng thứ nhất dùng nút của Cuồng Nộ, kỹ năng thứ hai dùng nút của Mưa Tên. Lướt giữ nguyên cho mọi hero.

### Nội lực

Nội lực gốc hồi 2,5 mỗi giây (`manaRecoveryPerSecond` trong `Player Behavior.prefab`). Phần còn lại đến từ nhẫn, dây chuyền, phù và thắt lưng. Hồ sơ cấp 59 đang mặc đồ cộng 31 nội lực mỗi 5 giây, nên tổng là 8,7 mỗi giây.

| | Nội lực cần mỗi giây để dùng kỹ năng ngay khi hồi xong |
| --- | ---: |
| Cung thủ, chỉ tính Cuồng Nộ | 7,0 |
| Pháp sư | 8,4 |
| Hiệp sĩ | 8,5 |
| Hộ pháp | 8,3 |

Khi làm trang bị riêng, bốn món trên của mỗi hero phải giữ dòng hồi nội lực ở mức tương đương. Thiếu dòng này thì hero mất phần lớn sát thương kỹ năng.

### So sát thương lên một mục tiêu

| | Chỉ đánh thường | Gồm kỹ năng | So với Cung thủ |
| --- | ---: | ---: | ---: |
| Cung thủ có Cuồng Nộ | 1.548 | 2.947 | 100% |
| Pháp sư | 1.590 | 2.641 | 90%, hơn hẳn khi quái đông |
| Hiệp sĩ | 1.333 | 1.929 | 65% |
| Hộ pháp | 1.223 | 1.773 | 60%, đã tính Tiếng hét |

Đây là phép tính trên giấy theo hệ số đòn ban đầu, ở mức hồi 8,7 nội lực mỗi giây: kỹ năng dùng ngay khi hồi xong, chí mạng nhân 1,75, chưa trừ phòng thủ, chưa tính đòn trượt, thẻ kỹ năng và cây kỹ năng. Cuồng Nộ bắn 5 phát mỗi giây trong 5 giây, hồi chiêu 10 giây. Cung thủ chưa tính Mưa Tên.

Khi chưa có đồ hồi nội lực (2,5 mỗi giây), tỉ lệ so với Cung thủ là Pháp sư 93%, Hiệp sĩ 74%, Hộ pháp 68%.

## Hoạt ảnh

![Hiệp sĩ](Images/Heroes/Hero-hiepsi.gif)

![Hộ pháp](Images/Heroes/Hero-hophap.gif)

![Pháp sư](Images/Heroes/Hero-phapsu.gif)

Số sát thương trong ảnh là số trước khi trừ phòng thủ. Mọi động tác lấy từ `Models/Heroes/Ranger/Animation_Pack`. Ba model Knight, Barbarian, Mage có cùng bộ xương với gói này.

| Đòn | Động tác | Đoạn dùng (giây) | Tốc độ | Lúc trúng (giây) |
| --- | --- | --- | ---: | --- |
| Hiệp sĩ, nhát 1 | `Melee_1H_Attack_Slice_Diagonal` | 0,10–0,85 | 1,3 | 0,27 |
| Hiệp sĩ, nhát 2 | `Melee_1H_Attack_Slice_Horizontal` | 0,15–1,05 | 1,4 | 0,22 |
| Hiệp sĩ, nhát 3 | `Melee_1H_Attack_Stab` | 0,15–1,25 | 1,5 | 0,33 |
| Hiệp sĩ, nhát 4 | `Melee_2H_Attack_Spinning` | 0–0,70 | 1,2 | 0,15 |
| Lao kiếm | `Melee_1H_Attack_Stab` | 0–1,30 | 1 | 0,55 khi bắt đầu lao |
| Khiên hộ thể | `Melee_Block`, `Melee_Blocking`, `Melee_Block_Attack` | cả đoạn | 1–1,6 | đập khiên sau khi hết khiên |
| Hộ pháp, nhát 1 | `Melee_1H_Attack_Chop` | 0,10–0,90 | 1,2 | 0,47 |
| Hộ pháp, nhát 2 | `Melee_1H_Attack_Slice_Horizontal` | 0,15–0,95 | 1,2 | 0,26 |
| Hộ pháp, nhát 3 | `Melee_Unarmed_Attack_Kick` | 0–0,75 | 1,1 | 0,40 |
| Hộ pháp, nhát 4 | `Melee_1H_Attack_Jump_Chop` | 0,10–1,25 | 1,1 | 0,73 |
| Tiếng hét | `Melee_Block`, `Cheering` | 0,05–1,60 | 0,95 | 0,62 |
| Hồi phục | `Use_Item` | 0–1,50 | 0,9 | 0,20 |
| Lửa giáng | `Ranged_Magic_Shoot` | 0–0,80 | 1,15 | 0,32 |
| Thiên lôi | `Ranged_Magic_Raise` | 0–2,00 | 1,05 | 0,78 / 0,98 / 1,18 |
| Thiên thạch | `Ranged_Magic_Raise`, `Ranged_Magic_Spellcasting` | 0–1,10 | 1,3 | 1,14 |

Khi đưa vào game, tốc độ phát phải nhân theo tốc đánh để khớp số đòn mỗi giây ở bảng chỉ số.

**Vũ khí:** `Weapons/Knight/sword_1handed` và `shield_badge_color`, `Weapons/Barbarian/axe_1handed` và `shield_round_barbarian`, `Weapons/Mage/staff`. Gắn vào `handslot.r` và `handslot.l`.

**Hiệu ứng có sẵn:** `vfx_bubble`, `vfx_cactus_slam`, `vfx_dash_dust` cho Hiệp sĩ. `vfx_totem_fist_slam`, `vfx_buff_orange`, `vfx_rage`, `vfx_heal` cho Hộ pháp. `vfx_wand_hit`, `vfx_bomb_explosion`, `vfx_target_ring_big` cho Pháp sư. Vệt chém, lửa giáng, tia sét, đá thiên thạch và vòng sóng trong ảnh là bản dựng xem trước, phải làm thành prefab.

## Icon kỹ năng

| Lao kiếm | Khiên hộ thể | Tiếng hét | Hồi phục | Thiên lôi | Thiên thạch |
| --- | --- | --- | --- | --- | --- |
| ![](Images/Heroes/icon_laokiem.png) | ![](Images/Heroes/icon_khien.png) | ![](Images/Heroes/icon_tienghet.png) | ![](Images/Heroes/icon_hoiphuc.png) | ![](Images/Heroes/icon_thienloi.png) | ![](Images/Heroes/icon_thienthach.png) |

Ảnh 512×512, ghép từ các hình trong bộ icon của game, riêng bàn chân gấu là vẽ mới. Khi dùng thật thì chép vào `Assets/The Archer/Sprites/UI/Skill Tree`.

## Việc còn lại

1. Làm bộ trang bị riêng cho từng hero theo mục tiêu ở bảng chỉ số, thay ba vũ khí thử, rồi đo lại ở ba mốc 3-3, 6-3, 9-3. Hiện chín vị trí còn lại dùng chung đồ của Cung thủ.
2. Đã xong ngày 31/12/2026: mỗi hero có cây kỹ năng riêng, xem [Skill Tree](Skill%20Tree.md).
3. Quyết định cách mở khóa và cấp tài khoản mở từng hero trước khi đưa vào bản build.

Các thẻ thêm mũi tên, nảy, xuyên, tách đã được loại khỏi lượt chọn của ba hero này (`blockedAbilities`). Kỹ năng Glacial Orb cũ của Pháp sư không còn dùng.
