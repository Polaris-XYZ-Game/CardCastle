using System.Collections.Generic;
using UnityEngine;

namespace CardCastle.Entity
{
    public static class GeneralItemCatalog
    {
        public static ItemDataSO CreateItemByID(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;

            List<ItemDataSO> items = CreateShopAndEventItems();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].itemID == itemID)
                {
                    return items[i];
                }
            }

            return null;
        }

        public static List<ItemDataSO> CreateShopAndEventItems()
        {
            List<ItemDataSO> items = new List<ItemDataSO>();

            items.Add(Item("royal_knight_certificate", "皇家骑士认证", "最大生命值+16，物理伤害+8，抵御+4", ItemRarity.Legendary, 90,
                Mods(Mod(PlayerStatType.MaxHealth, 16), Mod(PlayerStatType.PhysicalDamage, 8), Mod(PlayerStatType.Defense, 4))));
            items.Add(Item("royal_mage_certificate", "皇家法师认证", "元素伤害+10，闪避+5，移动速度+4", ItemRarity.Legendary, 90,
                Mods(Mod(PlayerStatType.ElementalDamage, 10), Mod(PlayerStatType.Evasion, 5), Mod(PlayerStatType.MoveSpeed, 4))));
            items.Add(Item("broken_crown", "破碎皇冠", "最大生命值+2", ItemRarity.Rare, 28, Mods(Mod(PlayerStatType.MaxHealth, 2)), null, true));
            items.Add(Item("light_armor", "轻甲", "最大生命值+3，抵御+1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.MaxHealth, 3), Mod(PlayerStatType.Defense, 1))));
            items.Add(Item("heavy_armor", "重甲", "最大生命值+5，抵御+3，移动速度-2", ItemRarity.Common, 16,
                Mods(Mod(PlayerStatType.MaxHealth, 5), Mod(PlayerStatType.Defense, 3), Mod(PlayerStatType.MoveSpeed, -2))));
            items.Add(Item("helmet", "头盔", "最大生命值+3，抵御+1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.MaxHealth, 3), Mod(PlayerStatType.Defense, 1))));
            items.Add(Item("four_leaf_clover", "四叶草", "幸运+8，伤害加成-5", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.Luck, 8), Mod(PlayerStatType.DamageBonus, -5))));
            items.Add(Item("screaming_chicken", "尖叫鸡", "经验获取+10%，元素伤害-1", ItemRarity.Rare, 29,
                Mods(Mod(PlayerStatType.ExperienceGain, 10), Mod(PlayerStatType.ElementalDamage, -1))));
            items.Add(Item("magic_conch", "神奇海螺", "幸运+8，流转+2", ItemRarity.Rare, 32,
                Mods(Mod(PlayerStatType.Luck, 8), Mod(PlayerStatType.FlowRate, 2))));
            items.Add(Item("sword_in_stone", "石中剑", "物理伤害+2，伤害加成+6", ItemRarity.Common, 15,
                Mods(Mod(PlayerStatType.PhysicalDamage, 2), Mod(PlayerStatType.DamageBonus, 6))));
            items.Add(Item("forbidden_grimoire", "禁忌魔典", "元素伤害+8，物理伤害-3；所有卡牌伤害+10%", ItemRarity.Legendary, 88,
                Mods(Mod(PlayerStatType.ElementalDamage, 8), Mod(PlayerStatType.PhysicalDamage, -3)),
                Effects(CardDamageMultiplier(0.1f)), true));
            items.Add(Item("wizard_hat", "巫师帽", "元素伤害+4，物理伤害-1", ItemRarity.Common, 15,
                Mods(Mod(PlayerStatType.ElementalDamage, 4), Mod(PlayerStatType.PhysicalDamage, -1))));
            items.Add(Item("emblem", "纹章", "物理伤害+3，元素伤害+3，闪避-2，抵御-2", ItemRarity.Common, 15,
                Mods(Mod(PlayerStatType.PhysicalDamage, 3), Mod(PlayerStatType.ElementalDamage, 3), Mod(PlayerStatType.Evasion, -2), Mod(PlayerStatType.Defense, -2))));
            items.Add(Item("banner", "旗帜", "敌人血量+5，移动速度+4，伤害加成+15", ItemRarity.Epic, 52,
                Mods(Mod(PlayerStatType.EnemyHealth, 5), Mod(PlayerStatType.MoveSpeed, 4), Mod(PlayerStatType.DamageBonus, 15))));
            items.Add(Item("bait", "诱饵", "敌人数量+4，最大生命值+1", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.EnemyCount, 4), Mod(PlayerStatType.MaxHealth, 1))));
            items.Add(Item("chameleon", "变色龙", "闪避+5，抵御-2；静止不动时闪避+10", ItemRarity.Epic, 48,
                Mods(Mod(PlayerStatType.Evasion, 5), Mod(PlayerStatType.Defense, -2)),
                Effects(StationaryTemporary(Mod(PlayerStatType.Evasion, 10)))));
            items.Add(Item("cloak", "披风", "闪避+2，闪避上限+5", ItemRarity.Epic, 48,
                Mods(Mod(PlayerStatType.Evasion, 2)), Effects(EvasionCapBonus(5f)), false, 2));
            items.Add(Item("fresh_meat", "新鲜的肉", "最大生命值+3，生命回复+1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.MaxHealth, 3), Mod(PlayerStatType.HealthRegen, 1))));
            items.Add(Item("milk", "鲜奶", "生命回复+4，流转-1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.HealthRegen, 4), Mod(PlayerStatType.FlowRate, -1))));
            items.Add(Item("catalyst", "催化剂", "等级提升时随机获得最大生命值+2/抵御+1/物理伤害+1/元素伤害+1", ItemRarity.Epic, 54, null,
                Effects(LevelUpRandom("催化剂成长", Mod(PlayerStatType.MaxHealth, 2), Mod(PlayerStatType.Defense, 1), Mod(PlayerStatType.PhysicalDamage, 1), Mod(PlayerStatType.ElementalDamage, 1))), true));
            items.Add(Item("staff", "法杖", "元素伤害+2，最大生命值-1", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.ElementalDamage, 2), Mod(PlayerStatType.MaxHealth, -1))));
            items.Add(Item("sprite", "精灵", "下一次刷新不会出现白色品质的物品，每次触发后休息5次刷新", ItemRarity.Rare, 34, null,
                Effects(NoCommonRefresh(5)), true));
            items.Add(Item("mirror", "镜子", "下一个购买的物品额外获得一个，不超过数量限制，触发后失效", ItemRarity.Rare, 32, null,
                Effects(NextPurchaseDuplicate())));
            items.Add(Item("rotten_wood", "朽木", "流转+4，物理伤害-1，元素伤害-1，幸运-1", ItemRarity.Common, 15,
                Mods(Mod(PlayerStatType.FlowRate, 4), Mod(PlayerStatType.PhysicalDamage, -1), Mod(PlayerStatType.ElementalDamage, -1), Mod(PlayerStatType.Luck, -1)), null, false, 2));
            items.Add(Item("glasses", "眼镜", "拾取范围+10，移动速度-2", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.PickupRange, 10), Mod(PlayerStatType.MoveSpeed, -2))));
            items.Add(Item("silk", "丝绸", "移动速度+2，闪避+2", ItemRarity.Rare, 29,
                Mods(Mod(PlayerStatType.MoveSpeed, 2), Mod(PlayerStatType.Evasion, 2))));
            items.Add(Item("lantern", "灯笼", "元素伤害+2；每次洗牌时吸收场上所有掉落物", ItemRarity.Epic, 46,
                Mods(Mod(PlayerStatType.ElementalDamage, 2)), Effects(CollectPickupsOnShuffle()), true));
            items.Add(Item("fuel", "燃料", "经验获取+6，幸运-2", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.ExperienceGain, 6), Mod(PlayerStatType.Luck, -2))));
            items.Add(Item("ink", "墨水", "每次触发洗牌，立即打出当前卡槽里的牌", ItemRarity.Epic, 50, null,
                Effects(FireWaitingCardsOnShuffle()), true));
            items.Add(Item("stimulant", "亢奋剂", "物理伤害+7，最大生命值-5，闪避-2", ItemRarity.Rare, 33,
                Mods(Mod(PlayerStatType.PhysicalDamage, 7), Mod(PlayerStatType.MaxHealth, -5), Mod(PlayerStatType.Evasion, -2))));
            items.Add(Item("backpack", "背包", "移动速度+2；每次获得卡牌时最大生命值+2", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.MoveSpeed, 2)), Effects(CardAddedPermanent(Mod(PlayerStatType.MaxHealth, 2)))));
            items.Add(Item("puppet", "木偶", "拾取范围+10，经验获取+5，流转-2", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.PickupRange, 10), Mod(PlayerStatType.ExperienceGain, 5), Mod(PlayerStatType.FlowRate, -2))));
            items.Add(Item("hot_water", "热水", "元素伤害+2，伤害加成+4，抵御-2", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.ElementalDamage, 2), Mod(PlayerStatType.DamageBonus, 4), Mod(PlayerStatType.Defense, -2))));
            items.Add(Item("shovel", "铲子", "物理伤害+4，流转-2", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.PhysicalDamage, 4), Mod(PlayerStatType.FlowRate, -2))));
            items.Add(Item("ice_cube", "冰块", "元素伤害+3，闪避-2", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.ElementalDamage, 3), Mod(PlayerStatType.Evasion, -2))));
            items.Add(Item("fruit_basket", "果篮", "水果的回复量+1", ItemRarity.Common, 13, Mods(Mod(PlayerStatType.FruitRecovery, 1))));
            items.Add(Item("coupon", "优惠券", "道具优惠+5", ItemRarity.Common, 13, Mods(Mod(PlayerStatType.ItemPrice, 5)), null, false, 5));
            items.Add(Item("magic_hat", "魔术帽", "商店免费刷新次数+1", ItemRarity.Rare, 31, null, Effects(FreeRefresh(1))));
            items.Add(Item("strange_eye", "奇怪的眼睛", "流转+4，拾取范围+20，最大生命值-3", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.FlowRate, 4), Mod(PlayerStatType.PickupRange, 20), Mod(PlayerStatType.MaxHealth, -3))));
            items.Add(Item("salted_fish", "咸鱼", "敌人血量-5；每永久持有5流转，幸运-2", ItemRarity.Rare, 31,
                Mods(Mod(PlayerStatType.EnemyHealth, -5)), Effects(PermanentHeld(PlayerStatType.FlowRate, 5, PlayerStatType.Luck, -2))));
            items.Add(Item("vine", "藤蔓", "移动速度-3，敌人速度-5", ItemRarity.Rare, 29,
                Mods(Mod(PlayerStatType.MoveSpeed, -3), Mod(PlayerStatType.EnemySpeed, -5)), null, false, 4));
            items.Add(Item("boots", "靴子", "移动速度+3", ItemRarity.Common, 13, Mods(Mod(PlayerStatType.MoveSpeed, 3))));
            items.Add(Item("headband", "头巾", "移动速度+2，流转+1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.MoveSpeed, 2), Mod(PlayerStatType.FlowRate, 1))));
            items.Add(Item("bone", "骨头", "物理伤害+4，幸运-5", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.PhysicalDamage, 4), Mod(PlayerStatType.Luck, -5))));
            items.Add(Item("old_mouse", "老鼠", "刷新优惠+10，进入战斗时失去所有金币", ItemRarity.Epic, 48,
                Mods(Mod(PlayerStatType.RefreshPrice, 10)), Effects(LoseAllCoinsOnBattleStart()), true));
            items.Add(Item("codex", "法典", "元素伤害+8，物理伤害-4，流转+2", ItemRarity.Rare, 34,
                Mods(Mod(PlayerStatType.ElementalDamage, 8), Mod(PlayerStatType.PhysicalDamage, -4), Mod(PlayerStatType.FlowRate, 2))));
            items.Add(Item("parchment", "羊皮卷", "最大生命值+2", ItemRarity.Common, 12, Mods(Mod(PlayerStatType.MaxHealth, 2))));
            items.Add(Item("candy", "糖果", "水果回复-1；水果掉落时5%概率变成糖果，拾取糖果最大生命值+1", ItemRarity.Rare, 27,
                Mods(Mod(PlayerStatType.FruitRecovery, -1)), Effects(CandyFruitDrop(0.05f, 1))));
            items.Add(Item("feather", "羽毛", "幸运+5，移动速度+2", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.Luck, 5), Mod(PlayerStatType.MoveSpeed, 2))));
            items.Add(Item("steel_pen", "钢笔", "物理伤害+3，拾取范围-10", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.PhysicalDamage, 3), Mod(PlayerStatType.PickupRange, -10))));
            items.Add(Item("perfume", "香水", "元素伤害+4，抵御-1", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.ElementalDamage, 4), Mod(PlayerStatType.Defense, -1))));
            items.Add(Item("scalpel", "手术刀", "物理伤害+3，每次击杀敌人10%概率回复5点生命", ItemRarity.Epic, 50,
                Mods(Mod(PlayerStatType.PhysicalDamage, 3)), Effects(KillHeal(0.1f, 5))));
            items.Add(Item("medkit", "医疗箱", "生命回复+15，最大生命值+10", ItemRarity.Legendary, 86,
                Mods(Mod(PlayerStatType.HealthRegen, 15), Mod(PlayerStatType.MaxHealth, 10))));
            items.Add(Item("rose", "玫瑰花", "幸运+5，最大生命值-2", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.Luck, 5), Mod(PlayerStatType.MaxHealth, -2))));
            items.Add(Item("sponge", "海绵", "幸运+3，生命回复+1；每拥有一个海星，最大生命值+1", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.Luck, 3), Mod(PlayerStatType.HealthRegen, 1)), Effects(CountBonus("starfish", PlayerStatType.MaxHealth, 1)), false, 5));
            items.Add(Item("starfish", "海星", "抵御+1，闪避+1；每拥有一个海绵，经验获取+3", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.Defense, 1), Mod(PlayerStatType.Evasion, 1)), Effects(CountBonus("sponge", PlayerStatType.ExperienceGain, 3)), false, 5));
            items.Add(Item("octopus", "章鱼", "闪避+10，移动速度+6；每拥有一个海绵或海星，伤害加成-2", ItemRarity.Rare, 34,
                Mods(Mod(PlayerStatType.Evasion, 10), Mod(PlayerStatType.MoveSpeed, 6)),
                Effects(CountBonus("sponge", PlayerStatType.DamageBonus, -2), CountBonus("starfish", PlayerStatType.DamageBonus, -2)), false, 2));
            items.Add(Item("idol", "神像", "每次在商店购买道具后，10%概率获得道具价格30%的金币", ItemRarity.Rare, 32, null,
                Effects(ShopPurchaseCoin(0.1f, 0.3f))));
            items.Add(Item("ruby", "红宝石", "每次打出卡牌时5%概率获得10金币", ItemRarity.Rare, 31, null,
                Effects(CardCoin(0.05f, 10)), false, 4));
            items.Add(Item("cross", "十字架", "对头目伤害+15，物理伤害+2，元素伤害+2，生命回复-4", ItemRarity.Epic, 52,
                Mods(Mod(PlayerStatType.BossDamageBonus, 15), Mod(PlayerStatType.PhysicalDamage, 2), Mod(PlayerStatType.ElementalDamage, 2), Mod(PlayerStatType.HealthRegen, -4))));
            items.Add(Item("mask", "面具", "流转+1，最大生命值+2", ItemRarity.Common, 13,
                Mods(Mod(PlayerStatType.FlowRate, 1), Mod(PlayerStatType.MaxHealth, 2))));
            items.Add(Item("pearl", "珍珠", "幸运+4；每永久持有10幸运，伤害加成+1", ItemRarity.Rare, 31,
                Mods(Mod(PlayerStatType.Luck, 4)), Effects(PermanentHeld(PlayerStatType.Luck, 10, PlayerStatType.DamageBonus, 1))));
            items.Add(Item("koi", "锦鲤", "幸运+20，每次战斗结束幸运+5", ItemRarity.Legendary, 92,
                Mods(Mod(PlayerStatType.Luck, 20)), Effects(WaveEndPermanent(Mod(PlayerStatType.Luck, 5)))));
            items.Add(Item("seed", "种子", "生命回复+2，战斗中每过5秒生命回复+1，战斗结束移除临时增长", ItemRarity.Rare, 31,
                Mods(Mod(PlayerStatType.HealthRegen, 2)), Effects(WaveTimed(Mod(PlayerStatType.HealthRegen, 1), 5f))));
            items.Add(Item("scroll", "卷轴", "伤害加成+10，敌人伤害+5", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.DamageBonus, 10), Mod(PlayerStatType.EnemyDamage, 5))));
            items.Add(Item("hourglass", "沙漏", "战斗时间过半时，临时获得物理伤害+10、元素伤害+10", ItemRarity.Rare, 31, null,
                Effects(HalfTime(Mod(PlayerStatType.PhysicalDamage, 10), Mod(PlayerStatType.ElementalDamage, 10)))));
            items.Add(Item("beetle", "甲虫", "抵御+2，最大生命值+2", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.Defense, 2), Mod(PlayerStatType.MaxHealth, 2))));
            items.Add(Item("dice", "骰子", "每次商店刷新，50%获得最大生命值+1，否则幸运-1", ItemRarity.Rare, 30, null,
                Effects(ShopRefreshRandomStat(Mod(PlayerStatType.MaxHealth, 1), Mod(PlayerStatType.Luck, -1))), false, 3));
            items.Add(Item("peace_dove", "和平鸽", "伤害加成-12，敌人伤害-10", ItemRarity.Epic, 49,
                Mods(Mod(PlayerStatType.DamageBonus, -12), Mod(PlayerStatType.EnemyDamage, -10)), null, false, 2));

            items.Add(Item("furnace", "熔炉", "每次主动刷新50%概率获得铸造+1", ItemRarity.Epic, 52, null,
                Effects(ManualRefreshPermanentStat(0.5f, Mod(PlayerStatType.ExclusiveStat, 1))), true, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("wooden_hammer", "木锤", "铸造+4", ItemRarity.Common, 14,
                Mods(Mod(PlayerStatType.ExclusiveStat, 4)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("stone_hammer", "石锤", "铸造+8", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.ExclusiveStat, 8)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("iron_hammer", "铁锤", "铸造+12", ItemRarity.Epic, 50,
                Mods(Mod(PlayerStatType.ExclusiveStat, 12)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("golden_hammer", "金锤", "铸造+16", ItemRarity.Legendary, 88,
                Mods(Mod(PlayerStatType.ExclusiveStat, 16)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("iron_arm", "铁臂", "铸造+5，物理伤害+3，抵御+1", ItemRarity.Rare, 31,
                Mods(Mod(PlayerStatType.ExclusiveStat, 5), Mod(PlayerStatType.PhysicalDamage, 3), Mod(PlayerStatType.Defense, 1)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("iron_leg", "铁腿", "移动速度+3，抵御+1", ItemRarity.Rare, 30,
                Mods(Mod(PlayerStatType.MoveSpeed, 3), Mod(PlayerStatType.Defense, 1)), null, false, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("poison_agent", "淬毒剂", "所有卡牌额外造成10%元素伤害", ItemRarity.Epic, 52, null,
                Effects(CardScaling(CardFamily.None, 0f, 0.1f)), false, 3, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("xuan_iron", "玄铁", "所有“剑”系牌额外造成5%物理伤害", ItemRarity.Rare, 30, null,
                Effects(CardScaling(CardFamily.Sword, 0.05f, 0f)), false, 4, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("emergency_toolbox", "应急工具箱", "每场战斗中第一次兵器耗尽，立即补充30%铸造的兵器", ItemRarity.Rare, 32, null,
                Effects(WeaponDepletedRefill(0.3f)), true, 0, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("reinforced_arrowhead", "强化箭头", "所有“箭”系牌额外造成5%物理伤害", ItemRarity.Rare, 30, null,
                Effects(CardScaling(CardFamily.Arrow, 0.05f, 0f)), false, 4, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("golden_quiver", "黄金箭袋", "打出“箭”系牌时，10%概率获得1兵器", ItemRarity.Rare, 31, null,
                Effects(CardFamilyWeaponGain(CardFamily.Arrow, 0.1f, 1)), false, 3, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));
            items.Add(Item("golden_sword_case", "黄金剑匣", "打出“剑”系牌时，10%概率获得1兵器", ItemRarity.Rare, 31, null,
                Effects(CardFamilyWeaponGain(CardFamily.Sword, 0.1f, 1)), false, 3, ItemSourceType.Shop, CharacterMechanicType.ArmMaster));

            items.Add(Item("golden_crown", "华光金冠", "最大生命值+20，幸运+10；每次商店刷新时50%概率令一个道具半价", ItemRarity.Legendary, 0,
                Mods(Mod(PlayerStatType.MaxHealth, 20), Mod(PlayerStatType.Luck, 10)), Effects(HalfPrice(0.5f, 0.5f)), true, 0, ItemSourceType.Event));
            items.Add(Item("special_bait", "特制诱饵", "敌人数量+7，每拥有一个特制诱饵伤害加成+2", ItemRarity.Rare, 0,
                Mods(Mod(PlayerStatType.EnemyCount, 7)), Effects(CountBonus("special_bait", PlayerStatType.DamageBonus, 2)), false, 0, ItemSourceType.Event));
            items.Add(Item("crystal_ball", "水晶球", "以50%生命进入战斗，刷新优惠+10；每次进入战备阶段，锁定物品价格-10%", ItemRarity.Epic, 0,
                Mods(Mod(PlayerStatType.RefreshPrice, 10)), Effects(BattleStartHealth(0.5f), PrepLockedOfferDiscount(0.1f)), true, 0, ItemSourceType.Event));
            items.Add(Item("treasure_map", "藏宝图", "战斗开始10秒后生成奖励区域，连续停留10秒后获得金币", ItemRarity.Epic, 0, null,
                Effects(TreasureMapReward()), true, 0, ItemSourceType.Event));
            items.Add(Item("death_contract", "亡灵契约", "战斗中死亡会以40%最大生命值继续战斗，触发后失效", ItemRarity.Legendary, 0, null,
                Effects(DeathRevive(0.4f)), true, 0, ItemSourceType.Event));
            items.Add(Item("magic_ring", "魔戒", "最大生命值-10，可以在战备阶段删除诅咒卡", ItemRarity.Legendary, 0,
                Mods(Mod(PlayerStatType.MaxHealth, -10)), null, true, 0, ItemSourceType.Event));
            items.Add(Item("assembly_line", "流水线", "战斗中每4秒获得1兵器", ItemRarity.Rare, 0, null,
                Effects(WaveTimedWeaponGain(4f, 1)), true, 0, ItemSourceType.Event, CharacterMechanicType.ArmMaster));
            items.Add(Item("automation", "自动化", "战斗中每3秒获得1兵器", ItemRarity.Epic, 0, null,
                Effects(WaveTimedWeaponGain(3f, 1)), true, 0, ItemSourceType.Event, CharacterMechanicType.ArmMaster));
            items.Add(Item("factory", "工厂", "战斗中每2秒获得1兵器", ItemRarity.Legendary, 0, null,
                Effects(WaveTimedWeaponGain(2f, 1)), true, 0, ItemSourceType.Event, CharacterMechanicType.ArmMaster));

            return items;
        }

        private static ItemDataSO Item(
            string id,
            string name,
            string description,
            ItemRarity rarity,
            int cost,
            List<ItemStatModifier> modifiers = null,
            List<ItemEffectSO> effects = null,
            bool unique = false,
            int maxStack = 0,
            ItemSourceType sourceType = ItemSourceType.Shop,
            CharacterMechanicType requiredCharacterMechanic = CharacterMechanicType.None)
        {
            ItemDataSO item = ScriptableObject.CreateInstance<ItemDataSO>();
            item.name = $"General_{id}";
            item.itemID = id;
            item.itemName = name;
            item.description = description;
            item.sourceType = sourceType;
            item.requiredCharacterMechanic = requiredCharacterMechanic;
            item.rarity = rarity;
            item.cost = cost;
            item.isUnique = unique;
            item.shopWeight = GetDefaultWeight(rarity);
            item.hasPurchaseLimit = maxStack > 0;
            item.maxStack = Mathf.Max(1, maxStack);
            item.statModifiers = modifiers ?? new List<ItemStatModifier>();
            item.effects = effects ?? new List<ItemEffectSO>();
            return item;
        }

        private static float GetDefaultWeight(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common:
                    return 1.2f;
                case ItemRarity.Rare:
                    return 0.85f;
                case ItemRarity.Epic:
                    return 0.45f;
                case ItemRarity.Legendary:
                    return 0.18f;
                default:
                    return 1f;
            }
        }

        private static ItemStatModifier Mod(PlayerStatType statType, float value, StatModifierType modifierType = StatModifierType.Flat)
        {
            return new ItemStatModifier
            {
                statType = statType,
                modifierType = modifierType,
                value = value
            };
        }

        private static List<ItemStatModifier> Mods(params ItemStatModifier[] modifiers)
        {
            return new List<ItemStatModifier>(modifiers);
        }

        private static List<ItemEffectSO> Effects(params ItemEffectSO[] effects)
        {
            return new List<ItemEffectSO>(effects);
        }

        private static FreeShopRefreshChargeItemEffectSO FreeRefresh(int charges)
        {
            FreeShopRefreshChargeItemEffectSO effect = ScriptableObject.CreateInstance<FreeShopRefreshChargeItemEffectSO>();
            effect.charges = charges;
            effect.description = $"商店免费刷新次数+{charges}";
            return effect;
        }

        private static CardDamageMultiplierItemEffectSO CardDamageMultiplier(float bonusMultiplier)
        {
            CardDamageMultiplierItemEffectSO effect = ScriptableObject.CreateInstance<CardDamageMultiplierItemEffectSO>();
            effect.bonusMultiplier = bonusMultiplier;
            return effect;
        }

        private static CardDamageScalingBonusItemEffectSO CardScaling(CardFamily requiredFamily, float physicalScalingBonus, float elementalScalingBonus)
        {
            CardDamageScalingBonusItemEffectSO effect = ScriptableObject.CreateInstance<CardDamageScalingBonusItemEffectSO>();
            effect.requiredFamily = requiredFamily;
            effect.physicalScalingBonus = physicalScalingBonus;
            effect.elementalScalingBonus = elementalScalingBonus;
            return effect;
        }

        private static ManualShopRefreshPermanentStatChanceItemEffectSO ManualRefreshPermanentStat(float chance, ItemStatModifier modifier)
        {
            ManualShopRefreshPermanentStatChanceItemEffectSO effect = ScriptableObject.CreateInstance<ManualShopRefreshPermanentStatChanceItemEffectSO>();
            effect.chance = chance;
            effect.modifier = modifier;
            return effect;
        }

        private static WeaponDepletedRefillOnceItemEffectSO WeaponDepletedRefill(float refillPortion)
        {
            WeaponDepletedRefillOnceItemEffectSO effect = ScriptableObject.CreateInstance<WeaponDepletedRefillOnceItemEffectSO>();
            effect.refillPortion = refillPortion;
            return effect;
        }

        private static CardFamilyWeaponGainChanceItemEffectSO CardFamilyWeaponGain(CardFamily requiredFamily, float chance, int weaponAmount)
        {
            CardFamilyWeaponGainChanceItemEffectSO effect = ScriptableObject.CreateInstance<CardFamilyWeaponGainChanceItemEffectSO>();
            effect.requiredFamily = requiredFamily;
            effect.chance = chance;
            effect.weaponAmount = weaponAmount;
            return effect;
        }

        private static WaveTimedWeaponGainItemEffectSO WaveTimedWeaponGain(float interval, int weaponAmount)
        {
            WaveTimedWeaponGainItemEffectSO effect = ScriptableObject.CreateInstance<WaveTimedWeaponGainItemEffectSO>();
            effect.tickInterval = interval;
            effect.weaponAmount = weaponAmount;
            return effect;
        }

        private static EvasionCapBonusItemEffectSO EvasionCapBonus(float bonusPercentPoints)
        {
            EvasionCapBonusItemEffectSO effect = ScriptableObject.CreateInstance<EvasionCapBonusItemEffectSO>();
            effect.bonusPercentPoints = bonusPercentPoints;
            return effect;
        }

        private static BattleStartHealthPortionItemEffectSO BattleStartHealth(float portion)
        {
            BattleStartHealthPortionItemEffectSO effect = ScriptableObject.CreateInstance<BattleStartHealthPortionItemEffectSO>();
            effect.healthPortion = portion;
            return effect;
        }

        private static PrepLockedOfferDiscountItemEffectSO PrepLockedOfferDiscount(float discount)
        {
            PrepLockedOfferDiscountItemEffectSO effect = ScriptableObject.CreateInstance<PrepLockedOfferDiscountItemEffectSO>();
            effect.discount = discount;
            return effect;
        }

        private static PermanentHeldStatBonusItemEffectSO PermanentHeld(PlayerStatType source, float sourcePerBonus, PlayerStatType target, float value)
        {
            PermanentHeldStatBonusItemEffectSO effect = ScriptableObject.CreateInstance<PermanentHeldStatBonusItemEffectSO>();
            effect.sourceStatType = source;
            effect.sourceValuePerBonus = sourcePerBonus;
            effect.targetStatType = target;
            effect.modifierType = StatModifierType.Flat;
            effect.valuePerBonus = value;
            return effect;
        }

        private static ItemCountStatBonusItemEffectSO CountBonus(string countedItemID, PlayerStatType target, float value)
        {
            ItemCountStatBonusItemEffectSO effect = ScriptableObject.CreateInstance<ItemCountStatBonusItemEffectSO>();
            effect.countedItemID = countedItemID;
            effect.targetStatType = target;
            effect.modifierType = StatModifierType.Flat;
            effect.valuePerItem = value;
            return effect;
        }

        private static ShopPurchaseCoinChanceItemEffectSO ShopPurchaseCoin(float chance, float portion)
        {
            ShopPurchaseCoinChanceItemEffectSO effect = ScriptableObject.CreateInstance<ShopPurchaseCoinChanceItemEffectSO>();
            effect.chance = chance;
            effect.costPortion = portion;
            return effect;
        }

        private static NextPurchaseDuplicateItemEffectSO NextPurchaseDuplicate()
        {
            return ScriptableObject.CreateInstance<NextPurchaseDuplicateItemEffectSO>();
        }

        private static ShopRefreshNoCommonOnceItemEffectSO NoCommonRefresh(int cooldownRefreshes)
        {
            ShopRefreshNoCommonOnceItemEffectSO effect = ScriptableObject.CreateInstance<ShopRefreshNoCommonOnceItemEffectSO>();
            effect.cooldownRefreshes = cooldownRefreshes;
            return effect;
        }

        private static ShopRefreshRandomHalfPriceItemEffectSO HalfPrice(float chance, float multiplier)
        {
            ShopRefreshRandomHalfPriceItemEffectSO effect = ScriptableObject.CreateInstance<ShopRefreshRandomHalfPriceItemEffectSO>();
            effect.chance = chance;
            effect.multiplier = multiplier;
            return effect;
        }

        private static ShopRefreshRandomPermanentStatItemEffectSO ShopRefreshRandomStat(ItemStatModifier success, ItemStatModifier failure)
        {
            ShopRefreshRandomPermanentStatItemEffectSO effect = ScriptableObject.CreateInstance<ShopRefreshRandomPermanentStatItemEffectSO>();
            effect.successModifier = success;
            effect.failureModifier = failure;
            return effect;
        }

        private static BattleStartLoseAllCoinsItemEffectSO LoseAllCoinsOnBattleStart()
        {
            return ScriptableObject.CreateInstance<BattleStartLoseAllCoinsItemEffectSO>();
        }

        private static WaveEndPermanentStatItemEffectSO WaveEndPermanent(ItemStatModifier modifier)
        {
            WaveEndPermanentStatItemEffectSO effect = ScriptableObject.CreateInstance<WaveEndPermanentStatItemEffectSO>();
            effect.modifier = modifier;
            return effect;
        }

        private static WaveTimedTemporaryStatItemEffectSO WaveTimed(ItemStatModifier modifier, float interval)
        {
            WaveTimedTemporaryStatItemEffectSO effect = ScriptableObject.CreateInstance<WaveTimedTemporaryStatItemEffectSO>();
            effect.modifierPerTick = modifier;
            effect.tickInterval = interval;
            return effect;
        }

        private static WaveHalfTimeTemporaryStatsItemEffectSO HalfTime(params ItemStatModifier[] modifiers)
        {
            WaveHalfTimeTemporaryStatsItemEffectSO effect = ScriptableObject.CreateInstance<WaveHalfTimeTemporaryStatsItemEffectSO>();
            effect.modifiers = new List<ItemStatModifier>(modifiers);
            return effect;
        }

        private static TreasureMapRewardZoneItemEffectSO TreasureMapReward()
        {
            return ScriptableObject.CreateInstance<TreasureMapRewardZoneItemEffectSO>();
        }

        private static StationaryTemporaryStatItemEffectSO StationaryTemporary(ItemStatModifier modifier)
        {
            StationaryTemporaryStatItemEffectSO effect = ScriptableObject.CreateInstance<StationaryTemporaryStatItemEffectSO>();
            effect.modifier = modifier;
            return effect;
        }

        private static LevelUpRandomPermanentStatItemEffectSO LevelUpRandom(string description, params ItemStatModifier[] modifiers)
        {
            LevelUpRandomPermanentStatItemEffectSO effect = ScriptableObject.CreateInstance<LevelUpRandomPermanentStatItemEffectSO>();
            effect.description = description;
            effect.candidates = new List<ItemStatModifier>(modifiers);
            return effect;
        }

        private static EnemyKillHealChanceItemEffectSO KillHeal(float chance, int healAmount)
        {
            EnemyKillHealChanceItemEffectSO effect = ScriptableObject.CreateInstance<EnemyKillHealChanceItemEffectSO>();
            effect.chance = chance;
            effect.healAmount = healAmount;
            return effect;
        }

        private static CardFiredCoinChanceItemEffectSO CardCoin(float chance, int amount)
        {
            CardFiredCoinChanceItemEffectSO effect = ScriptableObject.CreateInstance<CardFiredCoinChanceItemEffectSO>();
            effect.chance = chance;
            effect.coinAmount = amount;
            return effect;
        }

        private static DeckShuffleFireWaitingCardsItemEffectSO FireWaitingCardsOnShuffle()
        {
            return ScriptableObject.CreateInstance<DeckShuffleFireWaitingCardsItemEffectSO>();
        }

        private static DeckShuffleCollectPickupsItemEffectSO CollectPickupsOnShuffle()
        {
            return ScriptableObject.CreateInstance<DeckShuffleCollectPickupsItemEffectSO>();
        }

        private static FruitDropCandyChanceItemEffectSO CandyFruitDrop(float chance, int maxHealthBonus)
        {
            FruitDropCandyChanceItemEffectSO effect = ScriptableObject.CreateInstance<FruitDropCandyChanceItemEffectSO>();
            effect.chance = chance;
            effect.maxHealthBonus = maxHealthBonus;
            return effect;
        }

        private static CardAddedPermanentStatItemEffectSO CardAddedPermanent(ItemStatModifier modifier)
        {
            CardAddedPermanentStatItemEffectSO effect = ScriptableObject.CreateInstance<CardAddedPermanentStatItemEffectSO>();
            effect.modifier = modifier;
            return effect;
        }

        private static DeathReviveOnceItemEffectSO DeathRevive(float portion)
        {
            DeathReviveOnceItemEffectSO effect = ScriptableObject.CreateInstance<DeathReviveOnceItemEffectSO>();
            effect.maxHealthPortion = portion;
            return effect;
        }
    }
}
