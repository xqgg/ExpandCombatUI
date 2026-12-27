using TaleWorlds.Library;

namespace ExpandCombatUI;

/// <summary>
/// 命中目标状态面板的 VM，对应 TargetStatusDisplay.xml，向界面提供目标名字、护甲、血量、坐骑和盾牌数据。
/// </summary>
public class TargetEnemyStatusVM : ViewModel
{
    /// <summary>
    /// 目标名字文本的存储字段。
    /// </summary>
    private string _targetName = "";

    /// <summary>
    /// 面板是否显示的存储字段。
    /// </summary>
    private bool _showTargetPanel = false;

    /// <summary>
    /// 护甲文字信息的存储字段。
    /// </summary>
    private string _targetArmorText = "";

    /// <summary>
    /// 目标当前血量的存储字段。
    /// </summary>
    private int _targetHealth = 100;

    /// <summary>
    /// 目标最大血量的存储字段。
    /// </summary>
    private int _targetHealthMax = 100;

    /// <summary>
    /// 目标坐骑当前血量的存储字段。
    /// </summary>
    private int _targetMountHealth = 50;

    /// <summary>
    /// 目标坐骑最大血量的存储字段。
    /// </summary>
    private int _targetMountHealthMax = 100;

    /// <summary>
    /// 目标盾牌当前耐久的存储字段。
    /// </summary>
    private int _targetShieldHealth = 50;

    /// <summary>
    /// 盾牌条是否显示的存储字段。
    /// </summary>
    private bool _showTargetShieldBar = false;

    /// <summary>
    /// 目标盾牌最大耐久的存储字段。
    /// </summary>
    private int _targetShieldHealthMax = 100;

    /// <summary>
    /// 坐骑条是否显示的存储字段。
    /// </summary>
    private bool _showTargetMountBar = false;

    /// <summary>
    /// 护甲信息是否显示的存储字段。
    /// </summary>
    private bool _showTargetArmor = true;

    /// <summary>
    /// 目标名字文本（普通兵带兵种等级前缀），绑定 XML 的 @TargetName。
    /// </summary>
    [DataSourceProperty]
    public string TargetName
    {
        get
        {
            return _targetName;
        }
        set
        {
            if (_targetName != value)
            {
                _targetName = value;
                OnPropertyChanged("TargetName");
            }
        }
    }

    /// <summary>
    /// 血量的括号文本“（当前/上限）”，计算属性，没有单独的存储字段。
    /// </summary>
    [DataSourceProperty]
    public string TargetHealthText => $" ({_targetHealth}/{_targetHealthMax})";

    /// <summary>
    /// 整个目标状态面板是否显示，绑定 XML 的 @ShowTargetPanel。
    /// </summary>
    [DataSourceProperty]
    public bool ShowTargetPanel
    {
        get
        {
            return _showTargetPanel;
        }
        set
        {
            if (_showTargetPanel != value)
            {
                _showTargetPanel = value;
                OnPropertyChanged("ShowTargetPanel");
            }
        }
    }

    /// <summary>
    /// 护甲文字信息，绑定 XML 的 @TargetArmorText；每次赋值都会通知界面，没有比较旧值。
    /// </summary>
    [DataSourceProperty]
    public string TargetArmorText
    {
        get
        {
            return _targetArmorText;
        }
        set
        {
            _targetArmorText = value;
            OnPropertyChanged("TargetArmorText");
        }
    }

    /// <summary>
    /// 目标当前血量，绑定 XML 的血条；变化时同时通知派生文本 TargetHealthText。
    /// </summary>
    [DataSourceProperty]
    public int TargetHealth
    {
        get
        {
            return _targetHealth;
        }
        set
        {
            if (_targetHealth != value)
            {
                _targetHealth = value;
                OnPropertyChanged("TargetHealth");
                OnPropertyChanged("TargetHealthText");
            }
        }
    }

    /// <summary>
    /// 目标最大血量，绑定 XML 的血条上限；变化时同时通知派生文本 TargetHealthText。
    /// </summary>
    [DataSourceProperty]
    public int TargetHealthMax
    {
        get
        {
            return _targetHealthMax;
        }
        set
        {
            if (_targetHealthMax != value)
            {
                _targetHealthMax = value;
                OnPropertyChanged("TargetHealthMax");
                OnPropertyChanged("TargetHealthText");
            }
        }
    }

    /// <summary>
    /// 目标坐骑当前血量，绑定 XML 的坐骑血条。
    /// </summary>
    [DataSourceProperty]
    public int TargetMountHealth
    {
        get
        {
            return _targetMountHealth;
        }
        set
        {
            if (_targetMountHealth != value)
            {
                _targetMountHealth = value;
                OnPropertyChanged("TargetMountHealth");
            }
        }
    }

    /// <summary>
    /// 目标坐骑最大血量，绑定 XML 的坐骑血条上限。
    /// </summary>
    [DataSourceProperty]
    public int TargetMountHealthMax
    {
        get
        {
            return _targetMountHealthMax;
        }
        set
        {
            if (_targetMountHealthMax != value)
            {
                _targetMountHealthMax = value;
                OnPropertyChanged("TargetMountHealthMax");
            }
        }
    }

    /// <summary>
    /// 目标盾牌当前耐久，绑定 XML 的盾牌条；每次赋值都会通知界面。
    /// </summary>
    [DataSourceProperty]
    public int TargetShieldHealth
    {
        get
        {
            return _targetShieldHealth;
        }
        set
        {
            _targetShieldHealth = value;
            OnPropertyChanged("TargetShieldHealth");
        }
    }

    /// <summary>
    /// 目标盾牌最大耐久，绑定 XML 的盾牌条上限。
    /// </summary>
    [DataSourceProperty]
    public int TargetShieldHealthMax
    {
        get
        {
            return _targetShieldHealthMax;
        }
        set
        {
            if (_targetShieldHealthMax != value)
            {
                _targetShieldHealthMax = value;
                OnPropertyChanged("TargetShieldHealthMax");
            }
        }
    }

    /// <summary>
    /// 盾牌条是否显示，绑定 XML 的盾牌条可见性。
    /// </summary>
    [DataSourceProperty]
    public bool ShowTargetShieldBar
    {
        get
        {
            return _showTargetShieldBar;
        }
        set
        {
            if (_showTargetShieldBar != value)
            {
                _showTargetShieldBar = value;
                OnPropertyChanged("ShowTargetShieldBar");
            }
        }
    }

    /// <summary>
    /// 坐骑条是否显示，绑定 XML 的坐骑条可见性。
    /// </summary>
    [DataSourceProperty]
    public bool ShowTargetMountBar
    {
        get
        {
            return _showTargetMountBar;
        }
        set
        {
            if (_showTargetMountBar != value)
            {
                _showTargetMountBar = value;
                OnPropertyChanged("ShowTargetMountBar");
            }
        }
    }

    /// <summary>
    /// 护甲信息是否显示，绑定 XML 的 @ShowTargetArmor；由逻辑层每帧同步 MCM 设置项。
    /// </summary>
    [DataSourceProperty]
    public bool ShowTargetArmor
    {
        get
        {
            return _showTargetArmor;
        }
        set
        {
            if (_showTargetArmor != value)
            {
                _showTargetArmor = value;
                OnPropertyChanged("ShowTargetArmor");
            }
        }
    }
}
