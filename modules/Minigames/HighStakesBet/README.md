# High Stakes Bet — 高赌注纸牌 / Higher Card Game Stakes

为《ATOM RPG: Trudograd》纸牌小游戏提高赌注档位。

Raises the betting tiers of the card mini-game in *ATOM RPG: Trudograd*.

---

## 功能 / What it does

原版下注档位是 `为了开心 / 5 / 10 / 15 / 20` 卢布，本 mod 默认改为：

| 原档位 | 新档位 |
| --- | --- |
| 为了开心（0） | 20 |
| 5 | 100 |
| 10 | 500 |
| 15 | 2000 |
| 20 | 10000 |

界面上显示的数字会同步更新，且**跟随游戏语言**——中文显示「赌100卢布」，英文显示对应英文文案，俄文同理。

The on-screen labels update as well and follow the game language, because only the number inside the localized string is replaced.

## 安装 / Installation

1. 已安装 BepInEx 5.4.x（x64，Mono）到游戏根目录；
2. 把 `HighStakesBet.dll` 放进 `BepInEx\plugins\`；
3. 启动游戏。

1. Install BepInEx 5.4.x (x64, Mono) into the game folder.
2. Put `HighStakesBet.dll` into `BepInEx\plugins\`.
3. Launch the game.

## 配置 / Configuration

首次运行后生成：

```
BepInEx\config\com.julian.highstakesbet.cfg
```

| 键 | 默认值 | 说明 |
| --- | --- | --- |
| `BetMap` | `0=20,5=100,10=500,15=2000,20=10000` | 原档位=新档位，逗号分隔；改这里即可自定义 |
| `Multiplier` | `10` | `BetMap` 未匹配到时，新档位 = 原档位 × 该倍数 |
| `Verbose` | `false` | 日志详细程度；排查问题时设为 `true` |

`BetMap` 示例：

```ini
# 温和一点：只翻 5 倍
BetMap = 0=0,5=25,10=50,15=75,20=100

# 疯狂模式
BetMap = 0=100,5=1000,10=5000,15=20000,20=100000
```

## 注意事项 / Notes

- **「为了开心」现在不是免费局**：它从 0 变成了 20 卢布，但本地化文案里没有数字，所以按钮文字仍显示「为了开心」。想恢复免费，把 `BetMap` 里的 `0=20` 改成 `0=0`。
- **买不起的档位会被禁用**：这是游戏原有逻辑（`CheckMoney` 按钱包余额禁用按钮）。想玩 10000 的局，得先有 10000 卢布。
- 开局时游戏会从**双方**的会话金额和你的钱包里各扣一份赌注，这也是原版逻辑。
- 本 mod 只改下注档位，不改胜率、不改牌、不改奖励系数。

- **"For fun" is no longer free**: it went from 0 to 20 rubles, but its localized text contains no number, so the label still reads "为了开心". Set `0=0` in `BetMap` to restore the free game.
- **Unaffordable tiers are disabled** by the game's own `CheckMoney` logic.
- The bet is deducted from both sides' session money and from your inventory — original behaviour.
- The mod only changes bet tiers; it does not touch win rates, cards, or reward multipliers.

## 技术说明 / Technical

- 通过 Harmony 钩住 `ABBG.ABBGBetButtonHUD.Init`，改写 `Bet` 字段；
- 钩住 `LocalizedStyleText.UpdateText`（`LocalizedText` 的子类），在本地化写入文字后替换其中的数字。

- Harmony postfix on `ABBG.ABBGBetButtonHUD.Init` to rewrite the `Bet` field.
- Harmony postfix on `LocalizedStyleText.UpdateText` (`LocalizedText` subclass) to swap the number after localization runs.

## 环境 / Tested with

- ATOM RPG: Trudograd — Steam 版
- BepInEx 5.4.23.6 (x64)
- Unity 2021.3.45

## 变更记录 / Changelog

- 1.5.0 — 默认关闭详细日志（`Verbose = false`），仅保留一行加载提示
- 1.4.0 — 修正本地化键匹配（`abbg.mainmenu.Nrub`），首次打开即显示新数字
- 1.3.0 — 同时挂钩 `LocalizedStyleText`
- 1.0.0 — 首版
