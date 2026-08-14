extends SceneTree


func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 1:
		push_error("Usage: godot --headless --path tools/font_prerender --script check_configured_cache.gd -- FONTDATA")
		quit(2)
		return

	var font := ResourceLoader.load(ProjectSettings.globalize_path(args[0])) as FontFile
	if font == null:
		push_error("Could not load font resource")
		quit(2)
		return

	var cache_size := Vector2i(16, 0)
	print("before=%d" % font.get_glyph_list(0, cache_size).size())
	font.multichannel_signed_distance_field = true
	font.msdf_pixel_range = maxi(font.msdf_pixel_range, 20)
	font.msdf_size = maxi(font.msdf_size, 48)
	print("after=%d" % font.get_glyph_list(0, cache_size).size())
	quit()
