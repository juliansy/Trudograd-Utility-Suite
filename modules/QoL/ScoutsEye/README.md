# Scout's Eye — 斥候之眼 / «Всё вижу»

扩大《ATOM RPG: Trudograd》中 ALT 高亮的搜索范围，并把「按住 ALT」改成「按一下切换」。

Widens the ALT highlight radius and turns hold-to-highlight into a toggle.

---

## 功能 / What it does

| | 原版 / Vanilla | 本 mod |
| --- | --- | --- |
| 高亮触发 | 按住 ALT | **按一下切换** |
| 高亮半径 | 难度系数 × 警觉属性 | **再 × 3** |
| 名称与描边 | 受影响范围小 | 同步扩大 |

### 为什么原版范围会这么小

`PlayerSelection.Update` 每帧算：

```csharp
radius = GetLootVisibilityScale() * Character.Stats.Alertness;
```

`GetLootVisibilityScale()` 按难度返回固定系数：**2.0 / 1.0 / 0.5 / 0.25**。高难度下系数只有 0.25，再乘警觉属性，范围就非常小 —— 这也正是本 mod 收益最大的场景。

`FindHighlightedLoots` 内部是一句 `Physics.OverlapSphere(center, radius, -5)`，所以放大半径 = 直接放大探测范围。

## 安装 / Installation

1. 已安装 BepInEx 5.4.x（x64，Mono）；
2. 把 `ScoutsEye.dll` 放进 `BepInEx\plugins\`；
3. 启动游戏。

## 配置 / Configuration

首次运行后生成 `BepInEx\config\com.julian.scoutseye.cfg`：

```ini
[General]

## 高亮搜索半径倍数（原版半径 × 该值）。默认 3。
## 数值越大，一次探测到的物体越多，描边渲染开销也越高。
RadiusMultiplier = 3

## true = 按一下 ALT 切换高亮；false = 原版按住 ALT 才显示。
ToggleMode = true

## 输出详细日志，排查问题时改为 true。
Verbose = false
```

改完**必须重启游戏**才生效（配置只在启动时读取一次）。

### 倍率怎么选

`RadiusMultiplier` 是一个纯数值，按自己需要调即可。下面只是开发时的个人感受，**不是系统化的性能测试结论**：

- **3×** —— 默认值。屏幕内可见的物品基本都能亮到，改动幅度最小。
- **5×** —— 明显超出视野，配合移动视角能提前看到画面外的物品。
- **10×** —— 半径较大，一次框住的物体会显著增多。

开销主要来自两处：`Physics.OverlapSphere` 返回的物体数量，以及每个物体的描边渲染（`CommandBuffer`）。**实际帧率取决于 CPU、场景物体密度和画质设置**，同一倍率在不同机器、不同地图上差别可能很大，也没有在极端场景做过压力测试。

建议从 3× 起步，自己往上试；卡了就降一档。

## 注意事项 / Notes

- **只放大「物品高亮」，不影响扫描仪装备的扫描波**。扫描波走的是 `SetScanner` 另一条路径，本 mod 不干预。
- **未做系统化性能测试**：帧率影响随倍率、场景物体密度和硬件变化，请以自己机器上的实际表现为准。
- **原版自带的高亮慢呼吸**（`Sin(×1.5)`，约 4 秒一个周期）保留了，这是设计如此，不是 bug。
- **名称显示**受游戏设置里的「显示物品名称」开关控制（`GameSettings.ShowObjectNames`）。
- **手柄**输入走另一套接口，本 mod 只覆盖键鼠。
- **切换场景**时高亮开关会自动复位，避免进新地图还亮着。
- 改键有效：mod 用的是 `InputManager.Action.Highlight` 枚举，你在设置里把高亮改到别的键也能用。

## 环境 / Tested with

- ATOM RPG: Trudograd — Steam 版
- BepInEx 5.4.23.6 (x64) / Unity 2021.3.45

## 变更记录 / Changelog

- 1.0.0 — 首版：半径倍率 + ALT 切换 + 描边修复
