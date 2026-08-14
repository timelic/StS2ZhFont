extends SceneTree


func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 1:
		push_error("Usage: godot --headless --path tools/font_prerender --script validate_pck.gd -- MOD_PCK")
		quit(2)
		return

	var pck_path := ProjectSettings.globalize_path(args[0])
	if not ProjectSettings.load_resource_pack(pck_path, true):
		push_error("Could not load mod PCK: %s" % pck_path)
		quit(2)
		return

	var mod_id := "StS2ZhFontDev" if pck_path.contains("StS2ZhFontDev") else "StS2ZhFont"
	var names := [
		"SweiSpringCJKsc-SemiBold-GB2312",
		"CorpSrcWinSong-0.400",
		"NanXiChuXiaSong-Shifted",
		"ChillJinshuSong-CompactRegular",
	]
	if mod_id == "StS2ZhFontDev":
		names.append("ZhenKai_GBK-Regular")
		names.append("TsangerJinKai02-W05")

	for name in names:
		var path := "res://%s/fonts/prebaked/%s.fontdata" % [mod_id, name]
		var font := ResourceLoader.load(path) as FontFile
		if font == null:
			push_error("Could not load %s" % path)
			quit(2)
			return
		var glyphs := font.get_glyph_list(0, Vector2i(16, 0))
		print("Loaded %s: cached_glyphs=%d textures=%d msdf=%s range=%d" % [
			path,
			glyphs.size(),
			font.get_texture_count(0, Vector2i(16, 0)),
			font.multichannel_signed_distance_field,
			font.msdf_pixel_range,
		])
	quit()
