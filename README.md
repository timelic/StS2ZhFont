# StS2ZhFont

《杀戮尖塔 2》中文字体 Mod。它不是将所有中文文本粗暴替换成同一字体；进入简中时会按游戏共享主题中的英文字体家族，一次性安装对应的中文字体。

本 Mod 依赖 BaseLib，并在 BaseLib 的模组配置页提供字体设置。标题字体默认使用司源赢宋，也可以切换为南西初夏宋(更窄)、寒蝉锦书宋(更宽)、自定义字体或游戏默认字体；Kreon Regular、Kreon Bold 和正文斜体也可以分别选择替换字体、自定义字体或游戏默认字体。

选择“自定义字体”后，可以从本机选择 TTF、OTF、WOFF 或 WOFF2 文件。Mod 会先验证字体，再将副本保存到游戏用户数据目录中的 `mod_data/StS2ZhFont/fonts/`，配置只记录副本文件名，因此原字体移动或改名不会影响已导入的字体。自定义字体作为中文回退字体使用，尽量保留游戏原有的英文字体；字体文件不会被打包或上传到创意工坊。

此外，Mod 默认会对替换字体启用 Godot MSDF 渲染，使高分辨率下的中文更清晰。设置页还可以暂时恢复游戏默认字体，或关闭 MSDF 字体显示优化；离开简中时会恢复游戏原始字体资源。

## 设置项

- `标题字体`：在司源赢宋、南西初夏宋(更窄)、寒蝉锦书宋、用户自定义字体和游戏默认字体之间选择 Spectral 中文字体。
- `Kreon Regular 字体`：默认使用霞鹜臻楷，也可以切换为仓耳今楷02 W05、用户自定义字体或游戏默认字体。
- `Kreon Bold 字体`：在仓耳今楷02 W05、用户自定义字体和游戏默认字体之间选择 Kreon Bold 中文字体（试验项）。
- `正文斜体字体`：在獅尾四季春、用户自定义字体和游戏默认字体之间选择 Bitter 中文字体。
- 选择自定义字体后，对应设置项会显示“选择字体文件”按钮；至少选择一个自定义字体时，设置页会显示排版风险提示：不同字体的基线、行高和宽度差异很大，可能出现标题偏上、文字换行或边缘裁切。
- `开启 MSDF 字体显示优化`：默认开启，为替换字体启用 Godot MSDF 高分辨率渲染。

## 当前字体映射

| 游戏原英文字体 | 中文替换字体 | 说明 |
| --- | --- | --- |
| Bitter | `SweiSpringCJKsc-SemiBold-GB2312.woff` | 獅尾四季春 SC SemiBold 的 GB2312 裁剪版 WOFF。 |
| Kreon Regular | `ZhenKai_GBK-Regular.woff` / `TsangerJinKai02-W05.woff` | Kreon Regular 保持为主字体，选中的中文字体通过 Godot fallback 链补齐汉字；英文、数字和符号继续使用 Kreon。 |
| Kreon Bold | `TsangerJinKai02-W05.woff` | Kreon Bold 保持为主字体，仓耳今楷中文通过 Godot fallback 链补齐；按仓耳官网条件可免费分发和使用。 |
| Source Code Pro | 不替换 | 保留游戏原样。 |
| Spectral | 默认 `CorpSrcWinSong-0.400.woff`；可选 `NanXiChuXiaSong-Shifted.woff` / `ChillJinshuSong-CompactRegular.woff` | 三者均替换游戏 Spectral 对应的中文字体；默认司源赢宋。 |

## 工作目录

```
src/StS2ZhFont/                 C# Mod 源码
fonts/                          原始候选字体
fonts/generated/                可部署的合成或位置校正字体
fonts/release/                  构建时生成并随 Mod 发布的 WOFF 字体
extracted/game-fonts/           从本机游戏提取的英文与中文原字体
tools/                          字体提取、合成、裁剪和 MSDF 预烘焙脚本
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
- 版本：`v0.2.0-dev`
- DEV PCK 会额外嵌入 `ZhenKai_GBK-Regular.ttf` 与 `TsangerJinKai02-W05.ttf` 的启动字形缓存；正式版只嵌入发布字体缓存。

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

发布包只带实际运行时会加载的六份字体、一个本 Mod 的 PCK 和运行所需文件；字体原文件和字体处理的中间产物不会被带入。Bitter 与三种标题字体会先裁剪到 GB2312 字符集，再转换为 WOFF；Kreon 中文字体直接作为 Godot fallback 使用。PCK 还会嵌入带启动常用字形缓存的 Godot `FontFile` 资源，以及 BaseLib 设置页需要的 `settings_ui.json`。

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

命令会重新生成 WOFF 字体、以 Release 配置编译 DLL，并清空重建：

`release/StS2ZhFont/`

这个目录就是上传内容，包含：

- `StS2ZhFont.dll`
- `StS2ZhFont.pck`
- `metadata.json`
- 六份实际使用的 `.woff` 字体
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

### 构建 Kreon + CJK 合成字体

该工具以对应的 Kreon Regular 或 Bold 为母版，只将 Kreon 不覆盖的码位补入 CJK 字体。这样 Kreon 的英文、数字、符号、字宽、行高和布局表都会保留；可分别调节中文、原 Kreon、数字的轮廓位置。

```bash
python3 tools/build_kreon_zhenkai_composite.py \
  --kreon extracted/game-fonts/english/Kreon-Regular.ttf \
  --cjk-font fonts/ZhenKai_GBK-Regular.ttf \
  --reference extracted/game-fonts/zhs/SourceHanSerifSC-Bold.otf \
  --family-name 'Kreon Regular ZhenKai GB Composite' \
  --postscript-name KreonRegular-ZhenKaiGB-Composite \
  --vertical-offset 30 \
  --kreon-glyph-y-offset 35 \
  --digit-y-offset 0 \
  --output fonts/generated/KreonRegular-ZhenKaiGB-Composite.ttf
```

Kreon Bold 的试验字体使用用户提供的仓耳今楷文件：

```bash
python3 tools/build_kreon_zhenkai_composite.py \
  --kreon extracted/game-fonts/english/Kreon-Bold.ttf \
  --cjk-font fonts/TsangerJinKai02-W05.ttf \
  --reference extracted/game-fonts/zhs/SourceHanSerifSC-Bold.otf \
  --family-name 'Kreon Bold Tsanger JinKai02 W05 Composite' \
  --postscript-name KreonBold-TsangerJinKai02W05-Composite \
  --vertical-offset -30 \
  --kreon-glyph-y-offset 35 \
  --digit-y-offset 0 \
  --output fonts/generated/KreonBold-TsangerJinKai02W05-Composite.ttf
```

合成字体还会通过 GPOS 仅为相邻的中文与 ASCII 字母/数字组合补足视觉间距；普通中文之间的字宽不变。
默认中文后接字母/数字的最小视觉间距为 200 个字体单位，反向组合为 100 个字体单位，可分别用
`--cjk-to-latin-gap` 与 `--latin-to-cjk-gap` 调整。

`SweiSpringCJKsc-SemiBold.ttf` 也会先加入同样的 GPOS 间距规则，再裁剪为 GB2312 字符集并转换为发布用 WOFF。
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

- `SharedFontThemeManager.cs`：在语言切换通知 UI 之前，一次性替换共享 `FontVariation` 资源；离开简中时恢复原始资源，并按文件路径缓存动态字体。内置字体直接替换共享字体；用户导入的字体作为共享字体的 fallback，以尽量保留原有英文、数字和符号。
- `CustomFontStorage.cs`：通过 Godot 文件选择器导入并验证用户字体，以内容哈希保存到用户数据目录；选择完成后保存配置并刷新当前语言字体。
- `RichTextCjkSpacingPatch.cs`：仅在简中且确实存在中西文 BBCode 边界时补入窄不可断空格，避免 GPOS 无法跨彩色文本段生效。
- `ActBannerLayoutPatch.cs`：保留少数中文字体基线和布局的场景级修正。
- `metadata.json`：Mod 元数据。

共享字体方案不会在每次创建文本控件时重新分类和覆盖字体。游戏仍会照常创建 `Label`、`MegaLabel` 和悬浮提示，但它们直接继承已经修改过的共享主题资源；因此运行期间没有逐控件字体日志、metadata 写入或场景树递归刷新。
