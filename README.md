# Silksong Fishing Journal（丝之歌钓鱼笔记 Mod）

为《空洞骑士：丝之歌（Hollow Knight: Silksong）》DLC《悲恸之海（Sea of Sorrow）》新增原生风格的**钓鱼笔记（Fishing Journal）**物品栏标签页，结构与交互仿照原版**猎人笔记（Hunter's Journal）**，可在探索途中随时查看实时收集进度。

> A strictly read-only native **Fishing Journal** inventory tab mod for *Hollow Knight: Silksong* (*Sea of Sorrow* DLC), modeled after the in-game Hunter's Journal.

## 核心特性
- **严格只读，零存档风险**：绝不写入 `PlayerData`、不改动 `ReelbugsDeposited` / `Collectables`、不触发提交或解锁逻辑、不修改钓点概率池，不影响游戏任务进度与原版内容。
- **原生物品栏无缝融入**：挂载在物品栏末尾（保留原版 0..4 标签索引与全部快捷键不变），复用游戏原生滚动网格、光标、字体、音效及键鼠/手柄导航，并自动适配当前游戏语言（简体中文 / 繁体中文 / English / 日本語 / 한국어）。
- **三种直观收集状态**：
  - **未捕获**：空槽图标；完成 12 种初始垂钓委托（`Bay Linecaster`）后自动按官方栖息地颜色着色并显示栖息地提示（与盐碎庄园展示板一致）。
  - **背包持有（待提交）**：显示水生虫图标 + 普通边框，并在笔记区高亮持有数量。
  - **已提交**：显示水生虫图标 + 完成边框。
- **实时双计数与里程碑提醒**：底部实时显示 **已捕获 X / 60** 与 **已提交 Y / 60**，并提示下一阶段目标（12 初始委托 / 22 熔岩鱼饵 / 36 生命血鱼饵 / 60 垂钓纪念品）。
- **当前房间/区域钓点识别（只读）**：自动读取当前场景 `ReelbugSource` 与当前地图区域默认鱼池，标记 `[当前房间可钓]` / `[当前区域可钓]`。
- **一键筛选**：在钓鱼笔记页按菜单**额外键（Extra）**可在 `全部` / `未捕获` / `背包待提交` / `当前区域` 间循环切换。
- **自动防剧透解锁**：默认在遇见盐仆、接取钓鱼委托、获得投线器或捕获任意水生虫后自动显示标签页，并在裸装剧情期间按原版规则自动隐藏。

## 快速安装（推荐：一键装卸包）

1. 下载预打包的一键装卸压缩包：[releases/SilksongFishingJournal_v1.0.1_OneClick.zip](releases/SilksongFishingJournal_v1.0.1_OneClick.zip)（内含 `BepInExPack_Silksong` v1.0.3 与本 Mod v1.0.1）。
2. 解压到任意目录后：
   - 双击 **`一键安装.bat`**：自动定位 Steam 游戏目录 → 自动备份当前存档 → 安装 BepInEx（如已安装则保留原配置与其他 Mod）→ 部署钓鱼笔记 Mod。
   - 双击 **`一键卸载.bat`**：安全卸载本 Mod；若无其他 BepInEx 插件，可选按白名单一并移除 BepInEx 还原纯净目录（绝不动游戏原版文件与存档）。
   - 双击 **`一键备份存档.bat`**：随时一键备份全部丝之歌存档。

## 配置文件

启动一次游戏后会自动生成配置文件：
`<游戏目录>\BepInEx\config\com.antigravity.silksong.fishingjournal.cfg`

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `AlwaysShowFishingTab` | `false` | 设为 `true` 时始终显示钓鱼笔记标签（裸装剧情除外） |
| `AlwaysShowRegionHints` | `false` | 设为 `true` 时未完成 12 种委托前也显示未捕获鱼类的栖息提示与槽位颜色 |
| `ShowLureRequirementForUncaught` | `true` | 解锁提示后显示未捕获鱼类所需的鱼饵类型（含解锁状态） |
| `ShowCurrentAreaIndicator` | `true` | 只读标记当前房间钓点 / 当前区域鱼池可获的鱼类 |
| `ShowCaughtDetails` | `true` | 为已捕获鱼类显示鱼饵、体型、难度、稀有度、栖息提示与工具亲和 |
| `EnableDebugLogs` | `false` | 在 `BepInEx\LogOutput.log` 输出调试诊断日志 |

## 从源码编译

需要 .NET SDK（支持 `netstandard2.1`）以及本地已安装《空洞骑士：丝之歌》与 BepInEx 5：

```powershell
dotnet build SilksongFishingJournal.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong"
```

编译产物位于 `bin\Release\netstandard2.1\SilksongFishingJournal.dll`，复制到 `<游戏目录>\BepInEx\plugins\SilksongFishingJournal\` 即可。

## 致谢与许可

- 基于 [BepInEx 5](https://github.com/BepInEx/BepInEx) 与 [BepInExPack-Silksong](https://github.com/silksong-modding/BepInExPack-Silksong) 构建。
- 本项目源码采用 [MIT License](LICENSE) 开源。
