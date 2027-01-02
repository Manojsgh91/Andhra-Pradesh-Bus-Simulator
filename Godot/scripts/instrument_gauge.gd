extends Control

@export var title: String = "SPEED"
@export var unit: String = "km/h"
@export var maximum: float = 120.0
@export var value: float = 0.0:
	set(new_value):
		value = clampf(new_value, 0.0, maximum)
		queue_redraw()
@export var accent: Color = Color(0.25, 0.88, 0.72, 1.0)

func _ready() -> void:
	custom_minimum_size = Vector2(128, 128)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	queue_redraw()

func _draw() -> void:
	var center := size * 0.5
	var radius := minf(size.x, size.y) * 0.39
	draw_circle(center, radius + 12.0, Color(0.015, 0.025, 0.035, 0.98))
	draw_arc(center, radius + 5.0, deg_to_rad(135.0), deg_to_rad(405.0), 72, Color(0.18, 0.28, 0.32), 5.0, true)
	draw_arc(center, radius + 5.0, deg_to_rad(135.0), deg_to_rad(135.0 + 270.0 * value / maxf(maximum, 1.0)), 72, accent, 5.0, true)
	for i in range(21):
		var angle := deg_to_rad(135.0 + 270.0 * float(i) / 20.0)
		var outer := center + Vector2(cos(angle), sin(angle)) * (radius + 1.0)
		var inner := center + Vector2(cos(angle), sin(angle)) * (radius - (10.0 if i % 2 == 0 else 5.0))
		draw_line(inner, outer, Color(0.82, 0.90, 0.92, 0.92), 2.0 if i % 2 == 0 else 1.0, true)
	var needle_angle := deg_to_rad(135.0 + 270.0 * value / maxf(maximum, 1.0))
	var tip := center + Vector2(cos(needle_angle), sin(needle_angle)) * (radius - 15.0)
	var side := Vector2(-sin(needle_angle), cos(needle_angle)) * 3.0
	draw_colored_polygon(PackedVector2Array([center + side, tip, center - side]), accent)
	draw_circle(center, 6.0, Color(0.92, 0.95, 0.96))
	var font := ThemeDB.fallback_font
	if font:
		draw_string(font, Vector2(0, center.y + 22.0), str(int(round(value))), HORIZONTAL_ALIGNMENT_CENTER, size.x, 22, Color(0.96, 0.98, 1.0))
		draw_string(font, Vector2(0, center.y + 38.0), unit, HORIZONTAL_ALIGNMENT_CENTER, size.x, 10, Color(0.65, 0.77, 0.80))
		draw_string(font, Vector2(0, size.y - 2.0), title, HORIZONTAL_ALIGNMENT_CENTER, size.x, 10, accent)
