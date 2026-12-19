# 经济与交易

## 商人与交易面板调整

配置节：`[Economy.TraderTuning]`

- `CashBonusAtBarter200Multiplier`：讨价还价 200 级现金增加效果的倍率（默认 10）。
- `RestockSpeedAtBarter250Multiplier`：讨价还价 250 级补货速度倍率（默认 10）。
- `RightClickTraderExitLiquidatesStock`：交易面板右键退出按钮时把商人库存折算为现金并清空。
- `RightClickContainerExitLiquidatesContents`：容器拾取面板右键退出按钮时把右侧容器物品折算为现金并清空。
- `RightClickBlankAreaClosesPanel`：空白处右键关闭当前面板（组合键右键不触发）。
- `VerboseLogging`：调试日志。

> 说明：右键面板动作目前与商人调整同属一个模块，后续会拆分为 `Interface.PanelRightClickActions`。
