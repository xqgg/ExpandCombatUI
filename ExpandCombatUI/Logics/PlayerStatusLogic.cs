using System;
using TaleWorlds.MountAndBlade;

namespace ExpandCombatUI;

/// <summary>
/// 玩家状态逻辑：每帧读取玩家单位的血量、坐骑和盾牌数据，写入右下角状态面板。
/// </summary>
internal class PlayerStatusLogic : MissionLogic
{
	/// <summary>
	/// 右下角三行文本（盾牌、血量、坐骑）的 VM。
	/// </summary>
	public PlayerStatusVM hvm;

	/// <summary>
	/// 下次允许刷新面板的时刻，用于限制刷新频率。
	/// </summary>
	private MissionTime updateHealthDisplay;

	/// <summary>
	/// 战斗开始后调用：创建状态面板 VM，构造函数里会自行建图层并挂到屏幕。
	/// </summary>
	public override void AfterStart()
	{
		// VM 的构造函数里创建图层并挂到屏幕
		hvm = new PlayerStatusVM();
	}

	/// <summary>
	/// 每帧调用：节流地刷新玩家血量、坐骑血量与盾牌耐久；玩家不在场时隐藏面板。
	/// </summary>
	public override void OnMissionTick(float dt)
	{
		try
		{
			Agent main = Agent.Main;
			if (main != null)
			{
				// 节流：首次默认值视为已过期，第一帧就会刷新
				if (updateHealthDisplay.IsPast)
				{
					// 有玩家就显示面板
					hvm.ShowBar = true;
					hvm.PlayerHealthText = (int)main.Health + "/" + (int)main.HealthLimit;
					// 有坐骑才显示马血
					if (main.HasMount)
					{
						hvm.PlayerMountHealth = (int)main.MountAgent.Health + "/" + (int)main.MountAgent.HealthLimit;
					}
					else
					{
						hvm.PlayerMountHealth = "";
					}
					// 只统计正举着的盾；背在背上的不算
					MissionWeapon wieldedOffhandWeapon = main.WieldedOffhandWeapon;
					if (!wieldedOffhandWeapon.IsEmpty && wieldedOffhandWeapon.IsShield())
					{
						hvm.PlayerShieldHealth = wieldedOffhandWeapon.HitPoints + "/" + wieldedOffhandWeapon.ModifiedMaxHitPoints;
					}
					else
					{
						hvm.PlayerShieldHealth = "";
					}
					// 每 0.5 秒刷新一次
					updateHealthDisplay = MissionTime.SecondsFromNow(0.5f);
				}
			}
			else
			{
				// 玩家未出场或已阵亡：隐藏面板
				updateHealthDisplay = MissionTime.Zero;
				hvm.ShowBar = false;
			}
		}
		catch (Exception)
		{
			// 忽略异常，避免单帧刷新出错打断玩家状态显示
		}
		base.OnMissionTick(dt);
	}
}
