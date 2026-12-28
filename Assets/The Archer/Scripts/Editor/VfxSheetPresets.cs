namespace MrX.EditorTools
{
    internal static class VfxSheetPresets
    {
        // The source sheets use different cell counts even when their texture dimensions match.
        internal static bool TryGet(string textureName, out int columns, out int rows)
        {
            (columns, rows) = textureName switch
            {
                "FX_Bullet_JianQi_Blue" or
                    "FX_Bullet_JianQi_Golden" => (1, 2),

                "FX_Bullet_DaoBo" or
                    "FX_Bullet_FaLao" or
                    "FX_Bullet_GeBuLin" or
                    "FX_Bullet_GuLong" or
                    "FX_Bullet_HuoQiu" or
                    "FX_Bullet_JianQi_Red" or
                    "FX_Bullet_MoHu" or
                    "FX_Bullet_WangLingFaShi" or
                    "FX_Bullet_WangLingFaShi_Skill" or
                    "FX_Bullet_XiXueGui" or
                    "FX_Hit_Dao_001" or
                    "FX_Hit_HaiShe" or
                    "FX_Hit_LangRen_002" or
                    "FX_Hit_RongYanJuRen_001" or
                    "FX_Hit_ShiLaiMu" or
                    "FX_Hit_ShiTouRen" or
                    "FX_Hit_WangLingFaShi" or
                    "FX_Hit_XiXueGui" or
                    "FX_NiRen_Bullet" or
                    "FX_ShengDanLu" => (2, 2),

                "FX_Bullet_LvLong" or
                    "FX_Bullet_MoHu_LevelRed" or
                    "FX_Bullet_NvWu" => (2, 3),

                "FX_Aoe_DuoTianShi_Red_DiLie" or
                    "FX_MoJian_DiLie" or
                    "FX_ShuiLang" => (2, 4),

                "FX_Hit_AiJiYanHou" or
                    "FX_Hit_AnYingChangQiang_TuoWei" or
                    "FX_Hit_Bing" or
                    "FX_Hit_ChuanShuoQiShi" or
                    "FX_Hit_DiYuQuan" or
                    "FX_Hit_GeBuLin" or
                    "FX_Hit_HuoQiangShou_001" or
                    "FX_Hit_JianXiQiShi" or
                    "FX_Hit_LangRen_001" or
                    "FX_Hit_MoQiang_TuoWei" or
                    "FX_Hit_RenLeiSheShou" or
                    "FX_Hit_ShengGuang_BeiJi" or
                    "FX_NiRen_Hit" => (3, 2),

                "FX_Aoe_DuoTianShi_BaoZha" or
                    "FX_Aoe_DuoTianShi_Hit" or
                    "FX_Aoe_DuoTianShi_Red_BaoZha" or
                    "FX_Aoe_LiuHuangHuo_BaoZha" or
                    "FX_Buff_BaoJi_001" or
                    "FX_Buff_JiaGong_001" or
                    "FX_Buff_LiuLianDun" or
                    "FX_Bullet_MeiMo_01" or
                    "FX_Hit_AiKuGui" or
                    "FX_Hit_BaBa" or
                    "FX_Hit_BianFu" or
                    "FX_Hit_CaiGu" or
                    "FX_Hit_ChiHou" or
                    "FX_Hit_ChuanShuoYouXia" or
                    "FX_Hit_DaE" or
                    "FX_Hit_DaE_JinBi" or
                    "FX_Hit_FengXingZhe_001" or
                    "FX_Hit_FengXingZhe_002" or
                    "FX_Hit_JianShi" or
                    "FX_Hit_LeiBao" or
                    "FX_Hit_LeiShenZhiMao" or
                    "FX_Hit_MeiMo_01" or
                    "FX_Hit_MoHu_LevelRed" or
                    "FX_Hit_NvFaShi" or
                    "FX_Hit_RongYanJuRen_002" or
                    "FX_Hit_ShenShengShiXiang_002" or
                    "FX_Hit_WangLingFaShi_Skill" or
                    "FX_Hit_XueRen" or
                    "FX_Hit_YanYaLong" or
                    "FX_Hit_YouLinGongZhu" or
                    "FX_Hit_YouLingWaWa" or
                    "FX_LeiBao_Golden" or
                    "FX_LiWeiTan_Huo_02" or
                    "FX_MiGong_ZhaDan" or
                    "FX_MoFaQiu_Blue_Die" or
                    "FX_MoFaQiu_Golden_Die" or
                    "FX_MoFaQiu_Red_Die" or
                    "FX_MoJian_Bo" => (3, 3),

                "FX_Hit_DuoTianShi_02" => (3, 4),

                "FX_Hit_DaTianGou" or
                    "FX_Hit_LangRen_003" or
                    "FX_Hit_ShanDianYun" or
                    "FX_LiWeiTan_Huo_01" or
                    "FX_ShanDian_001" or
                    "FX_ShanDian_002" or
                    "FX_ShanDian_002_Golden" => (4, 2),

                "FX_Buff_FanKuiJiaCheng" or
                    "FX_Buff_XuanYun" or
                    "FX_Hit_HuoQiangShou_002" or
                    "FX_Hit_MoGuChui" or
                    "FX_HuoJian_Hit" or
                    "FX_ZhaDan_Hit" => (4, 3),

                "FX_BianShen" or
                    "FX_Buff_BingDongSui" or
                    "FX_Buff_JiaXue_Once" or
                    "FX_Hit_AnYingChangQiang_DiMian" or
                    "FX_Hit_BingCi" or
                    "FX_Hit_BingFengBao" or
                    "FX_Hit_EMo" or
                    "FX_Hit_FaLao" or
                    "FX_Hit_GuangQiang_DiMian" or
                    "FX_Hit_GuLong" or
                    "FX_Hit_HuoQiu" or
                    "FX_Hit_LiuLianChui" or
                    "FX_Hit_MoQiang_DiMian" or
                    "FX_Hit_NvWu" or
                    "FX_MoFaQiu_Blue" or
                    "FX_MoFaQiu_Golden" or
                    "FX_MoFaQiu_Red" or
                    "FX_ShuiWen_003" or
                    "FX_ShuiWen_004" or
                    "FX_XuanWo" => (4, 4),

                "FX_Hit_SiWangQuanZhang_Dian" or
                    "FX_Hit_SiWangQuanZhang_DiMian" or
                    "FX_TianFa_Dian" or
                    "FX_TianFa_DiMian" => (5, 2),
                string name when name.StartsWith("AB01_", System.StringComparison.Ordinal) => (4, 4),
                string name when name.StartsWith("AB02_", System.StringComparison.Ordinal) => (3, 3),
                _ => (0, 0)
            };

            return columns != 0;
        }
    }
}
