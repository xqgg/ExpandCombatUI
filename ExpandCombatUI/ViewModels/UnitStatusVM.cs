using MCM.Abstractions.Base.Global;
using System;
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
    /// 界面列表里第一个英雄 VM 的下标（同时也是普通单位 VM 的数量）。
    /// 列表始终按“普通单位在前、英雄在后”排列，英雄血条和名字最后绘制，压在其他单位上方。
    /// </summary>
    private int _heroStartIndex;

    /// <summary>
    /// 战斗相机，用于计算距离和把世界坐标投影到屏幕。
    /// </summary>
    private Camera _camera;

    /// <summary>
    /// H 键切换后的全局隐藏状态。
    /// </summary>
    private bool _keyToggledHide = false;

    /// <summary>
    /// 近距离渐隐的隐藏距离（米）：小于等于该距离时完全透明并隐藏，与原版单位徽章一致。
    /// </summary>
    private const float NearFadeHideDistance = 1.5f;

    /// <summary>
    /// 近距离渐隐的结束距离（米）：达到该距离时完全显示。
    /// </summary>
    private const float NearFadeFullDistance = 8f;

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
    /// 由视图每帧调用：处理 H 键总开关，并每帧刷新所有血条的位置与可见性，保证与当前帧相机同步。
    /// </summary>
    public void Tick()
    {
        // H 键（InputKey 35）开关总显示
        if (GlobalSettings<MCMSettings>.Instance.IsHotkeyToggleDisplay)
        {
            if (ScreenManager.FocusedLayer.Input.IsKeyReleased((InputKey)35))
            {
                _keyToggledHide = !_keyToggledHide;
            }
        }
        else
        {
            // 关闭热键选项时解除 H 键隐藏，避免血条被锁死在隐藏状态
            _keyToggledHide = false;
        }
        // 每帧刷新一次位置与可见性（不再做 20ms 节流，避免与渲染帧率不同步导致拖影）
        RefreshAgentStatus();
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
            // 名称显示开关对可见和隐藏单位都每帧同步，避免隐藏期间切换开关后重新显示时沿用旧状态
            agentStatusVM.SyncNameDisplay();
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
            // 屏幕定位锚点：用眼睛骨骼位置，跟随人物实际动作（蹲伏、挥砍、上下马等）；比脚底逻辑坐标 + 固定高度更贴合模型
            Vec3 position = agent.GetEyeGlobalPosition();
            // 略高于头顶，避免与人物模型重叠
            position.z += 0.5f;
            // 缩放距离（血条宽高、字号、MCM 距离过滤）改用脚底位置 + 固定高度：
            // 眼睛骨骼随走路/奔跑/挥砍上下晃动，直接拿它算距离会让缩放与字号跟着逐帧抖动；
            // 脚底位置只随真实位移平滑变化，不受动画骨骼晃动影响
            Vec3 scalePosition = agent.Position;
            scalePosition.z += 1.5f;
            agentStatusVM.Distance = scalePosition.Distance(_camera.Position);
            // 超过 MCM 设置的距离就隐藏
            if (agentStatusVM.Distance > (float)GlobalSettings<MCMSettings>.Instance.HealthBarsDistance)
            {
                agentStatusVM.IsHidden = true;
                continue;
            }
            // 渐隐只作用于友军，与本体阵营徽章一致（FriendlyTroopsBannerOpacity）：
            // 敌人血条是近身接敌时的核心信息，必须始终清晰，不做距离渐隐
            agentStatusVM.Alpha = 1f;
            if (agent.Team.IsPlayerAlly)
            {
                // 渐隐距离与本体阵营徽章（MissionAgentLabelView.SetBannerHighlightVisibility）一致：
                // 取脚底 + 2m 到相机的距离，不用屏幕锚点，否则头部高度差会让渐隐时机与徽章不同步
                Vec3 labelPosition = agent.Position;
                labelPosition.z += 2f;
                float labelDistance = labelPosition.Distance(_camera.Position);
                // 1.5 米内完全透明并隐藏，1.5~8 米线性渐显（原版为严格小于）
                if (labelDistance < NearFadeHideDistance)
                {
                    agentStatusVM.IsHidden = true;
                    continue;
                }
                agentStatusVM.Alpha = Math.Min(1f, (labelDistance - NearFadeHideDistance) / (NearFadeFullDistance - NearFadeHideDistance));
            }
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
                AgentStatusVM removedVM = _agentStatusMap[removedAgent];
                _agentStatusMap.Remove(removedAgent);
                int removedIndex = _agentStatusList.IndexOf(removedVM);
                if (removedIndex >= 0)
                {
                    _agentStatusList.RemoveAt(removedIndex);
                    if (removedIndex < _heroStartIndex)
                    {
                        _heroStartIndex--;
                    }
                }
                // 移除后让 VM 释放对 Agent 的引用并收尾
                removedVM.OnFinalize();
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
            if (agent.IsHero)
            {
                // 英雄追加到末尾，绘制时位于其他单位之上
                _agentStatusList.Add(agentStatusVM);
            }
            else
            {
                // 普通单位插在英雄区块之前，保持英雄始终排在列表末尾
                _agentStatusList.Insert(_heroStartIndex, agentStatusVM);
                _heroStartIndex++;
            }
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
