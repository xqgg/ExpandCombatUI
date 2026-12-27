using MCM.Abstractions.Base.Global;
using System;
using System.Collections.Generic;
using System.Text;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace ExpandCombatUI;

/// <summary>
/// 命中目标状态逻辑：玩家本人或坐骑命中敌人后在屏幕上显示该敌人的状态面板，
/// 命中后保留 10 秒，目标阵亡后保留 3 秒；目标血量变化时由事件立即刷新，其余数据每秒刷新一次兜底。
/// </summary>
public class TargetEnemyStatusLogic : MissionLogic
{
    /// <summary>
    /// 语言键：总护甲（英文默认文本 Total Armor）。
    /// </summary>
    private const string ArmorTotalKey = "{=excmb_Armor_Total}Total Armor";

    /// <summary>
    /// 语言键：头部护甲（英文默认文本 Head Armor）。
    /// </summary>
    private const string ArmorHeadKey = "{=excmb_Armor_Head}Head Armor";

    /// <summary>
    /// 语言键：身体护甲（英文默认文本 Body Armor）。
    /// </summary>
    private const string ArmorBodyKey = "{=excmb_Armor_Body}Body Armor";

    /// <summary>
    /// 语言键：手臂护甲（英文默认文本 Arm Armor）。
    /// </summary>
    private const string ArmorArmKey = "{=excmb_Armor_Arm}Arm Armor";

    /// <summary>
    /// 语言键：腿部护甲（英文默认文本 Leg Armor）。
    /// </summary>
    private const string ArmorLegKey = "{=excmb_Armor_Leg}Leg Armor";

    /// <summary>
    /// 语言键：坐骑护甲（英文默认文本 Horse Armor）。
    /// </summary>
    private const string ArmorHorseKey = "{=excmb_Armor_Horse}Horse Armor";

    /// <summary>
    /// 语言键：装备没有前缀时的占位文本（英文默认文本 None）。
    /// </summary>
    private const string ArmorPrefixNoneKey = "{=excmb_Armor_PrefixNone}None";

    /// <summary>
    /// 护甲槽位标签，顺序与 ArmorSlots 一致（头盔、斗篷、护甲、手套、靴子）。
    /// 直接使用游戏自带语言键（物品栏槽位提示 str_inventory_*_slot 的文本），随游戏语言自动切换。
    /// </summary>
    private static readonly string[] ArmorSlotLabelKeys = new string[5]
    {
        "{=bg6x6Hbv}Helm",
        "{=QAv3upYr}Cloak",
        "{=ahiBhAqU}Armor",
        "{=3ZRTekjS}Glove",
        "{=Xx9EbSwG}Boot"
    };

    /// <summary>
    /// 目标状态面板的 VM。
    /// </summary>
    private TargetEnemyStatusVM _viewModel;

    /// <summary>
    /// 面板隐藏的时刻，作为显示倒计时使用。
    /// </summary>
    private MissionTime _hideAt;

    /// <summary>
    /// 命中敌人后面板保持显示的时长（秒）。
    /// </summary>
    private const int DisplaySeconds = 10;

    /// <summary>
    /// 目标阵亡后面板保持显示的时长（秒）。
    /// </summary>
    private const int DieDisplaySeconds = 3;

    /// <summary>
    /// 下次刷新目标数据的时刻，用于每秒刷新一次。
    /// </summary>
    private MissionTime _nextRefreshTime;

    /// <summary>
    /// 上次生成静态信息（名字、护甲前缀行）的目标士兵，用来避免同一士兵重复计算；
    /// 按 Agent 判断而不是按角色 ID，同兵种的不同士兵前缀不同，必须各自重算。
    /// </summary>
    private Agent _staticAgent;

    /// <summary>
    /// 当前目标的护甲前缀行（基于 SpawnEquipment，同一士兵不变），换目标时生成并缓存。
    /// </summary>
    private string _armorPrefixLine;

    /// <summary>
    /// 当前目标是否已被移除（阵亡/逃离），用于避免再次命中时把倒计时重置回 10 秒。
    /// </summary>
    private bool _targetDied;

    /// <summary>
    /// 护甲文本相关的语言键列表，在 AfterStart 里一次性解析为 _armorLabels：
    /// 护甲标签、无前缀占位、各护甲槽位标签。
    /// </summary>
    private static readonly string[] ArmorLabelKeys = new string[6 + 1 + 5]
    {
        ArmorTotalKey,
        ArmorHeadKey,
        ArmorBodyKey,
        ArmorArmKey,
        ArmorLegKey,
        ArmorHorseKey,
        ArmorPrefixNoneKey,
        ArmorSlotLabelKeys[0],
        ArmorSlotLabelKeys[1],
        ArmorSlotLabelKeys[2],
        ArmorSlotLabelKeys[3],
        ArmorSlotLabelKeys[4]
    };

    /// <summary>
    /// 语言键到已翻译标签文本的映射，在 AfterStart 里初始化一次，避免每次刷新都新建 TextObject。
    /// </summary>
    private readonly Dictionary<string, string> _armorLabels = new Dictionary<string, string>();

    /// <summary>
    /// 护甲前缀行用到的护甲槽位，顺序与游戏物品栏一致：头盔、斗篷、护甲、手套、靴子。
    /// </summary>
    private static readonly EquipmentIndex[] ArmorSlots = new EquipmentIndex[5]
    {
        EquipmentIndex.Head,
        EquipmentIndex.Cape,
        EquipmentIndex.Body,
        EquipmentIndex.Gloves,
        EquipmentIndex.Leg
    };

    /// <summary>
    /// 当前正在追踪显示的目标单位。
    /// </summary>
    private Agent _target;

    /// <summary>
    /// 当前实际订阅了血量事件的目标，与 _target 对齐用：
    /// 不依赖各条退出路径手动取消，每帧开头按 _target 自动补订/退订。
    /// </summary>
    private Agent _subscribedAgent;

    /// <summary>
    /// 每帧调用：先把血量事件订阅对齐到当前目标；同步护甲显示开关；
    /// 模组开关关闭或原版“隐藏战斗界面”开启时立即清空目标并隐藏面板；
    /// 否则倒计时结束就清空目标并隐藏面板，目标仍在时每秒刷新一次目标数据兜底。
    /// </summary>
    public override void OnMissionTick(float dt)
    {
        // 放在所有 return 之前：_target 在任意路径被清空或替换后，最迟下一帧自动退订旧目标、订阅新目标
        SyncHealthSubscription();
        // 把 MCM 的护甲显示开关同步给 VM，值变化时 VM 会发属性变更通知刷新界面
        _viewModel.ShowTargetArmor = GlobalSettings<MCMSettings>.Instance.IsDisplayTargetArmor;
        // 开关被关闭时立刻隐藏，不等当前显示倒计时走完
        if (!IsTargetStatusAllowed())
        {
            _target = null;
            _staticAgent = null;
            _armorPrefixLine = null;
            _targetDied = false;
            _viewModel.ShowTargetPanel = false;
            return;
        }
        // 倒计时结束：清空目标并隐藏面板
        if (_hideAt.IsPast)
        {
            _target = null;
            _staticAgent = null;
            _armorPrefixLine = null;
            _targetDied = false;
            _viewModel.ShowTargetPanel = false;
        }
        // 目标还在：每秒刷新一次数据（兜底护甲、盾牌等没有事件的数据）
        else if (_target != null && _nextRefreshTime.IsPast)
        {
            UpdateTargetStatus();
            _nextRefreshTime = MissionTime.SecondsFromNow(1f);
        }
    }

    /// <summary>
    /// 把血量事件订阅同步到目标处理器：_subscribedAgent 与 _target 不一致时退订旧目标、订阅新目标。
    /// 只在这里订阅和退订，任何修改 _target 的路径都不必单独处理事件。
    /// </summary>
    private void SyncHealthSubscription()
    {
        if (_subscribedAgent == _target)
        {
            return;
        }
        if (_subscribedAgent != null)
        {
            _subscribedAgent.OnAgentHealthChanged -= OnTargetHealthChanged;
            _subscribedAgent.OnMountHealthChanged -= OnTargetMountHealthChanged;
        }
        if (_target != null)
        {
            _target.OnAgentHealthChanged += OnTargetHealthChanged;
            _target.OnMountHealthChanged += OnTargetMountHealthChanged;
        }
        _subscribedAgent = _target;
    }

    /// <summary>
    /// 目标血量变化回调：血量一变化立刻刷新面板并重置每秒轮询计时。
    /// 参数只用于过滤，实际数值在 UpdateTargetStatus 里统一从 _target 读取。
    /// </summary>
    private void OnTargetHealthChanged(Agent agent, float oldHealth, float newHealth)
    {
        RefreshOnTargetValueChanged(agent);
    }

    /// <summary>
    /// 目标坐骑血量变化回调（事件挂在骑手目标上，agent 是骑手，mount 是坐骑）。
    /// </summary>
    private void OnTargetMountHealthChanged(Agent agent, Agent mount, float oldHealth, float newHealth)
    {
        RefreshOnTargetValueChanged(agent);
    }

    /// <summary>
    /// 血量事件统一入口：目标已清空或回调来自已不是当前目标的旧订阅时忽略，否则立即刷新。
    /// </summary>
    private void RefreshOnTargetValueChanged(Agent agent)
    {
        if (_target == null || agent != _target || !IsTargetStatusAllowed())
        {
            return;
        }
        UpdateTargetStatus();
        _nextRefreshTime = MissionTime.SecondsFromNow(1f);
    }

    /// <summary>
    /// 判断目标状态面板当前是否允许显示：模组开关开启且原版单机选项“隐藏战斗界面”未开启。
    /// </summary>
    private static bool IsTargetStatusAllowed()
    {
        return GlobalSettings<MCMSettings>.Instance.IsDisplayTargetStatus
            && ManagedOptions.GetConfig(ManagedOptions.ManagedOptionsType.HideBattleUI) == 0f;
    }

    /// <summary>
    /// 战斗开始后调用：创建目标状态 VM 和界面层，加载 TargetStatusDisplay 预制体并挂到顶层屏幕。
    /// </summary>
    public override void AfterStart()
    {
        _viewModel = new TargetEnemyStatusVM();
        foreach (string key in ArmorLabelKeys)
        {
            _armorLabels[key] = new TextObject(key, null).ToString();
        }
        // 排序 1、不抢焦点
        GauntletLayer layer = new GauntletLayer("GauntletLayer", 1, false);
        layer.LoadMovie("TargetStatusDisplay", _viewModel);
        ScreenManager.TopScreen.AddLayer(layer);
    }

    /// <summary>
    /// 单位受击回调：过滤无效参数与关闭显示的设置；把打中坐骑归到骑手；
    /// 玩家本人或坐骑打中其他单位时切换目标并立即刷新，重复命中当前目标则重置倒计时。
    /// </summary>
    public override void OnAgentHit(Agent affectedAgent, Agent affectorAgent, in MissionWeapon affectorWeapon, in Blow blow, in AttackCollisionData attackCollisionData)
    {
        base.OnAgentHit(affectedAgent, affectorAgent, in affectorWeapon, in blow, in attackCollisionData);
        // 参数无效、玩家不在场，或目标面板被模组开关 / 原版“隐藏战斗界面”关闭时跳过
        if (affectedAgent == null
            || affectorAgent == null
            || Agent.Main == null
            || !IsTargetStatusAllowed())
        {
            return;
        }
        try
        {
            // 打中坐骑也算打中骑手
            Agent target = (affectedAgent.IsMount ? affectedAgent.RiderAgent : affectedAgent);
            // 空坐骑（骑手已死）没有目标可显示
            if (target == null)
            {
                return;
            }
            // 还是当前目标：只重置倒计时；已移除的目标保持 3 秒倒计时，不再延长
            if (target == _target)
            {
                if (!_targetDied && target.Health > 0f)
                {
                    _hideAt = MissionTime.SecondsFromNow((float)DisplaySeconds);
                }
            }
            // 玩家本人或其坐骑打中别人：切换目标并立刻刷新
            else if ((affectorAgent == Agent.Main || affectorAgent == Agent.Main.MountAgent) && target.Character != null)
            {
                _target = target;
                _targetDied = false;
                UpdateTargetStatus();
                _nextRefreshTime = MissionTime.SecondsFromNow(1f);
                _hideAt = MissionTime.SecondsFromNow((float)DisplaySeconds);
            }
        }
        catch (Exception ex)
        {
            // 记录异常，避免单次命中通知出错时没有任何线索
            ModLog.Error("TargetEnemyStatusLogic.OnAgentHit", ex);
        }
    }

    /// <summary>
    /// 单位移除回调：如果被移除的正是当前目标，把面板隐藏倒计时缩短为 3 秒。
    /// </summary>
    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
    {
        // 目标阵亡：3 秒后自动隐藏
        if (_target == affectedAgent)
        {
            _targetDied = true;
            _hideAt = MissionTime.SecondsFromNow((float)DieDisplaySeconds);
        }
    }

    /// <summary>
    /// 生成护甲前缀行：按 ArmorSlots 顺序列出各部位护甲装备随机到的前缀，无前缀或无装备显示“无”。
    /// 槽位标签和“无”使用游戏语言键解析后的本地化文本。
    /// </summary>
    private string GetArmorPrefixLine(Equipment equipment)
    {
        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < ArmorSlots.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(' ');
            }
            builder.Append(_armorLabels[ArmorSlotLabelKeys[i]]).Append(':').Append(GetArmorPrefix(equipment[ArmorSlots[i]]));
        }
        return builder.ToString();
    }

    /// <summary>
    /// 取一件装备的修饰符前缀文本（如“生锈的”）；无装备或无修饰符返回本地化的“无”。
    /// 修饰符名称是“前缀 + {ITEMNAME}”模板，且游戏会往共享模板里写入物品名；
    /// 这里用临时 TextObject 求值：不设置 ITEMNAME，该占位符解析为空，只剩前缀部分，
    /// 既不依赖物品名匹配，也不改动共享模板。修饰符名称是游戏自带的本地化文本，会随游戏语言变化。
    /// </summary>
    private string GetArmorPrefix(EquipmentElement element)
    {
        if (element.Item == null || element.ItemModifier == null)
        {
            return _armorLabels[ArmorPrefixNoneKey];
        }
        string prefix = new TextObject(element.ItemModifier.Name.Value).ToString().Trim();
        return prefix.Length > 0 ? prefix : _armorLabels[ArmorPrefixNoneKey];
    }

    /// <summary>
    /// 刷新当前目标的状态数据并写入 VM：静态信息（名字、护甲前缀行）只在换目标时计算一次；
    /// 护甲、血量、坐骑、盾牌等运行期数值每次刷新都重读，最后把面板设为显示。
    /// </summary>
    private void UpdateTargetStatus()
    {
        try
        {
            Agent target = _target;
            if (target == null)
            {
                return;
            }
            // 静态信息：只在换目标时算一次（按 Agent 判断；同兵种不同士兵前缀不同，也要重算）
            if (target != _staticAgent)
            {
                _staticAgent = target;
                // 前缀行基于该士兵的实战装备，同一士兵不变，缓存起来
                _armorPrefixLine = GetArmorPrefixLine(target.SpawnEquipment);
                // 普通兵名字前加 T+兵种等级
                string tierPrefix = (target.IsHero ? string.Empty : ("T" + target.Character.GetBattleTier() + " "));
                _viewModel.TargetName = tierPrefix + target.Name + " (Lv:" + target.Character.Level + ")";
            }
            // 护甲每次刷新都重读最终值：含装备随机前缀、队长特长（工程225冶金学 +5、跑动225无视痛苦 等）
            // 和本人的百分比加成；队长阵亡/更换等变化也会在 1 秒内反映出来
            if (target.IsHuman)
            {
                AgentDrivenProperties drivenProperties = target.AgentDrivenProperties;
                int headArmor = (int)drivenProperties.ArmorHead;
                int bodyArmor = (int)drivenProperties.ArmorTorso;
                int armArmor = (int)drivenProperties.ArmorArms;
                int legArmor = (int)drivenProperties.ArmorLegs;
                // 坐骑护甲取坐骑自己的战斗属性（骑手没骑乘时回退到装备求和）
                int horseArmor = target.MountAgent != null
                    ? (int)target.MountAgent.AgentDrivenProperties.ArmorTorso
                    : (int)target.SpawnEquipment.GetHorseArmorSum();
                int totalArmor = headArmor + bodyArmor + armArmor + legArmor;
                // 前两行是护甲数值；第三行是各护甲槽位装备随机到的前缀，可在 MCM 设置里关闭
                string armorText =
                    $"{_armorLabels[ArmorTotalKey]}:{totalArmor} {_armorLabels[ArmorHeadKey]}:{headArmor} {_armorLabels[ArmorBodyKey]}:{bodyArmor}\n" +
                    $"{_armorLabels[ArmorArmKey]}:{armArmor} {_armorLabels[ArmorLegKey]}:{legArmor} {_armorLabels[ArmorHorseKey]}:{horseArmor}";
                if (GlobalSettings<MCMSettings>.Instance.IsDisplayTargetArmorPrefix)
                {
                    armorText += "\n" + _armorPrefixLine;
                }
                _viewModel.TargetArmorText = armorText;
            }
            _viewModel.TargetHealth = (int)target.Health;
            _viewModel.TargetHealthMax = (int)target.HealthLimit;
            // 先写入当前坐骑的血量，再按血量决定坐骑条是否显示（坐骑刚被移除时 MountAgent 可能为空）
            if (target.HasMount && target.MountAgent != null)
            {
                _viewModel.TargetMountHealth = (int)target.MountAgent.Health;
                _viewModel.TargetMountHealthMax = (int)target.MountAgent.HealthLimit;
                _viewModel.ShowTargetMountBar = _viewModel.TargetMountHealth > 0;
            }
            else
            {
                _viewModel.ShowTargetMountBar = false;
            }
            MissionWeapon wieldedOffhandWeapon = target.WieldedOffhandWeapon;
            if (!wieldedOffhandWeapon.IsEmpty && wieldedOffhandWeapon.IsShield())
            {
                _viewModel.TargetShieldHealth = wieldedOffhandWeapon.HitPoints;
                _viewModel.TargetShieldHealthMax = wieldedOffhandWeapon.ModifiedMaxHitPoints;
                _viewModel.ShowTargetShieldBar = _viewModel.TargetShieldHealth > 0;
            }
            else
            {
                _viewModel.ShowTargetShieldBar = false;
            }
            // 数据填完后再显示面板
            _viewModel.ShowTargetPanel = true;
        }
        catch (Exception ex)
        {
            // 记录异常，避免刷新目标状态出错时没有任何线索
            ModLog.Error("TargetEnemyStatusLogic.UpdateTargetStatus", ex);
        }
    }
}
