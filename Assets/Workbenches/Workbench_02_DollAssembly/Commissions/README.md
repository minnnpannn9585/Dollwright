# 工作台 2 · 人偶委托

打开 `Assets/Workbenches/Workbench_02_DollAssembly.unity` 并按 Play。点击圆形操作台拼装，点击右侧木板上的委托纸进入关卡。首次游玩只出现「工作室」，通关后依次出现「街道 1」「街道 2」。

| 委托 | 可测试内容 |
| --- | --- |
| 工作室 | 三个重量按钮、两段可动齿轮带、终点前的吊环手 |
| 街道 1 | 三个吊环、一个重量按钮、一段可动齿轮带 |
| 街道 2 | 摆荡取滑翔翼、中途回工作台装翼、风带与荆棘、两个重量按钮和终点齿轮带 |

仓库按默认安装面分类。头装在顶部，成对的双腿装在底部，手臂可装在任一侧，翼装在背部。选中部件后可用右侧两个坐标微调，也可将部件拖回仓库。空白处按住左键拖动可查看整体。

A / D 移动。长按 E，用鼠标选择放下的部件。在吊环附近按住 F 摆荡，松手脱环。装备滑翔翼后，在风带中按住 F 展翼。长按 Z 倒放人偶与机关状态，松手后继续。Esc 可放弃当次尝试，恢复进入时的装配。

通关后回工作台并保留身上剩余的部件。第三关在中转工作台装翼后，再点「街道 2」从高台继续。进度、装配快照和一次性按键提示使用独立存档 `Dollwright.Workbench2.PaperCommissions.v1`。

三关在工作台场景中按需生成。布局位于 `Runtime/CampaignStage.Layout.cs`，机关、运动与回溯位于 `Runtime/CampaignStage.cs`，木板入口与存档位于 `Runtime/WorkshopCampaign.cs`。Play Mode 检查见 `WorkshopCampaignTests` 和 `AssemblyMountTests`。
