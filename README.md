# 元素之诗工具箱 (CALAMITY Tools)

《我的世界》RPG 服务器「元素之诗」的桌面辅助工具，基于 **C# / WPF / .NET 10**。

界面采用 Win10/Fluent 风格的现代化简约设计，支持白天 / 黑夜主题切换、圆角窗口与页面过渡动画。

当前版本：**v0.3.0 · 格挡训练**

## 功能

- **主页**：Logo、GitHub 仓库入口、作者信息、更新日志、AI 制作声明
- **金币计算**
  - 当前金价（1 RMB = 多少万赫勒，默认包税并显示卖家实供价）
  - 赫勒、材料金（页 / 组 / 个，1 页 = 36 组 = 2304 个）、乌金（箱 / 袋 / 个，1 乌金 = 100 赫勒）
  - 实时加减按钮与底部详细汇总统计
  - 页面数据自动保存，重启后恢复
- **日志分析**
  - 导入日志到项目的 `logs/` 文件夹，自动校验，无法读取的文件会提示且不会加入
  - 自动识别 GBK / GB18030、UTF-8、UTF-16 编码，支持 `.log`、`.txt`、`.log.gz`
  - 分类筛选：死亡、进退游戏、聊天、系统、招募、其他，支持多选同时显示
  - 每条日志带彩色分类标识，底部横线分隔
- **炼药配方**
  - 自定义添加 / 编辑 / 删除配方，支持成品与每个材料的图片、介绍
  - 无图默认显示问号；支持标记为「无配方」并记录获取途径 / 备注
  - 服务器炼药机制：按秒数放入材料（如 `0s 香甜草 → 3s 香甜草`）
  - 内置 Wiki 药水与食物配方，以及对应的成品 / 材料图标
- **格挡训练**（v0.3.0 独立版本）
  - 完美格挡时序训练（贝库诺德 6 连击）：2s / 0.5s / 0.7s / 0.5s / 0.7s / 1.3s 攻击间隔
  - 可配置格挡容错窗口 `HOLD_MS`（默认 75ms），支持自定义格挡按键
  - 视频演示同步播放（右下角可拖动调整大小）、金色开场标题动画、时间轴印记、逐击误差与训练总结
- **其他**
  - 顶部悬浮计算器（Topmost，可拖动）
  - 主题偏好与金币数据自动保存

## 运行

需要 Windows 10/11 与 .NET 10 SDK。

```powershell
dotnet run --project src/YszsTools/YszsTools.csproj
```

也可以直接运行构建产物：

```text
src/YszsTools/bin/Debug/net10.0-windows/YszsTools.exe
```

## 目录

- `src/YszsTools/Views` - 主页、金币计算、日志分析、炼药配方、副本机制等页面
- `src/YszsTools/Services` - 日志读取与分类、配方存储、主题管理等
- `src/YszsTools/Models` - 数据模型
- `src/YszsTools/Themes` - 白天 / 黑夜主题资源
- `src/YszsTools/Assets/RecipeIcons` - 内置炼药 / 烹饪图标
- `src/YszsTools/Resources/brew-seed.json` - 内置 Wiki 药水与食物配方数据
- `logs/` - 导入的日志文件目录（日志内容不纳入版本管理）

## 日志文件夹

导入的日志会被复制到项目根目录的 `logs/` 文件夹，程序界面左侧会显示其中所有合法日志。原始日志仍保留在游戏目录中。

## 作者

路小雨

## GitHub

<https://github.com/ZevRain/yszs-tools>

## 素材声明

格挡训练演示视频素材来自视频【元素之诗-时之遗迹-古代科技回廊 宝藏格挡！】：

<https://www.bilibili.com/video/BV1Nxa269EsN/?share_source=copy_web&vd_source=98ea00aa518b2ce56f5444cec0a494ab>

若有侵权，立即删除。

## AI 制作声明

本工具的界面与代码由 AI 辅助设计、编写与整理，游戏数据以官方 Wiki 与服务器实际内容为准。
