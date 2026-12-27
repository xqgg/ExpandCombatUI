using MCM.Abstractions.Base.Global;
using System;
using TaleWorlds.Core;
using TaleWorlds.DotNet;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace ExpandCombatUI;

/// <summary>
/// 头顶单位血条视图：MissionView 负责界面层的创建与销毁，同时通过战斗事件收集或移除需要显示血条的单位。
/// </summary>
public class UnitStatusMissionView : MissionView
{
    /// <summary>
    /// 血条列表的数据源 VM。
    /// </summary>
    private UnitStatusVM _viewModel;

    /// <summary>
    /// 承载 UnitStatus 预制体的界面层。
    /// </summary>
    private GauntletLayer _gauntletLayer;

    /// <summary>
    /// 界面层是否已经创建成功。
    /// </summary>
    private bool _initialized = false;

    /// <summary>
    /// 上次检测到的三档血条开关（友军/敌军/英雄），在界面创建时记录初始值，之后用于发现战斗中的开关切换。
    /// </summary>
    private bool _lastAllyHealthBars;
    private bool _lastEnemyHealthBars;
    private bool _lastHeroHealthBars;

    /// <summary>
    /// 每帧调用：开关变化时重扫全场单位，然后驱动数据源刷新血条位置。
    /// 游戏暂停时引擎传入的帧间隔为 0，整帧跳过，避免暂停期间仍响应 H 键切换而画面不动。
    /// </summary>
    /// <param name="deltaTime">距上一帧经过的秒数，正常运行时大于 0，暂停时为 0。</param>
    public override void OnMissionTick(float deltaTime)
    {
        base.OnMissionTick(deltaTime);
        if (!_initialized || deltaTime <= 0f)
        {
            return;
        }
        Mission.TeamCollection teams = Mission.Current.Teams;
        if (teams != null && teams.Count > 0)
        {
            CheckHealthBarSettingsChanged();
            _viewModel.Tick();
        }
    }

    /// <summary>
    /// 战斗界面初始化回调：调用 CreateUI 创建血条界面。
    /// </summary>
    public override void OnMissionScreenInitialize()
    {
        base.OnMissionScreenInitialize();
        CreateUI();
    }

    /// <summary>
    /// 获取战斗相机，创建 UnitStatusVM 与界面层，加载 UnitStatus 预制体并挂到顶层屏幕。
    /// </summary>
    private void CreateUI()
    {
        try
        {
            Camera camera = null;
            if (MissionScreen == null || (NativeObject)(object)MissionScreen.CombatCamera == (NativeObject)null)
            {
                ScreenBase topScreen = ScreenManager.TopScreen;
                MissionScreen missionScreen = (MissionScreen)(object)((topScreen is MissionScreen) ? topScreen : null);
                if (missionScreen == null)
                {
                    return;
                }
                camera = missionScreen.CombatCamera;
            }
            else
            {
                camera = MissionScreen.CombatCamera;
            }
            // 排序沿用 ViewOrderPriority
            _viewModel = new UnitStatusVM(camera);
            _gauntletLayer = new GauntletLayer("GauntletLayer", base.ViewOrderPriority, false);
            _gauntletLayer.LoadMovie("UnitStatus", _viewModel);
            ScreenManager.TopScreen.AddLayer(_gauntletLayer);
            // 界面创建时记录开关初始值，之后只对比变化，避免开场误触发重扫
            SnapshotHealthBarSettings();
            _initialized = true;
        }
        catch (Exception ex)
        {
            // 记录异常，避免界面初始化失败时没有任何线索
            ModLog.Error("UnitStatusMissionView.CreateUI", ex);
        }
    }

    /// <summary>
    /// 战斗界面销毁回调：调用 DestroyUI 清理血条界面。
    /// </summary>
    public override void OnMissionScreenFinalize()
    {
        base.OnMissionScreenFinalize();
        DestroyUI();
    }

    /// <summary>
    /// 移除界面层、结束数据源并清空引用，重置初始化标记。
    /// </summary>
    private void DestroyUI()
    {
        if (_initialized)
        {
            MissionScreen.RemoveLayer(_gauntletLayer);
            _viewModel.OnFinalize();
            _viewModel = null;
            _gauntletLayer = null;
            _initialized = false;
        }
    }

    /// <summary>
    /// 单位出场回调：界面已经初始化时尝试把该单位加入血条显示。
    /// </summary>
    public override void OnAgentBuild(Agent agent, Banner banner)
    {
        base.OnAgentBuild(agent, banner);
        if (_initialized)
        {
            // 单位出场时按 MCM 开关筛选是否显示血条
            AddAgent(agent);
        }
    }

    /// <summary>
    /// 判断单位是否命中当前的血条显示开关（友军、敌军、英雄任一）。
    /// </summary>
    private static bool IsAgentAllowedBySettings(Agent agent)
    {
        MCMSettings settings = GlobalSettings<MCMSettings>.Instance;
        bool isPlayerAlly = agent.Team.IsPlayerAlly;
        return (settings.IsAllyHealthBars && isPlayerAlly)
            || (settings.IsEnemyHealthBars && !isPlayerAlly)
            || (settings.IsHeroHealthBars && agent.IsHero);
    }

    /// <summary>
    /// 判断单位是否满足血条显示条件（人形且有队伍，并命中友军、敌军、英雄任一开关），满足则加入数据源。
    /// 返回是否满足条件并已确保在数据源中。
    /// </summary>
    private bool AddAgent(Agent agent)
    {
        if (agent != null && agent.IsHuman && agent.Team != null && agent.Team.Mission != null && IsAgentAllowedBySettings(agent))
        {
            _viewModel.AddAgentToMap(agent);
            return true;
        }
        return false;
    }

    /// <summary>
    /// 记录当前三档血条开关，供 OnMissionTick 对比是否在战斗中发生变化。
    /// </summary>
    private void SnapshotHealthBarSettings()
    {
        MCMSettings settings = GlobalSettings<MCMSettings>.Instance;
        _lastAllyHealthBars = settings.IsAllyHealthBars;
        _lastEnemyHealthBars = settings.IsEnemyHealthBars;
        _lastHeroHealthBars = settings.IsHeroHealthBars;
    }

    /// <summary>
    /// 检测三档血条开关是否在战斗中发生变化；变化时重扫全场单位，
    /// 新允许的单位立即加入，不再允许的单位走延迟删除，使切换即时生效。
    /// </summary>
    private void CheckHealthBarSettingsChanged()
    {
        MCMSettings settings = GlobalSettings<MCMSettings>.Instance;
        bool ally = settings.IsAllyHealthBars;
        bool enemy = settings.IsEnemyHealthBars;
        bool hero = settings.IsHeroHealthBars;
        if (ally == _lastAllyHealthBars && enemy == _lastEnemyHealthBars && hero == _lastHeroHealthBars)
        {
            return;
        }
        _lastAllyHealthBars = ally;
        _lastEnemyHealthBars = enemy;
        _lastHeroHealthBars = hero;
        RefreshAgentRegistration();
    }

    /// <summary>
    /// 按当前开关重扫全场单位：满足条件的补进数据源，不满足的登记删除。
    /// 已死亡的单位跳过，交给常规的死亡清理流程处理。
    /// </summary>
    private void RefreshAgentRegistration()
    {
        if (_viewModel == null || Mission.Current == null)
        {
            return;
        }
        foreach (Agent agent in Mission.Current.Agents)
        {
            if (agent == null || !agent.IsHuman || agent.Health <= 0f || agent.Team == null || agent.Team.Mission == null)
            {
                continue;
            }
            if (IsAgentAllowedBySettings(agent))
            {
                _viewModel.AddAgentToMap(agent);
            }
            else
            {
                _viewModel.OnAgentRemoved(agent);
            }
        }
    }

    /// <summary>
    /// 单位离场回调：登记到待删除名单，实际删除在下一次刷新中执行。
    /// </summary>
    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
    {
        base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);
        if (_initialized)
        {
            // 单位离场只登记待删，真正删除在下一次 20ms 刷新里做
            _viewModel.OnAgentRemoved(affectedAgent);
        }
    }

    /// <summary>
    /// 单位受击回调：补加界面初始化之前就已出场而漏掉的单位，并立即刷新对应血条数据；
    /// 打中坐骑时按骑手处理，刷新的是骑手血条（含坐骑血量）。
    /// </summary>
    public override void OnAgentHit(Agent affectedAgent, Agent affectorAgent, in MissionWeapon affectorWeapon, in Blow blow, in AttackCollisionData attackCollisionData)
    {
        base.OnAgentHit(affectedAgent, affectorAgent, in affectorWeapon, in blow, in attackCollisionData);
        if (!_initialized || affectedAgent == null)
        {
            return;
        }
        // 打中坐骑时归属骑手：坐骑本身不入表，只补加并刷新骑手
        Agent target = affectedAgent.IsMount ? affectedAgent.RiderAgent : affectedAgent;
        if (target != null)
        {
            // 已登记的单位会被跳过，只补加漏掉的
            AddAgent(target);
        }
        // 是否在映射表中由 OnAgentHit 内部判断，不在表里（如被开关过滤）则直接跳过
        _viewModel.OnAgentHit(affectedAgent);
    }

    /// <summary>
    /// 单位上马回调：刷新该单位的数据，更新坐骑血条显示。
    /// </summary>
    public override void OnAgentMount(Agent agent)
    {
        base.OnAgentMount(agent);
        if (_initialized)
        {
            // 上下马后刷新一次，更新坐骑血条
            _viewModel.OnAgentMount(agent);
        }
    }

    /// <summary>
    /// 单位下马回调：刷新该单位的数据，隐藏坐骑血条。
    /// </summary>
    public override void OnAgentDismount(Agent agent)
    {
        base.OnAgentDismount(agent);
        if (_initialized)
        {
            _viewModel.OnAgentDismount(agent);
        }
    }
}
