using System;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.GauntletUI.ExtraWidgets;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// XML 标签 AgentStatusWidget 对应的自定义控件：负责单个血条的尺寸缩放、屏幕定位以及按阵营配色。
/// </summary>
internal class AgentStatusWidget : ListPanel
{
    /// <summary>
    /// 当前控件对应的战斗单位。
    /// </summary>
    private Agent _agent;

    /// <summary>
    /// 当前控件对应的血条 VM。
    /// </summary>
    private AgentStatusVM _agentVM;

    /// <summary>
    /// 显示单位名字的文本控件。
    /// </summary>
    private TextWidget _nameText;

    /// <summary>
    /// 盾牌耐久条控件。
    /// </summary>
    private FillBar _shieldBar;

    /// <summary>
    /// 单位血条控件。
    /// </summary>
    private FillBar _healthBar;

    /// <summary>
    /// 血条上的血量数值文本控件。
    /// </summary>
    private TextWidget _healthText;

    /// <summary>
    /// 坐骑血条控件。
    /// </summary>
    private FillBar _mountBar;

    /// <summary>
    /// 由 XML 模板传入的血条 VM；赋值时同步取出它对应的战斗单位。
    /// </summary>
    public AgentStatusVM AgentVM
    {
        get
        {
            return _agentVM;
        }
        set
        {
            _agentVM = value;
            _agent = value.Agent;
        }
    }

    /// <summary>
    /// 控件构造函数，只转交基类。
    /// </summary>
    public AgentStatusWidget(UIContext context)
        : base(context)
    {
    }

    /// <summary>
    /// 首次显示时调用：按 XML 里的 Id 找到各个子控件，设置名字字号，并按阵营设置血条和名字的颜色。
    /// </summary>
    public void Initialize()
    {
        if (Children.Count == 0)
        {
            return;
        }
        _nameText = (TextWidget)FindChild("AgentNameText", false);
        _shieldBar = (FillBar)FindChild("AgentShieldHealthBar", false);
        _healthBar = (FillBar)FindChild("AgentHealthBar", true);
        _healthText = (TextWidget)FindChild("AgentHealthText", true);
        _mountBar = (FillBar)FindChild("AgentMountHealthBar", false);
        // 英雄名字字号 14，小兵 9
        int fontSize = (_agent.IsHero ? 14 : 9);
        _nameText.Brush.FontSize = fontSize;
        uint healthColorValue = 0u;
        if (_agent.Team.IsPlayerAlly)
        {
            healthColorValue = ((!_agent.Team.IsPlayerTeam) ? 4284582646u : 4281440527u);
        }
        else
        {
            healthColorValue = 4288034344u;
        }
        Color healthColor = Color.FromUint(healthColorValue);
        // 自己/队友/敌军三种主色，再派生空血条底色（低饱和）
        _healthBar.Brush.GetLayer("ChangeFill").Color = healthColor;
        Vec3 healthHsb = MBMath.RGBtoHSB(healthColor);
        healthColor = MBMath.HSBtoRGB(healthHsb.x, healthHsb.y * 0.3f, healthHsb.z, healthColor.Alpha);
        _healthBar.Brush.GetLayer("EmptyFill").Color = healthColor;
        uint nameColorValue = 0u;
        if (_agent.Team.IsPlayerAlly)
        {
            if (!_agent.Team.IsPlayerTeam)
            {
                nameColorValue = 4284591081u;
            }
        }
        else
        {
            nameColorValue = 4291576885u;
        }
        // 名字颜色：队友与敌军分别取色；自己不改默认
        if (nameColorValue != 0)
        {
            _nameText.Brush.DefaultStyle.FontColor = Color.FromUint(nameColorValue);
        }
    }

    /// <summary>
    /// 每帧调用：根据 VM 的距离缩放血条尺寸，30 米外隐藏名字、盾条和坐骑条，
    /// 并把控件偏移设为 VM 提供的屏幕坐标（有名字时以名字宽度居中）。
    /// </summary>
    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
        // 都隐藏了就不更新
        if (IsHidden)
        {
            return;
        }
        if (_healthBar == null)
        {
            Initialize();
        }
        try
        {
            // 血条宽高按 1/距离 缩放（固定常量 1000/100）
            float scale = 1f / AgentVM.Distance;
            _healthBar.ScaledSuggestedWidth = 1000f * scale;
            _healthBar.ScaledSuggestedHeight = 100f * scale;
            // 30 米外只留血条，隐藏名字/盾条/马条
            if (AgentVM.Distance > 30f)
            {
                TextWidget healthText = _healthText;
                FillBar mountBar = _mountBar;
                bool isHidden = (_shieldBar.IsHidden = true);
                mountBar.IsHidden = isHidden;
                healthText.IsHidden = isHidden;
            }
            else
            {
                _healthText.Show();
                _healthText.ScaledSuggestedWidth = _healthBar.ScaledSuggestedWidth;
                _healthText.ScaledSuggestedHeight = _healthBar.ScaledSuggestedHeight;
                if (AgentVM.HasMount)
                {
                    _mountBar.ScaledSuggestedWidth = _healthBar.ScaledSuggestedWidth;
                    _mountBar.ScaledSuggestedHeight = _healthBar.ScaledSuggestedHeight * 0.4f;
                    _mountBar.Show();
                }
                if (AgentVM.HasShield)
                {
                    _shieldBar.ScaledSuggestedWidth = _healthBar.ScaledSuggestedWidth;
                    _shieldBar.ScaledSuggestedHeight = _healthBar.ScaledSuggestedHeight * 0.4f;
                    _shieldBar.Show();
                }
            }
            // 有名字时以名字宽度居中，否则以血条宽度居中；贴上屏幕坐标
            if (AgentVM.HasTargetName)
            {
                _nameText.ScaledSuggestedWidth = 1000f * (1f + (1f - scale));
                ScaledPositionXOffset = AgentVM.ScreenXPosition - _nameText.ScaledSuggestedWidth * 0.5f;
                ScaledPositionYOffset = AgentVM.ScreenYPosition - _nameText.ScaledSuggestedHeight;
            }
            else
            {
                ScaledPositionXOffset = AgentVM.ScreenXPosition - _healthBar.ScaledSuggestedWidth * 0.5f;
                ScaledPositionYOffset = AgentVM.ScreenYPosition;
            }
        }
        catch (OverflowException)
        {
        }
    }
}
