using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v1;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// MCM 全局设置类：声明各项开关的名称、提示与默认值，设置界面由 MCM 自动生成。
/// 所有选项都设为 RequireRestart=false，修改后即时生效，代码里通过 GlobalSettings 读取当前值。
/// </summary>
public class MCMSettings : AttributeGlobalSettings<MCMSettings>
{
    /// <summary>
    /// IsPlayerBannerDisplay 的存储字段。
    /// </summary>
    private bool _isPlayerBannerDisplay = true;

    /// <summary>
    /// 配置的唯一标识，同时决定配置文件的名称。
    /// </summary>
    public override string Id => "ExpandCombatUI";

    /// <summary>
    /// MCM 设置菜单中显示的名称：本地化后的模组名加上版本号前三位。
    /// </summary>
    public override string DisplayName
    {
        get
        {
            return new TextObject("{=excmb_ModName}Expand Combat UI", null).ToString() + typeof(MCMSettings).Assembly.GetName().Version?.ToString(3);
        }
    }

    /// <summary>
    /// MCM 保存配置时使用的子目录名。
    /// </summary>
    public override string FolderName => "Default";

    /// <summary>
    /// 配置保存格式，MCMv5 使用 json2。
    /// </summary>
    public override string FormatType => "json2";

    /// <summary>
    /// 是否在屏幕顶部显示双方兵力信息。
    /// 特性里的显示名和提示用“键+英文兜底”的写法，中文由 CNs 语言包覆盖。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayBattleInfo_Name}has display top battle info", RequireRestart = false, HintText = "{=excmb_IsDisplayBattleInfo_Desc}has display top battle info", Order = 3)]
    [SettingPropertyGroup("{=excmb_Default}default", GroupOrder = 1)]
    public bool IsDisplayBattleInfo { get; set; } = true;

    /// <summary>
    /// 是否显示己方部队的旗帜。
    /// 有副作用：赋值时直接修改游戏配置 BannerlordConfig.FriendlyTroopsBannerOpacity 并保存。
    /// </summary>
    [SettingProperty("{=excmb_IsPlayerBannerDisplay_Name}display our unit banner", RequireRestart = false, HintText = "{=excmb_IsPlayerBannerDisplay_Desc}toggle display our unit banner!", Order = 4)]
    [SettingPropertyGroup("{=excmb_Default}default", GroupOrder = 1)]
    public bool IsPlayerBannerDisplay
    {
        get
        {
            return _isPlayerBannerDisplay;
        }
        set
        {
            _isPlayerBannerDisplay = value;
            BannerlordConfig.FriendlyTroopsBannerOpacity = (value ? 1f : 0f);
            BannerlordConfig.Save();
        }
    }

    /// <summary>
    /// 血条上是否显示英雄的名字。
    /// </summary>
    [SettingProperty("{=excmb_IsHeroShowName_Name}has show hero name", RequireRestart = false, HintText = "{=excmb_IsHeroShowName_Desc}Show or hide hero names on health bars. Takes effect next battle.", Order = 1)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsHeroShowName { get; set; } = true;

    /// <summary>
    /// 血条上是否显示普通士兵的名字。
    /// </summary>
    [SettingProperty("{=excmb_IsUnitShowName_Name}has show unit name", RequireRestart = false, HintText = "{=excmb_IsUnitShowName_Desc}Show or hide troop names on health bars. Takes effect next battle.", Order = 1)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsUnitShowName { get; set; } = false;

    /// <summary>
    /// 是否显示友军单位的血条。
    /// </summary>
    [SettingProperty("{=excmb_IsAllyHealthBars_Name}has display my troops health bars", RequireRestart = false, HintText = "{=excmb_IsAllyHealthBars_Desc}Do you want to display my troops' health bars", Order = 2)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsAllyHealthBars { get; set; } = true;

    /// <summary>
    /// 是否显示敌军单位的血条。
    /// </summary>
    [SettingProperty("{=excmb_IsEnemyHealthBars_Name}has display enemy troops health bars", RequireRestart = false, HintText = "{=excmb_IsEnemyHealthBars_Desc}Do you want to display enemy troops' health bars", Order = 3)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsEnemyHealthBars { get; set; } = true;

    /// <summary>
    /// 是否显示英雄单位的血条（不论阵营）。
    /// </summary>
    [SettingProperty("{=excmb_IsHeroHealthBars_Name}has display hero health bars", RequireRestart = false, HintText = "{=excmb_IsHeroHealthBars_Desc}Do you want to display  hero health bars", Order = 4)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsHeroHealthBars { get; set; } = true;

    /// <summary>
    /// 血条可见的最大距离，滑块范围 30 到 500，默认 100。
    /// </summary>
    [SettingProperty("{=excmb_HealthBarsDistance_Name}visible distance of blood bar", 30, 500, RequireRestart = false, HintText = "{=excmb_HealthBarsDistance_Desc}Set the maximum distance at which health bars are visible.", Order = 5)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public int HealthBarsDistance { get; set; } = 100;

    /// <summary>
    /// 是否启用 H 键一键显示或隐藏全部单位血条。
    /// </summary>
    [SettingProperty("{=excmb_IsHotkeyToggleDisplay_Name}has hotkey [H] toggle display", RequireRestart = false, HintText = "{=excmb_IsHotkeyToggleDisplay_Desc}Do you want to use the hotkey [H] to turn on/off the health of troops!", Order = 6)]
    [SettingPropertyGroup("{=excmb_UnitInfo}unit info", GroupOrder = 2)]
    public bool IsHotkeyToggleDisplay { get; set; } = true;

    /// <summary>
    /// 是否显示命中目标的状态面板。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetStatus_Name}has show target status", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetStatus_Desc}Show or hide the target unit status panel; shows basic target info after attacking.", Order = 1)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}target enemy status", GroupOrder = 3)]
    public bool IsDisplayTargetStatus { get; set; } = true;

    /// <summary>
    /// 目标状态面板中是否显示目标的护甲信息文字。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetArmor_Name}has show target armor status", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetArmor_Desc}Show or hide the target unit's armor status.", Order = 2)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}target enemy status", GroupOrder = 3)]
    public bool IsDisplayTargetArmor { get; set; } = true;

    /// <summary>
    /// 目标状态面板的护甲信息中是否附带各部位护甲的前缀（物品修饰符，如“生锈的”“领主的”）。
    /// 默认关闭；前缀文本取自游戏自带的修饰符名称本地化文本，会随游戏语言变化。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetArmorPrefix_Name}has show target armor prefix", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetArmorPrefix_Desc}Show or hide the item modifier prefixes of the target unit's armor.", Order = 3)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}target enemy status", GroupOrder = 3)]
    public bool IsDisplayTargetArmorPrefix { get; set; } = false;
}
