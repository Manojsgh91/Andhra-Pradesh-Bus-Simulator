extends Control

@export var title: String = "SPEED"
@export var unit: String = "km/h"
@export var maximum: float = 120.0
@export var value: float = 0.0:
	set(new_value):
		value = clampf(new_value, 0.0, maximum)
		queue_redraw()
@export var accent: Color = Color(0.25, 0.88, 0.72, 1.0)
@export var redline_start: float = 0.82

func _ready() -> void:
	custom_minimum_size = Vector2(128, 128)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	queue_redraw()


func _draw() -> void:
	var center := size * 0.5
	var radius := minf(size.x, size.y) * 0.39
	var dial_bg := Color(0.012, 0.021, 0.030, 0.99)
	var rim := Color(0.40, 0.47, 0.51, 0.95)
	var muted := Color(0.53, 0.63, 0.67, 0.95)
	draw_circle(center, radius + 13.0, Color(0.025, 0.035, 0.043, 1.0))
	draw_arc(center, radius + 10.0, 0.0, TAU, 96, rim, 2.0, true)
	draw_circle(center, radius + 5.0, dial_bg)
	draw_arc(center, radius + 5.0, deg_to_rad(135.0), deg_to_rad(405.0), 80, Color(0.12, 0.19, 0.23), 5.0, true)

	var redline_angle := deg_to_rad(135.0 + 270.0 * clampf(redline_start, 0.0, 1.0))
	draw_arc(center, radius + 5.0, redline_angle, deg_to_rad(405.0), 32, Color(0.82, 0.16, 0.12), 5.0, true)
	var value_angle := deg_to_rad(135.0 + 270.0 * value / maxf(maximum, 1.0))
	draw_arc(center, radius + 5.0, deg_to_rad(135.0), value_angle, 80, accent, 5.0, true)

	for i in range(21):
		var fraction := float(i) / 20.0
		var angle := deg_to_rad(135.0 + 270.0 * fraction)
		var outer := center + Vector2(cos(angle), sin(angle)) * (radius + 1.0)
		var tick_length := 11.0 if i % 2 == 0 else 5.5
		var inner := center + Vector2(cos(angle), sin(angle)) * (radius - tick_length)
		var tick_color := Color(0.95, 0.30, 0.22) if fraction >= redline_start else Color(0.82, 0.90, 0.92, 0.96)
		draw_line(inner, outer, tick_color, 2.0 if i % 2 == 0 else 1.0, true)

	var font := ThemeDB.fallback_font
	if font:
		for i in range(5):
			var fraction := float(i) / 4.0
			var angle := deg_to_rad(135.0 + 270.0 * fraction)
			var label_pos := center + Vector2(cos(angle), sin(angle)) * (radius - 23.0)
			var label_value := int(round(maximum * fraction))
			draw_string(font, label_pos + Vector2(-10.0, 4.0), str(label_value), HORIZONTAL_ALIGNMENT_CENTER, 20.0, 8, muted)

	var needle_angle := value_angle
	var tip := center + Vector2(cos(needle_angle), sin(needle_angle)) * (radius - 15.0)
	var side := Vector2(-sin(needle_angle), cos(needle_angle)) * 3.2
	draw_colored_polygon(PackedVector2Array([center + side, tip, center - side]), Color(0.96, 0.96, 0.90))
	draw_circle(center, 7.0, Color(0.72, 0.78, 0.80))
	draw_circle(center, 3.5, Color(0.055, 0.075, 0.085))

	if font:
		draw_string(font, Vector2(0, center.y + 22.0), str(int(round(value))), HORIZONTAL_ALIGNMENT_CENTER, size.x, 21, Color(0.97, 0.99, 1.0))
		draw_string(font, Vector2(0, center.y + 37.0), unit, HORIZONTAL_ALIGNMENT_CENTER, size.x, 9, muted)
		draw_string(font, Vector2(0, size.y - 2.0), title, HORIZONTAL_ALIGNMENT_CENTER, size.x, 10, accent)
