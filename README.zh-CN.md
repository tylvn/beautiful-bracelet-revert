# 华美手镯回调（Beautiful Bracelet Revert）

简体中文 | [English](README.md)

《杀戮尖塔 2》独立 Mod，将先古遗物「华美手镯」在 v0.111.0 被削弱的效果回调。

| 版本 | 拾起时效果 |
| --- | --- |
| 原版（v0.111.0 起） | 为牌组中**随机 4 张**牌附魔「迅捷 2」 |
| 安装本 Mod 后 | **自选 4 张**牌，各附魔「迅捷 2」 |

附魔张数与「迅捷」数值从遗物变量读取，因此与其他修改这些数值的 Mod 兼容。遗物描述和先古（Nonupeipe）事件描述也同步覆盖全部 **17 种游戏语言**。

无框架依赖，仅引用游戏自带的 `sts2.dll`、`0Harmony.dll` 与 `GodotSharp.dll`。

## 安装

1. 构建（或下载 Release）获得以下三个文件：
   - `BeautifulBraceletRevert.dll`
   - `BeautifulBraceletRevert.pck`
   - `BeautifulBraceletRevert.json`
2. 放入 `<Slay the Spire 2>/mods/BeautifulBraceletRevert/` 目录。
3. 在游戏内 Mod 菜单启用 **Beautiful Bracelet Revert**，按提示重启游戏。

直接运行 `python build.py` 可完成编译、打包本地化 PCK 并安装到游戏目录；使用 `python build.py --no-install` 可仅构建不安装。

## 从源码构建

环境要求：
- **Slay the Spire 2**（已在 **v0.115.0** 验证），包含 `data_sts2_windows_x86_64/sts2.dll`、`0Harmony.dll`、`GodotSharp.dll`
- **.NET 10** 运行时（`dotnet` 在 PATH 中，或位于 `C:\Program Files\dotnet\dotnet.exe`）
- Python 3.10+

```bash
python build.py --no-install   # 在项目目录生成 DLL + PCK
python build.py                # 并自动安装到游戏 mods 目录
```

首次运行时脚本会自动从 NuGet 下载 Roslyn 编译器与 .NET 10 参考程序集到 `.build_tools/`（已被 git 忽略）。如 Steam 库不在默认路径，可通过环境变量指定游戏目录：

```bash
STS2_GAME_DIR="/path/to/Slay the Spire 2" python build.py
```

同时提供 `BeautifulBraceletRevert.csproj`，可用 Visual Studio / MSBuild 构建；必要时传入 `-p:GameDir=<data_sts2 目录路径>`。

## 实现说明

- **Harmony Prefix** 拦截 `MegaCrit.Sts2.Core.Models.Relics.BeautifulBracelet.AfterObtained()`，将原版 `TakeRandom` 随机逻辑替换为 `CardSelectCmd.FromDeckForEnchantment`，打开游戏原生附魔选牌面板（含附魔预览、支持联机同步）。
- 对每张选中的牌调用 `CardCmd.Enchant<Swift>` 并播放 `NCardEnchantVfx`。
- 选牌张数与「迅捷」层数优先读取遗物 `DynamicVars`，并提供 `4` / `2` 的安全回退值。
- **本地化**：`descriptions.json` 为单一数据源，既嵌入 DLL，也打包进 PCK 的 `BeautifulBraceletRevert/localization/<lang>/relics.json`；另有 `LocManager.SetLanguageInternal` Postfix 自愈，防止 PCK 未加载或被其他 Mod 覆盖文案。
- 日志统一带 `[BeautifulBraceletRevert]` 前缀，便于排查问题。

## 文件说明

| 文件 | 用途 |
| --- | --- |
| `Plugin.cs` | Mod 入口、Harmony 补丁、选牌与附魔逻辑、本地化自愈 |
| `Descriptions.cs` | 内嵌本地化加载器（含 eng/zhs 回退） |
| `descriptions.json` | 17 种语言的遗物与事件描述 |
| `BeautifulBraceletRevert.json` | 游戏 Mod 清单 |
| `build.py` | 编译 DLL、生成 PCK、可选安装 |
| `BeautifulBraceletRevert.csproj` | MSBuild 工程文件 |

## 备注

非官方粉丝 Mod，与 MegaCrit Games 无关。请针对自己游玩的游戏版本构建：补丁按方法名定位原版 `BeautifulBracelet.AfterObtained`，若游戏内部 API 变动会在日志中报错。
