# ExpandCombatUI

《骑马与砍杀2：霸主》（Mount & Blade II: Bannerlord）v1.5.7 的轻量战斗 HUD 扩展模组。
可配置的部队血条、命中目标信息面板、玩家状态面板与顶部战况概览，所有面板均可在 MCM 中单独开关。

Expand Combat UI is a lightweight combat HUD mod for Mount & Blade II: Bannerlord v1.5.7:
configurable unit health bars, target inspection, player status and a clean top battle overview.

## 功能

- **玩家状态面板**：实时显示自己的生命值、盾牌耐久与坐骑生命值。
- **目标信息面板**：命中敌人后显示兵种等级、名称、等级、生命值、盾牌、坐骑生命值与护甲明细；
  护甲为战斗中的最终数值，受伤后生命值与坐骑生命值立即更新，护甲与盾牌 1 秒内刷新。
  （可选显示护甲前缀行，默认关闭）
- **部队血条**：单位头顶显示生命、盾牌、坐骑条与英雄名称；可分别筛选友军 / 敌军 / 英雄血条与英雄名称；
  可按距离淡出，支持 `H` 键一键显示 / 隐藏；适用于普通战斗与竞技场。
- **顶部战况信息**：显示双方剩余、阵亡、受伤、溃逃人数，按攻守左右对称排列；竞技场中自动隐藏。
- **MCM 设置**：面板开关、筛选、显示距离、名字字号、热键等均可调整；多数开关即时生效。
- **语言**：内置简体中文与英文。

## 环境要求

- Mount & Blade II: Bannerlord **v1.5.7**
- **Bannerlord.MBOptionScreen（MCM）v5**（必需，需先于本模组加载）
- **War Sails（NavalDLC）**（可选）

## 安装

1. 解压 `ExpandCombatUI` 文件夹到游戏的 `Modules\` 目录；
2. 确认 MCM 已启用且加载顺序在本模组之前；
3. 启动游戏即可，无需新建存档。

## 从源码构建

- 使用 Visual Studio 打开 `ExpandCombatUI\ExpandCombatUI.slnx`；
- 目标框架为 .NET Framework 4.7.2，平台为 `x64`；
- 工程中的游戏程序集引用统一走 `$(BannerlordGameRoot)` 属性，默认指向本机游戏目录；换机器或游戏装在别处时，用 `dotnet build -p:BannerlordGameRoot=...` 或在发布脚本上传 `-GameRoot` 覆盖，无需改 csproj；
- 产物位于 `ExpandCombatUI\bin\x64\Debug\`（或 `Release\`）。

## 仓库结构

- `ExpandCombatUI/Logics/`：各面板的数据收集与刷新逻辑
- `ExpandCombatUI/ViewModels/`：界面绑定用的数据模型
- `ExpandCombatUI/Views/`：面板与血条绘制
- `ExpandCombatUI/GUI/`：界面画刷与预制体
- `ExpandCombatUI/Settings/`：MCM 设置项
- `ExpandCombatUI/ModuleData/`：语言包
- 根目录 `.ps1`：本地同步、打包与清理脚本（发布流程见 [WORKFLOW.md](WORKFLOW.md)）

## 链接

- Nexus Mods：https://www.nexusmods.com/mountandblade2bannerlord/mods/15750
- 更新日志：[CHANGELOG.md](CHANGELOG.md)

---

# English

**Expand Combat UI** is a lightweight combat HUD mod for Mount & Blade II: Bannerlord v1.5.7:
configurable unit health bars, target inspection, player status and a clean top battle overview.
Every panel can be toggled in MCM; the mod can be added or removed at any time and requires no new save.

## Features

- **Player Status Panel**: real-time health, shield durability and mount health.
- **Target Info Panel**: after hitting an enemy, shows tier, name, level, health, shield, mount health and armor breakdown.
  Armor values are the final in-battle values; health and mount health update instantly, while armor and shield refresh within 1 second.
  The optional armor prefix line is off by default.
- **Unit Health Bars**: health, shield and mount bars plus hero names above units; separate filters for ally / enemy / hero bars and hero names;
  distance fade; `H` hotkey to toggle all bars; works in normal battles and arena tournaments.
- **Top Battle Info**: remaining, dead, wounded and routed counts for both sides, arranged symmetrically around the center; hidden automatically in arena tournaments.
- **MCM Settings**: panels, filters, display distance, hero name size, hotkeys and more; most options take effect immediately.
- **Languages**: English and Simplified Chinese.

## Requirements

- Mount & Blade II: Bannerlord **v1.5.7**
- **Bannerlord.MBOptionScreen (MCM) v5** (required, must load before this mod)
- **War Sails (NavalDLC)** (optional)

## Installation

1. Extract the `ExpandCombatUI` folder into the game's `Modules\` directory;
2. Make sure MCM is enabled and loads before this mod;
3. Launch the game — no new save required.

## Building from Source

- Open `ExpandCombatUI\ExpandCombatUI.slnx` in Visual Studio;
- Target framework: .NET Framework 4.7.2, platform: `x64`;
- Game assembly references use the `$(BannerlordGameRoot)` MSBuild property (defaulting to the local game path); on another machine pass `-p:BannerlordGameRoot=...` to `dotnet build` or `-GameRoot` to the publish script — no need to edit the csproj;
- Output goes to `ExpandCombatUI\bin\x64\Debug\` (or `Release\`).

## Repository Layout

- `ExpandCombatUI/Logics/`: data collection and refresh logic for each panel
- `ExpandCombatUI/ViewModels/`: data models bound to the UI
- `ExpandCombatUI/Views/`: panel and health bar rendering
- `ExpandCombatUI/GUI/`: UI brushes and prefabs
- `ExpandCombatUI/Settings/`: MCM settings
- `ExpandCombatUI/ModuleData/`: localization files
- `.ps1` scripts in the repository root: local sync, packaging and cleanup (see [WORKFLOW.md](WORKFLOW.md) for the release flow)

## Links

- Nexus Mods: https://www.nexusmods.com/mountandblade2bannerlord/mods/15750
- Changelog: [CHANGELOG.md](CHANGELOG.md)
