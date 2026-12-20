using MCM.Abstractions.Base.Global;
using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// 屏幕顶部双方兵力统计逻辑：分别统计攻击方与防守方的在场、阵亡、昏迷、溃逃人数并刷新文本。
/// </summary>
public class BattleInfoLogic : MissionLogic
{
    /// <summary>
    /// 语言键：在场人数（英文默认文本 Remaining）。
    /// </summary>
    private const string ActiveLabelKey = "{=excmb_BattleInfo_Remaining}Remaining";

    /// <summary>
    /// 语言键：阵亡人数（英文默认文本 Dead）。
    /// </summary>
    private const string KilledLabelKey = "{=excmb_BattleInfo_Dead}Dead";

    /// <summary>
    /// 语言键：昏迷人数（英文默认文本 Wounded）。
    /// </summary>
    private const string UnconsciousLabelKey = "{=excmb_BattleInfo_Wounded}Wounded";

    /// <summary>
    /// 语言键：溃逃人数（英文默认文本 Routed）。
    /// </summary>
    private const string FledLabelKey = "{=excmb_BattleInfo_Routed}Routed";

    /// <summary>
    /// 顶部兵力文本的 VM。
    /// </summary>
    private BattleInfoDisplayVM _battleInfoDisplayVM;

    /// <summary>
    /// 攻击方已离场单位的分桶表，键为 AgentState（2 溃逃、3 昏迷、4 阵亡），用集合去重计数。
    /// </summary>
    private Dictionary<AgentState, List<Agent>> _attackerOutcomeAgents = new Dictionary<AgentState, List<Agent>>();

    /// <summary>
    /// 防守方已离场单位的分桶表，结构与攻击方相同。
    /// </summary>
    private Dictionary<AgentState, List<Agent>> _defenderOutcomeAgents = new Dictionary<AgentState, List<Agent>>();

    /// <summary>
    /// 上次统计时的 Agent 总数，用于只在数量变化时重新统计。
    /// </summary>
    private int _lastAgentCount = 0;

    /// <summary>
    /// 战斗开始后调用：创建兵力显示 VM，并初始化两张分桶表中的各个状态集合。
    /// </summary>
    public override void AfterStart()
    {
        _battleInfoDisplayVM = new BattleInfoDisplayVM();
        // 2=溃逃 3=昏迷 4=阵亡，按状态分桶用于去重计数
        _attackerOutcomeAgents[(AgentState)2] = new List<Agent>();
        _attackerOutcomeAgents[(AgentState)3] = new List<Agent>();
        _attackerOutcomeAgents[(AgentState)4] = new List<Agent>();
        _defenderOutcomeAgents[(AgentState)2] = new List<Agent>();
        _defenderOutcomeAgents[(AgentState)3] = new List<Agent>();
        _defenderOutcomeAgents[(AgentState)4] = new List<Agent>();
    }

    /// <summary>
    /// 每帧调用：开启显示且场上 Agent 数量变化时重新统计兵力并刷新文本；关闭显示时清空文本。
    /// </summary>
    public override void OnMissionTick(float dt)
    {
        try
        {
            if (GlobalSettings<MCMSettings>.Instance.IsDisplayBattleInfo)
            {
                // 数量变化才重算，避免每帧遍历所有单位
                if (Mission.Current.Agents.Count != _lastAgentCount)
                {
                    string attackerInfo;
                    string defenderInfo;
                    GetTroopBattleInfo(out attackerInfo, out defenderInfo);
                    _battleInfoDisplayVM.AttackerValue = attackerInfo;
                    _battleInfoDisplayVM.DefenderValue = defenderInfo;
                    _lastAgentCount = Mission.Current.Agents.Count;
                }
            }
            else
            {
                // 关闭显示时清空文本，并重置计数缓存，保证重新开启后第一帧就会刷新
                _battleInfoDisplayVM.AttackerValue = "";
                _battleInfoDisplayVM.DefenderValue = "";
                _lastAgentCount = -1;
            }
        }
        catch (Exception)
        {
            // 忽略异常，避免单帧统计出错打断顶部兵力刷新
        }
    }

    /// <summary>
    /// 遍历当前战斗的所有 Agent，按队伍和状态统计在场人数并累计各状态集合，
    /// 分别输出攻击方与防守方兵力文本（中间的分隔符由界面层固定显示）。
    /// </summary>
    private void GetTroopBattleInfo(out string attackerInfo, out string defenderInfo)
    {
        int attackerActiveCount = 0;
        int defenderActiveCount = 0;
        foreach (Agent agent in Mission.Current.AllAgents)
        {
            // 跳过坐骑和无队伍的 Agent
            if (agent.IsMount || agent.Team == null)
            {
                continue;
            }
            Dictionary<AgentState, List<Agent>> outcomeAgents = (agent.Team.IsAttacker ? _attackerOutcomeAgents : _defenderOutcomeAgents);
            AgentState state = agent.State;
            switch ((int)state)
            {
                // 1=Active 在场：直接累加
                case 1:
                    if (agent.Team.IsAttacker)
                    {
                        attackerActiveCount++;
                    }
                    else
                    {
                        defenderActiveCount++;
                    }
                    break;
                // 4/3/2 各自放进桶里并去重
                case 4:
                    if (!outcomeAgents[(AgentState)4].Contains(agent))
                    {
                        outcomeAgents[(AgentState)4].Add(agent);
                    }
                    break;
                case 3:
                    if (!outcomeAgents[(AgentState)3].Contains(agent))
                    {
                        outcomeAgents[(AgentState)3].Add(agent);
                    }
                    break;
                case 2:
                    if (!outcomeAgents[(AgentState)2].Contains(agent))
                    {
                        outcomeAgents[(AgentState)2].Add(agent);
                    }
                    break;
            }
        }
        // 使用原版内置文本键获取当前语言下的统计项标签
        string activeLabel = new TextObject(ActiveLabelKey, null).ToString();
        string killedLabel = new TextObject(KilledLabelKey, null).ToString();
        string unconsciousLabel = new TextObject(UnconsciousLabelKey, null).ToString();
        string fledLabel = new TextObject(FledLabelKey, null).ToString();

        // 攻击方从左到右为 在场/阵亡/昏迷/溃逃，防守方按镜像顺序 溃逃/昏迷/阵亡/在场 排列，
        // 使靠近中线 VS 的两侧都是“在场”，向外依次镜像对称
        attackerInfo = string.Join("  ",
            $"{activeLabel}:{attackerActiveCount}",
            $"{killedLabel}:{_attackerOutcomeAgents[(AgentState)4].Count}",
            $"{unconsciousLabel}:{_attackerOutcomeAgents[(AgentState)3].Count}",
            $"{fledLabel}:{_attackerOutcomeAgents[(AgentState)2].Count}");

        defenderInfo = string.Join("  ",
            $"{fledLabel}:{_defenderOutcomeAgents[(AgentState)2].Count}",
            $"{unconsciousLabel}:{_defenderOutcomeAgents[(AgentState)3].Count}",
            $"{killedLabel}:{_defenderOutcomeAgents[(AgentState)4].Count}",
            $"{activeLabel}:{defenderActiveCount}");
    }
}
