# my-game-libra

局域网游戏的共用管理器。纯 C#，不依赖 Unity，客户端和房间进程都可以引用。

| 类 | 职责 |
|---|---|
| `App` | 创建并驱动各个管理器 |
| `Module` | 创建、初始化、每帧更新、销毁 |
| `EventMgr` | 按消息类型监听和派发 |
| `TimerMgr` | 毫秒计时，可重复、可取消 |
| `ObjectMgr` | 按类型取出和归还对象 |
| `RoomMgr` | 房间内玩家名单和位置 |
| `NetMgr` | 局域网 TCP 收发 |
| `LanAddress` | 挑本机局域网地址、显示房主地址、解析客人填的地址和端口 |
| `Deadlock` | 没通关且没有合法动作才是死局。局面仍在各游戏里 |
| `Shuffle` | 原地 Fisher-Yates。随机数由调用方提供 |
| `GridLanding` | 一列最近空格、一排槽的第一个空位。只读调用方的数组 |
| `QueueCursor` | 队头游标的前进和取值。游标 int 仍由游戏持有 |
| `ActionMgr` | 创建、推进、销毁行为。位移、缩放这类动画走 Tween 行为 |
| `TweenActionUIMove` | UI 锚点位移 |
| `TweenActionUIJump` | UI 锚点位移，中间抬一段弧 |
| `TweenActionScale` | 本地缩放 |
| `TweenActionMove` | 世界坐标位移 |
| `TweenActionUIAlpha` | UI 透明度 |
| `TweenActionUICanvasGroupAlpha` | CanvasGroup 透明度 |
| `TweenActionUIColor` | UI 颜色，只插 RGB |
| `ActionSpawn` | 几条行为同时跑 |
| `ActionCallback` | 执行时调一次回调 |
| `ActionPlaySound` | 执行时播一条 2D 音效 |
| `ActionSetActive` | 执行时开关一个物体 |
| `ReferencePool` | 临时引用对象的取出和归还 |
| `LocalStorage` | PlayerPrefs 键值，写入后可自动落盘 |
| `ScreenMgr` | 屏幕宽高、横竖和安全区 |
| `CameraMgr` | 登记场景相机和 UI 相机 |
| `SceneMgr` | 按场景名整场景替换 |
| `InputMgr` | 点击、拖动、缩放和返回键 |
| `QualityMgr` | 画质档和目标帧率 |
| `RedDotMgr` | 父子红点向上汇总 |
| `EffectMgr` | 按路径播特效，到时归还预制池 |

```csharp
var app = new App();
app.Init();
app.Net.StartServer(29000);
app.Room.SetLocalPlayer(1, "host");

// 每帧
app.Update(16);
```
