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
    /// 兵力文本的存储字段。
    /// </summary>
    private string _showValue = "";

    /// <summary>
    /// 显示的兵力文本，绑定 XML 的 @ShowValue；值变化时才通知界面。
    /// </summary>
    [DataSourceProperty]
    public string ShowValue
    {
        get
        {
            return _showValue;
        }
        set
        {
            if (_showValue != value)
            {
                _showValue = value;
                OnPropertyChangedWithValue<string>(value, "ShowValue");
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
