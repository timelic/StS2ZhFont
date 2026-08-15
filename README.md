# StS2ZhFont

《杀戮尖塔 2》中文字体 Mod。它不是将所有中文文本粗暴替换成同一字体；进入简中或繁中时，内置替换和自定义字体按游戏共享主题中的英文字体家族安装，对“原生中文字体+原生英文字体”则遵循游戏控件自己的字体类型。

本 Mod 依赖 BaseLib，并在 BaseLib 的模组配置页提供字体设置。标题字体默认使用司源赢宋，也可以切换为南西初夏宋(更窄)、寒蝉锦书宋(更宽)、自定义字体、游戏默认字体或“原生中文字体+原生英文字体”；Kreon Regular、Kreon Bold 和正文斜体也可以分别选择替换字体、自定义字体、游戏默认字体或“原生中文字体+原生英文字体”。

选择“自定义字体”后，可以从本机选择 TTF、OTF、WOFF 或 WOFF2 文件。Mod 会先验证字体，再将副本保存到游戏用户数据目录中的 `mod_data/StS2ZhFont/fonts/`，配置只记录副本文件名，因此原字体移动或改名不会影响已导入的字体。自定义字体作为中文回退字体使用，尽量保留游戏原有的英文字体；字体文件不会被打包或上传到创意工坊。

此外，Mod 默认会对替换字体启用 Godot MSDF 渲染，使高分辨率下的中文更清晰，并在中西文边界插入窄空格改善字间距。设置页还可以暂时恢复游戏默认字体，关闭 MSDF 字体显示优化或关闭字间距优化；离开简繁中文时会恢复游戏原始字体资源。繁中不提供司源赢宋；如果旧配置仍选择它，进入繁中时会自动改为寒蝉锦书宋并保存。

## 设置项

- `标题字体`：在司源赢宋、南西初夏宋(更窄)、寒蝉锦书宋、用户自定义字体、游戏默认字体和“原生中文字体+原生英文字体”之间选择 Spectral 中文字体。繁体中文设置页隐藏司源赢宋；切换到繁中时旧配置会自动改为寒蝉锦书宋。
- `Kreon Regular 字体`：默认使用霞鹜臻楷，也可以切换为仓耳今楷02 W05、用户自定义字体、游戏默认字体或“原生中文字体+原生英文字体”。
- `Kreon Bold 字体`：在仓耳今楷02 W05、用户自定义字体、游戏默认字体和“原生中文字体+原生英文字体”之间选择 Kreon Bold 中文字体（试验项）。
- `正文斜体字体`：在獅尾四季春、用户自定义字体、游戏默认字体和“原生中文字体+原生英文字体”之间选择 Bitter 中文字体。
- “原生中文字体+原生英文字体”保留每个控件原本的英文 BaseFont，并按当前语言及游戏传入的 `Regular`、`Bold` 或 `Italic` 类型选择对应的原生中文 fallback；英文、数字和原字体已有的符号继续使用原始英文字体。选择“游戏默认字体”仍保持完全原生行为。
- 实现说明：当前内置字体的英文处理策略按字体角色区分。Kreon Regular/Bold 的内置中文字体通过 fallback 链加入，英文继续由游戏 Kreon 绘制；自定义字体也作为中文 fallback 使用。Spectral 标题和 Bitter 装饰字体的内置选项则直接替换对应共享字体资源，因此这些选项可能同时改变英文、数字和符号的字形。“原生中文字体+原生英文字体”和“游戏默认字体”分别保持混合原生与完全原生行为。
- 该模式会将控件组合字体中的原始英文层上移约字体高度的 3%，原生中文 fallback 保持原始基线，以改善英文数字与中文的视觉对齐。
- 选择自定义字体后，对应设置项会显示“选择字体文件”按钮；至少选择一个自定义字体时，设置页会显示排版风险提示：不同字体的基线、行高和宽度差异很大，可能出现标题偏上、文字换行或边缘裁切。
- `开启 MSDF 字体显示优化`：默认开启，为替换字体启用 Godot MSDF 高分辨率渲染。
- `优化字体字间距`：默认开启，在中文与字母/数字边界插入窄空格，弥补字体 fallback 跨字体排版时的间距损失。

## 当前字体映射

| 游戏原英文字体 | 中文替换字体 | 说明 |
| --- | --- | --- |
| Bitter | `SweiSpringCJKsc-SemiBold-GB2312.woff` | 獅尾四季春 SC SemiBold 的简繁中文 UI 字集裁剪版 WOFF（保留历史文件名）。 |
| Kreon Regular | `ZhenKai_GBK-Regular.ttf` / `TsangerJinKai02-W05.ttf`（构建源） | Kreon Regular 保持为主字体，选中的中文字体通过 Godot fallback 链补齐汉字；英文、数字和符号继续使用 Kreon。DEV 与 Release 使用相同的预烘焙资源。 |
| Kreon Bold | `TsangerJinKai02-W05.ttf`（构建源） | Kreon Bold 保持为主字体，仓耳今楷中文通过 Godot fallback 链补齐；按仓耳官网条件可免费分发和使用。 |
| Source Code Pro | 不替换 | 保留游戏原样。 |
| Spectral | 简中默认 `CorpSrcWinSong-0.400.woff`；繁中自动使用 `ChillJinshuSong-CompactRegular.woff`；可选 `NanXiChuXiaSong-Shifted.woff` | 三者均替换游戏 Spectral 对应的中文字体；司源赢宋仅保留简中。 |

## 工作目录

```
src/StS2ZhFont/                 C# Mod 源码
fonts/                          原始候选字体
fonts/generated/                可部署的裁剪或位置校正字体
fonts/release/                  构建时生成并随 Mod 发布的四份 WOFF 字体
extracted/game-fonts/           从本机游戏提取的英文与中文原字体
tools/                          字体提取、转换、裁剪和 MSDF 预烘焙脚本
reference/                      参考 Mod 源码
```

其中 `reference/St2ChineseFontFix` 是用于借鉴 MSDF 渲染配置的上游仓库；它不参与构建。

## 环境（本机）

- macOS / Apple Silicon
- 游戏目录：
  `/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app`
- 游戏程序集目录：
  `Contents/Resources/data_sts2_macos_arm64/`
- .NET SDK：
  `/Users/timel/.dotnet/dotnet`
- Python 字体工具依赖（FontTools）：
  `/var/folders/8n/vlh06pfx34x4jyr_j9bkc6wm0000gn/T/tmp.z6FQSd28gi`
- Godot 4.5.1：构建时用于生成启动字形缓存；通过 `GODOT` 环境变量指定可执行文件

`StS2ZhFont.csproj` 中的游戏程序集引用为本机绝对路径；迁移至另一台机器时，应先修改 `GodotSharp.dll` 与 `sts2.dll` 的 `HintPath`。

## 构建

在仓库根目录执行：

```bash
env \
  GODOT="/path/to/Godot.app/Contents/MacOS/Godot" \
  PATH="/Users/timel/.dotnet:$PATH" \
  DOTNET_ROOT="/Users/timel/.dotnet" \
  dotnet build src/StS2ZhFont/StS2ZhFont.csproj \
  --configuration Debug --verbosity minimal
```

Debug 构建会自动生成开发版元数据和 `StS2ZhFontDev.pck`：

- ID：`StS2ZhFontDev`
- 显示名：`[DEV] 铁画银钩 | 细致地优化中文字体`
- 版本：`v1.1.0-dev`
- DEV 与 Release PCK 都嵌入同一套六份启动字形缓存；霞鹜臻楷和仓耳今楷均从相同的 TTF 生成。

构建成功后，必须把产物同步到游戏目录再启动游戏测试。直接在仓库根目录执行：

```bash
GAME_MOD_DIRECTORY="/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/StS2ZhFontDev"
mkdir -p "$GAME_MOD_DIRECTORY"
rsync -a --delete \
  src/StS2ZhFont/bin/Debug/net9.0/ \
  "$GAME_MOD_DIRECTORY/"
```

这里的 `--delete` 只会清理目标 Mod 目录中已经不在最新 Debug 构建产物里的文件；请确认目标路径保持为上面的 `StS2ZhFontDev`。

构建产物位于：

`src/StS2ZhFont/bin/Debug/net9.0/`

## 生成创意工坊发布包

发布包只带 Mod DLL、PCK 和运行所需文件；字体源文件和字体处理的中间产物不会被带入。Bitter 与三种标题字体会裁剪到 GB2312+Big5 简繁中文 UI 字集，再转换为 WOFF；Kreon 中文字体仍从 TTF 生成 fallback。六份字体都会在构建时预烘焙为带简繁启动常用字形缓存的 Godot `FontFile` 资源并嵌入 PCK，因此 DEV 与 Release 均不需要单独携带 TTF/WOFF。PCK 还会嵌入 BaseLib 设置页需要的 `settings_ui.json`。

先让 Python 找到 FontTools，并使用本机 .NET SDK：

```bash
env \
  GODOT="/path/to/Godot.app/Contents/MacOS/Godot" \
  PATH="/Users/timel/.dotnet:$PATH" \
  DOTNET_ROOT="/Users/timel/.dotnet" \
  PYTHONPATH="/var/folders/8n/vlh06pfx34x4jyr_j9bkc6wm0000gn/T/tmp.z6FQSd28gi" \
  python3 tools/build_release.py
```

> 注意：上例中的 `PYTHONPATH` 是这台机器的临时 FontTools 位置；迁移环境后请改为自己的 FontTools 安装位置。

命令会重新生成四份 WOFF 字体、以 Release 配置编译 DLL，并清空重建：

`release/StS2ZhFont/`

这个目录就是上传内容，包含：

- `StS2ZhFont.dll`
- `StS2ZhFont.pck`
- `metadata.json`
- PCK 内嵌六份预烘焙的 `FontFile` 字体资源（不再额外携带 TTF/WOFF）
- `THIRD_PARTY_NOTICES.md`
- `OFL-1.1.txt`
- `SHA256SUMS.txt`（用于核对上传内容）

`docs/workshop-description.md` 提供可直接粘贴到创意工坊的中英文页面文案和首发更新说明。

同一命令还会更新可直接交给官方上传器的工作区：

`workshop/StS2ZhFont/`

其中 `content/` 是发布包副本，`image.png` 是封面，`previews/` 是预览图。它们由
`assets/workshop/` 中保留的原始图片生成，输出均为小于 1 MiB 的 PNG。生成预览图需要
本机已安装 ImageMagick 与 `pngquant`；本机已具备这两个工具。

首发前检查 `workshop/StS2ZhFont/workshop.json` 中的标题、说明与可见性；当前首发可见性已
设为 `public`。若要先只让自己检查创意工坊页面，可临时改为 `private`。使用官方 Mod Uploader
上传时，把该目录作为 `-w` 参数即可。

## Steam 创意工坊发布

已发布：<https://steamcommunity.com/sharedfiles/filedetails/?id=3773102248>

官方上传器 `v0.2.0` 的 macOS Apple Silicon 版已放在 `tools/ModUploader/`。以后每次更新的
完整流程是在仓库根目录执行：

```bash
env \
  PATH="/Users/timel/.dotnet:$PATH" \
  DOTNET_ROOT="/Users/timel/.dotnet" \
  PYTHONPATH="/var/folders/8n/vlh06pfx34x4jyr_j9bkc6wm0000gn/T/tmp.z6FQSd28gi" \
  python3 tools/build_release.py

./tools/ModUploader/ModUploader upload \
  -w "/Users/timel/Code/Mod/StS2ZhFont/workshop/StS2ZhFont"
```

首次上传成功后，上传器在工作区中写入 `mod_id.txt`（当前为 `3773102248`）。**不要删除或改动
这个文件**；它让后续上传更新现有创意工坊条目，而不会新建一个条目。每次发布前相应更新
`workshop.json` 的 `changeNote` 与 Mod 元数据版本号。

## 部署测试包

本地 Debug 测试目录：

`/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/StS2ZhFontDev`

正式 Release 目录：

`/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/StS2ZhFont`

本地测试每次构建后都要重新执行上一节的 `rsync`，然后**完全退出并重新启动游戏**。游戏运行中替换
DLL、PCK 或字体不会自动生效。开发版和正式版目录可以同时存在，
但测试开发版时应在 Mod 列表中禁用正式版，避免两份 Mod 同时执行同一套 Harmony Patch。

## 字体处理工具

以下命令均需在仓库根目录执行，并让 Python 找到 FontTools：

```bash
export PYTHONPATH="/var/folders/8n/vlh06pfx34x4jyr_j9bkc6wm0000gn/T/tmp.z6FQSd28gi"
```

### 构建 Kreon 中文 fallback

正式构建不再生成或分发 Kreon + CJK 合成字体。Kreon Regular/Bold 由游戏提供并保持为主字体；
`build_release.py` 会将六份字体预烘焙为 Godot `FontFile` 资源并嵌入 PCK；DEV 和 Release 均通过同一套 fallback 资源加载字体，不再将原始 TTF/WOFF 复制到运行目录。
这样不会把游戏自带 Kreon 复制进 Mod，也能保留它原有的英文、数字、符号和 fallback 链。

`SweiSpringCJKsc-SemiBold.ttf` 也会先加入同样的 GPOS 间距规则，再裁剪为 GB2312+Big5 简繁中文 UI 字集并转换为发布用 WOFF。
游戏的 RichText 彩色短数字可能被拆成独立排版段，Mod 会在中西文彩色标签边界补入不可见空格，
处理 GPOS 无法跨段生效的情况。

### 整体上移一份字体

`shift_font_vertical.py` 同时支持 TrueType `glyf` 和 OpenType CFF 字体，保留字宽与行高，只移动轮廓：

```bash
python3 tools/shift_font_vertical.py \
  --input INPUT_FONT \
  --output fonts/generated/OUTPUT_FONT \
  --y-offset 10
```

大型字体可加 `--cjk-ui-only`，只重编码中文 UI 所需的字形，以降低内存占用：

```bash
python3 tools/shift_font_vertical.py \
  --input INPUT_FONT \
  --output fonts/generated/OUTPUT_FONT \
  --y-offset 40 --cjk-ui-only
```

## 关键实现

- `SharedFontThemeManager.cs`：在语言切换通知 UI 之前更新共享 `FontVariation` 资源；Kreon 中文字体与用户字体通过 fallback 链安装，标题和斜体内置字体直接替换对应共享字体；“原生中文字体+原生英文字体”则按控件的 `FontType` 生成组合 fallback。离开简繁中文时恢复原始资源，并按文件路径缓存动态字体。
- `CustomFontStorage.cs`：通过 Godot 文件选择器导入并验证用户字体，以内容哈希保存到用户数据目录；选择完成后保存配置并刷新当前语言字体。
- `RichTextCjkSpacingPatch.cs`：按设置在简繁中文且确实存在中西文边界时补入窄不可断空格，避免 GPOS 无法跨字体或彩色文本段生效。
- `ActBannerLayoutPatch.cs`：保留少数中文字体基线和布局的场景级修正。
- `metadata.json`：Mod 元数据。

共享字体方案不会在每次创建文本控件时重新分类和覆盖替换字体。游戏仍会照常创建 `Label`、`MegaLabel` 和悬浮提示；只有“原生中文字体+原生英文字体”需要按游戏传入的 `FontType` 添加轻量组合 override，其余选择直接继承已经修改过的共享主题资源。
