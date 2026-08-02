# StS2ZhFont

《杀戮尖塔 2》中文字体 Mod。它不是将所有中文文本粗暴替换成同一字体；进入简中时会按游戏共享主题中的英文字体家族，一次性安装对应的中文字体。

此外，Mod 会对替换字体启用 Godot MSDF 渲染，使高分辨率下的中文更清晰；离开简中时会恢复游戏原始字体资源。

## 当前字体映射

| 游戏原英文字体 | 中文替换字体 | 说明 |
| --- | --- | --- |
| Bitter | `SweiSpringSugarCJKsc-SemiBold.woff` | 獅尾四季春加糖 SC SemiBold 的无损 WOFF 封装。 |
| Kreon Regular / Bold | `KreonBold-ZhenKaiGB-Composite.woff` | 以 Kreon Bold 为母版，加入臻楷中文；中文上移 30 单位，原 Kreon 可见字符上移 35 单位。 |
| Source Code Pro | 不替换 | 保留游戏原样。 |
| Spectral | `NanXiChuXiaSong-Shifted.woff` | 南西初夏宋（简繁），字形整体上移 10 单位。 |

## 工作目录

```
src/StS2ZhFont/                 C# Mod 源码
fonts/                          原始候选字体
fonts/generated/                可部署的合成或位置校正字体
extracted/game-fonts/           从本机游戏提取的英文与中文原字体
tools/                          字体提取、合成和位置校正脚本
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

`StS2ZhFont.csproj` 中的游戏程序集引用为本机绝对路径；迁移至另一台机器时，应先修改 `GodotSharp.dll` 与 `sts2.dll` 的 `HintPath`。

## 构建

在仓库根目录执行：

```bash
env \
  PATH="/Users/timel/.dotnet:$PATH" \
  DOTNET_ROOT="/Users/timel/.dotnet" \
  dotnet build src/StS2ZhFont/StS2ZhFont.csproj \
  --configuration Debug --verbosity minimal
```

Debug 构建会自动生成开发版元数据：

- ID：`StS2ZhFontDev`
- 显示名：`[DEV] 铁画银钩 | 细致地优化中文字体`
- 版本：`v0.1.2-dev`

因此可以将 `src/StS2ZhFont/bin/Debug/net9.0/` 的内容部署到：

`/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/StS2ZhFontDev`

构建产物位于：

`src/StS2ZhFont/bin/Debug/net9.0/`

## 生成创意工坊发布包

发布包只带实际运行时会加载的三份字体；候选字体和字体处理的中间产物不会被带入。字体会从 TTF 无损封装为 WOFF，完整保留全部字形、字符映射和文字布局表，同时将字体体积从约 49 MiB 降至约 29 MiB。

先让 Python 找到 FontTools，并使用本机 .NET SDK：

```bash
env \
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
- `metadata.json`
- 三份实际使用的 `.woff` 字体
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

Mod 安装目录是 `.app` 包内的：

`/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/StS2ZhFont`

将发布包内的文件复制到此目录，然后**完全退出并重新启动游戏**。游戏运行中替换 DLL 或字体不会自动生效。

开发版使用上面的 `StS2ZhFontDev` 目录；正式版使用 `StS2ZhFont` 目录。两个目录可以同时存在，
但测试开发版时应在 Mod 列表中禁用正式版，避免两份 Mod 同时执行同一套 Harmony Patch。

## 字体处理工具

以下命令均需在仓库根目录执行，并让 Python 找到 FontTools：

```bash
export PYTHONPATH="/var/folders/8n/vlh06pfx34x4jyr_j9bkc6wm0000gn/T/tmp.z6FQSd28gi"
```

### 构建 Kreon + 臻楷合成字体

该工具以 Kreon Bold 为母版，只将 Kreon 不覆盖的码位补入臻楷。字宽、行高不变；可分别调节中文、原 Kreon、数字的轮廓位置。

```bash
python3 tools/build_kreon_zhenkai_composite.py \
  --kreon extracted/game-fonts/english/Kreon-Bold.ttf \
  --zhenkai fonts/ZhenKai_GBK-Regular.ttf \
  --reference extracted/game-fonts/zhs/SourceHanSerifSC-Bold.otf \
  --vertical-offset 30 \
  --kreon-glyph-y-offset 35 \
  --digit-y-offset 0 \
  --output fonts/generated/KreonBold-ZhenKaiGB-Composite.ttf
```

合成字体还会通过 GPOS 仅为相邻的中文与 ASCII 字母/数字组合补足视觉间距；普通中文之间的字宽不变。
默认中文后接字母/数字的最小视觉间距为 200 个字体单位，反向组合为 100 个字体单位，可分别用
`--cjk-to-latin-gap` 与 `--latin-to-cjk-gap` 调整。

`SweiSpringSugarCJKsc-SemiBold.ttf` 也会先加入同样的 GPOS 间距规则，再转换为发布用 WOFF。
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

- `SharedFontThemeManager.cs`：在语言切换通知 UI 之前，一次性替换共享 `FontVariation` 资源；离开简中时恢复原始资源，并按文件路径缓存动态字体。
- `RichTextCjkSpacingPatch.cs`：仅在简中且确实存在中西文 BBCode 边界时补入窄不可断空格，避免 GPOS 无法跨彩色文本段生效。
- `ActBannerLayoutPatch.cs`：保留少数中文字体基线和布局的场景级修正。
- `metadata.json`：Mod 元数据。

共享字体方案不会在每次创建文本控件时重新分类和覆盖字体。游戏仍会照常创建 `Label`、`MegaLabel` 和悬浮提示，但它们直接继承已经修改过的共享主题资源；因此运行期间没有逐控件字体日志、metadata 写入或场景树递归刷新。
