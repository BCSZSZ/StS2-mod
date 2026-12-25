# 全员圣诞帽 · Santa Hats

独立的《杀戮尖塔 2》外观模组，按 v0.115.0 的原版角色制作。无需 BaseLib 或 CardValueOverlay，不改战斗逻辑和存档。

从安装包解压 `SantaHats.dll` 和 `SantaHats.json` 到游戏的 `mods/SantaHats/` 目录，在模组管理器启用 **Santa Hats | 全员圣诞帽**。帽子图案内嵌于 DLL。若其他皮肤替换了骨骼、头部轮廓或头像，帽子可能偏移或不显示。

## 试戴范围

- 铁甲战士的帽口沿面甲压低，静默猎手的帽边绕过角根，储君的尖顶撑起窄帽身，毛边正中向下折。
- 亡灵契约师的帽边沿颅骨倾斜，故障机器人的宽帽口避开镜片，愚者的帽檐架在双角铃铛之间。
- 异鸟宝宝和小异鸟、瓦皮、佩尔的士兵、奥斯提、抬王座的仆从、俯冲仆从及五种充能球也有帽子。
- 覆盖战斗、休息处、商店、选角动画和头像、联机大厅及队友状态头像。

## 本地开发

使用 .NET 9 和已安装的游戏。Windows 下沿用仓库的 `STS2_MOD_PROFILE`，对应用户环境变量需包含 `sts2Path`、`modsPath` 和 Godot 4.5.1 .NET 版的 `godotPath`。从仓库根目录运行。

```powershell
.\SantaHats\scripts\test.ps1
.\SantaHats\scripts\publish-local.ps1
.\SantaHats\scripts\package-workshop.ps1
```

- 测试使用独立的 Godot 无窗口进程，在本地加载游戏资源和 Spine 扩展。检查骨骼跟随、翻转、形态切换、帽身摆动、头像切换和重复挂载。不会启动游戏。实机验收还需查看选角画面上沿、攻击动作和联机头像。
- 本地安装要求游戏已关闭。脚本从独立暂存目录复制两个运行文件并核对 SHA-256。
- 工坊脚本将 ZIP、封面、内容目录和私有新条目 VDF 写到 `dist/workshop/SantaHats/`。它不会上传，也不会更新 CardValueOverlay 的条目。

## 调整版型

`Art/` 中每种版型的 SVG 左半幅是帽身，右半幅是帽口及投影。每半幅为 400 × 320，分别以 (200, 230) 对齐头部。毛球用独立图层。`Fittings.cs` 记录各场景的骨骼、偏移、宽度和角度，`Portraits.cs` 则按头像显示尺寸定位。

`Hat.cs` 让帽口跟随骨骼，用阻尼弹簧近似帽身和毛球的惯性。储君的尖顶支撑帽身，因此帽身的弯曲和伸缩幅度较小。
