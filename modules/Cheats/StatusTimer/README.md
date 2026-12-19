# Status Timer

调整角色身上状态（buff/debuff）的剩余时长：**按住 PageUp 或 PageDown 点击右下角状态图标**。

## 用法

| 操作 | 效果 |
| --- | --- |
| 按住 `PageUp` 点击状态图标 | 持续时间 **+60 分钟** |
| 按住 `PageDown` 点击状态图标 | 持续时间 **-60 分钟** |

支持的状态（ConditionType）：中毒气体、寒冷、酒精成瘾、药物成瘾、超重、饥饿、特质效果、幻觉、兽语者、翻滚。

## 原理

- 状态图标点击走 `StatusHUD.OnPointerDown`，它根据 `hoverObject_idx` 取 `statusData[idx]`；
- `statusData[idx].hint` 是本地化后的 `condition.<名称>_hint`，据此反查 `ConditionType`；
- 条件对象在 `Character.Conditions[枚举值]`，其时长由 `_processTime` 决定
  （`EndTime = _processTime + 3600000`，即 1 小时），改 `_processTime` 即等量增减时长；
- 调整后调用 `StatusHUD.Invalidate()` 刷新图标上的倒计时。

## 配置

`BepInEx\config\com.julian.statustimer.cfg`

`ini
[Main]
Enable = true
ExtendKey = PageUp
ShortenKey = PageDown
StepMinutes = 60
MaxMultiplier = 2      # Effect 允许延长到原版时长 × 此倍数（1=不改）

[Debug]
Verbose = false
`

## 已知限制

- 只覆盖 `Character.Conditions`（`ConditionType` 枚举里的 10 种）；盲、眩晕、泰瑟等不在该数组里的状态不处理；
- 缩短到超过剩余时间时，状态会直接消失；
- 调整只改当前存档里的运行时数据，重载后按存档原值恢复（未修改存档写入逻辑）。


