using UnityEngine;

namespace MrX.Enemy
{
	public enum EnemyType
	{
		[InspectorName("Cauldron · Vạc phép")] Cauldron = 0,
		[InspectorName("Jelly · Quái thạch")] Jelly = 1,
		[InspectorName("Plant · Cây ăn thịt")] Plant = 2,
		[InspectorName("Wasp · Ong bắp cày")] Wasp = 3,
		[InspectorName("Eye · Con mắt")] Eye = 4,
		[InspectorName("Slime · Slime")] Slime = 5,
		[InspectorName("SmallSlime · Slime nhỏ")] SmallSlime = 6,
		[InspectorName("TinySlime · Slime tí hon")] TinySlime = 7,
		[InspectorName("Bomb · Bom")] Bomb = 8,
		[InspectorName("Pumpkin · Bí ngô")] Pumpkin = 9,
		[InspectorName("Bat · Dơi")] Bat = 10,
		[InspectorName("Hand · Bàn tay")] Hand = 11,
		[InspectorName("Mole · Chuột chũi")] Mole = 12,
		[InspectorName("Trap · Bẫy")] Trap = 13,
		[InspectorName("Candle · Nến")] Candle = 14,
        [InspectorName("Spike · Gai nhọn")] Spike = 15,
        [InspectorName("SkeletonMinion · Lính xương")] SkeletonMinion = 16,
        [InspectorName("SpriteDuelist · Đấu sĩ 2.5D (thử nghiệm)")] SpriteDuelist = 17,
        [InspectorName("MageSoulLantern · Đèn hồn pháp sư")] MageSoulLantern = 18,
        [InspectorName("QueenWasp · Boss Ong Chúa")] QueenWasp = 100,
		[InspectorName("Cactus · Boss Xương Rồng Khổng Lồ")] Cactus = 101,
		[InspectorName("Totem · Boss Vật Tổ Nguyền Rủa")] Totem = 102,
		[InspectorName("IceSlime · Boss Slime Băng")] IceSlime = 103,
		[InspectorName("Mask · Boss Mặt Nạ Bí Ẩn")] Mask = 104,
		[InspectorName("Golem · Boss Golem Cổ Đại")] Golem = 105,
        [InspectorName("SkeletonWarrior · Boss Chiến Binh Xương")] SkeletonWarrior = 106,
        [InspectorName("SkeletonRogue · Boss Sát Thủ Xương")] SkeletonRogue = 107,
        [InspectorName("SkeletonMage · Boss Pháp Sư Xương")] SkeletonMage = 108,
        [InspectorName("SphinxGuardian · Boss Nhân Sư (thử nghiệm)")] SphinxGuardian = 109,
        [InspectorName("SkeletonMinionCaptain · Boss Đội Trưởng Lính Xương")] SkeletonMinionCaptain = 110,
	}
}
