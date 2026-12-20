using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ExpandCombatUI;

/// <summary>
/// 玩家右下角状态面板的 VM，对应 PlayerStatusDisplay.xml，向界面提供面板显隐与三行文本。
/// </summary>
public class PlayerStatusVM : ViewModel
{
    /// <summary>
    /// 面板显隐的存储字段，默认显示。
    /// </summary>
    private bool _showPanel = true;

    /// <summary>
    /// 血量文本的存储字段。
    /// </summary>
    private string _playerHealthText = "";

    /// <summary>
    /// 坐骑血量文本的存储字段。
    /// </summary>
    private string _playerMountHealth = "";

    /// <summary>
    /// 盾牌耐久文本的存储字段。
    /// </summary>
    private string _playerShieldHealth = "";

    /// <summary>
    /// 面板是否显示，绑定 XML 的 @ShowPanel；值变化时才通知界面刷新。
    /// </summary>
    [DataSourceProperty]
    public bool ShowPanel
    {
        get
        {
            return _showPanel;
        }
        set
        {
            if (_showPanel != value)
            {
                _showPanel = value;
                OnPropertyChangedWithValue(value, "ShowPanel");
            }
        }
    }

    /// <summary>
    /// 玩家血量文本，格式为“当前值/上限”。
    /// </summary>
    [DataSourceProperty]
    public string PlayerHealthText
    {
        get
        {
            return _playerHealthText;
        }
        set
        {
            if (_playerHealthText != value)
            {
                _playerHealthText = value;
                OnPropertyChangedWithValue<string>(value, "PlayerHealthText");
            }
        }
    }

    /// <summary>
    /// 坐骑血量文本，没有坐骑时为空字符串。
    /// </summary>
    [DataSourceProperty]
    public string PlayerMountHealth
    {
        get
        {
            return _playerMountHealth;
        }
        set
        {
            if (_playerMountHealth != value)
            {
                _playerMountHealth = value;
                OnPropertyChangedWithValue<string>(value, "PlayerMountHealth");
            }
        }
    }

    /// <summary>
    /// 盾牌耐久文本，没有举盾时为空字符串。
    /// </summary>
    [DataSourceProperty]
    public string PlayerShieldHealth
    {
        get
        {
            return _playerShieldHealth;
        }
        set
        {
            if (_playerShieldHealth != value)
            {
                _playerShieldHealth = value;
                OnPropertyChangedWithValue<string>(value, "PlayerShieldHealth");
            }
        }
    }

    /// <summary>
    /// 构造函数：创建界面层，加载 PlayerStatusDisplay 预制体并挂到顶层屏幕，同时抢占键盘焦点。
    /// </summary>
    public PlayerStatusVM()
    {
        // 构造即建层并挂到顶层屏幕；图层引用未保存，无法主动移除
        GauntletLayer layer = new GauntletLayer("GauntletLayer", 1, true);
        layer.LoadMovie("PlayerStatusDisplay", this);
        ScreenManager.TopScreen.AddLayer(layer);
        // 抢键盘焦点
        ScreenManager.TrySetFocus(layer);
    }
}
