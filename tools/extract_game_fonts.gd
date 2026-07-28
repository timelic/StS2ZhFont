extends SceneTree

# One-off / update helper for the locally installed macOS copy of Slay the Spire 2.
# Run with a compatible Godot 4.5.x executable:
#   godot --headless --script tools/extract_game_fonts.gd

const GAME_PCK := "/Users/timel/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/Resources/Slay the Spire 2.pck"
const OUTPUT_DIR := "res://extracted/game-fonts"

const FONTS := {

	"english/Bitter-MediumItalic.ttf": "res://.godot/imported/bitter_medium_italic.ttf-92c479ff6780df2f74f735b7f108e0e9.fontdata",
	"english/Kreon-Bold.ttf": "res://.godot/imported/kreon_bold.ttf-a39b3c2b8efde4e39050a84b27e67a76.fontdata",
	"english/Kreon-Regular.ttf": "res://.godot/imported/kreon_regular.ttf-a20220d5ba8adf850addcf353acfb496.fontdata",
	"english/SourceCodePro-Medium.ttf": "res://.godot/imported/source_code_pro_medium.ttf-42cc704cdf728adbe8d0ac6480960df4.fontdata",
	"english/SourceCodePro-Semibold.ttf": "res://.godot/imported/source_code_pro_semibold.ttf-d97019f12ae606d07c23e8b03c8070e7.fontdata",
	"english/Spectral-Bold.ttf": "res://.godot/imported/spectral_bold.ttf-e378b9e7ebaebc8fb5ecb687a6943388.fontdata",
	"zhs/NotoSansMonoCJKsc-Regular.otf": "res://.godot/imported/NotoSansMonoCJKsc-Regular.otf-305974efdd77ba2d99a45c70df2b9c8e.fontdata",
	"zhs/SourceHanSerifSC-Bold.otf": "res://.godot/imported/SourceHanSerifSC-Bold.otf-04194762e7aa80a4d47a9f4f008eea67.fontdata",
	"zhs/SourceHanSerifSC-Medium.otf": "res://.godot/imported/SourceHanSerifSC-Medium.otf-8b1ba143f94f2163fdbd47c3f56634f6.fontdata",
}

func _init() -> void:
	if not ProjectSettings.load_resource_pack(GAME_PCK, false):
		printerr("Could not mount game PCK: ", GAME_PCK)
		quit(1)
		return

	for output_name: String in FONTS:
		var font := ResourceLoader.load(FONTS[output_name]) as FontFile
		if font == null:
			printerr("Could not load font resource: ", FONTS[output_name])
			quit(1)
			return
		var output_path := OUTPUT_DIR.path_join(output_name)
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(output_path.get_base_dir()))
		var file := FileAccess.open(output_path, FileAccess.WRITE)
		if file == null:
			printerr("Could not create: ", output_path)
			quit(1)
			return
		file.store_buffer(font.data)
		print(output_path, " (", font.data.size(), " bytes)")

	quit()
