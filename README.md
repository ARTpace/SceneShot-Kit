# SceneShot-Kit

SceneShot-Kit 是一个功能强大的 Unity 截图工具包，提供覆盖游戏视图、场景视图的完整截图解决方案，支持构图辅助线、透明背景、全景截图、批量截图、水印合成等专业功能。

## 📋 项目概述

SceneShot-Kit 是专为 Unity 开发者设计的截图工具集合，旨在简化游戏截图、宣传图与素材的创建、管理和查看流程。无论是日常开发截图、产品宣传图，还是 360° 全景素材，SceneShot-Kit 均能一站式满足需求。

**版本：** v1.0.0  
**包名：** `com.sceneshotkit.editor`

---

## ✨ 功能特点

### 🎮 GameView 截图 Overlay
- **浮动工具栏**：游戏视图内嵌悬浮工具栏，随时截图无需切换面板
- **准确分辨率**：通过 6 种反射方式精确获取 GameView 实际渲染尺寸
- **分辨率倍率**：支持 1x / 2x / 3x 倍率放大截图
- **快捷截图**：一键截取当前帧，自动写入指定目录
- **多种格式**：支持 PNG、JPG、TGA、BMP、EXR 等格式
- **灰度效果**：可选通过 URP Volume/ColorAdjustments 临时应用灰度后效

### 🎬 SceneView 截图 Overlay
- **场景视图工具栏**：使用 `[Overlay]` 特性集成到 SceneView 工具栏
- **与面板联动**：分辨率倍率等设置与 SceneShot Pro 面板实时同步
- **一键截图**：直接在场景视图内触发截图

### 🖥️ SceneShot Pro 截图面板
通过菜单 `Tools / 场景 / SceneShot Pro` 打开，提供完整截图参数配置界面：

#### 相机设置
- 自由选择截图使用的相机
- 场景相机下拉快速切换
- **后效一键开关**：快速启用/禁用场景中所有 PostProcessVolume / Volume 组件

#### 基础设置
- 自定义分辨率（宽 × 高）
- **同步 GameView 分辨率**：一键同步 GameView 当前尺寸
- **分辨率倍率**：1x / 2x / 3x 循环切换
- 分辨率预设管理（保存 / 删除自定义预设）
- 图片格式选择（PNG / JPG / TGA / BMP / EXR / GIF）

#### 高级功能
支持以下模式，可按需单独启用或组合使用：

| 功能 | 说明 |
|------|------|
| 🎯 **对象聚焦（Object Isolation）** | 隔离特定对象进行截图，支持 Include / Exclude 两种模式 |
| 📦 **批量模式（Batch Mode）** | 为多个选中对象逐一生成截图，支持添加/清空对象列表 |
| 🌫️ **透明背景** | 双底色算法精确提取 Alpha 通道，支持 Alpha 阈值、边缘平滑、背景色溢出校正、抗锯齿级别 |
| 📐 **外扩截图** | 向上/下/左/右各自扩展指定像素，支持对称外扩，自动显示外扩后总分辨率 |
| 🏷️ **水印 / LOGO** | 叠加水印图片，支持位置（左上/右上/左下/右下/居中）、大小、透明度、边距调节 |
| 📱 **设备合成图（Device Frame）** | 将截图嵌入设备外壳图片（如 iPhone 边框），通过归一化坐标精确定义屏幕区域 |
| 🌐 **全景截图（Panorama）** | 拍摄 360° 全景图，支持 Cubemap（6 张）和 Equirectangular（2:1）两种格式，分辨率预设：2048 / 4096 / 8192 / 自定义 |
| ⏱️ **定时截图（Timed Screenshot）** | 按设定时间间隔自动截图，支持 Game/Scene 相机切换、操作检测（空闲时才截图）、实时进度显示 |

#### 保存设置
- 自定义保存路径（桌面 / 图片 / 项目目录 / 自定义）
- 自定义文件名前缀，实时预览完整文件名

### 📐 构图辅助线系统

通过菜单 `Tools / SceneShot Kit / Guide Line Settings` 或 SceneShot Pro 面板内的辅助线区域进行管理。

#### 支持的辅助线类型

| 类型 | 说明 |
|------|------|
| **无** | 不显示任何辅助线 |
| **三分法（九宫格）** | 将画面分为 3×3 格，交叉点为视觉焦点，适用于风景/人像 |
| **中心十字线** | 标记画面正中心，适用于对称构图 |
| **黄金分割** | 基于黄金比例 1:1.618 的参考线 |
| **对角线** | 帮助创建动态构图 |
| **网格线（Grid）** ⭐ | 可自定义密度（2–20 格）+ 正方形/长方形双模式，适用于精确对齐 |
| **安全区域（SafeArea）** | 可调边距比例（0–30%），防止重要内容被裁剪 |

#### 辅助线参数
- **线条样式**
  - 线条粗细（1–10 px）
  - 线条颜色 + 透明度（0–100%）
- **中心点设置**
  - 中心点显示开关
  - 中心点大小（5–50 px）
- **显示控制**
  - 同时显示于 SceneView / GameView（Play 模式）
  - **包含在截图中**：开启后辅助线将烘焙到最终图片上
- **实时预览**：200×200 缩略图实时预览效果
- **快速切换**：一键开启/关闭辅助线显示
- **重置功能**：支持一键恢复所有设置为默认值

#### 网格辅助线高级参数

当选择「网格线」类型时，提供以下专属设置：

| 参数 | 说明 | 范围 |
|------|------|------|
| **网格密度** | 将画面分为 N×N 格 | 2–20 |
| **网格模式** | **正方形模式**：格子保持 1:1 比例，网格覆盖整个视口（超出部分自动裁剪）；**长方形模式**：水平和垂直方向分别按密度等分，保持视口原始比例 | 自动继承线条样式设置 |

> 💡 **小技巧**：正方形模式适合需要精确像素对齐的场景；长方形模式适合需要保持画面原始宽高比的展示场景。

### 🎥 自由相机控制器（Free Camera Controller）

运行时挂载到游戏中，提供飞行相机功能：

| 操作 | 功能 |
|------|------|
| `W / A / S / D` | 前进 / 左 / 后退 / 右 |
| `E / Q` | 上升 / 下降 |
| `Shift` | 加速 |
| `鼠标右键 + 移动` | 旋转视角 |
| `滚轮` | 调整移动速度 |
| `Ctrl + 滚轮` | 调整视野（FOV） |

**额外特性：**
- **Cinemachine 冲突检测**：自动识别并临时禁用 Cinemachine Brain 等组件，避免相机抢控
- **平滑加速**：位置与旋转均有平滑插值
- **游戏内 UI 面板**：实时显示当前速度、FOV、世界坐标和 FPS
- **Input System 支持**：同时支持新版 Input System 和旧版 Legacy Input

### 🖼️ 截图图库（Gallery Window）

- 缩略图网格视图，可调节缩略图大小
- 按日期分组显示
- 多文件夹管理（支持切换和新增文件夹）
- 拖拽导入外部图片
- 框选多选（Marquee Selection）
- 查看大图、文件名、分辨率、文件大小、拍摄时间等详情
- 收藏功能（⭐ 标记）
- 快速删除和批量删除

---

## 📦 安装方法

### 通过 UPM（推荐）
将以下内容添加到 `Packages/manifest.json`：

```json
{
  "dependencies": {
    "com.sceneshotkit.editor": "file:../Packages/SceneShot-Kit"
  }
}
```

### 手动安装
1. 将 `SceneShot-Kit` 文件夹复制到 Unity 项目的 `Packages/` 目录
2. Unity 自动检测并编译插件
3. 安装完成后在菜单栏的 `Tools` 中可找到所有入口

---

## 🚀 使用指南

### 快速开始：SceneShot Pro 面板

1. 菜单栏 → **Tools / 场景 / SceneShot Pro**
2. 在「相机设置」中选择截图相机
3. 在「基础设置」中配置分辨率和格式
4. 在「保存设置」中选择保存路径和文件名
5. 点击顶部 **「开始截图」** 按钮

### GameView 截图

1. 打开 GameView 窗口
2. 工具栏会自动显示 SceneShot 浮动面板
3. 直接点击截图按钮，或在运行时使用
4. 截图保存至 `Application.persistentDataPath/Screenshots`（默认）

### 使用透明背景

1. 在「高级功能」中启用 **透明背景**
2. 将格式改为 PNG（JPG 不支持透明）
3. 可调整 Alpha 阈值和边缘平滑参数
4. 点击截图，输出带透明通道的 PNG

### 批量截图

1. 在「高级功能」中启用 **批量模式**
2. 在场景中选中多个 GameObject，点击 **「添加选中对象」**
3. 确认对象列表后点击截图
4. 每个对象单独生成一张以对象名命名的截图

### 全景截图

1. 启用 **全景截图** 功能
2. 选择格式：Cubemap（6 张独立图）或 Equirectangular（2:1 全景图）
3. 选择分辨率预设（标准 4096 / 高清 8192 / 自定义）
4. 点击截图，完成后弹窗提示并可直接打开输出目录

### 定时截图

定时截图功能允许按设定的时间间隔自动进行截图，即使关闭设置面板也会继续运行。

#### 使用方法

**方式一：SceneView 工具栏**
1. 在 SceneView 工具栏中找到定时截图按钮（⏱️ 图标）
2. 点击按钮开启/关闭定时截图
3. 开启后按钮会显示浅绿色背景和橙色环形进度条

**方式二：SceneShot Pro 面板**
1. 在「高级功能」中启用 **定时截图**
2. 配置时间间隔和截图目标
3. 点击开关按钮启动定时截图

#### 参数设置

| 参数 | 说明 |
|------|------|
| **截图目标** | Game（使用 Main Camera）或 Scene（使用 SceneView 相机） |
| **间隔时间** | 设置小时、分钟、秒（如 0时 0分 30秒 = 每30秒截图一次） |
| **检测操作** | 开启后只在用户空闲时截图，避免打断操作 |
| **空闲阈值** | 用户停止操作多少秒后视为空闲（默认3秒） |

#### 功能特点

- **独立运行**：即使关闭 SceneShot Pro 面板，定时截图仍会继续执行
- **操作检测**：检测 SceneView 相机移动、选择变化等操作，只在空闲时截图
- **进度可视化**：SceneView 工具栏显示橙色环形进度条，直观显示下次截图时间
- **状态同步**：面板开关与工具栏按钮状态实时同步
- **自动重置**：切换开关时自动重置计时器

#### 典型应用场景

- 🎬 **录制演示**：每隔固定时间自动截图，用于制作演示视频或 GIF
- 📊 **进度记录**：开发过程中定时记录场景状态
- 🔍 **监控变化**：长时间运行时自动记录画面变化
- 📸 **批量素材**：游戏运行时自动生成多张截图素材

### 构图辅助线

1. 菜单栏 → **Tools / SceneShot Kit / Guide Line Settings**
2. 选择辅助线类型（三分法 / 黄金分割 / 网格线 / 安全区域等）
3. 调整线条颜色、粗细、透明度
4. 开启「包含在截图中」可将辅助线烘焙到输出图片

#### 网格辅助线使用技巧

**使用步骤：**
1. 在辅助线设置窗口中，选择类型为「**网格线（Grid）**」
2. 调整**网格密度**：拖动滑块设置 2–20 之间的数值
3. 选择**网格模式**（默认继承线条样式设置）：
   - **正方形模式**：适合需要 1:1 等比网格的场景（如像素艺术、对齐 UI 元素）
   - **长方形模式**：适合需要覆盖整个视口、保持画面比例的场景
4. 配合**线条样式**调整颜色、粗细和透明度
5. 开启**实时预览**查看效果

**典型应用场景：**
- 📐 **UI 对齐**：使用 3×3 或 4×4 网格快速对齐 UI 元素
- 🎨 **像素艺术**：使用正方形模式 + 高密度网格（10×10 以上）进行像素级对齐
- 📱 **多分辨率适配**：使用安全区域功能预览内容在窄屏/宽屏下的裁剪情况
- 🖼️ **场景构图**：使用低密度网格（2×2、3×3）辅助场景布局和物体摆放

### 自由相机控制器

1. 在场景中创建一个 GameObject，挂载 `GameViewFreeCameraController` 组件
2. 运行游戏后，游戏内 UI 面板自动显示
3. 点击启用按钮激活自由相机
4. 使用 WASD + 鼠标右键进行飞行漫游

---

## 🛠️ 技术细节

### 核心组件

#### Editor/

| 文件 | 说明 |
|------|------|
| `ScreenshotPanel.cs` | SceneShot Pro 主面板，所有高级功能的 UI 入口与逻辑编排 |
| `ScreenshotUtility.cs` | 截图渲染核心引擎（RenderTexture 管理、透明双底色算法、全景 Cubemap 渲染） |
| `GameViewScreenshotOverlay.cs` | GameView 浮动工具栏，通过反射获取精确渲染尺寸 |
| `SceneViewScreenshotOverlay.cs` | SceneView 工具栏（使用 `[Overlay]` 特性） |
| `GameViewGuideLineOverlay.cs` | 在 GameView 上叠加构图辅助线的渲染器 |
| `GuideLineRenderer.cs` | 静态辅助线绘制引擎，支持输出到 SceneView 和 Texture2D |
| `GuideLineSettings.cs` | 辅助线参数数据类，含 EditorPrefs 序列化 |
| `GuideLineSettingsWindow.cs` | 独立辅助线设置窗口，含实时预览 |
| `GalleryWindow.cs` | 截图图库界面（缩略图、收藏、多选、拖拽导入） |
| `ScreenshotManager.cs` | 截图数据管理与缩略图缓存 |
| `ImagePreviewPopup.cs` | 图片大图预览弹窗 |
| `TimedScreenshotManager.cs` | 定时截图管理器，独立于面板运行，支持操作检测和进度追踪 |

#### Scripts/（运行时）

| 文件 | 说明 |
|------|------|
| `SimpleCameraController.cs` | 飞行相机核心逻辑，支持新旧两套 Input System |
| `GameViewFreeCameraController.cs` | 运行时自由相机控制器，含 Cinemachine 冲突检测与游戏内 UI |
| `ScreenshotTaker.cs` | F12 快捷截图监听器（运行时） |

### 透明背景算法

采用**双底色差分算法**精确提取 Alpha 通道：

1. 用**纯白背景**渲染一帧，获取 RGB_white
2. 用**纯黑背景**渲染一帧，获取 RGB_black
3. 通过差值反推每像素真实 Alpha：`A = 1 - (R_white - R_black)`
4. 对边缘进行平滑处理并校正背景色溢出
5. 并行处理像素（`System.Threading.Tasks.Parallel.For`）以提升性能

### GameView 分辨率获取策略

依次尝试 6 种反射方法以确保跨版本兼容：

1. `size` 属性（旧版 Unity）
2. `targetSize` 属性（中间版本）
3. `position` 矩形
4. `GetRenderSize()` 方法
5. `actualSize` 属性（新版 Unity）
6. `CalcSize()` 方法

### 依赖项

```json
{
  "com.unity.inputsystem": "1.x+",
  "com.unity.render-pipelines.core": "（可选，URP 支持）",
  "com.unity.render-pipelines.universal": "（可选，URP 后效控制）"
}
```

### 支持的 Unity 版本

- Unity 2019.4 LTS+
- Unity 2020.x / 2021.x / 2022.x / 2023.x
- Unity 6（Unity 2023.3+）

### 平台支持

- Windows Editor
- macOS Editor
- Linux Editor

---

## 📂 项目结构

```
SceneShot-Kit/
├── Editor/                              # Unity 编辑器扩展
│   ├── ScreenshotPanel.cs               # SceneShot Pro 主面板
│   ├── ScreenshotUtility.cs             # 截图渲染核心引擎
│   ├── GameViewScreenshotOverlay.cs     # GameView 浮动工具栏
│   ├── SceneViewScreenshotOverlay.cs    # SceneView Overlay 工具栏
│   ├── GameViewGuideLineOverlay.cs      # GameView 辅助线叠加渲染
│   ├── GuideLineRenderer.cs             # 辅助线绘制引擎
│   ├── GuideLineSettings.cs             # 辅助线参数数据类
│   ├── GuideLineSettingsWindow.cs       # 辅助线独立设置窗口
│   ├── GalleryWindow.cs                 # 截图图库窗口
│   ├── ScreenshotManager.cs             # 截图数据管理与缓存
│   ├── ImagePreviewPopup.cs             # 大图预览弹窗
│   ├── TimedScreenshotManager.cs        # 定时截图管理器
│   ├── GalleryStyles.uss                # 图库 UIElements 样式表
│   ├── SceneShotKit.Editor.asmdef       # 编辑器程序集定义
│   └── README_GameViewResolution.md    # GameView 分辨率技术文档
├── Scripts/                             # 运行时脚本
│   ├── SimpleCameraController.cs        # 飞行相机核心控制器
│   ├── GameViewFreeCameraController.cs  # 运行时自由相机（含 UI）
│   ├── ScreenshotTaker.cs               # F12 快捷截图（运行时）
│   └── SceneShotKit.Runtime.asmdef      # 运行时程序集定义
├── package.json                         # UPM 包配置
└── README.md                            # 本文档
```

---

## 菜单入口汇总

| 菜单路径 | 功能 |
|----------|------|
| `Tools / 场景 / SceneShot Pro` | 打开主截图面板 |
| `Tools / SceneShot Kit / Guide Line Settings` | 打开辅助线设置窗口 |

---

## 🤝 贡献指南

欢迎对 SceneShot-Kit 进行贡献！如果您有任何建议或改进，请：

1. Fork 项目
2. 创建特性分支 (`git checkout -b feature/AmazingFeature`)
3. 提交更改 (`git commit -m 'Add some AmazingFeature'`)
4. 推送到分支 (`git push origin feature/AmazingFeature`)
5. 提交 Pull Request

---

## 📄 许可证

SceneShot-Kit 采用 MIT 许可证，详情请参阅 LICENSE 文件。

---

## 🙏 致谢

- Unity Technologies：提供强大的游戏开发引擎
- 所有为 SceneShot-Kit 做出贡献的开发者

---

**SceneShot-Kit** — 让每一帧都值得被记录 📷
