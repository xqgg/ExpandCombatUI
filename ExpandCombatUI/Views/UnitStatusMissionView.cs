using System;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Core;
using TaleWorlds.DotNet;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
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
	private UnitStatusVM _dataSource;

	/// <summary>
	/// 承载 UnitStatus 预制体的界面层。
	/// </summary>
	private GauntletLayer _gauntletLayer;

	/// <summary>
	/// 界面层是否已经创建成功。
	/// </summary>
	private bool _initialized = false;

	/// <summary>
	/// 每帧调用：只有队伍已就绪且屏幕存在焦点层时，才驱动数据源刷新血条位置。
	/// </summary>
	public override void OnMissionTick(float dt)
	{
		base.OnMissionTick(dt);
		Mission.TeamCollection teams = Mission.Current.Teams;
		if (teams != null && teams.Count > 0 && ScreenManager.FocusedLayer != null)
		{
			_dataSource.Tick();
		}
	}

	/// <summary>
	/// 战斗界面初始化回调：调用 UnitStatusInitialize 创建血条界面。
	/// </summary>
	public override void OnMissionScreenInitialize()
	{
		base.OnMissionScreenInitialize();
		UnitStatusInitialize();
	}

	/// <summary>
	/// 获取战斗相机，创建 UnitStatusVM 与界面层，加载 UnitStatus 预制体并挂到顶层屏幕。
	/// </summary>
	public void UnitStatusInitialize()
	{
		try
		{
			Camera val = null;
			if (MissionScreen == null || (NativeObject)(object)MissionScreen.CombatCamera == (NativeObject)null)
			{
				ScreenBase topScreen = ScreenManager.TopScreen;
				MissionScreen val2 = (MissionScreen)(object)((topScreen is MissionScreen) ? topScreen : null);
				if (val2 == null)
				{
					return;
				}
				val = val2.CombatCamera;
			}
			else
			{
				val = MissionScreen.CombatCamera;
			}
			// 排序沿用 ViewOrderPriority
			_dataSource = new UnitStatusVM(val);
			_gauntletLayer = new GauntletLayer("GauntletLayer", base.ViewOrderPriority, false);
			_gauntletLayer.LoadMovie("UnitStatus", _dataSource);
			ScreenManager.TopScreen.AddLayer(_gauntletLayer);
			_initialized = true;
		}
		catch (Exception)
		{
			// 忽略异常，避免界面初始化失败打断整场战斗
		}
	}

	/// <summary>
	/// 战斗界面销毁回调：调用 UnitStatusFinalize 清理血条界面。
	/// </summary>
	public override void OnMissionScreenFinalize()
	{
		base.OnMissionScreenFinalize();
		UnitStatusFinalize();
	}

	/// <summary>
	/// 移除界面层、结束数据源并清空引用，重置初始化标记。
	/// </summary>
	public void UnitStatusFinalize()
	{
		if (_initialized)
		{
			MissionScreen.RemoveLayer(_gauntletLayer);
			_dataSource.OnFinalize();
			_dataSource = null;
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
	/// 判断单位是否满足血条显示条件（人形且有队伍，并命中友军、敌军、英雄任一开关），满足则加入数据源。
	/// 返回是否成功加入。
	/// </summary>
	private bool AddAgent(Agent agent)
	{
		if (agent != null && agent.IsHuman && agent.Team != null && agent.Team.Mission != null)
		{
			bool isPlayerAlly = agent.Team.IsPlayerAlly;
			// 过滤：人形且有队伍；友军/敌军/英雄任一开关命中即加入（& 按位与，布尔下同 &&）
			if ((GlobalSettings<MCMSettings>.Instance.IsAllyHealthBars & isPlayerAlly) || (GlobalSettings<MCMSettings>.Instance.IsEnemyHealthBars && !isPlayerAlly) || (GlobalSettings<MCMSettings>.Instance.IsHeroHealthBars && agent.IsHero))
			{
				_dataSource.AddAgentToMap(agent);
				return true;
			}
		}
		return false;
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
			_dataSource.OnAgentRemoved(affectedAgent);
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
		_dataSource.OnAgentHit(affectedAgent);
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
			_dataSource.OnAgentMount(agent);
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
			_dataSource.OnAgentDismount(agent);
		}
	}
}
