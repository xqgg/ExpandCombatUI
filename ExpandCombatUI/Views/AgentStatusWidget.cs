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
    /// 上一次实际写入控件的血条宽度，用于避免距离微小变化时每帧触发界面重排。
    /// </summary>
    private float _lastBarWidth = -1f;

    /// <summary>
    /// 上一次实际写入控件的血条高度，与 _lastBarWidth 同步更新。
    /// </summary>
    private float _lastBarHeight = -1f;

    /// <summary>
    /// 上一次实际写入控件的名字文本宽度，用于避免每帧触发界面重排。
    /// </summary>
    private float _lastNameWidth = -1f;

    /// <summary>
    /// 血量数字目标字高相对血条高度的比例（字高 ≈ 血条高度的 2/3）。
    /// </summary>
    private const float HealthFontHeightRatio = 2f / 3f;

    /// <summary>
    /// 英雄名字目标字高相对血条高度的比例；小兵名字略小。
    /// </summary>
    private const float HeroNameFontHeightRatio = 1f;
    private const float TroopNameFontHeightRatio = 0.7f;

    /// <summary>
    /// 字号为整数，缓存上次写入值避免每帧触发文字重排。
    /// </summary>
    private int _lastHealthFontSize = -1;
    private int _lastNameFontSize = -1;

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
        // 名字字号改由 OnLateUpdate 按距离实时计算，实现与血条一致的近大远小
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
            // 应用近距渐隐透明度：必须用 SetAlpha 而不是只写 AlphaFactor——
            // 血条填充与文字走 brush 渲染（读 Brush.GlobalAlphaFactor），只有 sprite 才读 Widget.AlphaFactor；
            // SetAlpha 两条路径都会设置，且需逐个控件调用（不会自动传播到子控件）
            float alpha = AgentVM.Alpha;
            _nameText.SetAlpha(alpha);
            _shieldBar.SetAlpha(alpha);
            _healthBar.SetAlpha(alpha);
            _healthText.SetAlpha(alpha);
            _mountBar.SetAlpha(alpha);
            // 血条宽高按 1/距离 透视缩放（固定世界尺寸：常量 1000/100），与原版 3D 徽章一样由距离决定屏幕大小
            float scale = 1f / AgentVM.Distance;
            float barWidth = 1000f * scale;
            float barHeight = 100f * scale;
            // 距离变化不足半个像素时沿用上次尺寸，避免每帧都触发 Gauntlet 布局重算
            if (Math.Abs(barWidth - _lastBarWidth) > 0.5f)
            {
                _lastBarWidth = barWidth;
                _lastBarHeight = barHeight;
                _healthBar.ScaledSuggestedWidth = barWidth;
                _healthBar.ScaledSuggestedHeight = barHeight;
            }
            // 字号跟随血条高度按距离缩放，实现与 3D 徽章一致的"世界尺寸固定、近大远小"：
            // Brush.FontSize 渲染时会乘全局 CustomScale，故这里先除掉，得到目标屏幕字高
            float uiScale = Context.CustomScale;
            if (uiScale > 0f)
            {
                // 血量数字：字高 ≈ 血条高度的 2/3
                int healthFontSize = Math.Max(1, Math.Min(50, (int)(barHeight * HealthFontHeightRatio / uiScale)));
                if (healthFontSize != _lastHealthFontSize)
                {
                    _lastHealthFontSize = healthFontSize;
                    _healthText.Brush.FontSize = healthFontSize;
                }
                // 名字：英雄/小兵按各自比例，字高同样随距离缩放
                int nameFontSize = Math.Max(1, Math.Min(50, (int)(barHeight * (_agent.IsHero ? HeroNameFontHeightRatio : TroopNameFontHeightRatio) / uiScale)));
                if (nameFontSize != _lastNameFontSize)
                {
                    _lastNameFontSize = nameFontSize;
                    _nameText.Brush.FontSize = nameFontSize;
                }
            }
            // 30 米外只留血条，隐藏名字/盾条/马条
            if (AgentVM.Distance > 30f)
            {
                _shieldBar.Hide();
                _mountBar.Hide();
                _healthText.Hide();
            }
            else
            {
                _healthText.Show();
                _healthText.ScaledSuggestedWidth = _lastBarWidth;
                _healthText.ScaledSuggestedHeight = _lastBarHeight;
                if (AgentVM.HasMount)
                {
                    _mountBar.ScaledSuggestedWidth = _lastBarWidth;
                    _mountBar.ScaledSuggestedHeight = _lastBarHeight * 0.4f;
                    _mountBar.Show();
                }
                if (AgentVM.HasShield)
                {
                    _shieldBar.ScaledSuggestedWidth = _lastBarWidth;
                    _shieldBar.ScaledSuggestedHeight = _lastBarHeight * 0.4f;
                    _shieldBar.Show();
                }
            }
            // 有名字时以名字宽度居中，否则以血条宽度居中；贴上屏幕坐标
            if (AgentVM.HasTargetName)
            {
                float nameWidth = 1000f * (1f + (1f - scale));
                if (Math.Abs(nameWidth - _lastNameWidth) > 0.5f)
                {
                    _lastNameWidth = nameWidth;
                    _nameText.ScaledSuggestedWidth = nameWidth;
                }
                ScaledPositionXOffset = AgentVM.ScreenXPosition - _lastNameWidth * 0.5f;
                ScaledPositionYOffset = AgentVM.ScreenYPosition - _nameText.ScaledSuggestedHeight;
            }
            else
            {
                ScaledPositionXOffset = AgentVM.ScreenXPosition - _lastBarWidth * 0.5f;
                ScaledPositionYOffset = AgentVM.ScreenYPosition;
            }
        }
        catch (OverflowException)
        {
        }
    }
}
