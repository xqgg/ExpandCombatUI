using System;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// 玩家状态逻辑：每帧检查玩家状态，每 0.5 秒刷新一次玩家单位的血量、坐骑和盾牌数据，写入右下角状态面板。
/// </summary>
internal class PlayerStatusLogic : MissionLogic
{
    /// <summary>
    /// 右下角三行文本（盾牌、血量、坐骑）的 VM。
    /// </summary>
    private PlayerStatusVM _playerStatusVM;

    /// <summary>
    /// 下次允许刷新面板的时刻，用于限制刷新频率。
    /// </summary>
    private MissionTime _nextRefreshTime;

    /// <summary>
    /// 战斗开始后调用：创建状态面板 VM，构造函数里会自行建图层并挂到屏幕。
    /// </summary>
    public override void AfterStart()
    {
        // VM 的构造函数里创建图层并挂到屏幕
        _playerStatusVM = new PlayerStatusVM();
    }

    /// <summary>
    /// 每帧调用：节流地刷新玩家血量、坐骑血量与盾牌耐久；玩家不在场时隐藏面板。
    /// </summary>
    public override void OnMissionTick(float dt)
    {
        try
        {
            Agent player = Agent.Main;
            if (player != null)
            {
                // 节流：首次默认值视为已过期，第一帧就会刷新
                if (_nextRefreshTime.IsPast)
                {
                    // 有玩家就显示面板
                    _playerStatusVM.ShowPanel = true;
                    _playerStatusVM.PlayerHealthText = (int)player.Health + "/" + (int)player.HealthLimit;
                    // 有坐骑才显示马血
                    if (player.HasMount)
                    {
                        _playerStatusVM.PlayerMountHealth = (int)player.MountAgent.Health + "/" + (int)player.MountAgent.HealthLimit;
                    }
                    else
                    {
                        _playerStatusVM.PlayerMountHealth = "";
                    }
                    // 只统计正举着的盾；背在背上的不算
                    MissionWeapon wieldedOffhandWeapon = player.WieldedOffhandWeapon;
                    if (!wieldedOffhandWeapon.IsEmpty && wieldedOffhandWeapon.IsShield())
                    {
                        _playerStatusVM.PlayerShieldHealth = wieldedOffhandWeapon.HitPoints + "/" + wieldedOffhandWeapon.ModifiedMaxHitPoints;
                    }
                    else
                    {
                        _playerStatusVM.PlayerShieldHealth = "";
                    }
                    // 每 0.5 秒刷新一次
                    _nextRefreshTime = MissionTime.SecondsFromNow(0.5f);
                }
            }
            else
            {
                // 玩家未出场或已阵亡：隐藏面板
                _nextRefreshTime = MissionTime.Zero;
                _playerStatusVM.ShowPanel = false;
            }
        }
        catch (Exception ex)
        {
            // 记录异常，避免单帧刷新出错时没有任何线索
            ModLog.Error("PlayerStatusLogic.OnMissionTick", ex);
        }
        base.OnMissionTick(dt);
    }
}
