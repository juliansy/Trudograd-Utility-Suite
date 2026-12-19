# Quick Console

打开游戏内置控制台的快捷键，并跳过每次启动都要输入的 `youshallnotpass` 口令。

## 配置

`BepInEx\config\com.julian.quickconsole.cfg`

```ini
[Keys]
ConsoleKey = F10            # 开关控制台的按键（None = 关闭）
ConsoleModifier = LeftControl   # 同时按住的修饰键（None = 单键）

[General]
SkipPassword = true         # 跳过 youshallnotpass 口令

[Debug]
Verbose = false
```

默认 **Ctrl + F10**。控制台内可用 `Help`、`AddItem <原型名>`、`Items`、`SaveGame` 等命令（注意实际命令名以 Help 为准）。

## 实现

- 打开控制台时通过 `Console.Toggle` 的 postfix 把私有字段 `youShallNotPass` 置为 false；
- `Console.ExecuteCommand` 的 prefix 再设一次作为保险；
- 因此任何时候都不需要再输入口令。

