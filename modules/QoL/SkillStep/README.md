# Skill Step Tweaks

把技能/属性面板中「按住 Shift 点击加号或减号一次增减 5 点」的步进值改为可配置。

## 安装

把 `SkillStep.dll` 放到 `BepInEx\plugins\`。

## 配置

首次运行后生成 `BepInEx\config\com.julian.skillstep.cfg`：

- `Step.ShiftClickStep`：Shift 步进值，默认 20；
- `Step.IncludeSkills`：是否对技能加点生效，默认开启；
- `Step.IncludeStats`：是否对属性加点生效，默认关闭（属性上限 11，不需要大跨步）。

修改配置后重启游戏生效。
