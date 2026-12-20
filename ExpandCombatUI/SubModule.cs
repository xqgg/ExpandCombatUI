using System;
using SandBox.Tournaments.MissionLogics;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;

namespace ExpandCombatUI;

/// <summary>
/// 模组入口：游戏启动时按 SubModule.xml 的配置反射实例化，战斗创建时向 Mission 挂载各个功能组件。
/// </summary>
public class SubModule : MBSubModuleBase
{
    /// <summary>
    /// 每场战斗创建时回调一次：只处理普通战斗，挂载目标状态、玩家状态、单位血条、顶部兵力四个组件。
    /// </summary>
    public override void OnMissionBehaviorInitialize(Mission mission)
    {
        base.OnMissionBehaviorInitialize(mission);
        // 只处理普通战斗（Combat=0），排除竞技场(1)与无战斗(2)场景
        if ((int)mission.CombatType <= 0)
        {
            // 命中目标状态面板（事件驱动）
            mission.AddMissionBehavior(new TargetEnemyStatusLogic());
            // 玩家自身血量/盾/坐骑状态面板
            mission.AddMissionBehavior(new PlayerStatusLogic());
            // 头顶单位血条：MissionView 带界面层，用工厂创建并绑定到本场战斗
            mission.AddMissionBehavior(ViewCreatorManager.CreateMissionView<UnitStatusMissionView>(false, mission, Array.Empty<object>()));
            // 锦标赛或带离开逻辑的任务场景不显示顶部兵力
            if (!mission.HasMissionBehavior<TournamentBehavior>() && !mission.HasMissionBehavior<BasicLeaveMissionLogic>())
            {
                mission.AddMissionBehavior(new BattleInfoLogic());
            }
        }
    }

    /// <summary>
    /// 主菜单出现前回调一次：在左上角显示模组加载成功的绿色提示。
    /// </summary>
    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        base.OnBeforeInitialModuleScreenSetAsRoot();
        // 启动提示；键 excmb_ModLoaded 由 CNs 语言包提供中文，其他语言回退到英文文本
        InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=excmb_ModLoaded}ExpandCombatUI loaded!", null).ToString(), Colors.Green));
    }
}
