using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ExpandCombatUI;

/// <summary>
/// 屏幕顶部兵力显示的 VM，对应 BattleInfoDisplay.xml。
/// </summary>
public class BattleInfoDisplayVM : ViewModel
{
    /// <summary>
    /// 攻击方兵力文本的存储字段。
    /// </summary>
    private string _attackerValue = "";

    /// <summary>
    /// 防守方兵力文本的存储字段。
    /// </summary>
    private string _defenderValue = "";

    /// <summary>
    /// 中间分隔文本“VS”，固定在屏幕正中央。
    /// </summary>
    [DataSourceProperty]
    public string CenterValue => "VS";

    /// <summary>
    /// 攻击方兵力文本，绑定 XML 左侧文本；值变化时才通知界面。
    /// </summary>
    [DataSourceProperty]
    public string AttackerValue
    {
        get
        {
            return _attackerValue;
        }
        set
        {
            if (_attackerValue != value)
            {
                _attackerValue = value;
                OnPropertyChangedWithValue<string>(value, "AttackerValue");
            }
        }
    }

    /// <summary>
    /// 防守方兵力文本，绑定 XML 右侧文本；值变化时才通知界面。
    /// </summary>
    [DataSourceProperty]
    public string DefenderValue
    {
        get
        {
            return _defenderValue;
        }
        set
        {
            if (_defenderValue != value)
            {
                _defenderValue = value;
                OnPropertyChangedWithValue<string>(value, "DefenderValue");
            }
        }
    }

    /// <summary>
    /// 构造函数：创建界面层，加载 BattleInfoDisplay 预制体并挂到顶层屏幕。
    /// </summary>
    public BattleInfoDisplayVM()
    {
        // 构造即建层并挂到顶层屏幕
        GauntletLayer layer = new GauntletLayer("GauntletLayer", 1, true);
        layer.LoadMovie("BattleInfoDisplay", this);
        ScreenManager.TopScreen.AddLayer(layer);
    }
}
