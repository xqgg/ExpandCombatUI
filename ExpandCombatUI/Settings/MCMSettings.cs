using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v1;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Localization;

namespace ExpandCombatUI;

/// <summary>
/// MCM 全局设置类：声明各项开关的名称、提示与默认值，设置界面由 MCM 自动生成。
/// 所有选项都设为 RequireRestart=false，修改后即时生效，代码里通过 GlobalSettings 读取当前值。
/// </summary>
public class MCMSettings : AttributeGlobalSettings<MCMSettings>
{
    /// <summary>
    /// 配置的唯一标识，同时决定配置文件的名称。
    /// </summary>
    public override string Id => "ExpandCombatUI";

    /// <summary>
    /// MCM 设置菜单中显示的名称：本地化后的模组名加上完整版本号（四段，如 1.5.7.0）。
    /// </summary>
    public override string DisplayName
    {
        get
        {
            return new TextObject("{=excmb_ModName}Expand Combat UI", null).ToString() + typeof(MCMSettings).Assembly.GetName().Version?.ToString(4);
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
    [SettingProperty("{=excmb_IsDisplayBattleInfo_Name}Show top battle info", RequireRestart = false, HintText = "{=excmb_IsDisplayBattleInfo_Desc}Show or hide the top battle info panel.", Order = 3)]
    [SettingPropertyGroup("{=excmb_Default}Default", GroupOrder = 1)]
    public bool IsDisplayBattleInfo { get; set; } = true;

    /// <summary>
    /// 血条上是否显示英雄的名字。
    /// </summary>
    [SettingProperty("{=excmb_IsHeroShowName_Name}Show hero names", RequireRestart = false, HintText = "{=excmb_IsHeroShowName_Desc}Show or hide hero names on health bars.", Order = 1)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsHeroShowName { get; set; } = true;

    /// <summary>
    /// 英雄名字是否随距离缩放。关闭时保持固定字号；开启后近大远小。
    /// </summary>
    [SettingProperty("{=excmb_IsHeroNameScaleWithDistance_Name}Scale hero names with distance", RequireRestart = false, HintText = "{=excmb_IsHeroNameScaleWithDistance_Desc}When enabled, hero names get larger up close and smaller at range. When disabled, the name uses a fixed size.", Order = 2)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsHeroNameScaleWithDistance { get; set; } = false;

    /// <summary>
    /// 英雄名字的基础字号（屏幕像素）。固定模式下为固定字号，缩放模式下为 6 米处的基准字号。
    /// </summary>
    [SettingProperty("{=excmb_HeroNameBaseSize_Name}Hero name base size (px)", 10, 36, RequireRestart = false, HintText = "{=excmb_HeroNameBaseSize_Desc}Hero name height in screen pixels. Used as the fixed size, or as the size at the 6 m reference distance when scaling is enabled.", Order = 3)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public int HeroNameBaseFontSize { get; set; } = 18;

    /// <summary>
    /// 英雄名字随距离缩放的强度（百分比）。仅开启缩放时生效，0% 等同不缩放，100% 为完整的随距离缩放幅度。
    /// </summary>
    [SettingProperty("{=excmb_HeroNameScaleStrength_Name}Hero name scaling strength (%)", 0, 100, RequireRestart = false, HintText = "{=excmb_HeroNameScaleStrength_Desc}How strongly the name size changes with distance. Only used when distance scaling is enabled. 0% equals no scaling.", Order = 4)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public int HeroNameScaleStrength { get; set; } = 100;

    /// <summary>
    /// 是否显示友军单位的血条。
    /// </summary>
    [SettingProperty("{=excmb_IsAllyHealthBars_Name}Show ally troop health bars", RequireRestart = false, HintText = "{=excmb_IsAllyHealthBars_Desc}Show or hide health bars for allied troops.", Order = 5)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsAllyHealthBars { get; set; } = true;

    /// <summary>
    /// 是否显示敌军单位的血条。
    /// </summary>
    [SettingProperty("{=excmb_IsEnemyHealthBars_Name}Show enemy troop health bars", RequireRestart = false, HintText = "{=excmb_IsEnemyHealthBars_Desc}Show or hide health bars for enemy troops.", Order = 6)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsEnemyHealthBars { get; set; } = true;

    /// <summary>
    /// 是否显示英雄单位的血条（不论阵营）。
    /// </summary>
    [SettingProperty("{=excmb_IsHeroHealthBars_Name}Show hero health bars", RequireRestart = false, HintText = "{=excmb_IsHeroHealthBars_Desc}Show or hide health bars for heroes, regardless of team.", Order = 7)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsHeroHealthBars { get; set; } = true;

    /// <summary>
    /// 血条可见的最大距离，滑块范围 30 到 500，默认 100。
    /// </summary>
    [SettingProperty("{=excmb_HealthBarsDistance_Name}Health bar visible distance", 30, 500, RequireRestart = false, HintText = "{=excmb_HealthBarsDistance_Desc}Set the maximum distance at which health bars are visible.", Order = 8)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public int HealthBarsDistance { get; set; } = 100;

    /// <summary>
    /// 是否启用 H 键一键显示或隐藏全部单位血条。
    /// </summary>
    [SettingProperty("{=excmb_IsHotkeyToggleDisplay_Name}Toggle display hotkey", RequireRestart = false, HintText = "{=excmb_IsHotkeyToggleDisplay_Desc}Enable or disable the [H] hotkey that toggles all troop health bars.", Order = 9)]
    [SettingPropertyGroup("{=excmb_UnitInfo}Unit Info", GroupOrder = 2)]
    public bool IsHotkeyToggleDisplay { get; set; } = true;

    /// <summary>
    /// 是否显示命中目标的状态面板。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetStatus_Name}Show target info panel", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetStatus_Desc}Show or hide the target unit status panel; shows basic target info after attacking.", Order = 1)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}Target Info", GroupOrder = 3)]
    public bool IsDisplayTargetStatus { get; set; } = true;

    /// <summary>
    /// 目标状态面板中是否显示目标的护甲信息文字。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetArmor_Name}Show target armor", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetArmor_Desc}Show or hide the target unit's armor values.", Order = 2)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}Target Info", GroupOrder = 3)]
    public bool IsDisplayTargetArmor { get; set; } = true;

    /// <summary>
    /// 目标状态面板的护甲信息中是否附带各部位护甲的前缀（物品修饰符，如“生锈的”“领主的”）。
    /// 默认关闭；前缀文本取自游戏自带的修饰符名称本地化文本，会随游戏语言变化。
    /// </summary>
    [SettingProperty("{=excmb_IsDisplayTargetArmorPrefix_Name}Show target armor prefixes", RequireRestart = false, HintText = "{=excmb_IsDisplayTargetArmorPrefix_Desc}Show or hide the item modifier prefixes of the target unit's armor.", Order = 3)]
    [SettingPropertyGroup("{=excmb_TargetEnemyStatus}Target Info", GroupOrder = 3)]
    public bool IsDisplayTargetArmorPrefix { get; set; } = false;
}
