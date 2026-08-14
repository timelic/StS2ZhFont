extends SceneTree

const CACHE_SIZE := Vector2i(16, 0)
const MSDF_PIXEL_RANGE := 20
const MSDF_SIZE := 48


func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 3:
		push_error("Usage: godot --headless --path tools/font_prerender --script prerender.gd -- INPUT OUTPUT CHARS")
		quit(2)
		return

	var input_path := ProjectSettings.globalize_path(args[0])
	var output_path := ProjectSettings.globalize_path(args[1])
	var chars_path := ProjectSettings.globalize_path(args[2])
	var characters := _read_characters(chars_path)
	if characters.is_empty():
		push_error("No characters found in %s" % chars_path)
		quit(2)
		return

	var font := FontFile.new()
	var load_error := font.load_dynamic_font(input_path)
	if load_error != OK:
		push_error("Could not load %s: %s" % [input_path, load_error])
		quit(2)
		return

	font.multichannel_signed_distance_field = true
	font.msdf_pixel_range = MSDF_PIXEL_RANGE
	font.msdf_size = MSDF_SIZE

	var rendered := 0
	for character in characters:
		var codepoint := character.unicode_at(0)
		font.render_range(0, CACHE_SIZE, codepoint, codepoint)
		rendered += 1

	var glyphs := font.get_glyph_list(0, CACHE_SIZE)
	var save_error := ResourceSaver.save(font, output_path, ResourceSaver.FLAG_COMPRESS)
	if save_error != OK:
		push_error("Could not save %s: %s" % [output_path, save_error])
		quit(2)
		return

	print(
		"Created %s: requested=%d rendered_cache_glyphs=%d textures=%d" %
		[output_path, rendered, glyphs.size(), font.get_texture_count(0, CACHE_SIZE)]
	)
	quit()


func _read_characters(path: String) -> Array[String]:
	var file := FileAccess.open(path, FileAccess.READ)
	if file == null:
		push_error("Could not open %s" % path)
		return []

	var result: Array[String] = []
	var seen := {}
	for character in file.get_as_text():
		if character == "\n" or character == "\r" or character == "\t":
			continue
		var codepoint := character.unicode_at(0)
		if codepoint < 0x20 or seen.has(codepoint):
			continue
		seen[codepoint] = true
		result.append(character)
	return result
