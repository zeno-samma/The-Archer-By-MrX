# Thiết kế ba hero: Hiệp sĩ, Hộ pháp, Pháp sư

> Người dùng duyệt thiết kế và duyệt đưa vào game ngày 30/12/2026. **Từ ngày 31/12/2026, chỉ Cung thủ mở sẵn. Pháp sư, Hiệp sĩ và Hộ pháp khóa, bị che thành bóng đen và mở bằng 10 thẻ của chính hero đó (`unlockCards`).** Muốn chơi thử trong Unity mà không cần thẻ thì bật `openInEditor`. Các bảng chỉ số bên dưới là mục tiêu ở cấp 59 với bộ trang bị riêng sau này. Số đang chạy trong game nằm ở mục [Bản chơi thử](#bản-chơi-thử).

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
- Số đo này dùng ba vũ khí thử có chỉ số tạm. Từ ngày 31/12/2026, chúng đã được thay bằng bộ vũ khí thật, xem mục **Vũ khí của ba hero**.
- Bốn nhát của Hộ pháp tăng từ 100 / 100 / 90 / 140% lên **150 / 150 / 135 / 210%**, Tiếng hét từ 150% lên **250%**. Cận chiến mất nhiều thời gian áp sát hơn phép tính trên giấy.
- Chuỗi bốn nhát được nhớ trong 2 giây, nên nhích chân hoặc dùng kỹ năng giữa chừng không bắt đầu lại từ nhát một.

## Vũ khí của ba hero (31/12/2026)

Mỗi hero có đủ 30 vũ khí như Cung thủ: 10 ải, mỗi ải ba phẩm. Tổng cộng thêm 90 món, đặt cạnh cây cung cùng bộ trong `Scriptables/Armory/Items/Equipment Sets`, tên đổi Bow thành Staff, Sword hoặc Axe. Ba vũ khí thử đã thành món Common của ải 1 và giữ nguyên ID, nên hồ sơ cũ vẫn đọc được.

- **Giữ như cung:** công cơ bản, cấp yêu cầu, ngũ hành, 10% công mỗi cấp cường hóa, các mốc +4, +8, +10, +12, +14 và nội lực.
- **Dòng % công so với cung:** Kiếm ×1,2, Rìu ×0,8, Gậy ×0,5. Gậy cộng nội công.
- **Đánh trúng:** Kiếm cộng thêm 20–200 theo ải vì điểm gốc của Hiệp sĩ thấp. Gậy không có dòng này vì phép không trượt.
- **Hệ số bốn nhát** trên prefab vũ khí: Kiếm 1,25 / 1,25 / 1,55 / 1,8. Rìu 1,35 / 1,35 / 1,2 / 1,9. Gậy 0,45 / 0,45 / 0,45 / 0,9.
- **Rơi đồ:** bảng thưởng vẫn ghi cây cung. `ArmoryManager.ForEquippedHero` đổi sang vũ khí cùng bộ của hero đang dùng khi mở rương boss, thưởng Tháp và khi xem trước ở bảng Thưởng boss. Bộ trang bị tính vũ khí của mọi hero, kể cả bộ 10/10.
- `Tools → MrX Studio → UI → Verify Bag Stats and Upgrades` báo lỗi khi một bộ thiếu vũ khí cho hero nào đó.

Thứ tự sức đánh một mục tiêu do người dùng chốt: **Cung thủ > Hộ pháp > Hiệp sĩ > Pháp sư**.

Đo trong trận với đồ Rare ải 10 +4, nội lực dư, không thẻ kỹ năng, không cây kỹ năng, so với Cung thủ:

| | Hộ pháp | Hiệp sĩ | Pháp sư |
| --- | ---: | ---: | ---: |
| Một mục tiêu, chưa tính né và chí mạng | 85% | 70% | 42% |
| Một boss ải 10, đã tính né 31% và chí mạng | 85% | 69% | 70% |
| 5 quái đứng gần, đã tính né 23% và chí mạng | 396% | 346% | 287% |

Đòn vật lý bị boss né 22–31% tùy ải, còn phép luôn trúng, nên số "chưa tính né" của Pháp sư phải thấp hơn hẳn. Ở ải 1–9, boss né ít hơn nên Pháp sư còn khoảng 62–67%, dưới Hiệp sĩ. Riêng ải 10 hai hero ngang nhau. Mức cầu lửa 0,65, Thiên lôi 400% và Thiên thạch 800% trước đó cho Pháp sư ngang Cung thủ khi đánh boss, người dùng đã duyệt giảm ngày 31/12/2026. Hai dòng cuối ghép số đo với tỉ lệ né và chí mạng tính theo công thức. Khi đo sức đánh, phải gỡ thẻ ngẫu nhiên nhận lúc vào trận và cố định hệ của quái, nếu không hai lượt có thể lệch tới gấp ba.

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
| Tầm đánh | 40 | 30 | 5,5 | 4,5 |
| Hệ số sát thương nhận (`DamageReduction`) | 1 | 1 | 0,8 | 0,9 |
| Điểm đánh trúng gốc | 332 | không dùng | 216 | 332 |
| Phòng thủ gốc | 166 | 50 | 108 | 166 |

Máu, công, đánh trúng và phòng thủ theo tiềm năng lấy từ `PcCharacterBaseStats.GetGameplayBase`. Hai dòng "cần có từ trang bị riêng" là mục tiêu khi làm bộ đồ cho từng hero.

## Kỹ năng

| Hero | Kỹ năng | Hồi chiêu | Nội lực | Tác dụng |
| --- | --- | ---: | ---: | --- |
| Pháp sư | Đánh thường: Lửa giáng | – | – | 45% sức công, trúng ngay, lan 1,5 m. Đòn thứ 4 gấp đôi |
| | Thiên lôi | 8 giây | 70 | Sét đánh 6 quái gần nhất, mỗi tia 268% |
| | Thiên thạch | 16 giây | 100 | Nổ bán kính 3,5 m, 536%, thêm 35% chí mạng |
| Hiệp sĩ | Đánh thường: 4 nhát | – | – | 90%, 90%, 110%, 130%. Mỗi nhát phóng đao khí bay 6 m, xuyên quái. Nhát cuối xoáy quanh người |
| | Lao kiếm | 6 giây | 50 | Lao 7 m, mọi quái cách đường lao 2 m nhận 350% |
| | Khiên hộ thể | 14 giây | 100 | Chặn mọi đòn 4 giây, rồi đập khiên 300% và choáng 1,5 giây |
| Hộ pháp | Đánh thường: 4 nhát | – | – | 150%, 150%, 135% kèm hất, 210% bổ đất. Mỗi nhát phóng lưỡi rìu bay 5 m, xuyên quái. Nhát thứ 4 trúng quái hồi 1% máu |
| | Tiếng hét | 14 giây | 100 | Hất văng và choáng quái thường 1 giây, 250%. Tăng 30% công, 30% tốc đánh, 20% thủ trong 8 giây |
| | Hồi phục | 20 giây | 100 | Hồi 15% máu tối đa |

Kỹ năng thứ nhất dùng nút của Cuồng Nộ, kỹ năng thứ hai dùng nút của Mưa Tên. Từ ngày 01/01/2027, kỹ năng thứ hai (Thiên thạch, Khiên hộ thể, Hồi phục) chỉ mở cùng bảng Nâng cấp kỹ năng và không tốn điểm. Các số đo sức mạnh trong tài liệu này tính với đủ hai kỹ năng. Lướt giữ nguyên cho mọi hero.

### Lưỡi đao của hai hero cận chiến (31/12/2026)

- Mỗi nhát phóng một lưỡi đao về hướng nhìn. Lưỡi đao xuyên quái, dừng ở tường và trúng mỗi quái một lần. Nhát 4 đánh quanh người 3,2 m rồi phóng lưỡi đao lớn hơn 1,3 lần, quái đã trúng vòng xoáy không bị trúng thêm.
- Tầm bay bằng `Tầm đánh` của hero cộng 0,5 m. Sửa một số ở HeroData là đủ. Bề rộng, tốc độ và bóng mờ nằm ở `Knight Blade`, `Guardian Blade` và `Knight Dash Blade` trong `Prefabs/Projectiles/Heroes`.
- So với cách chém tại chỗ trước đó, đo trong trận thử ải 10, cùng sức công:

| | Một boss | 7 quái vây quanh |
| --- | ---: | ---: |
| Hiệp sĩ | +2% | −2% |
| Hộ pháp | +5% | +15% |

Mỗi số boss đo một lượt 36 giây, mỗi số đông quái đo xen kẽ 4 cặp lượt 24 giây. Quái và đòn trượt là ngẫu nhiên nên chênh lệch dưới 5% coi như không đổi.

### Thẻ mũi tên bản riêng (31/12/2026)

| Thẻ của Cung thủ | Pháp sư | Hiệp sĩ, Hộ pháp |
| --- | --- | --- |
| Bắn thêm đạn thẳng | Thêm cầu lửa: rơi xuống quái gần mục tiêu, không có thì rơi vào chính mục tiêu | Thêm lưỡi đao: bay song song |
| Bắn về sau | Lửa hộ thân: rơi xuống quái gần người nhất | Đao sau lưng |
| Bắn chéo | Lửa hai bên: rơi xuống quái bên trái và bên phải | Đao chéo: hai lưỡi 45° |
| Đạn nảy | Cầu lửa nảy: nảy sang quái chưa trúng trong 6 m | Đao nảy |
| Đạn tách | Tàn lửa: văng 5 tàn lửa quanh điểm nổ | Đao phân tán: văng 5 lưỡi nhỏ từ quái trúng đầu tiên |
| Bắn liên tiếp | Lửa liên hoàn | Đao liên hoàn |

Vẫn khóa với cả ba: nảy tường, xuyên quái, vũ khí bay, xuyên vật cản, tự ngắm. Hiệp sĩ và Hộ pháp khóa thêm Cận chiến và Bắn tỉa.

Hệ số cân bằng trên prefab vũ khí, nhân thêm vào số ghi trong dữ liệu thẻ:

| | Ra sau và chéo (`sidePower`) | Nảy (`bouncePower`) | Mảnh văng (`shardPower`) |
| --- | ---: | ---: | ---: |
| Pháp sư | 0,4 | 0,7 | 0,8 |
| Hiệp sĩ, Hộ pháp | 0,7 | 1 | 1 |

Tổng sát thương tăng bao nhiêu lần, đo bốn nhát liền với quái đứng yên, tắt chí mạng, đã tính tốc đánh giảm:

| | Cung thủ | Pháp sư | Hiệp sĩ | Hộ pháp |
| --- | ---: | ---: | ---: | ---: |
| Thêm phía trước cấp 1, một quái | 1,60 | 1,60 | 1,60 | 1,46 |
| Bắn nhiều lượt, một quái | 1,28 | 1,28 | 1,28 | 1,20 |
| Đủ sáu thẻ cấp cao nhất, một quái | 2,69 | 2,69 | 2,69 | 2,43 |
| Đủ sáu thẻ cấp cao nhất, 5 quái | 3,05 | 2,19 | 2,77 | 2,92 |

Hệ ngũ hành của vũ khí đổi theo từng lượt nên số với 5 quái chênh nhau khoảng 10% giữa các lần đo.

Các thẻ dùng chung khác chỉ đổi chữ và hình, cách hoạt động giữ nguyên. Hình nằm trong `Sprites/UI/Abilities`: `ui_ab_mage_*` cho Pháp sư, `ui_ab_knight_quick` và `ui_ab_guardian_quick` cho Đao nhanh, `ui_ab_blade_*` là bốn thẻ hệ dùng chung của Hiệp sĩ và Hộ pháp.

- **Bắn nhanh** (Pháp sư: Niệm nhanh, Hiệp sĩ và Hộ pháp: Đao nhanh): tăng tốc đánh, giảm sức công. Cỡ đạn và góc tản chỉ có tác dụng với cung, nên ba hero này không chịu hai cái giá đó.
- **Bốn thẻ tăng hệ:** chỉ tăng sát thương hệ. Phần tăng tốc độ đạn chỉ có tác dụng với cung.
- **Bắn tỉa** (Pháp sư: Lửa tầm xa): sát thương tăng theo khoảng cách từ Pháp sư tới quái.

### Nội lực

Từ ngày 31/12/2026, kỹ năng tốn nhiều nội lực hơn và tốn thêm theo từng cấp trong cây kỹ năng. Trang bị giữ nguyên.

**Mức tốn = mức gốc + 4 × số cấp trong cây có tác dụng lên kỹ năng đó.** Hai số này là `Nội lực mỗi lần` và `Nội lực thêm mỗi cấp` trên asset kỹ năng, riêng Mưa Tên nằm trong Skill Tree Database.

| Hero | Kỹ năng | Trước đây | Chưa nâng | Nâng hết | Số cấp tính thêm |
| --- | --- | ---: | ---: | ---: | ---: |
| Cung thủ | Cuồng Nộ | 70 | 100 | 140 | 10 |
| | Mưa Tên | 100 | 150 | 254 | 26 |
| Pháp sư | Thiên lôi | 35 | 70 | 126 | 14 |
| | Thiên thạch | 65 | 100 | 176 | 19 |
| Hiệp sĩ | Lao kiếm | 25 | 50 | 94 | 11 |
| | Khiên hộ thể | 60 | 100 | 188 | 22 |
| Hộ pháp | Tiếng hét | 60 | 100 | 184 | 21 |
| | Hồi phục | 80 | 100 | 168 | 17 |

Mức gốc của kỹ năng có từ đầu không vượt quá 100, vì nội lực gốc của hero ngoại công chỉ có 100.

Nội lực gốc hồi 2,5 mỗi giây (`manaRecoveryPerSecond` trong `Player Behavior.prefab`). Phần còn lại đến từ nhẫn, dây chuyền, phù và bội. Trang bị +4 cộng thêm tổng 12 mỗi giây. Ô Tập trung nâng hết nhân 1,24.

| | Cần mỗi giây, chưa nâng | Cần mỗi giây, nâng hết |
| --- | ---: | ---: |
| Cung thủ | 10,0 (chỉ Cuồng Nộ) | 28,8 |
| Pháp sư | 15,0 | 28,5 |
| Hiệp sĩ | 15,5 | 31,7 |
| Hộ pháp | 12,1 | 23,7 |

Lượng hồi khi học hết cây: hồ sơ cấp 100 chưa có đồ +4 là 10,8 mỗi giây, đủ bộ ải 6 +4 khoảng 28, đủ bộ ải 10 +4 khoảng 35. Trong trận thử ngày 31/12/2026, Pháp sư cấp 100 nâng hết cây dùng nút Tự động cạn 1.288 nội lực sau 53 giây.

Khi nội lực đã cạn, nâng cây làm tổng sát thương lên một mục tiêu giảm, vì mỗi lần dùng đắt hơn. Phép tính trên giấy cho trận 3 phút với đồ của hồ sơ trên, so với chưa nâng: Pháp sư −15%, Hiệp sĩ −5%, Cung thủ −4%, Hộ pháp +4%. Trong phút đầu hoặc khi đủ đồ ải 6 +4, cây vẫn có lợi. Muốn giảm tác động này thì hạ `Nội lực thêm mỗi cấp`.

Khi làm trang bị riêng, bốn món trên của mỗi hero phải giữ dòng hồi nội lực ở mức tương đương. Thiếu dòng này thì hero mất phần lớn sát thương kỹ năng.

### So sát thương lên một mục tiêu

| | Chỉ đánh thường | Gồm kỹ năng | So với Cung thủ |
| --- | ---: | ---: | ---: |
| Cung thủ có Cuồng Nộ | 1.548 | 2.947 | 100% |
| Pháp sư | 1.590 | 2.641 | 90%, hơn hẳn khi quái đông |
| Hiệp sĩ | 1.333 | 1.929 | 65% |
| Hộ pháp | 1.223 | 1.773 | 60%, đã tính Tiếng hét |

Đây là phép tính trên giấy theo hệ số đòn ban đầu, khi đủ nội lực để dùng liên tục (hồi từ 15,5 mỗi giây): kỹ năng dùng ngay khi hồi xong, chí mạng nhân 1,75, chưa trừ phòng thủ, chưa tính đòn trượt, thẻ kỹ năng và cây kỹ năng. Cuồng Nộ bắn 5 phát mỗi giây trong 5 giây, hồi chiêu 10 giây. Cung thủ chưa tính Mưa Tên.

Khi chưa đủ nội lực, phần kỹ năng giảm theo tỉ lệ dùng được. Các tỉ lệ so với Cung thủ lúc đó chưa tính lại sau khi đổi mức tốn.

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

1. Vũ khí đã có riêng cho từng hero. Làm chín vị trí còn lại theo mục tiêu ở bảng chỉ số, rồi đo lại ở ba mốc 3-3, 6-3, 9-3. Hiện chín vị trí còn lại dùng chung đồ của Cung thủ.
2. Đã xong ngày 31/12/2026: mỗi hero có cây kỹ năng riêng, xem [Skill Tree](Skill%20Tree.md).
3. Cách mở khóa đã chốt là 10 thẻ mỗi hero. Còn thiếu nguồn thẻ cho hero khóa, người dùng tự thiết kế. Trước khi phát hành phải có nguồn hoặc đặt `unlockCards` về 0.

Sáu thẻ mũi tên đã có bản riêng cho ba hero này, xem mục **Thẻ mũi tên bản riêng**. Các thẻ còn lại chỉ có nghĩa với mũi tên vẫn bị loại khỏi lượt chọn (`blockedAbilities`). Kỹ năng Glacial Orb cũ của Pháp sư không còn dùng.
