# MaxGodotUI

**简体中文** | [English](README.en.md)

面向 Godot 4.7+ .NET 的通用 UI 控件、交互动效与美漫／卡牌视觉特效插件。插件以「宿主供数据与时钟、插件供组件与着色器」为边界，不绑定游戏规则、存档或音画资产，同时支持 C# 与 GDScript，运行时无需启用编辑器插件。

## 功能一览

| 模块 | 核心能力 | 代表组件 |
|---|---|---|
| 卡牌与交互容器 | 扇形手牌调度与瞄准、网格悬浮动效、真透视 3D 按压倾斜、可撕裂卡包、全息闪卡与错版叠加 | [UiCardHand](runtime/UiCardHand.cs)、[UiCardFace](runtime/UiCardFace.cs)、[UiHandFan](runtime/UiHandFan.cs)、[UiCardMotionTile](runtime/UiCardMotionTile.cs)、[UiCardTilt3D](runtime/UiCardTilt3D.cs)、[UiPackPouch](runtime/UiPackPouch.cs)、[UiCardFx](runtime/UiCardFx.cs) |
| 美漫风格控件与面板 | 斜切／星芒／切角矢量按钮、带尖尾气泡与白边分镜框、GPU 网点面板、等离子进度条与警示裂隙牌 | [UiComicButton](runtime/UiComicButton.cs)、[UiComicFrame](runtime/UiComicFrame.cs)、[UiComicPanel](runtime/UiComicPanel.cs)、[UiEnergyBar](runtime/UiEnergyBar.cs)、[UiFracturePanel](runtime/UiFracturePanel.cs) |
| 引导、悬停与高亮 | 多目标聚光挖空引导、自适应安全区悬停说明、距离场柔光描边、弯曲／飘带箭头与通用拖放面 | [UiSpotlightGuide](runtime/UiSpotlightGuide.cs)、[HoverInspector](runtime/HoverInspector.cs)、[HoverDetails](runtime/HoverDetails.cs)、[UiHighlight](runtime/UiHighlight.cs)、[UiArrow](runtime/UiArrow.cs) |
| 动效时间轴与手感反馈 | 宿主显式时钟与效果预算、可中断滑入滑出、浮游／拖拽惯性运动、挤压与数值滚动触感 | [UiTimeline](runtime/UiTimeline.cs)、[UiPanelTransition](runtime/UiPanelTransition.cs)、[SurfaceMotion](runtime/SurfaceMotion.cs)、[UiJuice](runtime/UiJuice.cs)、[UiMotion](runtime/UiMotion.cs) |
| 冲击演出与 2D/3D 特效 | 3D 十字能量光束与冲击波、弹道／斩击／星芒、爆发词、斜切横幅、速度线与边缘火焰光环 | [UiBeam3D](runtime/UiBeam3D.cs)、[UiProjectile](runtime/UiProjectile.cs)、[UiSlashArc](runtime/UiSlashArc.cs)、[UiComicCallout](runtime/UiComicCallout.cs)、[UiShowcaseAura](runtime/UiShowcaseAura.cs) |
| 程序化背景与 2.5D 舞台 | 五类交叉淡化程序化背景、多层景深视差容器、图元漫画描边网点与单遍舞台氛围 | [ShaderBackground](runtime/ShaderBackground.cs)、[UiParallaxBackdrop](runtime/UiParallaxBackdrop.cs)、[UiRitualStage](runtime/UiRitualStage.cs)、[UiBackdropStage](runtime/UiBackdropStage.cs)、[UiSceneAtmosphere](runtime/UiSceneAtmosphere.cs) |
| 基础控件与无锯齿绘图 | 主题与控件构造、文本刷新绑定、无 MSAA 像素级抗锯齿多边形绘制、引用计数网点贴图 | [UiControls](runtime/UiControls.cs)、[UiStyles](runtime/UiStyles.cs)、[UiTextBinding](runtime/UiTextBinding.cs)、[UiVector](runtime/UiVector.cs)、[UiHalftone](runtime/UiHalftone.cs) |
| 着色器库（50 个文件） | 覆盖背景、氛围、3D 表面与遮挡、卡袋／卡套、美漫面板／光环、高光／聚光遮罩的 Compatibility shader | [UiShaders](runtime/UiShaders.cs) 与 `shaders/` 目录 |

## 共享三维控件

[UiStage3D](runtime/UiStage3D.cs) 让多个模型共用透明正交视口。调用 `Configure(canvasSize)`，把模型挂在 `World` 下，用 `At(pixel, depth)` 将画布点换算到局部坐标。每个单位对应一个逻辑像素，正 Z 朝向镜头。输入和文字留给原生控件。

- [UiRelief3D](runtime/UiRelief3D.cs) 的 `Build(contour, thickness, offset, front, sides)` 将相对转轴的简单多边形挤出为实体。轮廓和背面偏移按画布坐标传入。运行中可独立更换 `Fill`、`Side`。配合 `UiComicButton.ExternalSurface` 可读取 `HoverAmount` 和 `PressAmount` 驱动模型，按钮与文字保持原位。
- [UiSolidCard3D](runtime/UiSolidCard3D.cs) 先 `Configure(size, thickness, edge, glint)` 再 `SetFaces(frontTexture, backTexture)`。宿主驱动 `SampleFlip(progress)`，进度 0、0.5、1 分别显示背面、侧沿、正面。单独表现外包装时，在入树前设置 `UiPackPouch.InputOnly = true`，按撕口和分离进度驱动模型。
- 三维能量表面的普通和遮挡版本支持[世界坐标刻纹](shaders/engraved_stone_3d.gdshaderinc)。将 `stone_scale` 从默认 0 调至正数启用矿物分层和金属嵌条，`inlay_strength` 控制嵌条强度。流光跟随显式时钟。

## 安装与环境

- **环境要求**：Godot 4.7.2 .NET 与 .NET 8 SDK，兼容 GL Compatibility 渲染后端。
- **安装方式**：将本仓库根目录放到宿主工程 `addons/max_godot_ui/`。宿主 `.csproj` 保留 Godot 默认源码包含规则与 `<EnableDynamicLoading>true</EnableDynamicLoading>`。
- **独立性**：不依赖外部插件或特定宿主架构；运行时无需在编辑器中启用插件即可实例化全部 C# 类与 shader。

## 快速上手

### 1. 程序化背景交叉淡化（C# / GDScript）

```csharp
var style = new BackgroundStyle {
    Shader = GD.Load<Shader>("res://addons/max_godot_ui/shaders/background_nebula.gdshader"),
    PrimaryColor = new Color("55bbcc"),
    SecondaryColor = new Color("665599")
};
var background = new ShaderBackground { Size = new Vector2(1280, 720) };
AddChild(background);
background.SetStyle(style, 0.18);
// 在宿主 _Process 中按统一时钟推进，暂停时保持 clock 不变且 delta 传 0
background.UpdateSurface(clock, delta, pointerNorm, GetViewportRect().Size);
```

```gdscript
var style = load("res://addons/max_godot_ui/runtime/BackgroundStyle.cs").new()
style.Shader = load("res://addons/max_godot_ui/shaders/background_starmap.gdshader")
var background = load("res://addons/max_godot_ui/runtime/ShaderBackground.cs").new()
add_child(background)
background.size = Vector2(1280, 720)
background.SetStyle(style, 0.18)
background.UpdateSurface(clock, delta, Vector2.ZERO, Vector2(1280, 720))
```

### 2. 距离场柔光高亮与显式时间轴

```csharp
var outline = new UiHighlight { Source = cardVisual, Radius = 6f };
decorationLayer.AddChild(outline);
outline.SetStyle(new HighlightStyle { Ink = Colors.Cyan, GlowWidth = 8f, CornerLength = 14f, FlowSpeed = 1.2f });
outline.UpdateSurface(clock, delta);

var timeline = new UiTimeline();
AddChild(timeline);
timeline.Animate(panel, 0.18, p => panel.Modulate = new Color(1, 1, 1, p), channel: 0);
timeline.Advance(0, delta);
```

### 3. 交互式卡面 3D 按压倾斜

```csharp
var tilt = new UiCardTilt3D { Size = new Vector2(240f, 336f) };
tilt.Configure(new Vector2(240f, 336f), oversampleScale: 1.25f);
tilt.MountContent(cardFaceControl);
AddChild(tilt);
tilt.RequestCapture(3);
// 指针悬停时传入 [0, 1] 归一化坐标，指针触及处视觉压下并投射透视阴影
tilt.SetTiltTarget(active: true, normPointer: new Vector2(0.25f, 0.30f));
```

### 4. 组合手牌与 5∶7 卡面

[UiCardHand](runtime/UiCardHand.cs) 扩展 [UiHandFan](runtime/UiHandFan.cs)，将增量发牌、拖拽预览、倾斜和惯性运动组合成可直接绑定数据的手牌。每个 [UiHandCard](runtime/UiHandCard.cs) 持有独立卡面、可翻转的正面层和可选标记。仅使用排布或已有专用卡牌控件时，可继续使用底层的 `UiHandFan`。

```csharp
var hand = new UiCardHand();
AddChild(hand);
hand.DisplayFace = (face, id) =>
{
    if (!face.BeginFace(id.ToString())) return;
    face.PaperFrame(null, Colors.SteelBlue, Colors.Black, Colors.Gold, false);
    face.AddTitlePlate(UiCardFace.Finish.Matte, Colors.White, Colors.Gray,
        Colors.White, Colors.Black, false);
    face.TitleText($"Card {id}", new(24, 8, 310, 50), 22, Colors.Black, false);
    face.RulesBody("[b]Example[/b]");
};
hand.ShowCards([10, 11], true);
hand.SetInteraction(true, true, true);
hand.CardClicked = id => GD.Print(id);
```

- [UiCardFace](runtime/UiCardFace.cs) 在 360×504 画布中组合插画、标题条、徽章、正文和印刷叠层。`BeginFace` 根据宿主提供的键跳过重复绘制，键应包含会影响外观的全部数据。通过 [UiCardStyle](runtime/UiCardStyle.cs) 传入字体、颜色等主题，插画传入 `Texture2D`。可独立使用 [UiRoundedFrame](runtime/UiRoundedFrame.cs) 绘制各边线宽不同的圆角边框。
- `ShowCards` 按唯一 ID 同步手牌。`ChangeCards(ids, destination, played, redraw)` 在离手演出后补牌，未出牌传 `-1`，整手重抽传 `redraw: true`。`CreateCardBack` 返回挂在手牌项上的背面控件。外部时间轴可配合 `GetTransitionClock` 提供同步的秒数。`GetCard(id).SetMarker` 按需创建随卡面倾斜的标记。
- GDScript 使用 `BindFaces(Callable(self, "make_face"), Callable(self, "paint_face"))` 绑定无参数工厂和 `(face, id)` 绘制函数。工厂每次返回一个全新的 `UiCardFace`，`ShowCards` 接受 `PackedInt64Array` 和是否演出首发的布尔值。点击监听 `CardPressed` 信号。

---

## 功能模块详解

### 卡牌与交互容器

- [UiHandFan](runtime/UiHandFan.cs)：通用 2D 扇形手牌容器。负责按 ID 增量同步 `Synchronize`、卡堆贝塞尔飞入与翻面抽牌、弃牌弧线退场 `AnimateDiscarded`、连续弹簧重排、悬停放大、选中高亮与原生拖拽瞄准 `UiArrow`。
- [UiCardMotionTile](runtime/UiCardMotionTile.cs)：适用于牌组、图鉴与奖励网格的卡牌容器，封装交错弹入动画、待机微动、基于 `UiCardTilt3D` 的指针 3D 按压倾斜、悬停置顶放大与描边高光。
- [UiCardTilt3D](runtime/UiCardTilt3D.cs)：将任意 2D 卡面子控件捕获到离屏 `SubViewport`，通过单遍透视射线平面着色器 `card_tilt_3d` 实现光标按压感倾斜、光泽扫光与底层阴影。
- [UiPackPouch](runtime/UiPackPouch.cs)：交互式金属箔卡包控件，配合 `comic_pack_tear` 着色器支持横向拖拽划开撕裂与点击快拆，释放剪口闪粉轨迹与分离动画。
- [UiCardFx](runtime/UiCardFx.cs)：提供通用 2D 卡面特效辅助方法，包括全息闪膜叠加 `AddHoloOverlay`（`holo_foil_2d`）、错版故障材质 `CreateGlitchMaterial`（`glitch_shift_2d`）、红青重影文字 `AddChromaticGhostLabel` 及错位印刷叠加控件 `UiGlitchOverlay`。

### 美漫风格控件与面板

- [UiComicButton](runtime/UiComicButton.cs)：继承原生 `Godot.Button`（完整保留信号与禁用行为），绘制 `"skew"`（斜切）、`"starburst"`（双层 24 齿星芒）、`"cut"`（倒角铭牌）与 `"blade"`／`"blade_left"`／`"blade_right"`（菱刃）按钮，带双色硬影、Ben-Day 网点、扫光与待机呼吸脉冲。
- [UiComicFrame](runtime/UiComicFrame.cs)：输入透明的漫画分镜框与带黑墨尖尾的对话气泡，支持斜切轮廓、白边隔离沟（Gutter）、双色错位硬影、网点底纹与标题区分割唇边。
- [UiComicPanel](runtime/UiComicPanel.cs)：基于单遍 `comic_panel` 着色器的硬边面板，支持斜切倒角、高光斜边、边角印刷网点及双色硬影（`ConfigurePop`）。
- [UiEnergyBar](runtime/UiEnergyBar.cs)：分阶硬边 Cel 等离子进度条，搭配达标过载态与前端四角星芒脉冲。
- [UiFlameRibbon](runtime/UiFlameRibbon.cs)：锯齿边缘带动态燃火尾羽的美漫警示丝带横幅。
- [UiFracturePanel](runtime/UiFracturePanel.cs)：深墨底配 Voronoi 发光熔岩裂隙的警戒卡片／词条框。
- [UiDiamondCrest](runtime/UiDiamondCrest.cs)：带金丝翼缘与 Cel 切面的菱形徽章底座控件。

### 引导、悬停与高亮

- [UiSpotlightGuide](runtime/UiSpotlightGuide.cs)：输入透明的新手引导层，配合 `spotlight_mask` 着色器支持最多 4 个实时动态矩形挖空、漫画角标高光框、流动箭纹导向飘带与自动避让目标的紧凑提示卡。
- [HoverInspector](runtime/HoverInspector.cs)：锚定在画布安全区内的交互式说明列，自动在来源左右翻转、防裁切上移并支持超高滚动；搭配 `ContainsPoint` / `Retains` 在离开延迟内平滑关闭。
- [HoverDetails](runtime/HoverDetails.cs)：轻量 `PanelContainer` 浮层，将宿主构建的详情控件定位在画布锚点旁并保留边缘安全距。
- [UiHighlight](runtime/UiHighlight.cs) 与 [HighlightStyle](runtime/HighlightStyle.cs)：输入透明的 `highlight_outline` 距离场亮边与柔光控件，支持样式平滑渐变、`Pulse` 临时闪烁、角标与绕框流光，跨父节点重排不丢状态。
- [UiArrow](runtime/UiArrow.cs)：输入透明的方向指示箭头，支持弯曲与直线路径、`PointBetween` 自动连接旋转缩放后控件边框，以及带黑墨边与高亮核心的 `ComicRibbon` 漫画能量带。曲线的描边、色带与亮芯各一次绘制整条渐细折线，绘制次数不随采样点数增加。
- [UiDropSurface](runtime/UiDropSurface.cs)：与业务规则解耦的通用点击与原生拖拽接收面，通过 `ValidateDrop` 回调判定合法性并发射位置／载荷信号。

### 动效时间轴与手感反馈

- [UiTimeline](runtime/UiTimeline.cs)：有界、显式步进动画调度器。通道编号由宿主定义；支持 `MaxEffects` / `MaxParticles` 预算淘汰、按目标取消 `CancelTarget`、立即收束 `FinishAll` 与随设置加速。
- [UiPanelTransition](runtime/UiPanelTransition.cs)：驱动在宿主 `UiTimeline` 上的可中断面板进出场组件，支持位移＋淡变与纯位置淡变切换，发出一次性的 `Completed(bool shown)` 信号。
- [SurfaceMotion](runtime/SurfaceMotion.cs)：不改布局与命中区域的视觉层运动模型，计算待机浮游摆角、指针悬停倾角、拖拽速度甩尾、静止阅读区收敛及挤压拉伸 `JuiceUp` / `Shake`。
- [UiJuice](runtime/UiJuice.cs)：提供同卡多控件同步待机浮游／整卡悬停编组器 `UiFloatRig`，以及轻量触感原语（`Punch`、`RollInt` 滚动跳字、`SlamStamp` 印章砸落、`EnterElastic` 弹性滑入）。
- [UiMotion](runtime/UiMotion.cs)：基于场景树 `Tween` 的轻量工具（`Move`、`Flash`、`Shake`、`StopShake`），自动随树暂停并清理位移状态。

### 冲击演出与 2D/3D 特效

- [UiBeam3D](runtime/UiBeam3D.cs)：3D 空间十字能量光束与落地冲击环管理器，自动推进寿命并释放节点。
- [UiFacetMesh3D](runtime/UiFacetMesh3D.cs) 在一个动态表面内绘制平面着色的三角形。调用 `Configure(最大三角形数, 覆盖所有姿态的 Aabb)` 分配一次，每帧依次调用 `BeginFaces()`、任意次 `AddFace(a, b, c, tint, gains, path)` 和 `EndFaces()`。顶点按顺时针排列，`gains` 三分量分别控制 BC、CA、AB 的亮度（0～1），`path` 是 A、B、C 的流光相位（周期数）。相邻面共享端点的相位。通过 `SurfaceMaterial` 设置 `seam_light_3d` 的时钟、颜色等参数。减少面数或提交空帧时自动清除旧面。
- [UiProjectile](runtime/UiProjectile.cs)：根据 `Sample(progress, detailed)` 绘制能量光束（`beam`）、尖锋弹道（`bolt`）、弧形斩击（`slash`）、闪电链（`lightning`）与冲击波（`shockwave`）。
- [UiSlashArc](runtime/UiSlashArc.cs)：双色新月斩击弧光与中心爆散墨线控件。
- [UiBurst](runtime/UiBurst.cs)：确定性局部几何冲击（`cross` / `rays` / `segments` / `ring` / 漫画风格 `ComicStyle`），向时间轴申报粒子预算。
- [UiComicCallout](runtime/UiComicCallout.cs)：锯齿黑墨星芒配倾斜描边爆发词，支持色散重影。
- [UiBannerSlash](runtime/UiBannerSlash.cs)：不阻塞输入的斜切大标题／副标题横幅，内置切入／停顿／切出曲线。
- [UiFloatingText](runtime/UiFloatingText.cs)：受画质等级控制的弹出跳字工具，暴击／高光自动附带 `UiBurst` 星芒。
- [UiSpeedlines](runtime/UiSpeedlines.cs)：可控焦心、脉冲强度与双色交替的径向漫画速度线。
- [UiEdgeFlame](runtime/UiEdgeFlame.cs)：沿矩形或切角外框轮廓升腾的多边形距离场火焰与微火星光环。
- [UiShowcaseAura](runtime/UiShowcaseAura.cs)：适用于商店卡槽或展示区的 6 模式程序化聚光／法阵／电弧／烈焰底层光环。

### 程序化背景与 2.5D 舞台

- [ShaderBackground](runtime/ShaderBackground.cs) 与 [BackgroundStyle](runtime/BackgroundStyle.cs)：双绘制面交叉淡化背景控件，由宿主传入时间与归一化指针，内置 5 套零纹理单遍背景着色器。
- [UiParallaxBackdrop](runtime/UiParallaxBackdrop.cs)、[UiParallaxFx](runtime/UiParallaxFx.cs) 与 [ComicLayerStyle](runtime/ComicLayerStyle.cs)：2.5D 多层景深视差容器，自动计算防露边 Overscan 余量、驱动图层周期摆动／滑行，并为各图层与独立道具挂载单遍 Ben-Day 网点＋描边＋调色着色器及全息环／离子束／雷达闪烁道具特效。
- [UiRitualStage](runtime/UiRitualStage.cs)：单遍 GPU 舞台背景，绘制旋转星盘、硬边光束与底角云影。
- [UiBackdropStage](runtime/UiBackdropStage.cs)：为漫画或手绘背景图叠加 GPU 微视差、扫过光束与星尘火星。
- [UiSceneAtmosphere](runtime/UiSceneAtmosphere.cs)：柔和体积光锥、确定性微尘、外角印刷网点与暗角氛围层。
- [AmbientView](runtime/AmbientView.cs)：为传入纹理提供低对比微距视差与扫光呼吸。

### 基础控件、抗锯齿绘图与工具

- [UiControls](runtime/UiControls.cs)：轻量工厂，构造文本、按钮、分隔线、面板、`PadScroll` 滚动留白及防连点／防穿透按钮绑定 `BindPress`。
- C# 方法 `UiControls.FitSingleLine(font, text, availableWidth, minSize, maxSize)` 返回单行能放下的最大整数字号和实测宽度 `(Size, Width)`。字号范围含两端，要求 `1 <= minSize <= maxSize`。最小字号仍超宽时返回该字号和实际宽度。调用方预先扣除留白，并自行处理换行或省略。每次传入设计字号上限，文字变短时即可恢复原字号。
- [UiStyles](runtime/UiStyles.cs)：由宿主配置色板与内边距生成通用 `Theme` 及平滑 `StyleBoxFlat`。
- [UiTextBinding](runtime/UiTextBinding.cs)：响应式文本刷新绑定，支持退场冻结（`Enabled = false`）以防业务对象释放后刷新。
- [UiVector](runtime/UiVector.cs)：根据像素缩放自适应调整羽化宽度的抗锯齿多边形与折线绘制（`DrawPolygonAA`、`DrawPolylineAA`、`DrawLineAA`），保证无 2D MSAA 的 GL Compatibility 后端下旋转／斜切轮廓依然平滑。
- [UiHalftone](runtime/UiHalftone.cs)：引用计数共享无缝 45° Ben-Day 圆点贴图，离树零泄漏自动释放。
- [UiShaders](runtime/UiShaders.cs)：按名称缓存编译后的 `Shader` 资源，并为每个表面返回独立参数的 `ShaderMaterial`。

---

## 着色器库（`shaders/`）

全部着色器基于 GL Compatibility 路径编写，不依赖屏幕采样或内置 `TIME`；通过 `UiShaders.Material("<名称>")` 加载：

| 类别 | 文件 | 用途 |
|---|---|---|
| **背景与氛围（10）** | [background_common.gdshaderinc](shaders/background_common.gdshaderinc) | 背景着色器共用噪声、星点与调色头文件 |
| | [background_nebula](shaders/background_nebula.gdshader) | 流动星云色带背景 |
| | [background_starmap](shaders/background_starmap.gdshader) | 星图网格与轨道线背景 |
| | [background_warp](shaders/background_warp.gdshader) | 径向跃迁光带背景 |
| | [background_field](shaders/background_field.gdshader) | 外围脉冲能量场背景 |
| | [background_halo](shaders/background_halo.gdshader) | 扩散谐振光环背景 |
| | [ambient](shaders/ambient.gdshader) | 传入背景图的微视差与扫光呼吸 |
| | [scene_atmosphere](shaders/scene_atmosphere.gdshader) | 体积光锥、确定性微尘与网点暗角 |
| | [comic_ritual_stage](shaders/comic_ritual_stage.gdshader) | 旋转星盘、硬边光束与底角云影舞台 |
| | [comic_backdrop_fx](shaders/comic_backdrop_fx.gdshader) | 漫画背景微视差、扫光束与微粒 |
| **卡牌、卡包与 3D 表面（21）** | [card_surface](shaders/card_surface.gdshader) | 2D 卡面扫光、全息、揭示与斜切溶解 |
| | [card_tilt_3d](shaders/card_tilt_3d.gdshader) | 2D 卡面真透视 3D 按压倾斜与阴影 |
| | [holo_foil_2d](shaders/holo_foil_2d.gdshader) | 2D 棱镜斜向全息闪卡叠加层 |
| | [glitch_shift_2d](shaders/glitch_shift_2d.gdshader) | 2D 错版扫描线偏移与 RGB 色差撕裂 |
| | [comic_pack_tear](shaders/comic_pack_tear.gdshader) | 金属箔卡包沿撕口变形、高光与裂开 |
| | [holo_foil_3d](shaders/holo_foil_3d.gdshader) | 3D 卡面全息斜光反射与微纹理 |
| | [slot_pocket_3d](shaders/slot_pocket_3d.gdshader) | 3D 卡袋透明玻璃高光与候选呼吸边框 |
| | [lock_seal_3d](shaders/lock_seal_3d.gdshader) | 3D 卡位脉冲锁定封印格纹 |
| | [card_shadow_3d](shaders/card_shadow_3d.gdshader) | 3D 卡牌悬空投影柔影 |
| | [table_mat_3d](shaders/table_mat_3d.gdshader) | 3D 牌桌防滑垫网格、刻线与聚光灯感 |
| | [table_wood_3d](shaders/table_wood_3d.gdshader) | 3D 牌桌镶木纹与金属嵌线边框 |
| | [table_floor_3d](shaders/table_floor_3d.gdshader) | 3D 场景地面渐变与径向灯光氛围 |
| | [energy_surface_3d](shaders/energy_surface_3d.gdshader) | 世界坐标连续的受光实体表面，带流动光带及可选交点 |
| | [solid_energy_surface_3d](shaders/solid_energy_surface_3d.gdshader) | 同一流光的全不透明版本，省去逐片元丢弃判断 |
| | [faceted_energy_surface_3d](shaders/faceted_energy_surface_3d.gdshader) | 随模型运动的流光，每个面可独立调节呼吸周期和相位 |
| | [seam_light_3d](shaders/seam_light_3d.gdshader) | 沿指定共边移动的窄光带与光晕，面内保持静态 |
| | [mist_particle_3d](shaders/mist_particle_3d.gdshader) | 球形网格粒子，局部三维噪声与柔和的轮廓衰减 |
| | [energy_common_3d](shaders/energy_common_3d.gdshaderinc) | 共用的光带与色彩计算 |
| | [occlusion_3d](shaders/occlusion_3d.gdshaderinc) | 多目标屏幕遮罩与深度比较 |
| | [masked_surface_3d](shaders/masked_surface_3d.gdshader) | 支持遮挡淡化的受光顶点色表面，可选贴图和自发光 |
| | [masked_overlay_3d](shaders/masked_overlay_3d.gdshader) | 同一遮罩下的半透明双面顶点色表面 |
| **美漫控件与特效（14）** | [comic_panel](shaders/comic_panel.gdshader) | 黑墨倒角面板、硬阴影、网点与扫光 |
| | [comic_layer](shaders/comic_layer.gdshader) | 2.5D 视差图层的 45° 网点与外轮廓墨线 |
| | [comic_logo_sheen](shaders/comic_logo_sheen.gdshader) | Alpha 轮廓内裁切金属扫光横纹 |
| | [comic_energy_bar](shaders/comic_energy_bar.gdshader) | 硬边 Cel 等离子分阶能量条 |
| | [comic_flame_ribbon](shaders/comic_flame_ribbon.gdshader) | 锯齿撕裂横幅与焰尾动效 |
| | [comic_fracture_panel](shaders/comic_fracture_panel.gdshader) | Voronoi 熔岩裂隙警戒底板 |
| | [comic_edge_flame](shaders/comic_edge_flame.gdshader) | 多边形／倒角轮廓升腾火焰光环 |
| | [comic_showcase_aura](shaders/comic_showcase_aura.gdshader) | 6 模式陈列聚光／符阵／电弧／烈焰光环 |
| | [comic_slash_arc](shaders/comic_slash_arc.gdshader) | 新月形高速斩击弧光 |
| | [comic_speedlines](shaders/comic_speedlines.gdshader) | 双色交替径向漫画速度线 |
| | [comic_holo_ring](shaders/comic_holo_ring.gdshader) | 全息旋转环、扫描弧与六角锁装饰 |
| | [comic_energy_fx](shaders/comic_energy_fx.gdshader) | 离子喷焰、光柱、流水灯条与扫描光幕 |
| | [comic_beacon_spark](shaders/comic_beacon_spark.gdshader) | 星标呼吸灯、星群、雷达波与周期电弧 |
| | [energy_beam_3d](shaders/energy_beam_3d.gdshader) | 3D 空间能量连线光束与冲击扩散环 |
| **轮廓、几何与遮罩（5）** | [highlight_outline](shaders/highlight_outline.gdshader) | 像素导数抗锯齿距离场外发光轮廓与角标 |
| | [spotlight_mask](shaders/spotlight_mask.gdshader) | 最多支持 4 处动态羽化圆角挖空的半透明暗幕 |
| | [rounded_frame](shaders/rounded_frame.gdshader) | 单遍抗锯齿圆角边框与实心填充 |
| | [rectangle_edges](shaders/rectangle_edges.gdshader) | 矩形边缘柔和羽化或高亮描边 |
| | [ripple](shaders/ripple.gdshader) | 局部水波／能量涟漪扰动 |

---

### 连续的三维流光表面

用 `UiShaders.Material("energy_surface_3d")` 创建材质并赋给相邻网格的 `MaterialOverride`，无需 UV 或贴图。世界坐标决定纹理位置，顶点 RGB 同时调制底色和自发光，材质保留深度、场景灯光和投影。

- `base_color` 与 `wash_color` 控制色块，`flow_color` 与 `core_color` 控制光带，`intensity` 调整亮度。
- 在 XZ 平面用非零 `direction` 指定流向。`speed` 按世界单位每秒计，`scale_world` 调整纹理大小。相邻材质使用相同参数与显式秒数 `clock`。`detail = 2` 流动，其余档静止。
- `point_spacing` 默认 0，正值在水平面显示抗锯齿交点。交点相对世界原点偏移半个间距。`point_color` 的透明度控制可见度。

移动模型用 `UiShaders.Material("faceted_energy_surface_3d")`。流光改在局部坐标采样，速度和图案大小以模型单位计。为每个面分开顶点，在该面各顶点写入相同的 `UV2`。X 是相位（以一整轮为 1），Y 是周期秒数（非正时取 4）。`pulse_strength` 控制明暗振幅，设为 0 可单独关闭呼吸。`rim_color` 的透明度控制边光强度，`rim_power` 越大，边光越窄。`detail` 低于 2 时流光和呼吸都静止。

只照亮指定接缝时用 `seam_light_3d`。三角形三个顶点按顺序写入 UV (1,0)、(0,1)、(0,0)。在每个顶点的 UV2.x 写入同一掩码，三条对边的位值依次为 1、2、4，0 表示整面无光。UV2.y 沿路径插值，1 为一个周期，共边端点应写入相同的值。宿主驱动 `clock`，用 `speed` 控制每秒周期数，`half_width_px` 控制半宽。强度为 0 或 `detail` 低于 2 时隐藏接缝光。

将 `mist_particle_3d` 用于平滑法线的球形网格。实例颜色和透明度乘以 `tint`，`INSTANCE_CUSTOM.xyz` 为各粒子偏移噪声，`grain_scale` 控制局部采样密度。网格可自由旋转和缩放。

### 局部遮挡淡化

每个视口创建一个 [UiOcclusionMask3D](runtime/UiOcclusionMask3D.cs)。用 `Bind(material, minWorldY)` 绑定 `energy_surface_3d`、`masked_surface_3d` 和 `masked_overlay_3d`，低于指定世界高度的部分保留。始终不需要淡化时可用 `solid_energy_surface_3d`。

目标或相机变化时调用 `Clear()`，逐个调用 `AddEllipse(center, radii, depth, strength, feather)`，最后 `Upload()`。中心和半径使用视口左上为原点的像素坐标，深度取相机局部坐标的负 Z。强度和羽化宽度为 0～1，羽化按半径计。宿主决定目标和时间。仅比各目标靠近相机的片元参与淡化，重叠时取最大覆盖。清空后仍需上传。

要保护一片水平区域，调用 `SetPlaneMask(mask, bounds, worldY, strength, feather)`。将二维纹理的红色通道映射到世界 XZ 平面的 `Rect2`，左上角对应最小 X 和最小 Z。白色区域淡化前景，黑色区域保留原材质。透视和正交相机都沿当前视线投影，仅淡化高于 `worldY` 且挡在区域前方的片元，仍保留 `Bind` 指定的底部。强度 `strength` 和相邻纹素之间的过渡宽度 `feather` 均取 0～1，默认均为 1。重叠的椭圆和平面遮罩取最大值。

```csharp
// 每个纹素代表一块 1×1 的地面。区域从世界坐标 (-4, 0, -3) 开始。
occlusion.SetPlaneMask(coverage, new Rect2(-4, -3, 8, 6), 0, 1, .25f);
```

相机移动时投影自动更新。同尺寸内容可原位更新 `ImageTexture`，替换纹理或移动矩形时再次调用 `SetPlaneMask`。`Clear()` 仅清空椭圆，`ClearPlaneMask()` 独立关闭平面遮罩。视口退出时调用 `Release()`，解除材质绑定并释放参数纹理。平面遮罩纹理由调用方管理。

## 设计约定与跨语言调用

- **显式时钟与暂停冻结**：时间推进类组件（`ShaderBackground`、`UiHighlight`、`UiArrow`、`UiTimeline`、`UiSceneAtmosphere`、`UiParallaxBackdrop`、`UiSpotlightGuide` 等）均不读取全局系统时间；由宿主在每帧传入统一时钟 `clock` 与 `delta`，暂停时保持 `clock` 不变或 `delta = 0` 即可完全冻结视觉状态。
- **三档画质降级（`Detail`）**：大部分视觉组件支持 `Detail = 2 / 1 / 0`（对应完整动效 / 静态精简 / 关闭特效但保留必要边框与语义标记），方便宿主直接联动图形设置。
- **零泄漏生命周期**：所有自建 `ShaderMaterial`、`Texture2D` 与 `SubViewport` 资源均在节点 `_ExitTree()` 时主动解绑或释放引用计数。
- **GDScript 互操作说明**：公开属性、`Callable` 与信号均对 GDScript 开放；注意 C# 可选参数不会自动转为 GDScript 默认参数，GDScript 调用时请补齐完整参数（空回调用 `Callable()`，空对象用 `null`），且回调请传 `Callable(self, "method_name")`（受 Godot `.NET` Issue #97358 限制，GDScript 匿名函数或 `.bind()` 不可跨 C# 托管 `Callable` 往返）。
- **职责边界**：本插件不认识卡牌、战斗、商店、奖励或游戏流程，也不提供存档、本地化字典、主题色板或美术／音频资产；这些内容完全由宿主工程传入。

## 表单控件

[UiForms](runtime/UiForms.cs) 提供 C# 方法 `LabeledRow`、`IntSpin`、`DoubleSpin`、`EnumDropdown`、`ActionButton` 和 `ClearChildren`。`TexturePicker` 接收资源目录、过滤条件、预览尺寸与按钮文案。`Message` 传入确认回调时显示确认框。用 `Matches` 过滤文本，再将源索引、稳定标识和显示文案组成的行传给 `Populate` 重建 ItemList。返回保留的选中标识、首个可用标识或 null。数据、校验与操作由宿主提供。

## 许可

采用 [MIT License](LICENSE)。随源码请保留 Godot 自动生成的 `.cs.uid` 与 `.gdshader.uid` 文件。
