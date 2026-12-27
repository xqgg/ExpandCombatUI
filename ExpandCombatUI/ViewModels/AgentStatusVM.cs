using System;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// 单个单位的血条 VM：保存该单位的名字、血量、坐骑、盾牌数据以及由 UnitStatusVM 写入的屏幕位置。
/// </summary>
public class AgentStatusVM : ViewModel
{
    /// <summary>
    /// 是否骑乘（坐骑血条是否显示）的存储字段。
    /// </summary>
    private bool _hasMount;

    /// <summary>
    /// 是否持有耐久大于 0 的盾牌的存储字段。
    /// </summary>
    private bool _hasShield;

    /// <summary>
    /// 下次刷新名字和血量数据的时刻，用于把数据刷新限制在每 2 秒一次。
    /// </summary>
    private MissionTime _tickMissionTime;

    /// <summary>
    /// 血条是否隐藏的存储字段，初始为隐藏。
    /// </summary>
    private bool _isHidden = true;

    /// <summary>
    /// 显示名字的存储字段。
    /// </summary>
    private string _targetName;

    /// <summary>
    /// 是否显示名字的存储字段，由 MCM 开关和英雄/士兵类型共同决定。
    /// </summary>
    private bool _hasTargetName = false;

    /// <summary>
    /// 当前血量的存储字段。
    /// </summary>
    private int _health;

    /// <summary>
    /// 最大血量的存储字段。
    /// </summary>
    private int _maxHealth;

    /// <summary>
    /// 坐骑当前血量的存储字段。
    /// </summary>
    private int _mountHealth;

    /// <summary>
    /// 坐骑最大血量的存储字段。
    /// </summary>
    private int _maxMountHealth;

    /// <summary>
    /// 盾牌当前耐久的存储字段。
    /// </summary>
    private int _shieldHealth;

    /// <summary>
    /// 盾牌最大耐久的存储字段。
    /// </summary>
    private int _maxShieldHealth;

    /// <summary>
    /// 对应的战斗单位，仅供 VM 内部读写；外部通过只读属性 Agent 获取。
    /// </summary>
    private Agent _agent;

    /// <summary>
    /// 指向自身的引用，供只读属性 AgentVM 读取；XML 模板通过 @AgentVM 拿到该 VM 实例并传给自定义控件。
    /// </summary>
    private AgentStatusVM _agentVM;

    /// <summary>
    /// 是否骑马，绑定 XML 的坐骑血条显示条件。
    /// </summary>
    [DataSourceProperty]
    public bool HasMount
    {
        get
        {
            return _hasMount;
        }
        set
        {
            if (_hasMount != value)
            {
                _hasMount = value;
                OnPropertyChanged("HasMount");
            }
        }
    }

    /// <summary>
    /// 是否持有盾牌，绑定 XML 的盾牌条显示条件。
    /// </summary>
    [DataSourceProperty]
    public bool HasShield
    {
        get
        {
            return _hasShield;
        }
        set
        {
            if (_hasShield != value)
            {
                _hasShield = value;
                OnPropertyChanged("HasShield");
            }
        }
    }

    /// <summary>
    /// 该单位血条是否隐藏（超出距离、在相机背后、玩家自己或按 H 键隐藏），绑定 XML 的 @IsHidden。
    /// </summary>
    [DataSourceProperty]
    public bool IsHidden
    {
        get
        {
            return _isHidden;
        }
        set
        {
            if (_isHidden != value)
            {
                _isHidden = value;
                OnPropertyChanged("IsHidden");
            }
        }
    }

    /// <summary>
    /// 单位显示的名字，绑定 XML 的名字文本。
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
    /// 是否显示名字，绑定 XML 中名字文本和自定义控件的可见性。
    /// </summary>
    [DataSourceProperty]
    public bool HasTargetName
    {
        get
        {
            return _hasTargetName;
        }
        set
        {
            if (_hasTargetName != value)
            {
                _hasTargetName = value;
                OnPropertyChanged("HasTargetName");
            }
        }
    }

    /// <summary>
    /// 血条上的数值文本“当前血量/最大血量”，计算属性，血量或上限变化时手动通知。
    /// </summary>
    [DataSourceProperty]
    public string HealthText => Health + "/" + MaxHealth;

    /// <summary>
    /// 单位当前血量，绑定 XML 血条；变化时同时通知派生文本 HealthText。
    /// </summary>
    [DataSourceProperty]
    public int Health
    {
        get
        {
            return _health;
        }
        set
        {
            if (_health != value)
            {
                _health = value;
                OnPropertyChanged("Health");
                OnPropertyChanged("HealthText");
            }
        }
    }

    /// <summary>
    /// 单位最大血量，绑定 XML 血条上限。
    /// </summary>
    [DataSourceProperty]
    public int MaxHealth
    {
        get
        {
            return _maxHealth;
        }
        set
        {
            if (_maxHealth != value)
            {
                _maxHealth = value;
                OnPropertyChanged("MaxHealth");
                OnPropertyChanged("HealthText");
            }
        }
    }

    /// <summary>
    /// 坐骑当前血量，绑定 XML 的坐骑血条。
    /// </summary>
    [DataSourceProperty]
    public int MountHealth
    {
        get
        {
            return _mountHealth;
        }
        set
        {
            if (_mountHealth != value)
            {
                _mountHealth = value;
                OnPropertyChanged("MountHealth");
            }
        }
    }

    /// <summary>
    /// 坐骑最大血量，绑定 XML 的坐骑血条上限。
    /// </summary>
    [DataSourceProperty]
    public int MaxMountHealth
    {
        get
        {
            return _maxMountHealth;
        }
        set
        {
            if (_maxMountHealth != value)
            {
                _maxMountHealth = value;
                OnPropertyChanged("MaxMountHealth");
            }
        }
    }

    /// <summary>
    /// 盾牌当前耐久，绑定 XML 的盾牌条。
    /// </summary>
    [DataSourceProperty]
    public int ShieldHealth
    {
        get
        {
            return _shieldHealth;
        }
        set
        {
            if (_shieldHealth != value)
            {
                _shieldHealth = value;
                OnPropertyChanged("ShieldHealth");
            }
        }
    }

    /// <summary>
    /// 盾牌最大耐久，绑定 XML 的盾牌条上限。
    /// </summary>
    [DataSourceProperty]
    public int MaxShieldHealth
    {
        get
        {
            return _maxShieldHealth;
        }
        set
        {
            if (_maxShieldHealth != value)
            {
                _maxShieldHealth = value;
                OnPropertyChanged("MaxShieldHealth");
            }
        }
    }

    /// <summary>
    /// 血条在屏幕上的 X 坐标，每 20 毫秒由 UnitStatusVM 写入，供自定义控件定位。
    /// </summary>
    public float ScreenXPosition { get; set; }

    /// <summary>
    /// 血条在屏幕上的 Y 坐标，由 UnitStatusVM 写入，供自定义控件定位。
    /// </summary>
    public float ScreenYPosition { get; set; }

    /// <summary>
    /// 单位与战斗相机之间的距离，由 UnitStatusVM 写入，用于距离过滤与缩放。
    /// </summary>
    public float Distance { get; set; }

    /// <summary>
    /// 近距渐隐透明度（0~1），由 UnitStatusVM 每帧写入；1 为完全显示，0 为完全透明。
    /// </summary>
    public float Alpha { get; set; } = 1f;

    /// <summary>
    /// 对应的战斗单位，供 AgentStatusWidget 直接读取，不走界面绑定；只读，赋值只在 VM 内部进行。
    /// </summary>
    public Agent Agent => _agent;

    /// <summary>
    /// 指向自身的 VM 引用，XML 模板把 @AgentVM 传给自定义控件 AgentStatusWidget。
    /// </summary>
    [DataSourceProperty]
    public AgentStatusVM AgentVM
    {
        get
        {
            return _agentVM;
        }
        set
        {
            if (_agentVM != value)
            {
                _agentVM = value;
                OnPropertyChanged("AgentVM");
            }
        }
    }

    /// <summary>
    /// 构造函数：设置自引用，读取单位初始的血量、坐骑、盾牌数据和名字。
    /// </summary>
    public AgentStatusVM(in Agent agent)
    {
        // 自引用：XML 模板里 AgentStatusWidget.AgentVM="@AgentVM" 靠它拿到 VM 本身
        AgentVM = this;
        _agent = agent;
        HasMount = _agent.HasMount;
        _health = Convert.ToInt32(agent.Health);
        _maxHealth = Convert.ToInt32(agent.HealthLimit);
        if (HasMount)
        {
            _mountHealth = Convert.ToInt32(agent.MountAgent.Health);
            _maxMountHealth = Convert.ToInt32(agent.MountAgent.HealthLimit);
        }
        MissionWeapon wieldedOffhandWeapon = _agent.WieldedOffhandWeapon;
        if (!wieldedOffhandWeapon.IsEmpty && wieldedOffhandWeapon.IsShield())
        {
            ShieldHealth = wieldedOffhandWeapon.HitPoints;
            MaxShieldHealth = wieldedOffhandWeapon.ModifiedMaxHitPoints;
            if (ShieldHealth <= 0)
            {
                HasShield = false;
            }
            else
            {
                HasShield = true;
            }
        }
        else
        {
            HasShield = false;
        }
        // 初始名字，后续由 tick 按开关决定是否显示
        TargetName = _agent.Name;
    }

    /// <summary>
    /// 从战斗单位重新读取血量、坐骑和盾牌数据；盾牌只统计正举着的，背在背上的不算。
    /// </summary>
    public void UpdateAgent()
    {
        Health = Convert.ToInt32(_agent.Health);
        MaxHealth = Convert.ToInt32(_agent.HealthLimit);
        HasMount = _agent.HasMount;
        if (HasMount)
        {
            MountHealth = Convert.ToInt32(_agent.MountAgent.Health);
            MaxMountHealth = Convert.ToInt32(_agent.MountAgent.HealthLimit);
        }
        MissionWeapon wieldedOffhandWeapon = _agent.WieldedOffhandWeapon;
        if (!wieldedOffhandWeapon.IsEmpty && wieldedOffhandWeapon.IsShield())
        {
            ShieldHealth = wieldedOffhandWeapon.HitPoints;
            MaxShieldHealth = wieldedOffhandWeapon.ModifiedMaxHitPoints;
            HasShield = ShieldHealth > 0;
        }
        else
        {
            HasShield = false;
        }
    }

    /// <summary>
    /// 释放时调用：清空对战斗单位的引用，并调用基类的收尾方法。
    /// </summary>
    public override void OnFinalize()
    {
        _agent = null;
        // 清掉 Agent 引用后调基类收尾
        base.OnFinalize();
    }

    /// <summary>
    /// 按当前 MCM 开关同步名称是否显示（仅英雄显示名字）；对可见和隐藏单位都调用，保证切换开关后重新可见时不会沿用旧状态。
    /// </summary>
    public void SyncNameDisplay()
    {
        HasTargetName = _agent.IsHero && GlobalSettings<MCMSettings>.Instance.IsHeroShowName;
    }

    /// <summary>
    /// 由 UnitStatusVM 在单位可见时调用：每 2 秒刷新一次血量、坐骑和盾牌数据。
    /// </summary>
    public void Tick()
    {
        // 每 2 秒才刷新血量/盾，比位置刷新慢得多
        if (_tickMissionTime.IsPast)
        {
            UpdateAgent();
            _tickMissionTime = MissionTime.SecondsFromNow(2f);
        }
    }
}
