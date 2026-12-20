using MCM.Abstractions.Base.Global;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace ExpandCombatUI;

/// <summary>
/// 单位血条列表的数据源 VM：维护 Agent 到 AgentStatusVM 的映射，并周期性地把每个单位投影为屏幕坐标。
/// </summary>
public class UnitStatusVM : ViewModel
{
    /// <summary>
    /// Agent 到对应血条 VM 的映射，用于按单位快速查找。
    /// </summary>
    private Dictionary<Agent, AgentStatusVM> _agentStatusMap;

    /// <summary>
    /// 提供给界面绑定的列表，列表里每个元素会实例化一套血条。
    /// </summary>
    private MBBindingList<AgentStatusVM> _agentStatusList;

    /// <summary>
    /// 待删除名单：遍历字典时不能直接修改集合，所以先登记、稍后统一删除。
    /// </summary>
    private MBList<Agent> _removeAgentList;

    /// <summary>
    /// 战斗相机，用于计算距离和把世界坐标投影到屏幕。
    /// </summary>
    private Camera _camera;

    /// <summary>
    /// H 键切换后的全局隐藏状态。
    /// </summary>
    private bool _keyToggledHide = false;

    /// <summary>
    /// 下次刷新血条位置与可见性的时刻，用于把刷新限制在每 20 毫秒一次。
    /// </summary>
    private MissionTime _tickMissionTime;

    /// <summary>
    /// 列表型数据源属性，对应 XML 的 DataSource="{AgentStatus}"，界面为列表中的每个单位生成一套血条控件。
    /// </summary>
    [DataSourceProperty]
    public MBBindingList<AgentStatusVM> AgentStatus => _agentStatusList;

    /// <summary>
    /// 构造函数：保存战斗相机并初始化字典、界面列表和待删名单。
    /// </summary>
    public UnitStatusVM(Camera camera)
    {
        _camera = camera;
        _agentStatusMap = new Dictionary<Agent, AgentStatusVM>();
        _agentStatusList = new MBBindingList<AgentStatusVM>();
        _removeAgentList = new MBList<Agent>();
    }

    /// <summary>
    /// 由视图每帧调用：处理 H 键总开关，并每 20 毫秒刷新一次所有血条的位置与可见性。
    /// </summary>
    public void Tick()
    {
        // H 键（InputKey 35）开关总显示
        if (GlobalSettings<MCMSettings>.Instance.IsHotkeyToggleDisplay && ScreenManager.FocusedLayer.Input.IsKeyReleased((InputKey)35))
        {
            _keyToggledHide = !_keyToggledHide;
        }
        // 每 20ms 刷新一次位置与可见性
        if (_tickMissionTime.IsPast)
        {
            // 刷新内容见 RefreshAgentStatus
            RefreshAgentStatus();
            _tickMissionTime = MissionTime.MillisecondsFromNow(20f);
        }
    }

    /// <summary>
    /// 遍历所有已登记的单位：处理隐藏开关、死亡待删、跳过玩家自己、超距隐藏，
    /// 计算头顶位置并投影为屏幕坐标写入 VM，最后统一清理待删除的单位。
    /// </summary>
    private void RefreshAgentStatus()
    {
        foreach (KeyValuePair<Agent, AgentStatusVM> entry in _agentStatusMap)
        {
            Agent agent = entry.Key;
            AgentStatusVM agentStatusVM = entry.Value;
            // H 键隐藏全部血条
            if (_keyToggledHide)
            {
                agentStatusVM.IsHidden = true;
                continue;
            }
            // 死亡/离场：先登记待删，避免遍历字典时改集合
            if (agent.Health <= 0f)
            {
                RemoveAgent(agent);
                continue;
            }
            // 不给自己画血条
            if (agent.IsMainAgent && agent.IsPlayerControlled)
            {
                agentStatusVM.IsHidden = true;
                continue;
            }
            Vec3 position = agent.Position;
            agentStatusVM.Distance = position.Distance(_camera.Position);
            // 超过 MCM 设置的距离就隐藏
            if (agentStatusVM.Distance > (float)GlobalSettings<MCMSettings>.Instance.HealthBarsDistance)
            {
                agentStatusVM.IsHidden = true;
                continue;
            }
            // 抬高到头顶：骑乘 3.2m，步战 2.2m
            position.z += (agent.HasMount ? 3.2f : 2.2f);
            float screenXPosition = 0f;
            float screenYPosition = 0f;
            float depth = 0f;
            // 世界坐标投影为屏幕像素；depth < 0 表示在相机背后
            MBWindowManager.WorldToScreen(_camera, position, ref screenXPosition, ref screenYPosition, ref depth);
            if (depth >= 0f)
            {
                agentStatusVM.IsHidden = false;
                agentStatusVM.ScreenXPosition = screenXPosition;
                agentStatusVM.ScreenYPosition = screenYPosition;
                // 单位自身的数据（血量/名字）另有 2 秒节流
                agentStatusVM.Tick();
            }
            else
            {
                agentStatusVM.IsHidden = true;
            }
        }
        // 统一处理待删名单
        for (int index = _removeAgentList.Count; index > 0; index--)
        {
            Agent removedAgent = _removeAgentList[index - 1];
            if (_agentStatusMap.ContainsKey(removedAgent))
            {
                _agentStatusList.Remove(_agentStatusMap[removedAgent]);
                _agentStatusMap.Remove(removedAgent);
            }
            _removeAgentList.RemoveAt(index - 1);
        }
    }

    /// <summary>
    /// 把单位登记到待删除名单，实际从字典和界面列表移除在下一次刷新中执行。
    /// </summary>
    public void RemoveAgent(Agent agent)
    {
        _removeAgentList.Add(agent);
    }

    /// <summary>
    /// 单位受击时调用：如果打中的是坐骑则取骑手，单位在映射中时立即刷新其血量等数据。
    /// </summary>
    public void OnAgentHit(Agent agent)
    {
        Agent target = null;
        // 打马转为骑手
        if (agent.IsMount)
        {
            target = agent.RiderAgent;
        }
        else if (agent.IsHuman)
        {
            target = agent;
        }
        // 被命中的单位立即更新一次血量
        if (target != null && _agentStatusMap.ContainsKey(target))
        {
            _agentStatusMap[target].UpdateAgent();
        }
    }

    /// <summary>
    /// 单位上马时调用：单位在映射中则刷新其数据。
    /// </summary>
    public void OnAgentMount(Agent agent)
    {
        if (_agentStatusMap.ContainsKey(agent))
        {
            _agentStatusMap[agent].UpdateAgent();
        }
    }

    /// <summary>
    /// 单位下马时调用：单位在映射中则刷新其数据。
    /// </summary>
    public void OnAgentDismount(Agent agent)
    {
        if (_agentStatusMap.ContainsKey(agent))
        {
            _agentStatusMap[agent].UpdateAgent();
        }
    }

    /// <summary>
    /// 单位离场时调用：转交 RemoveAgent 登记待删。
    /// </summary>
    public void OnAgentRemoved(Agent agent)
    {
        RemoveAgent(agent);
    }

    /// <summary>
    /// 为一个合格单位创建对应的 AgentStatusVM，同时放入映射字典和界面列表，已存在则跳过。
    /// </summary>
    public void AddAgentToMap(Agent agent)
    {
        // 每个合格单位一个 AgentStatusVM；字典用于查找，列表给界面
        if (!_agentStatusMap.ContainsKey(agent))
        {
            AgentStatusVM agentStatusVM = new AgentStatusVM(in agent);
            _agentStatusMap.Add(agent, agentStatusVM);
            _agentStatusList.Add(agentStatusVM);
        }
    }

    /// <summary>
    /// 界面销毁时调用：结束所有子 VM、清空映射与相机引用，并调用基类收尾。
    /// </summary>
    public override void OnFinalize()
    {
        _agentStatusMap.ToList().ForEach((KeyValuePair<Agent, AgentStatusVM> entry) =>
        {
            entry.Value.OnFinalize();
        });
        _agentStatusMap = null;
        _camera = null;
        base.OnFinalize();
    }
}
