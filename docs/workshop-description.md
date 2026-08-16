# 创意工坊页面文案

## 标题

中文字体优化（按英文风格匹配）

## 简体中文描述

让《杀戮尖塔 2》的简体中文和繁体中文界面保留原有的英文字体风格。

本 Mod 不会把所有中文统一替换为同一套字体：内置替换和自定义字体会按游戏共享主题的英文字体家族匹配。设置页默认保留原生英文字母、数字和符号，并可关闭该行为。Kreon Regular 菜单、Kreon Bold 数值，Spectral 风格展示文字，以及 Bitter 风格文本会使用各自匹配的中文字体；等宽的 Source Code Pro 则维持游戏原样。

同时，Mod 会为中文字体启用 MSDF 渲染，让高分辨率下的笔画更清晰锐利。用户也可以为每个字体角色导入自己的 TTF、OTF、WOFF 或 WOFF2 文件；字体会保存在本机用户数据目录中，不会随 Mod 上传。

### 特性

- 支持简体中文（`zhs`）和繁体中文（`zht`），仅影响字体渲染，不修改文本、数值或玩法。
- 内置替换和自定义字体按原英文字体风格分别匹配中文；原生组合模式按游戏控件的字体类型选择中文，而不是全局粗暴替换。
- 支持语言切换，并在切换离开简繁中文时恢复游戏原始字体。繁中不显示司源赢宋；旧配置会自动改为寒蝉锦书宋。
- 依赖 BaseLib；可在 BaseLib 的模组配置页分别选择标题字体、Kreon Regular、Kreon Bold、正文斜体字体，也可以为每一类导入自定义字体、暂时恢复游戏默认字体，并开关原生英文字体字符保留、MSDF 字体显示优化和中西文边界窄空格优化。选择自定义字体时，设置页会提示字体基线、行高和宽度差异可能造成的排版变化。`affects_gameplay` 为 `false`。

### 兼容性与说明

- 适用于游戏 `v0.107.1` 及之后的版本。
- 不要与其他会替换中文字体的 Mod 同时启用；同类 Mod 的加载顺序可能导致其中一个覆盖另一个。
- 这是纯视觉 Mod，不改变联机玩法逻辑。
- 如遇显示异常，请附上 `godot.log` 和出现问题的界面截图反馈。

### 致谢

随 Mod 分发的字体包括獅尾四季春、霞鹜臻楷、仓耳今楷02 W05、南西初夏宋、司源赢宋与寒蝉锦书宋。Kreon 由游戏自身提供，Mod 只把中文字体接入它的 fallback 链；详细版权与许可见 Mod 文件夹中的 `THIRD_PARTY_NOTICES.md`。

## English description

Improves Simplified and Traditional Chinese typography while preserving Slay the Spire 2's
original English UI styles. Instead of applying one global CJK font, the Mod
installs a matching Chinese typeface into each shared theme family and enables
MSDF rendering for sharper high-resolution text.

- Visual-only: no gameplay or text changes.
- Supports Simplified Chinese (`zhs`) and Traditional Chinese (`zht`).
- Requires BaseLib for the in-game font settings: independent title, interface/number, and body-italic font choices, per-family custom font import and default-font fallback, plus MSDF rendering and font-spacing toggles.
- The native-English-character toggle is enabled by default. It keeps each control's original English BaseFont while adding the selected Chinese face as a fallback; when disabled, the selected font directly replaces the shared family. With a game-default selection, enabling it composes native English with the game's native Chinese fallback. SiYuanYingSong is removed from Traditional Chinese settings and old selections are migrated to ChillJinshuSong.
- Custom fonts are copied to the local user-data directory and are not included in the Workshop upload. Different font metrics may affect baselines, line wrapping, or clipping.
- Do not enable alongside another Chinese font replacement Mod.

Bundled fonts include Swei Spring CJK, LXGW ZhenKai, TsangerJinKai02,
NanXiChuXiaSong, SiYuanYingSong, and ChillJinshuSong. Kreon is supplied by the
game and is not redistributed by this Mod. See `THIRD_PARTY_NOTICES.md` for
full notices and licences.

## 更新说明

`v1.0`

- 六份内置字体均以预烘焙 `FontFile` 嵌入 PCK，不再单独携带 TTF/WOFF，大幅减少 Mod 体积。
- 默认开启“数字、字母和符号使用原生英文字体”，并移除各字体下拉框中的重复原生中英混合选项。

`v0.3.1`

- 更新字体设置文案，继续支持自定义字体导入。

`v0.3.0`

- 新增每个字体角色的自定义字体导入，支持 TTF、OTF、WOFF 和 WOFF2；自定义字体保存在本机，不随创意工坊上传。
- 为自定义字体保留游戏原生中文 fallback，并在设置页提示字体切换可能需要等待或重启游戏。

`v0.2.0`

- 增加 BaseLib 模组配置页，可分别选择标题字体、Kreon Regular、Kreon Bold、正文斜体字体，并为每一类提供默认字体回退与 MSDF 优化开关。
- 新增两份字体并转换为 WOFF 随 Mod 发布。

`v0.1.6`

- 新增战斗界面预览图。

`v0.1.5`

- 更换创意工坊封面图。

`v0.1.4`

- 更新创意工坊主图、预览图与页面文案。
- 继续保留共享主题级字体安装与性能修复。

`v0.1.3`

- 改为共享主题级字体安装，减少逐控件覆盖与冗余日志。
- 修复原生字体替换覆盖共享字体导致中文字体不生效的问题。

`v0.1.1`

- 优化进入新层时的层名称排版，中文标题与阶段编号间距更舒适。

`v0.1.0`

- 首次发布。
- 按原英文字体家族匹配简繁中文字体。
- 为中文字体启用 MSDF 高分辨率渲染。
