using System;
using MCM.Abstractions.Base.Global;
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
    /// 上一次实际写入的渐隐透明度，-1 表示尚未写入；用于避免透明度未变时每帧重复 SetAlpha。
    /// </summary>
    private float _lastAlpha = -1f;

    /// <summary>
    /// 玩家所在队伍的血条主色（0xAARRGGBB）。
    /// </summary>
    private const uint PlayerTeamHealthColor = 0xFF31990F;

    /// <summary>
    /// 友方其他队伍的血条主色（0xAARRGGBB）。
    /// </summary>
    private const uint AllyHealthColor = 0xFF618AF6;

    /// <summary>
    /// 敌军血条主色（0xAARRGGBB）。
    /// </summary>
    private const uint EnemyHealthColor = 0xFF963628;

    /// <summary>
    /// 友方名字颜色（0xAARRGGBB）。
    /// </summary>
    private const uint AllyNameColor = 0xFF61ABE9;

    /// <summary>
    /// 敌军名字颜色（0xAARRGGBB）。
    /// </summary>
    private const uint EnemyNameColor = 0xFFCC4435;

    /// <summary>
    /// 血量数字目标字高相对血条高度的比例（字高 ≈ 血条高度的 2/3）。
    /// </summary>
    private const float HealthFontHeightRatio = 2f / 3f;

    /// <summary>
    /// 英雄名字缩放基准距离（米）：缩放开启时，该距离处字高等于基础字号；近处放大、远处缩小。
    /// </summary>
    private const float HeroNameScaleReferenceDistance = 6f;

    /// <summary>
    /// 英雄名字缩放系数下限/上限：远处最小缩到 0.25 倍，近处最多放大到 3 倍。
    /// </summary>
    private const float HeroNameScaleMinFactor = 0.25f;
    private const float HeroNameScaleMaxFactor = 3f;

    /// <summary>
    /// 英雄名字字号滞回阈值（UI 单位）：与血量数字相同，避免整数名字字号在边界处来回跳。
    /// </summary>
    private const float NameFontSizeHysteresis = 1.0f;

    /// <summary>
    /// 名字控件高度相对字号的倍数，让大字不被裁切、名字底边仍贴着目标头顶屏幕坐标。
    /// </summary>
    private const float NameHeightPerFontSize = 1.4f;

    /// <summary>
    /// 血量数字字号滞回阈值：目标字号与当前字号相差超过该值才切换。
    /// 阈值 1 对应每次只跳 1px（从 5 升到 6 需字高 &gt; 6.0，降回 5 需字高 &lt; 5.0），
    /// 档位细分且与血条比例最贴近。
    /// </summary>
    private const float HealthFontSizeHysteresis = 1.0f;

    /// <summary>
    /// 血条缩放所用距离的平滑时间常数（秒）。残存的逐帧抖动会被指数滑动平均滤掉；
    /// 过大则快速接近/远离时缩放明显滞后。
    /// </summary>
    private const float DistanceSmoothTime = 0.25f;

    /// <summary>
    /// 平滑后的距离，-1 表示尚未初始化（首帧或重新显示时直接取原始距离）。
    /// </summary>
    private float _smoothedDistance = -1f;

    /// <summary>
    /// 字号为整数，缓存上次写入值避免每帧触发文字重排。
    /// </summary>
    private int _lastHealthFontSize = -1;
    private int _lastNameFontSize = -1;

    /// <summary>
    /// 上一次读取到的英雄名字相关 MCM 设置：设置变化时强制重新应用字号，保证滑块改 1px 也即时生效。
    /// </summary>
    private int _lastNameBaseSize = -1;
    private bool _lastNameScalingEnabled;
    private int _lastNameScaleStrength = -1;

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
            // 控件可能被列表复用给另一个单位，切换数据源时重置平滑与字号缓存
            if (_agentVM != value)
            {
                _smoothedDistance = -1f;
                _lastHealthFontSize = -1;
                _lastNameFontSize = -1;
            }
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
            healthColorValue = ((!_agent.Team.IsPlayerTeam) ? AllyHealthColor : PlayerTeamHealthColor);
        }
        else
        {
            healthColorValue = EnemyHealthColor;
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
                nameColorValue = AllyNameColor;
            }
        }
        else
        {
            nameColorValue = EnemyNameColor;
        }
        // 名字颜色：队友与敌军分别取色；自己不改默认
        if (nameColorValue != 0)
        {
            _nameText.Brush.DefaultStyle.FontColor = Color.FromUint(nameColorValue);
        }
    }

    /// <summary>
    /// 每帧调用：根据 VM 的距离缩放血条尺寸，30 米外隐藏血量数字、盾条和坐骑条，
    /// 并把控件偏移设为 VM 提供的屏幕坐标（有名字时以名字宽度居中）。
    /// </summary>
    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
        // 都隐藏了就不更新（保留平滑状态：短暂遮挡后重新显示可平滑接续，不会跳一下）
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
            if (_lastAlpha < 0f || Math.Abs(alpha - _lastAlpha) > 0.01f)
            {
                _lastAlpha = alpha;
                _nameText.SetAlpha(alpha);
                _shieldBar.SetAlpha(alpha);
                _healthBar.SetAlpha(alpha);
                _healthText.SetAlpha(alpha);
                _mountBar.SetAlpha(alpha);
            }
            // 血条宽高按 1/距离 透视缩放（固定世界尺寸：常量 1000/100），与原版 3D 徽章一样由距离决定屏幕大小。
            // 先对距离做短时指数平滑，滤掉残存的逐帧抖动，避免缩放与字号在阈值附近来回闪
            float rawDistance = AgentVM.Distance;
            if (_smoothedDistance < 0f || rawDistance <= 0f)
            {
                _smoothedDistance = rawDistance;
            }
            else
            {
                float smoothAlpha = (dt > 0f && dt < 0.25f) ? (float)(1.0 - Math.Exp(-dt / DistanceSmoothTime)) : 0.06f;
                _smoothedDistance += (rawDistance - _smoothedDistance) * smoothAlpha;
            }
            float safeDistance = Math.Max(_smoothedDistance, 0.01f);
            float scale = 1f / safeDistance;
            float barWidth = 1000f * scale;
            float barHeight = 100f * scale;
            // 距离变化不足半个像素时沿用上次尺寸，避免每帧都触发 Gauntlet 布局重算
            if (Math.Abs(barWidth - _lastBarWidth) > 0.5f)
            {
                _lastBarWidth = barWidth;
                _lastBarHeight = barHeight;
                _healthBar.ScaledSuggestedWidth = barWidth;
                _healthBar.ScaledSuggestedHeight = barHeight;
                // 文字和副条尺寸由同一组宽高派生，跟血条一起更新，避免每帧重复写入
                _healthText.ScaledSuggestedWidth = barWidth;
                _healthText.ScaledSuggestedHeight = barHeight;
                _mountBar.ScaledSuggestedWidth = barWidth;
                _mountBar.ScaledSuggestedHeight = barHeight * 0.4f;
                _shieldBar.ScaledSuggestedWidth = barWidth;
                _shieldBar.ScaledSuggestedHeight = barHeight * 0.4f;
            }
            // 字号跟随血条高度按距离缩放，实现与 3D 徽章一致的"世界尺寸固定、近大远小"：
            // Brush.FontSize 渲染时会乘全局 CustomScale，故这里先除掉，得到目标屏幕字高
            float uiScale = Context.CustomScale;
            if (uiScale > 0f)
            {
                // 血量数字：字高 ≈ 血条高度的 2/3，按平滑后的距离缩放；四舍五入并加滞回，减少整数字号在边界处来回闪烁
                float healthFontHeight = _lastBarHeight * HealthFontHeightRatio / uiScale;
                int healthFontSize = Math.Max(1, Math.Min(50, (int)Math.Round(healthFontHeight)));
                if (_lastHealthFontSize < 0 || (healthFontSize != _lastHealthFontSize && Math.Abs(healthFontHeight - _lastHealthFontSize) > HealthFontSizeHysteresis))
                {
                    _lastHealthFontSize = healthFontSize;
                    _healthText.Brush.FontSize = healthFontSize;
                }
                // 英雄名字：按 MCM 设置计算目标字高（屏幕像素，再按 UI 缩放折算为字号）
                MCMSettings settings = GlobalSettings<MCMSettings>.Instance;
                if (settings.HeroNameBaseFontSize != _lastNameBaseSize
                    || settings.IsHeroNameScaleWithDistance != _lastNameScalingEnabled
                    || settings.HeroNameScaleStrength != _lastNameScaleStrength)
                {
                    // 设置变化时强制重新应用，保证基础字号改 1px 也能即时生效
                    _lastNameBaseSize = settings.HeroNameBaseFontSize;
                    _lastNameScalingEnabled = settings.IsHeroNameScaleWithDistance;
                    _lastNameScaleStrength = settings.HeroNameScaleStrength;
                    _lastNameFontSize = -1;
                }
                float namePixelHeight = settings.HeroNameBaseFontSize;
                if (settings.IsHeroNameScaleWithDistance && settings.HeroNameScaleStrength > 0)
                {
                    // 距基准距离越近字越大、越远越小，再按缩放强度与基础字号插值；系数有上下限，避免极端字号
                    float distanceFactor = Math.Max(HeroNameScaleMinFactor, Math.Min(HeroNameScaleMaxFactor, HeroNameScaleReferenceDistance / safeDistance));
                    float scaleStrength = settings.HeroNameScaleStrength / 100f;
                    namePixelHeight *= 1f + scaleStrength * (distanceFactor - 1f);
                }
                float nameFontHeight = namePixelHeight / uiScale;
                int nameFontSize = Math.Max(1, (int)Math.Round(nameFontHeight));
                if (_lastNameFontSize < 0 || (nameFontSize != _lastNameFontSize && Math.Abs(nameFontHeight - _lastNameFontSize) > NameFontSizeHysteresis))
                {
                    _lastNameFontSize = nameFontSize;
                    _nameText.Brush.FontSize = nameFontSize;
                    // 字号变大时名字框同步加高，避免大字被裁切，同时保持名字底边贴着屏幕坐标
                    _nameText.ScaledSuggestedHeight = Math.Max(1f, nameFontSize * NameHeightPerFontSize);
                }
            }
            // 30 米外隐藏血量数字、盾条、坐骑条（名字保留）
            if (AgentVM.Distance > 30f)
            {
                _shieldBar.Hide();
                _mountBar.Hide();
                _healthText.Hide();
            }
            else
            {
                _healthText.Show();
                if (AgentVM.HasMount)
                {
                    _mountBar.Show();
                }
                if (AgentVM.HasShield)
                {
                    _shieldBar.Show();
                }
            }
            // 有名字时以名字宽度居中，否则以血条宽度居中；贴上屏幕坐标
            if (AgentVM.HasTargetName)
            {
                // 名字框宽度固定取 1000，与字号无关，仅用于把名字控件中心对准屏幕坐标
                float nameWidth = 1000f;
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
        catch (Exception ex)
        {
            // 记录异常，避免血条控件更新出错时没有任何线索
            ModLog.Error("AgentStatusWidget.OnLateUpdate", ex);
        }
    }
}
