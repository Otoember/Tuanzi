extends Sprite2D

const SPRITE = preload("res://pet.png")
const SPRITE_LONG_SIDE = 220.0
const PADDING = Vector2i(12, 12)
const SCREEN_MARGIN = Vector2i(24, 24)
const PULSE_SECONDS = 0.6

var _pulse: Tween


func _ready() -> void:
	OS.low_processor_usage_mode = true
	var image := SPRITE.get_image()
	var source := image.get_used_rect()
	image = image.get_region(source)
	var ratio := SPRITE_LONG_SIDE / float(maxi(source.size.x, source.size.y))
	var sprite_size := Vector2i((Vector2(source.size) * ratio).round())
	image.resize(sprite_size.x, sprite_size.y, Image.INTERPOLATE_CUBIC)
	texture = ImageTexture.create_from_image(image)
	position = Vector2(PADDING)

	var window := get_window()
	window.size = sprite_size + PADDING * 2
	var work_area := DisplayServer.screen_get_usable_rect(window.current_screen)
	window.position = work_area.end - window.size - SCREEN_MARGIN
	window.mouse_passthrough_polygon = _make_input_polygon(image, window.size)


func _make_input_polygon(image: Image, window_size: Vector2i) -> PackedVector2Array:
	var padded := Image.create_empty(window_size.x, window_size.y, false, Image.FORMAT_RGBA8)
	padded.blit_rect(image, Rect2i(Vector2i.ZERO, image.get_size()), PADDING)
	var mask := BitMap.new()
	mask.create_from_image_alpha(padded, 0.0)
	var bounds := Rect2i(Vector2i.ZERO, window_size)
	# On Windows the input polygon also clips the rendered window. Keep a small edge around the fur.
	mask.grow_mask(2, bounds)
	var silhouette := PackedVector2Array()
	var largest_area := 0.0
	for polygon in mask.opaque_to_polygons(bounds, 1.0):
		var double_area := 0.0
		for index in polygon.size():
			double_area += polygon[index].cross(polygon[(index + 1) % polygon.size()])
		if absf(double_area) > largest_area:
			largest_area = absf(double_area)
			silhouette = polygon
	return silhouette


func _input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		get_window().start_drag()
	elif event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_ESCAPE:
			get_tree().quit()
		elif event.keycode == KEY_SPACE and (_pulse == null or not _pulse.is_running()):
			_preview_pulse()


func _preview_pulse() -> void:
	_pulse = create_tween().set_trans(Tween.TRANS_SINE)
	_pulse.tween_property(self, "modulate", Color(0.72, 0.72, 0.72), PULSE_SECONDS)
	_pulse.tween_property(self, "modulate", Color.WHITE, PULSE_SECONDS)
