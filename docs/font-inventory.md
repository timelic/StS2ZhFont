# Slay the Spire 2 字体盘点

盘点来源：本机 Steam 版游戏 `v0.107.1` 的 `sts2.dll` 与 `Slay the Spire 2.pck`。

## 英文字体（已提取）

| 字体 | 字重 / 样式 | 提取文件 |
| --- | --- | --- |
| Bitter | Medium Italic | `extracted/game-fonts/english/Bitter-MediumItalic.ttf` |
| Kreon | Regular | `extracted/game-fonts/english/Kreon-Regular.ttf` |
| Kreon | Bold | `extracted/game-fonts/english/Kreon-Bold.ttf` |
| Source Code Pro | Medium | `extracted/game-fonts/english/SourceCodePro-Medium.ttf` |
| Source Code Pro | SemiBold | `extracted/game-fonts/english/SourceCodePro-Semibold.ttf` |
| Spectral | Bold | `extracted/game-fonts/english/Spectral-Bold.ttf` |

已能确认的界面资源例子：主菜单文本按钮直接使用 Kreon Regular；顶部的楼层、生命与金币数字使用 Kreon Bold；远古名称横幅使用 Spectral Bold。其余字体也被打包为主题资源，供其他界面或富文本使用。

## 游戏原生简中字体（已提取）

| 字体类型 | 游戏资源 | 提取文件 |
| --- | --- | --- |
| `Regular` | Noto Sans Mono CJK SC Regular | `extracted/game-fonts/zhs/NotoSansMonoCJKsc-Regular.otf` |
| `Bold` | Source Han Serif SC Bold | `extracted/game-fonts/zhs/SourceHanSerifSC-Bold.otf` |
| `Italic` | Source Han Serif SC Medium | `extracted/game-fonts/zhs/SourceHanSerifSC-Medium.otf` |

## 游戏原生繁中字体（游戏 PCK 已确认）

| 字体类型 | 游戏资源 | 用途 |
| --- | --- | --- |
| `Regular` | Noto Sans Mono CJK TC Regular | `zht` 的原生 Regular fallback |
| `Bold` | Source Han Serif TC Bold | `zht` 的原生 Bold fallback |
| `Italic` | Source Han Serif TC Medium | `zht` 的原生 Italic fallback |

这里的 `Italic` 是游戏内部的替换槽位名称，不表示该中文字体本身是斜体。

## 对 Mod 的含义

当前 Spectral、Kreon Regular、Kreon Bold 和 Bitter 共享资源对应的中文字体分别由 BaseLib 配置项控制。标题字体简中默认使用司源赢宋，繁中不显示司源赢宋并自动改为寒蝉锦书宋；也可以切换为南西初夏宋(更窄)、用户自定义字体、游戏默认字体或“原生中文字体+原生英文字体”。Kreon Regular、Kreon Bold、正文斜体也可以独立选择内置替换字体、用户自定义字体、游戏默认字体或“原生中文字体+原生英文字体”。用户字体会被复制到游戏用户数据目录，并作为共享英文字体的 fallback 加载，以保留英文、数字和符号。“原生中文字体+原生英文字体”保留每个控件原本的英文 BaseFont，并根据当前 `zhs`/`zht` 和游戏传入的字体类型接入对应 substitute；“游戏默认字体”仍恢复完全原生资源。设置页还可以关闭默认开启的 MSDF 字体显示优化，或关闭默认开启的中西文边界窄空格优化。Bitter 与 Spectral 字体裁剪到 GB2312+Big5 简繁中文 UI 字集；霞鹜臻楷和仓耳今楷由原始 TTF 生成。六份字体均预烘焙为 Godot `FontFile` 并嵌入 PCK，DEV 与 Release 使用相同资源而不再额外分发 TTF/WOFF。

游戏的本地化替换接口只有三个槽位：`Regular`、`Bold`、`Italic`。它会根据控件请求的槽位替换当前语言的字体；并不提供“按 Kreon / Spectral / Source Code Pro 分别替换”的接口。内置 Bitter 与 Spectral 字体在发布前裁剪到 GB2312+Big5 简繁中文 UI 字集；Kreon 本体不由 Mod 分发。

因此，单纯改写 `FontManager.GetSubstituteFont` 无法区分 Kreon、Spectral 和等宽 Source Code Pro。内置替换和自定义字体继续在共享主题资源层更新对应 `FontVariation` 的 `BaseFont` 或 fallback 列表；“原生中文字体+原生英文字体”则在控件级读取游戏本次传入的 `FontType`，为原始英文 BaseFont 创建对应当前 locale 的中文 fallback 组合，英文主 RID 加上约 -0.03 的基线偏移，中文 fallback 保持原始基线。

共享资源替换只在语言切换或设置刷新时执行，不会把三个槽位全部返回同一份 `zh_font.ttf`；原生组合模式只在游戏自己的 locale 调用中按 `FontType` 添加轻量 override。若其他 Mod 需要按 `FontType` 提供通用 CJK 回退字体，仍可单独采用以下思路：

- `Regular`：适合大段正文与菜单的中文无衬线字体；
- `Bold`：更有标题感、笔画更稳的粗体；
- `Italic`：可选择较轻的标题/强调字体，不必真的做斜体。

## 再次提取

`tools/extract_game_fonts.gd` 会挂载本机游戏 PCK，并将上述九份可直接预览的 TTF/OTF 导出到 `extracted/game-fonts/`。游戏更新后可用 Godot 4.5.x 的 headless 模式重跑它。

提取文件仅用于本机预览与 Mod 开发；发布 Mod 前请分别核对各字体及游戏资源的再分发许可。
