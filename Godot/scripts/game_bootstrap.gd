extends Node3D

const InstrumentGauge = preload("res://scripts/instrument_gauge.gd")

const ROAD_LENGTH := 2300.0
const ROAD_WIDTH := 14.0
const MAX_SPEED := 22.2 # 80 km/h service-bus speed limit
const ACCELERATION := 8.0
const BRAKE_POWER := 18.0
const STEERING_RATE := 0.78

var bus: CharacterBody3D
var bus_visual: Node3D
var bus_destination_display: Label3D
var camera: Camera3D
var camera_label: Label
var clock_label: Label
var route_progress_bar: ProgressBar
var orbit_yaw := 0.0
var orbit_pitch := 0.34
var wipers_on := false
var wiper_nodes: Array[Node3D] = []
var engine_audio: AudioStreamPlayer
var engine_playback: AudioStreamGeneratorPlayback
var audio_phase := 0.0
var horn_active := false
var roadside_lamps: Array[OmniLight3D] = []
var camera_mode := 0
var speed := 0.0
var steering := 0.0
var distance_travelled := 0.0
var suspension_offset := 0.0
var suspension_velocity := 0.0
var accel_pressed := false
var brake_pressed := false
var reverse_pressed := false
var handbrake_pressed := false
var indicator_left_on := false
var indicator_right_on := false
var left_pressed := false
var right_pressed := false
var speed_label: Label
var distance_label: Label
var route_label: Label
var engine_label: Label
var rpm_bar: ProgressBar
var fuel_bar: ProgressBar
var gear_label: Label
var speed_gauge: Control
var tachometer_gauge: Control
var passenger_count := 0
var fare_earned := 0
var stop_zone := false
var stop_served := false
var stop_dwell_timer := 0.0
var current_stop_index := 0
var traffic_vehicles: Array[Node3D] = []
var traffic_speeds: Array[float] = []
var traffic_speed_factors: Array[float] = []
var traffic_directions: Array[float] = []
var traffic_wheel_groups: Array = []
var traffic_brake_lamp_groups: Array = []
var headlights_on := false
var engine_rpm := 750.0
var current_gear := 1
var fuel_percent := 100.0
var wallet_balance := 0
var completed_stops := 0
var route_bonus := 0
var service_route_distance := 0.0
var mission_target_stops := 8
var mission_complete := false
var collision_cooldown := 0.0
var horn_time := 0.0
var horn_label: Label
var passenger_dialogue_label: Label
var passenger_dialogue_timer := 0.0
var ambient_dialogue_timer := 18.0
var dialogue_index := 0
var passenger_animation_time := 0.0
var autosave_timer := 45.0
var road_signs: Array[Node3D] = []
var fuel_station_zones: Array[Vector3] = []
var refuel_status_label: Label
var collision_count := 0
var save_label: Label
var pause_overlay: ColorRect
var game_paused := false
var game_started := false
var menu_overlay: Panel
var menu_title: Label
var menu_message: Label
var start_button: Button
var headlight_left: SpotLight3D
var headlight_right: SpotLight3D
var brake_lamps: Array[MeshInstance3D] = []
var indicator_lamps: Array[MeshInstance3D] = []
var steering_wheel_visual: MeshInstance3D
var passenger_door: Node3D
var door_open := false
var door_button: Button
var door_tween: Tween
var stop_passenger_groups: Array = []
var onboard_passenger_nodes: Array[Node3D] = []
var bus_wheels: Array[Node3D] = []
var front_steer_wheels: Array[Node3D] = []
var bus_livery_parts: Array[MeshInstance3D] = []
var bus_livery_index := 0
var bus_livery_names := ["APSRTC RED", "COASTAL BLUE", "GOLD EXPRESS", "GREEN HIGHWAY"]
var bus_livery_colors: Array[Color] = [Color(0.78, 0.08, 0.055), Color(0.04, 0.24, 0.62), Color(0.86, 0.52, 0.06), Color(0.05, 0.40, 0.22)]
var world_environment: Environment
var sun_light: DirectionalLight3D
var day_cycle_time := 0.0
var weather_mode := 0
var weather_label: Label
var rain_particles: GPUParticles3D
var road_surface: MeshInstance3D
var wet_road_material: ShaderMaterial
var reflection_probe: ReflectionProbe
var stop_names := ["VIJAYAWADA", "NUZVID", "GUNTUR", "TENALI", "ONGOLE", "CHIRALA", "BAPATLA", "PONNUR", "MANGALAGIRI"]


func _ready() -> void:
	_setup_input()
	_load_progress()
	_create_environment()
	_create_road()
	_create_roadside()
	_create_visual_polish()
	_create_weather()
	_create_settlement()
	_create_highway_landmarks()
	_create_fuel_stations()
	_create_bus()
	_apply_bus_livery()
	# Restore visible passenger models from the saved on-board count (coach capacity: 10).
	_spawn_onboard_passengers(mini(passenger_count, 10))
	passenger_count = mini(passenger_count, 10)
	_setup_audio()
	_create_bus_stops()
	_create_nuzvid_bus_terminal()
	_create_waiting_passengers()
	_create_traffic()
	_create_camera()
	_create_mobile_ui()


func _process(delta: float) -> void:
	_fill_engine_audio()
	_update_wipers(delta)
	# Keep the menu's hero coach alive with a slow cinematic front three-quarter orbit.
	if not game_started and not game_paused and camera:
		orbit_yaw += delta * 0.10
		_update_camera(delta)
	if passenger_dialogue_timer > 0.0:
		passenger_dialogue_timer = maxf(0.0, passenger_dialogue_timer - delta)
		if passenger_dialogue_timer == 0.0 and passenger_dialogue_label:
			passenger_dialogue_label.text = ""
	if game_started and not game_paused and passenger_count > 0:
		ambient_dialogue_timer -= delta
		if ambient_dialogue_timer <= 0.0:
			ambient_dialogue_timer = randf_range(24.0, 42.0)
			_show_ambient_passenger_conversation()
	# Periodic career autosave protects progress if Android closes the app unexpectedly.
	if game_started and not game_paused:
		autosave_timer -= delta
		if autosave_timer <= 0.0:
			autosave_timer = 45.0
			_save_progress()


func _input(event: InputEvent) -> void:
	# Drag in the open centre of the screen to orbit the exterior 360-degree camera.
	if camera_mode == 0 and event is InputEventScreenDrag:
		var screen_size := get_viewport().get_visible_rect().size
		# Keep a usable drag-to-orbit area between the steering and pedal touch zones.
		var left_safe_margin := minf(185.0, screen_size.x * 0.20)
		var right_safe_margin := minf(220.0, screen_size.x * 0.22)
		var bottom_safe_margin := minf(145.0, screen_size.y * 0.20)
		if event.position.x > left_safe_margin and event.position.x < screen_size.x - right_safe_margin and event.position.y < screen_size.y - bottom_safe_margin:
			orbit_yaw -= event.relative.x * 0.008
			orbit_pitch = clampf(orbit_pitch + event.relative.y * 0.004, -0.12, 1.05)
	elif camera_mode == 0 and event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		orbit_yaw -= event.relative.x * 0.006
		orbit_pitch = clampf(orbit_pitch + event.relative.y * 0.003, -0.12, 1.05)


func _physics_process(delta: float) -> void:
	if bus == null or not game_started or game_paused:
		return

	var throttle := Input.is_action_pressed("accelerate") or accel_pressed
	var braking := Input.is_action_pressed("brake") or brake_pressed
	var reversing := Input.is_action_pressed("reverse") or reverse_pressed
	var handbraking := Input.is_action_pressed("handbrake") or handbrake_pressed
	var left := Input.is_action_pressed("steer_left") or left_pressed
	var right := Input.is_action_pressed("steer_right") or right_pressed

	if fuel_percent <= 0.0:
		throttle = false
		reversing = false
	# Passenger-door interlock: the coach must remain stationary while the door is open.
	# This prevents driving away with passengers exposed at a stop.
	if door_open:
		throttle = false
		reversing = false
		handbraking = true
	var speed_before_control := speed
	if handbraking:
		speed = move_toward(speed, 0.0, BRAKE_POWER * 1.8 * delta)
	elif reversing:
		# A heavy coach must come to a complete stop before selecting reverse.
		if speed > 0.15:
			speed = move_toward(speed, 0.0, BRAKE_POWER * delta)
		else:
			speed = move_toward(speed, -8.0, ACCELERATION * 0.55 * delta)
	elif braking:
		speed = move_toward(speed, 0.0, BRAKE_POWER * delta)
	elif throttle:
		# Prevent an instant forward/reverse direction change while still rolling backwards.
		if speed < -0.15:
			speed = move_toward(speed, 0.0, BRAKE_POWER * delta)
		else:
			speed = move_toward(speed, MAX_SPEED, ACCELERATION * delta)
	else:
		speed = move_toward(speed, 0.0, 1.25 * delta)
	# A heavy coach pitches gently under acceleration and braking instead of moving like a rigid box.
	var longitudinal_acceleration := (speed - speed_before_control) / maxf(delta, 0.001)
	var target_pitch := clampf(longitudinal_acceleration * 0.0025, -0.04, 0.055)
	# Spring-damper suspension reacts to braking, acceleration and subtle road undulations.
	var road_wave := (sin(distance_travelled * 0.72) + sin(distance_travelled * 1.31 + 0.8) * 0.45) * 0.012
	var speed_bump_scale := clampf(absf(speed) / 12.0, 0.0, 1.0)
	var suspension_target := road_wave * speed_bump_scale - clampf(longitudinal_acceleration * 0.00045, -0.025, 0.035)
	var suspension_force := (suspension_target - suspension_offset) * 42.0 - suspension_velocity * 11.5
	suspension_velocity += suspension_force * delta
	suspension_offset = clampf(suspension_offset + suspension_velocity * delta, -0.065, 0.065)
	if bus_visual:
		bus_visual.position.y = suspension_offset
		bus_visual.rotation.x = lerpf(bus_visual.rotation.x, target_pitch, 1.0 - exp(-4.5 * delta))
	for lamp in brake_lamps:
		lamp.visible = braking or handbraking

	var steer_input := float(right) - float(left)
	steering = move_toward(steering, steer_input, 2.8 * delta)
	if absf(speed) > 0.15:
		var steering_speed_factor := clampf(absf(speed) / MAX_SPEED, 0.18, 1.0)
		var direction_sign := -1.0 if speed < 0.0 else 1.0
		bus.rotation.y -= steering * STEERING_RATE * delta * steering_speed_factor * direction_sign
	for wheel in bus_wheels:
		wheel.rotate_object_local(Vector3.RIGHT, speed * delta / 0.55)
	for front_wheel in front_steer_wheels:
		front_wheel.rotation.y = lerpf(front_wheel.rotation.y, -steering * 0.28, 1.0 - exp(-7.0 * delta))
	if bus_visual:
		bus_visual.rotation.z = lerpf(bus_visual.rotation.z, -steering * 0.045 * clampf(absf(speed) / 8.0, 0.0, 1.0), 1.0 - exp(-5.0 * delta))
	if steering_wheel_visual:
		steering_wheel_visual.rotation.z = -steering * 0.62

	var forward := -bus.global_transform.basis.z
	bus.velocity.x = forward.x * speed
	bus.velocity.z = forward.z * speed
	if not bus.is_on_floor():
		bus.velocity.y -= 9.8 * delta
	else:
		bus.velocity.y = -0.2
	bus.move_and_slide()

	distance_travelled += absf(speed) * delta
	service_route_distance += absf(speed) * delta
	_update_engine(delta, throttle)
	_update_day_night(delta)
	_update_weather()
	_update_indicators()
	if stop_zone and not stop_served and door_open and absf(speed) < 0.8:
		# Require a short stationary dwell so the exchange cannot trigger while rolling backwards.
		stop_dwell_timer += delta
		if stop_dwell_timer >= 1.0:
			_board_passengers()
	elif not stop_served:
		stop_dwell_timer = 0.0
	_update_traffic(delta)
	_check_traffic_collision(delta)
	_update_camera(delta)
	_update_wipers(delta)
	_update_horn(delta)
	_update_passenger_animations(delta)
	_update_hud()


func _setup_input() -> void:
	_add_key_action("accelerate", KEY_W)
	_add_key_action("accelerate", KEY_UP)
	_add_key_action("brake", KEY_S)
	_add_key_action("brake", KEY_DOWN)
	_add_key_action("steer_left", KEY_A)
	_add_key_action("steer_left", KEY_LEFT)
	_add_key_action("steer_right", KEY_D)
	_add_key_action("steer_right", KEY_RIGHT)
	_add_key_action("reverse", KEY_R)
	_add_key_action("handbrake", KEY_SPACE)
	_add_key_action("indicator_left", KEY_Q)
	_add_key_action("indicator_right", KEY_E)


func _add_key_action(action_name: String, keycode: Key) -> void:
	if not InputMap.has_action(action_name):
		InputMap.add_action(action_name)
	var event := InputEventKey.new()
	event.physical_keycode = keycode
	InputMap.action_add_event(action_name, event)


func _add_static_box(parent: Node, location: Vector3, dimensions: Vector3) -> StaticBody3D:
	var body := StaticBody3D.new()
	body.position = location
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = dimensions
	collision.shape = shape
	body.add_child(collision)
	parent.add_child(body)
	return body


func _create_environment() -> void:
	var world := WorldEnvironment.new()
	var environment := Environment.new()
	world_environment = environment
	environment.background_mode = Environment.BG_SKY
	environment.sky = Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color(0.16, 0.39, 0.68)
	sky_material.sky_horizon_color = Color(0.68, 0.82, 0.91)
	sky_material.ground_bottom_color = Color(0.19, 0.22, 0.15)
	sky_material.ground_horizon_color = Color(0.55, 0.61, 0.47)
	environment.sky.sky_material = sky_material
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	environment.ambient_light_color = Color(0.72, 0.78, 0.86)
	environment.ambient_light_energy = 0.72
	environment.reflected_light_source = Environment.REFLECTION_SOURCE_BG
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	# Restrained HDR bloom keeps lamps and sun highlights visible without washing out the road.
	environment.glow_enabled = true
	environment.glow_intensity = 0.38
	environment.glow_bloom = 0.10
	environment.glow_hdr_threshold = 1.15
	environment.adjustment_enabled = true
	environment.adjustment_brightness = 1.02
	environment.adjustment_contrast = 1.10
	environment.adjustment_saturation = 1.08
	world.environment = environment
	add_child(world)

	sun_light = DirectionalLight3D.new()
	sun_light.rotation_degrees = Vector3(-48.0, -28.0, 0.0)
	sun_light.light_energy = 1.15
	sun_light.shadow_enabled = true
	sun_light.directional_shadow_max_distance = 85.0
	sun_light.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	add_child(sun_light)

	# A local probe supplies image-based reflections on the coach and nearby wet surfaces.
	# UPDATE_ONCE avoids the cost of continuously refreshing the cubemap on mobile.
	reflection_probe = ReflectionProbe.new()
	reflection_probe.name = "MobileEnvironmentReflectionProbe"
	reflection_probe.position = Vector3(0, 2.2, -12)
	reflection_probe.size = Vector3(34, 12, 46)
	reflection_probe.update_mode = ReflectionProbe.UPDATE_ONCE
	reflection_probe.origin_offset = Vector3(0, 1.5, 0)
	add_child(reflection_probe)


func _create_road() -> void:
	_add_box(self, Vector3(0, -0.55, -ROAD_LENGTH * 0.5), Vector3(100, 1, ROAD_LENGTH), Color(0.28, 0.43, 0.22))
	_add_static_box(self, Vector3(0, -0.55, -ROAD_LENGTH * 0.5), Vector3(100, 1, ROAD_LENGTH))
	road_surface = _add_box(self, Vector3(0, -0.03, -ROAD_LENGTH * 0.5), Vector3(ROAD_WIDTH, 0.12, ROAD_LENGTH), Color(0.12, 0.13, 0.14))
	wet_road_material = _make_wet_road_material()
	road_surface.material_override = wet_road_material
	_add_box(self, Vector3(-ROAD_WIDTH * 0.5 + 0.18, 0.045, -ROAD_LENGTH * 0.5), Vector3(0.12, 0.025, ROAD_LENGTH), Color(0.92, 0.88, 0.72))
	_add_box(self, Vector3(ROAD_WIDTH * 0.5 - 0.18, 0.045, -ROAD_LENGTH * 0.5), Vector3(0.12, 0.025, ROAD_LENGTH), Color(0.92, 0.88, 0.72))
	for z in range(-20, -int(ROAD_LENGTH), -12):
		_add_box(self, Vector3(0, 0.05, float(z)), Vector3(0.16, 0.025, 5.0), Color(0.92, 0.88, 0.72))
	# Collision rails keep the coach on the carriageway without obstructing the view.
	_add_static_box(self, Vector3(-ROAD_WIDTH * 0.5 - 0.45, 0.55, -ROAD_LENGTH * 0.5), Vector3(0.35, 1.1, ROAD_LENGTH))
	_add_box(self, Vector3(-ROAD_WIDTH * 0.5 - 0.45, 0.55, -ROAD_LENGTH * 0.5), Vector3(0.35, 1.1, ROAD_LENGTH), Color(0.48, 0.49, 0.48))

	# Dashed lane dividers for a two-lane Indian highway.
	for z in range(-24, -int(ROAD_LENGTH), -18):
		_add_box(self, Vector3(-ROAD_WIDTH * 0.25, 0.052, float(z)), Vector3(0.10, 0.025, 7.0), Color(0.88, 0.84, 0.68))
		_add_box(self, Vector3(ROAD_WIDTH * 0.25, 0.052, float(z)), Vector3(0.10, 0.025, 7.0), Color(0.88, 0.84, 0.68))

	# Short rumble strips and reflective studs at regular intervals improve road readability.
	for z in range(-160, -int(ROAD_LENGTH), -240):
		for strip in range(5):
			_add_box(self, Vector3(0, 0.075, float(z - strip * 1.2)), Vector3(ROAD_WIDTH - 0.5, 0.045, 0.18), Color(0.30, 0.31, 0.30))
		for side: float in [-1.0, 1.0]:
			_add_box(self, Vector3(side * (ROAD_WIDTH * 0.5 - 0.48), 0.075, float(z - 7)), Vector3(0.12, 0.045, 0.20), Color(0.95, 0.78, 0.30))


	# Stage 2 highway pass: paved shoulders, drainage channels and two-sided safety rails.
	for side: float in [-1.0, 1.0]:
		_add_box(self, Vector3(side * 7.42, 0.005, -ROAD_LENGTH * 0.5), Vector3(0.78, 0.045, ROAD_LENGTH), Color(0.25, 0.26, 0.25))
		_add_box(self, Vector3(side * 8.05, -0.12, -ROAD_LENGTH * 0.5), Vector3(0.22, 0.18, ROAD_LENGTH), Color(0.34, 0.35, 0.32))
		_add_box(self, Vector3(side * 8.05, -0.015, -ROAD_LENGTH * 0.5), Vector3(0.28, 0.035, ROAD_LENGTH), Color(0.48, 0.49, 0.45))
		# A visual guardrail on each side gives the highway a consistent protected edge.
		_add_box(self, Vector3(side * 7.62, 0.62, -ROAD_LENGTH * 0.5), Vector3(0.10, 0.12, ROAD_LENGTH), Color(0.52, 0.55, 0.56))
		for rail_z in range(-40, -int(ROAD_LENGTH), -36):
			_add_box(self, Vector3(side * 7.62, 0.38, float(rail_z)), Vector3(0.10, 0.72, 0.10), Color(0.42, 0.44, 0.44))
		# Reflective roadside bollards repeat at safe, readable intervals.
		for marker_index in range(30):
			var marker_z := -55.0 - float(marker_index) * 72.0
			_add_box(self, Vector3(side * 8.45, 0.42, marker_z), Vector3(0.10, 0.82, 0.10), Color(0.88, 0.86, 0.76))
			_add_box(self, Vector3(side * 8.45, 0.67, marker_z - 0.015), Vector3(0.115, 0.12, 0.12), Color(0.92, 0.58, 0.12))
	# Textured-looking transverse shoulder rumble marks help communicate the road edge.
	for rumble_z in range(-90, -int(ROAD_LENGTH), -120):
		for side: float in [-1.0, 1.0]:
			for mark_index in range(4):
				_add_box(self, Vector3(side * (6.98 + float(mark_index) * 0.16), 0.045, float(rumble_z)), Vector3(0.07, 0.025, 2.8), Color(0.72, 0.72, 0.66))


func _add_multimesh(parent: Node, source_mesh: Mesh, material: Material, transforms: Array[Transform3D], colors: Array[Color] = []) -> void:
	# One draw-friendly MultiMesh node represents many repeated scenery objects.
	if transforms.is_empty():
		return
	var multi_mesh := MultiMesh.new()
	multi_mesh.transform_format = MultiMesh.TRANSFORM_3D
	multi_mesh.use_colors = not colors.is_empty()
	multi_mesh.mesh = source_mesh
	multi_mesh.instance_count = transforms.size()
	for index in range(transforms.size()):
		multi_mesh.set_instance_transform(index, transforms[index])
		if multi_mesh.use_colors and index < colors.size():
			multi_mesh.set_instance_color(index, colors[index])
	var scenery_batch := MultiMeshInstance3D.new()
	scenery_batch.multimesh = multi_mesh
	scenery_batch.material_override = material
	parent.add_child(scenery_batch)


func _create_roadside() -> void:
	# Dense highway trees are batched into two MultiMeshes instead of hundreds of nodes.
	var rng := RandomNumberGenerator.new()
	rng.seed = 78123
	var trunk_transforms: Array[Transform3D] = []
	var crown_transforms: Array[Transform3D] = []
	var crown_colors: Array[Color] = []
	var trunk_mesh := CylinderMesh.new()
	trunk_mesh.top_radius = 0.16
	trunk_mesh.bottom_radius = 0.28
	trunk_mesh.height = 2.0
	var crown_mesh := SphereMesh.new()
	crown_mesh.radius = 1.0
	crown_mesh.height = 2.0
	var trunk_material := StandardMaterial3D.new()
	trunk_material.albedo_color = Color(0.30, 0.18, 0.09)
	trunk_material.roughness = 1.0
	var crown_material := StandardMaterial3D.new()
	crown_material.vertex_color_use_as_albedo = true
	crown_material.roughness = 1.0
	for i in range(144):
		var z := -12.0 - float(i) * 12.0
		for side: float in [-1.0, 1.0]:
			var x := side * rng.randf_range(12.0, 29.0)
			var trunk_height := rng.randf_range(2.0, 3.5)
			trunk_transforms.append(Transform3D(Basis().scaled(Vector3(0.625, trunk_height * 0.5, 0.625)), Vector3(x, trunk_height * 0.5, z)))
			# Three overlapping canopy lobes give each tree a fuller, less spherical silhouette.
			var crown_radius := rng.randf_range(1.25, 1.85)
			var crown_center := Vector3(x, trunk_height + 1.25, z)
			crown_transforms.append(Transform3D(Basis().scaled(Vector3(crown_radius, crown_radius * 0.92, crown_radius)), crown_center))
			var green := rng.randf_range(0.28, 0.42)
			crown_colors.append(Color(0.12, green, 0.13))
			for lobe_index in range(2):
				var lobe_angle := float(lobe_index) * PI + rng.randf_range(-0.28, 0.28)
				var lobe_offset := Vector3(cos(lobe_angle) * crown_radius * 0.58, rng.randf_range(-0.12, 0.18), sin(lobe_angle) * crown_radius * 0.48)
				var lobe_scale := crown_radius * rng.randf_range(0.62, 0.76)
				crown_transforms.append(Transform3D(Basis().scaled(Vector3(lobe_scale, lobe_scale * rng.randf_range(0.82, 1.0), lobe_scale)), crown_center + lobe_offset))
				var shade := rng.randf_range(-0.035, 0.035)
				crown_colors.append(Color(0.12, clampf(green + shade, 0.22, 0.48), 0.13))
	_add_multimesh(self, trunk_mesh, trunk_material, trunk_transforms)
	_add_multimesh(self, crown_mesh, crown_material, crown_transforms, crown_colors)

	# Andhra Pradesh route and kilometre boards along the highway.
	var route_boards := ["VIJAYAWADA", "GUNTUR", "TENALI", "ONGOLE", "CHIRALA", "BAPATLA"]
	for i in range(12):
		var z := -95.0 - float(i) * 270.0
		var side := -1.0 if i % 2 == 0 else 1.0
		_add_box(self, Vector3(side * 9.0, 2.35, z), Vector3(0.14, 4.7, 0.14), Color(0.42, 0.43, 0.40))
		_add_box(self, Vector3(side * 9.0, 4.25, z), Vector3(2.35, 0.95, 0.12), Color(0.04, 0.34, 0.17))
		var board_text := Label3D.new()
		board_text.text = "%s  |  %d KM" % [route_boards[i % route_boards.size()], (i + 1) * 18]
		board_text.font_size = 24
		board_text.pixel_size = 0.006
		board_text.position = Vector3(side * 9.0, 4.25, z + 0.08)
		# Roadside board faces approaching traffic travelling toward -Z.
		board_text.rotation.y = 0.0
		board_text.modulate = Color(1.0, 0.96, 0.82)
		add_child(board_text)


	# Small Andhra roadside settlements: tiled-roof homes, shopfronts and compound walls.
	# These are spaced well beyond the shoulder so they read as a distant village edge.
	var village_rng := RandomNumberGenerator.new()
	village_rng.seed = 442091
	var house_wall_colors: Array[Color] = [Color(0.78, 0.68, 0.51), Color(0.72, 0.74, 0.66), Color(0.82, 0.77, 0.64), Color(0.66, 0.70, 0.68)]
	for house_index in range(18):
		var side := -1.0 if house_index % 2 == 0 else 1.0
		var house_z := -185.0 - float(house_index) * 112.0
		var house_x := side * village_rng.randf_range(20.0, 31.0)
		var house_width := village_rng.randf_range(3.8, 5.4)
		var house_depth := village_rng.randf_range(4.0, 6.2)
		var wall_color := house_wall_colors[house_index % house_wall_colors.size()]
		_add_box(self, Vector3(house_x, 1.35, house_z), Vector3(house_width, 2.7, house_depth), wall_color)
		var roof := _add_box(self, Vector3(house_x, 2.82, house_z), Vector3(house_width + 0.45, 0.22, house_depth + 0.45), Color(0.48, 0.20, 0.12))
		roof.rotation.z = deg_to_rad(-4.0 if side < 0.0 else 4.0)
		_add_box(self, Vector3(house_x, 0.82, house_z - house_depth * 0.5 - 0.035), Vector3(0.92, 1.55, 0.08), Color(0.20, 0.15, 0.11))
		for window_side: float in [-1.0, 1.0]:
			_add_box(self, Vector3(house_x + window_side * house_width * 0.29, 1.75, house_z - house_depth * 0.5 - 0.045), Vector3(0.62, 0.58, 0.07), Color(0.16, 0.30, 0.34))
		# A low boundary wall and a small shop sign make the cluster feel inhabited.
		_add_box(self, Vector3(house_x, 0.38, house_z - house_depth * 0.5 - 2.0), Vector3(house_width + 2.0, 0.72, 0.16), Color(0.58, 0.56, 0.48))
		if house_index % 3 == 0:
			_add_box(self, Vector3(house_x, 2.28, house_z - house_depth * 0.5 - 0.10), Vector3(2.1, 0.42, 0.10), Color(0.08, 0.32, 0.20))


func _create_visual_polish() -> void:
	# Palm trees, shrubs and road reflectors use instanced meshes for mobile efficiency.
	var rng := RandomNumberGenerator.new()
	rng.seed = 908172
	var palm_trunks: Array[Transform3D] = []
	var palm_crowns: Array[Transform3D] = []
	var palm_colors: Array[Color] = []
	var shrub_transforms: Array[Transform3D] = []
	var shrub_colors: Array[Color] = []
	var trunk_mesh := CylinderMesh.new()
	trunk_mesh.top_radius = 0.16
	trunk_mesh.bottom_radius = 0.28
	trunk_mesh.height = 2.0
	var crown_mesh := SphereMesh.new()
	crown_mesh.radius = 1.0
	crown_mesh.height = 2.0
	var shrub_mesh := SphereMesh.new()
	shrub_mesh.radius = 1.0
	shrub_mesh.height = 1.5
	var trunk_material := StandardMaterial3D.new()
	trunk_material.albedo_color = Color(0.34, 0.20, 0.10)
	trunk_material.roughness = 1.0
	var foliage_material := StandardMaterial3D.new()
	foliage_material.vertex_color_use_as_albedo = true
	foliage_material.roughness = 1.0
	var shrub_material := StandardMaterial3D.new()
	shrub_material.vertex_color_use_as_albedo = true
	shrub_material.roughness = 1.0
	for i in range(44):
		var z := -28.0 - float(i) * 48.0
		for side: float in [-1.0, 1.0]:
			var x := side * rng.randf_range(15.0, 24.0)
			palm_trunks.append(Transform3D(Basis().scaled(Vector3(1.0, 2.1, 1.0)), Vector3(x, 2.1, z)))
			palm_crowns.append(Transform3D(Basis().scaled(Vector3(1.45, 1.05, 1.45)), Vector3(x, 4.25, z)))
			palm_colors.append(Color(0.12, rng.randf_range(0.30, 0.43), 0.12))
			if i % 2 == 0:
				var radius := rng.randf_range(0.65, 1.0)
				shrub_transforms.append(Transform3D(Basis().scaled(Vector3(radius, radius * 0.75, radius)), Vector3(x + side * 3.0, 0.55, z + 12.0)))
				shrub_colors.append(Color(0.20, rng.randf_range(0.29, 0.39), 0.13))
	_add_multimesh(self, trunk_mesh, trunk_material, palm_trunks)
	_add_multimesh(self, crown_mesh, foliage_material, palm_crowns, palm_colors)
	_add_multimesh(self, shrub_mesh, shrub_material, shrub_transforms, shrub_colors)

	# Batch the repeated amber studs and red-topped roadside posts.
	var reflector_transforms: Array[Transform3D] = []
	var post_transforms: Array[Transform3D] = []
	var post_cap_transforms: Array[Transform3D] = []
	for i in range(52):
		var z := -18.0 - float(i) * 42.0
		for side: float in [-1.0, 1.0]:
			reflector_transforms.append(Transform3D(Basis.IDENTITY, Vector3(side * 7.18, 0.18, z)))
			if i % 2 == 0:
				post_transforms.append(Transform3D(Basis.IDENTITY, Vector3(side * 7.7, 0.42, z)))
				post_cap_transforms.append(Transform3D(Basis.IDENTITY, Vector3(side * 7.7, 0.65, z)))
	var reflector_mesh := BoxMesh.new()
	reflector_mesh.size = Vector3(0.12, 0.28, 0.32)
	var reflector_material := StandardMaterial3D.new()
	reflector_material.albedo_color = Color(0.92, 0.82, 0.48)
	reflector_material.roughness = 0.32
	reflector_material.metallic = 0.18
	reflector_material.emission_enabled = true
	reflector_material.emission = Color(0.28, 0.20, 0.06)
	reflector_material.emission_energy_multiplier = 0.35
	var post_mesh := BoxMesh.new()
	post_mesh.size = Vector3(0.16, 0.84, 0.16)
	var post_material := StandardMaterial3D.new()
	post_material.albedo_color = Color(0.82, 0.84, 0.78)
	var cap_mesh := BoxMesh.new()
	cap_mesh.size = Vector3(0.18, 0.18, 0.18)
	var cap_material := StandardMaterial3D.new()
	cap_material.albedo_color = Color(0.86, 0.12, 0.06)
	_add_multimesh(self, reflector_mesh, reflector_material, reflector_transforms)
	_add_multimesh(self, post_mesh, post_material, post_transforms)
	_add_multimesh(self, cap_mesh, cap_material, post_cap_transforms)

	# Keep the six individually controlled street lamps for the day/night system.
	for i in range(6):
		var z := -70.0 - float(i) * 340.0
		for side: float in [-1.0, 1.0]:
			_add_box(self, Vector3(side * 10.8, 4.1, z), Vector3(0.16, 8.2, 0.16), Color(0.30, 0.32, 0.33))
			_add_box(self, Vector3(side * 10.8 - side * 0.8, 8.1, z), Vector3(1.7, 0.12, 0.12), Color(0.30, 0.32, 0.33))
			var lamp := OmniLight3D.new()
			lamp.position = Vector3(side * 10.0, 7.95, z)
			lamp.light_color = Color(1.0, 0.78, 0.52)
			lamp.light_energy = 0.65
			lamp.omni_range = 13.0
			lamp.visible = false
			add_child(lamp)
			roadside_lamps.append(lamp)


func _add_bus_exterior_details() -> void:
	# Front fascia, mirrors, destination board, roof equipment and wheel hubs.

	# Side identity panels make the coach read as an APSRTC service from the chase view.
	for side: float in [-1.0, 1.0]:
		var operator_mark := Label3D.new()
		operator_mark.name = "APSRTCOperatorMark"
		operator_mark.text = "A P S R T C"
		operator_mark.font_size = 28
		operator_mark.pixel_size = 0.010
		operator_mark.position = Vector3(side * 1.205, 1.22, 0.10)
		operator_mark.rotation.y = PI * 0.5 * side
		operator_mark.modulate = Color(1.0, 0.91, 0.68)
		operator_mark.outline_size = 5
		operator_mark.outline_modulate = Color(0.10, 0.12, 0.13, 1.0)
		bus_visual.add_child(operator_mark)
		var service_mark := Label3D.new()
		service_mark.name = "CoachServiceMark"
		service_mark.text = "ANDHRA PRADESH  |  STATE ROAD TRANSPORT"
		service_mark.font_size = 12
		service_mark.pixel_size = 0.008
		service_mark.position = Vector3(side * 1.207, 1.02, 0.10)
		service_mark.rotation.y = PI * 0.5 * side
		service_mark.modulate = Color(0.94, 0.95, 0.91)
		service_mark.outline_size = 4
		service_mark.outline_modulate = Color(0.10, 0.12, 0.13, 1.0)
		bus_visual.add_child(service_mark)
	_add_box(bus_visual, Vector3(0, 1.02, -3.62), Vector3(1.25, 0.28, 0.10), Color(0.10, 0.12, 0.13))
	_add_box(bus_visual, Vector3(0, 0.72, -3.61), Vector3(1.9, 0.12, 0.12), Color(0.68, 0.70, 0.68))
	_add_box(bus_visual, Vector3(0, 2.88, -3.12), Vector3(1.65, 0.30, 0.12), Color(0.025, 0.08, 0.10))
	bus_destination_display = Label3D.new()
	bus_destination_display.text = "APSRTC  |  " + stop_names[current_stop_index]
	bus_destination_display.font_size = 22
	bus_destination_display.pixel_size = 0.009
	bus_destination_display.position = Vector3(0, 2.84, -3.20)
	# Label3D's front face must point out through the coach's -Z front windscreen.
	bus_destination_display.rotation.y = PI
	bus_destination_display.modulate = Color(1.0, 0.82, 0.28)
	bus_visual.add_child(bus_destination_display)
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.28, 2.55, -2.65), Vector3(0.52, 0.10, 0.12), Color(0.18, 0.19, 0.20))
		_add_box(bus_visual, Vector3(side * 1.48, 2.48, -2.62), Vector3(0.12, 0.48, 0.58), Color(0.045, 0.11, 0.14))
		_add_box(bus_visual, Vector3(side * 1.25, 2.94, 0.0), Vector3(0.18, 0.12, 1.8), Color(0.22, 0.23, 0.24))
		_add_box(bus_visual, Vector3(side * 1.20, 2.96, 0.0), Vector3(0.08, 0.06, 1.65), Color(0.90, 0.86, 0.72))
		var hub := MeshInstance3D.new()
		var hub_mesh := CylinderMesh.new()
		hub_mesh.top_radius = 0.23
		hub_mesh.bottom_radius = 0.23
		hub_mesh.height = 0.08
		hub.mesh = hub_mesh
		hub.rotation.z = PI * 0.5
		hub.position = Vector3(side * 1.37, 0.58, -2.35)
		var hub_mat := StandardMaterial3D.new()
		hub_mat.albedo_color = Color(0.62, 0.65, 0.67)
		hub_mat.metallic = 0.72
		hub_mat.roughness = 0.28
		hub.material_override = hub_mat
		bus_visual.add_child(hub)
		var rear_hub := MeshInstance3D.new()
		rear_hub.mesh = hub_mesh
		rear_hub.rotation.z = PI * 0.5
		rear_hub.position = Vector3(side * 1.37, 0.58, 2.35)
		rear_hub.material_override = hub_mat
		bus_visual.add_child(rear_hub)
	_add_box(bus_visual, Vector3(0, 2.96, 0.25), Vector3(1.2, 0.30, 1.8), Color(0.72, 0.73, 0.70))
	_add_box(bus_visual, Vector3(0, 2.77, 0.25), Vector3(1.0, 0.08, 1.6), Color(0.16, 0.18, 0.19))
	_add_box(bus_visual, Vector3(0, 0.42, -3.64), Vector3(2.25, 0.18, 0.16), Color(0.76, 0.78, 0.76))

	# Coach front detailing: split grille, headlamp housings, indicators and registration plate.
	_add_box(bus_visual, Vector3(0, 0.91, -3.70), Vector3(0.82, 0.34, 0.055), Color(0.055, 0.065, 0.07))
	for grille_y in [0.80, 0.88, 0.96, 1.04]:
		_add_box(bus_visual, Vector3(0, grille_y, -3.735), Vector3(0.74, 0.025, 0.018), Color(0.48, 0.51, 0.52))
	for side in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.78, 1.63, -3.69), Vector3(0.48, 0.34, 0.075), Color(0.12, 0.13, 0.14))
		_add_box(bus_visual, Vector3(side * 0.78, 1.63, -3.735), Vector3(0.36, 0.20, 0.025), Color(0.92, 0.88, 0.68))
		_add_box(bus_visual, Vector3(side * 1.04, 1.34, -3.69), Vector3(0.18, 0.12, 0.06), Color(1.0, 0.48, 0.035))
		# Lower side luggage-compartment seams and reflective safety strips.
		_add_box(bus_visual, Vector3(side * 1.205, 0.66, -0.65), Vector3(0.025, 0.48, 1.35), Color(0.20, 0.21, 0.22))
		_add_box(bus_visual, Vector3(side * 1.225, 0.42, 0.25), Vector3(0.025, 0.07, 5.8), Color(0.88, 0.78, 0.42))
	# Roof-mounted air-conditioning pod and exhaust details.
	_add_box(bus_visual, Vector3(0, 2.91, 0.25), Vector3(1.12, 0.30, 1.55), Color(0.68, 0.70, 0.69))
	_add_box(bus_visual, Vector3(0, 3.075, 0.25), Vector3(0.86, 0.035, 1.18), Color(0.24, 0.27, 0.28))
	for vent_z in [-0.18, 0.05, 0.28, 0.51, 0.74]:
		_add_box(bus_visual, Vector3(0, 3.10, vent_z), Vector3(0.78, 0.018, 0.035), Color(0.12, 0.14, 0.15))
	# Rear route plate and a pair of reverse lamps.
	_add_box(bus_visual, Vector3(0, 2.68, 3.66), Vector3(1.25, 0.22, 0.055), Color(0.025, 0.07, 0.08))
	_add_box(bus_visual, Vector3(-0.72, 0.88, 3.66), Vector3(0.20, 0.14, 0.055), Color(0.88, 0.90, 0.82))
	_add_box(bus_visual, Vector3(0.72, 0.88, 3.66), Vector3(0.20, 0.14, 0.055), Color(0.88, 0.90, 0.82))

	# More recognisable coach mirrors: long support arms and raised mirror housings.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.31, 2.44, -3.02), Vector3(0.08, 0.08, 0.62), Color(0.12, 0.13, 0.14))
		_add_box(bus_visual, Vector3(side * 1.43, 2.56, -3.20), Vector3(0.12, 0.42, 0.12), Color(0.12, 0.13, 0.14))
		var mirror := MeshInstance3D.new()
		var mirror_mesh := SphereMesh.new()
		mirror_mesh.radius = 0.20
		mirror_mesh.height = 0.34
		mirror.mesh = mirror_mesh
		mirror.scale = Vector3(0.55, 1.0, 0.72)
		mirror.position = Vector3(side * 1.48, 2.65, -3.24)
		var mirror_material := StandardMaterial3D.new()
		mirror_material.albedo_color = Color(0.30, 0.38, 0.42)
		mirror_material.metallic = 0.55
		mirror_material.roughness = 0.22
		mirror.material_override = mirror_material
		bus_visual.add_child(mirror)
		# Amber side marker lamps and lower passenger-step edge.
		for marker_z in [-2.55, -1.35, 0.0, 1.35, 2.55]:
			_add_box(bus_visual, Vector3(side * 1.225, 0.94, marker_z), Vector3(0.035, 0.10, 0.20), Color(1.0, 0.48, 0.06))
		_add_box(bus_visual, Vector3(side * 1.22, 0.24, -2.82), Vector3(0.10, 0.08, 0.72), Color(0.28, 0.29, 0.30))
	# Distinct luggage-bay doors, recessed seams and metal pull handles on both coach sides.
	for side: float in [-1.0, 1.0]:
		for bay_z: float in [-1.42, 0.0, 1.42]:
			_add_box(bus_visual, Vector3(side * 1.207, 0.78, bay_z), Vector3(0.028, 0.50, 1.30), Color(0.10, 0.12, 0.13, 0.42))
			_add_box(bus_visual, Vector3(side * 1.226, 0.91, bay_z + 0.43), Vector3(0.018, 0.055, 0.13), Color(0.66, 0.68, 0.67))
			_add_box(bus_visual, Vector3(side * 1.226, 0.91, bay_z - 0.43), Vector3(0.018, 0.055, 0.13), Color(0.66, 0.68, 0.67))
		# Small dark latch plates give the storage doors visible hardware.
		for latch_z in [-1.42, 0.0, 1.42]:
			_add_box(bus_visual, Vector3(side * 1.231, 0.80, latch_z), Vector3(0.018, 0.12, 0.055), Color(0.035, 0.045, 0.05))
	# Rear lamp clusters and a broad lower bumper complete the coach silhouette.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.94, 1.18, 3.69), Vector3(0.22, 0.52, 0.08), Color(0.12, 0.12, 0.13))
		_add_box(bus_visual, Vector3(side * 0.94, 1.30, 3.745), Vector3(0.15, 0.15, 0.025), Color(0.88, 0.08, 0.045))
		_add_box(bus_visual, Vector3(side * 0.94, 1.08, 3.745), Vector3(0.15, 0.12, 0.025), Color(1.0, 0.48, 0.05))
	_add_box(bus_visual, Vector3(0, 0.40, 3.70), Vector3(2.20, 0.16, 0.14), Color(0.24, 0.25, 0.26))


func _create_weather() -> void:
	rain_particles = GPUParticles3D.new()
	rain_particles.name = "RainParticles"
	rain_particles.amount = 420
	rain_particles.lifetime = 1.5
	rain_particles.emitting = false
	rain_particles.position = Vector3(0, 8, -5)
	var process := ParticleProcessMaterial.new()
	process.direction = Vector3(0.05, -1.0, 0.0)
	process.initial_velocity_min = 17.0
	process.initial_velocity_max = 23.0
	process.gravity = Vector3(0, -3.0, 0)
	process.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	process.emission_box_extents = Vector3(13, 4, 24)
	rain_particles.process_material = process
	var rain_mesh := BoxMesh.new()
	rain_mesh.size = Vector3(0.018, 0.42, 0.018)
	var rain_material := StandardMaterial3D.new()
	rain_material.albedo_color = Color(0.65, 0.78, 0.9, 0.72)
	rain_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	rain_mesh.material = rain_material
	rain_particles.draw_pass_1 = rain_mesh
	add_child(rain_particles)


	# Stage 2: a shallow canal crossing beneath the highway with concrete bridge parapets.
	# The water sits below the road deck so it remains scenery, not a driving obstacle.
	_add_box(self, Vector3(0, -0.34, -1180.0), Vector3(92.0, 0.10, 24.0), Color(0.10, 0.34, 0.39))
	_add_box(self, Vector3(0, -0.26, -1192.0), Vector3(92.0, 0.16, 0.55), Color(0.48, 0.45, 0.37))
	_add_box(self, Vector3(0, -0.26, -1168.0), Vector3(92.0, 0.16, 0.55), Color(0.48, 0.45, 0.37))
	for side: float in [-1.0, 1.0]:
		_add_box(self, Vector3(side * 6.55, 0.72, -1180.0), Vector3(0.22, 1.42, 25.0), Color(0.62, 0.62, 0.57))
		_add_box(self, Vector3(side * 6.55, 1.48, -1180.0), Vector3(0.28, 0.10, 25.0), Color(0.78, 0.78, 0.72))
		for post_index in range(9):
			_add_box(self, Vector3(side * 6.55, 1.58, -1191.0 + float(post_index) * 2.75), Vector3(0.30, 0.16, 0.18), Color(0.82, 0.82, 0.76))
	# Village access road branches off the highway at a signed junction.
	_add_box(self, Vector3(19.0, -0.015, -650.0), Vector3(25.0, 0.12, 6.4), Color(0.13, 0.14, 0.14))
	_add_box(self, Vector3(19.0, 0.052, -653.05), Vector3(25.0, 0.025, 0.12), Color(0.91, 0.86, 0.70))
	_add_box(self, Vector3(19.0, 0.052, -646.95), Vector3(25.0, 0.025, 0.12), Color(0.91, 0.86, 0.70))
	for dash_index in range(4):
		_add_box(self, Vector3(9.5 + float(dash_index) * 5.8, 0.055, -650.0), Vector3(2.8, 0.025, 0.12), Color(0.90, 0.86, 0.72))
	_add_box(self, Vector3(8.7, 2.35, -660.0), Vector3(0.14, 4.7, 0.14), Color(0.40, 0.42, 0.39))
	_add_box(self, Vector3(8.7, 4.25, -660.0), Vector3(3.0, 0.92, 0.14), Color(0.04, 0.34, 0.17))
	var junction_sign := Label3D.new()
	junction_sign.text = "VILLAGE ROAD  |  2 KM"
	junction_sign.font_size = 22
	junction_sign.pixel_size = 0.006
	junction_sign.position = Vector3(8.7, 4.25, -660.09)
	junction_sign.modulate = Color(1.0, 0.96, 0.82)
	add_child(junction_sign)
	# Coconut palms provide a recognisable Andhra coastal and village-road silhouette.
	for palm_index in range(14):
		var palm_side := -1.0 if palm_index % 2 == 0 else 1.0
		var palm_z := -260.0 - float(palm_index) * 128.0
		var palm_x := palm_side * (18.0 + float(palm_index % 3) * 2.4)
		var trunk := _add_box(self, Vector3(palm_x, 3.0, palm_z), Vector3(0.34, 6.0, 0.34), Color(0.39, 0.25, 0.13))
		trunk.rotation.z = palm_side * deg_to_rad(5.0)
		for frond_index in range(6):
			var angle := TAU * float(frond_index) / 6.0
			var frond := _add_box(self, Vector3(palm_x + cos(angle) * 1.35, 5.75 - absf(cos(angle)) * 0.24, palm_z + sin(angle) * 1.35), Vector3(0.22, 0.10, 2.9), Color(0.12, 0.34 + float(frond_index % 2) * 0.06, 0.13))
			frond.rotation.y = -angle
			frond.rotation.z = -0.18


	# Irrigated paddy plots and narrow field bunds extend the settlement into the farmland.
	for field_index in range(10):
		var field_side := -1.0 if field_index % 2 == 0 else 1.0
		var field_z := -340.0 - float(field_index) * 145.0
		var field_x := field_side * 43.0
		_add_box(self, Vector3(field_x, -0.39, field_z), Vector3(18.0, 0.08, 28.0), Color(0.20, 0.34, 0.19))
		_add_box(self, Vector3(field_x, -0.33, field_z), Vector3(17.2, 0.035, 27.2), Color(0.22, 0.38, 0.25))
		for bund_side: float in [-1.0, 1.0]:
			_add_box(self, Vector3(field_x + bund_side * 9.0, -0.22, field_z), Vector3(0.32, 0.28, 28.4), Color(0.43, 0.34, 0.20))
		_add_box(self, Vector3(field_x, -0.22, field_z - 14.0), Vector3(18.2, 0.28, 0.32), Color(0.43, 0.34, 0.20))
		_add_box(self, Vector3(field_x, -0.22, field_z + 14.0), Vector3(18.2, 0.28, 0.32), Color(0.43, 0.34, 0.20))
	# A shallow irrigation channel runs beside the outer fields.
	_add_box(self, Vector3(-35.0, -0.35, -950.0), Vector3(1.1, 0.08, 900.0), Color(0.12, 0.32, 0.38))
	_add_box(self, Vector3(-35.7, -0.20, -950.0), Vector3(0.18, 0.24, 900.0), Color(0.48, 0.40, 0.27))
	_add_box(self, Vector3(-34.3, -0.20, -950.0), Vector3(0.18, 0.24, 900.0), Color(0.48, 0.40, 0.27))


func _make_wet_road_material() -> ShaderMaterial:
	var shader := Shader.new()
	shader.code = """
shader_type spatial;
render_mode cull_back;
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform float rain_time = 0.0;
void fragment() {
	vec2 uv = UV * vec2(3.0, 180.0);
	float streak = sin(uv.y * 0.72 + rain_time * 1.8 + sin(uv.x * 2.0) * 1.4);
	float ripple = smoothstep(0.72, 0.98, streak) * wetness;
	float puddle_pattern = sin(uv.x * 5.1 + sin(uv.y * 0.08)) * sin(uv.y * 0.19);
	float puddles = smoothstep(0.42, 0.82, puddle_pattern) * wetness;
	float moving_glint = smoothstep(0.94, 1.0, sin(uv.y * 0.31 - rain_time * 1.1 + uv.x * 2.0)) * wetness;
	// Fine and medium-scale procedural aggregate gives the asphalt a visible grain
	// without adding texture files or expensive per-frame geometry on Android.
	vec2 fine_cell = floor(uv * vec2(86.0, 12.0));
	float fine_grain = fract(sin(dot(fine_cell, vec2(127.1, 311.7))) * 43758.5453);
	vec2 coarse_cell = floor(uv * vec2(18.0, 3.0));
	float coarse_grain = fract(sin(dot(coarse_cell, vec2(269.5, 183.3))) * 24634.6345);
	float asphalt_grain = (fine_grain - 0.5) * 0.022 + (coarse_grain - 0.5) * 0.035;
	vec3 dry_color = vec3(0.105, 0.112, 0.12);
	vec3 wet_color = vec3(0.045, 0.062, 0.075);
	vec3 asphalt_color = mix(dry_color, wet_color, wetness);
	ALBEDO = asphalt_color + vec3(asphalt_grain) + vec3(0.035, 0.045, 0.055) * ripple + vec3(0.018, 0.024, 0.03) * puddles + vec3(0.05, 0.065, 0.08) * moving_glint;
	ROUGHNESS = clamp(mix(0.94, 0.20, wetness) + puddles * 0.025, 0.18, 0.96);
	METALLIC = 0.10 * wetness;
}
"""
	var material := ShaderMaterial.new()
	material.shader = shader
	material.set_shader_parameter("wetness", 0.0)
	return material


func _cycle_weather() -> void:
	weather_mode = (weather_mode + 1) % 3
	if weather_label:
		weather_label.text = ["WEATHER: CLEAR", "WEATHER: RAIN", "WEATHER: FOG"][weather_mode]
	_update_weather()


func _update_weather() -> void:
	if rain_particles and bus:
		rain_particles.global_position = bus.global_position + Vector3(0, 8, -5)
	if not world_environment:
		return
	world_environment.fog_enabled = weather_mode == 2
	# Restore the daylight baseline when weather clears; rain must not permanently darken the world.
	world_environment.ambient_light_energy = 0.42 if weather_mode == 1 else (0.58 if weather_mode == 2 else 0.72)
	if weather_mode == 2:
		world_environment.fog_light_color = Color(0.68, 0.74, 0.78)
		world_environment.fog_density = 0.012
	if rain_particles:
		rain_particles.emitting = weather_mode == 1
	if wet_road_material:
		var wetness := 0.88 if weather_mode == 1 else (0.30 if weather_mode == 2 else 0.0)
		wet_road_material.set_shader_parameter("wetness", wetness)
		wet_road_material.set_shader_parameter("rain_time", float(Time.get_ticks_msec()) * 0.001)


func _create_settlement() -> void:
	# Small Andhra roadside settlement: houses, shops, compound walls and utility poles.
	var rng := RandomNumberGenerator.new()
	rng.seed = 44021
	var building_colors: Array[Color] = [Color(0.83, 0.72, 0.54), Color(0.72, 0.76, 0.67), Color(0.82, 0.58, 0.42), Color(0.68, 0.72, 0.78)]
	for i in range(24):
		var z := -38.0 - float(i) * 67.0
		for side: float in [-1.0, 1.0]:
			var x := side * rng.randf_range(18.0, 25.0)
			var width := rng.randf_range(5.0, 8.0)
			var depth := rng.randf_range(5.0, 8.0)
			var height := rng.randf_range(3.2, 4.8)
			var wall_color: Color = building_colors[rng.randi_range(0, building_colors.size() - 1)]
			_add_box(self, Vector3(x, height * 0.5, z), Vector3(width, height, depth), wall_color)
			_add_box(self, Vector3(x, height + 0.12, z), Vector3(width + 0.5, 0.24, depth + 0.5), Color(0.48, 0.19, 0.12))
			_add_box(self, Vector3(x, 1.1, z - depth * 0.5 - 0.035), Vector3(1.05, 2.1, 0.08), Color(0.22, 0.12, 0.08))
			_add_box(self, Vector3(x - width * 0.27, 2.35, z - depth * 0.5 - 0.05), Vector3(0.95, 0.72, 0.08), Color(0.18, 0.36, 0.48))
			_add_box(self, Vector3(x + width * 0.27, 2.35, z - depth * 0.5 - 0.05), Vector3(0.95, 0.72, 0.08), Color(0.18, 0.36, 0.48))
			_add_box(self, Vector3(x - side * (width * 0.5 + 0.8), 0.55, z), Vector3(0.18, 1.1, depth + 2.0), Color(0.72, 0.68, 0.55))
		if i % 3 == 0:
			var sign := Label3D.new()
			sign.text = "TEA & TIFFINS" if i % 2 == 0 else "ANDHRA MEESEVA"
			sign.font_size = 30
			sign.pixel_size = 0.012
			sign.position = Vector3(-18.0, 4.2, z - 4.0)
			sign.rotation.y = PI * 0.5
			sign.modulate = Color(1.0, 0.9, 0.55)
			add_child(sign)
	for i in range(18):
		var z := -25.0 - float(i) * 48.0
		for side: float in [-1.0, 1.0]:
			var x := side * 10.2
			_add_box(self, Vector3(x, 3.0, z), Vector3(0.14, 6.0, 0.14), Color(0.34, 0.32, 0.28))
			_add_box(self, Vector3(x - side * 0.9, 5.8, z), Vector3(2.0, 0.12, 0.12), Color(0.34, 0.32, 0.28))
			var lamp := OmniLight3D.new()
			lamp.position = Vector3(x - side * 1.65, 5.65, z)
			lamp.light_energy = 0.45
			lamp.omni_range = 8.0
			lamp.visible = false
			add_child(lamp)


func _create_highway_landmarks() -> void:
	# Fields, roadside walls, kilometre stones, highway signs and a small toll canopy.
	var field_colors: Array[Color] = [Color(0.42, 0.48, 0.19), Color(0.55, 0.52, 0.22), Color(0.30, 0.42, 0.18)]
	var rng := RandomNumberGenerator.new()
	rng.seed = 7731
	for i in range(48):
		var z := -18.0 - float(i) * 36.0
		for side: float in [-1.0, 1.0]:
			var field_x := side * 39.0
			_add_box(self, Vector3(field_x, -0.12, z), Vector3(22.0, 0.12, 34.0), field_colors[rng.randi_range(0, field_colors.size() - 1)])
			if i % 3 == 0:
				_add_box(self, Vector3(side * 9.1, 0.55, z), Vector3(0.14, 1.1, 0.14), Color(0.72, 0.72, 0.68))
				var marker := Label3D.new()
				marker.text = "%d KM" % (i + 1)
				marker.font_size = 24
				marker.pixel_size = 0.012
				marker.position = Vector3(side * 9.0, 1.35, z)
				marker.rotation.y = -PI * 0.5 if side < 0 else PI * 0.5
				marker.modulate = Color(0.95, 0.92, 0.72)
				add_child(marker)
		if i % 6 == 2:
			var board := Node3D.new()
			board.position = Vector3(-9.0, 0.0, z - 5.0)
			add_child(board)
			_add_box(board, Vector3(0, 3.0, 0), Vector3(0.18, 6.0, 0.18), Color(0.38, 0.38, 0.34))
			_add_box(board, Vector3(0, 5.7, 0), Vector3(0.18, 0.18, 0.18), Color(0.38, 0.38, 0.34))
			_add_box(board, Vector3(0, 4.8, -0.12), Vector3(0.22, 1.45, 3.8), Color(0.04, 0.30, 0.20))
			var sign := Label3D.new()
			sign.text = "VIJAYAWADA  →\nGUNTUR  ←"
			sign.font_size = 28
			sign.pixel_size = 0.012
			sign.position = Vector3(-0.13, 4.8, -0.15)
			sign.rotation.y = PI * 0.5
			sign.modulate = Color.WHITE
			board.add_child(sign)
	# Small toll plaza landmark ahead, outside the current playable road section.
	var toll_z := -1785.0
	for lane_x: float in [-4.5, 0.0, 4.5]:
		_add_box(self, Vector3(lane_x, 3.6, toll_z), Vector3(0.22, 7.2, 0.22), Color(0.76, 0.76, 0.72))
	_add_box(self, Vector3(0, 7.0, toll_z), Vector3(12.0, 0.35, 0.5), Color(0.88, 0.82, 0.66))
	for lane_x: float in [-4.5, 0.0, 4.5]:
		_add_box(self, Vector3(lane_x, 4.5, toll_z - 0.3), Vector3(3.4, 1.2, 0.16), Color(0.04, 0.28, 0.19))


func _check_traffic_collision(delta: float) -> void:
	collision_cooldown = maxf(0.0, collision_cooldown - delta)
	if collision_cooldown > 0.0:
		return
	for vehicle in traffic_vehicles:
		# Evaluate clearance in the bus's local frame so impacts remain correct while turning.
		# Use each vehicle's actual footprint so coaches and lorries register fairly.
		var relative := bus.to_local(vehicle.global_position)
		var half_length := float(vehicle.get_meta("traffic_length", 4.1)) * 0.5
		var half_width := float(vehicle.get_meta("traffic_width", 1.82)) * 0.5
		var longitudinal_clearance := 3.6 + half_length + 0.35
		var lateral_clearance := 1.225 + half_width + 0.25
		if absf(relative.z) < longitudinal_clearance and absf(relative.x) < lateral_clearance and absf(relative.y) < 2.0:
			# Apply impact braking in either direction, including while reversing.
			speed = move_toward(speed, 0.0, BRAKE_POWER * 0.85)
			collision_count += 1
			wallet_balance = maxi(0, wallet_balance - 100)
			collision_cooldown = 2.0
			if horn_label:
				horn_label.text = "TRAFFIC IMPACT - SLOW DOWN"
				horn_time = 2.0
			return


func _update_horn(delta: float) -> void:
	if horn_time > 0.0:
		horn_time = maxf(0.0, horn_time - delta)
		if horn_time == 0.0 and horn_label:
			horn_label.text = ""


func _stop_horn() -> void:
	horn_active = false


func _honk() -> void:
	horn_active = true
	if horn_label:
		horn_label.text = "HORN!"
		horn_time = 0.8


func _create_fuel_stations() -> void:
	for station_z in [-285.0, -665.0]:
		var station := Node3D.new()
		station.position = Vector3(13.0, 0.0, station_z)
		add_child(station)
		_add_box(station, Vector3(0, 0.12, 0), Vector3(8.0, 0.24, 12.0), Color(0.28, 0.30, 0.29))
		_add_box(station, Vector3(0, 3.1, -4.2), Vector3(7.0, 0.25, 2.0), Color(0.78, 0.10, 0.08))
		for pump_x: float in [-2.0, 2.0]:
			_add_box(station, Vector3(pump_x, 0.75, 0), Vector3(0.72, 1.5, 0.72), Color(0.88, 0.86, 0.78))
			_add_box(station, Vector3(pump_x, 1.58, 0), Vector3(0.55, 0.24, 0.48), Color(0.08, 0.15, 0.18))
			_add_box(station, Vector3(pump_x + 0.38, 0.88, 0.22), Vector3(0.08, 0.82, 0.08), Color(0.04, 0.04, 0.04))
		var sign := Label3D.new()
		sign.text = "FUEL  |  DIESEL"
		sign.font_size = 34
		sign.pixel_size = 0.014
		sign.position = Vector3(0, 3.55, -4.0)
		sign.modulate = Color(1.0, 0.94, 0.76)
		station.add_child(sign)
		fuel_station_zones.append(station.global_position)


func _is_at_fuel_station() -> bool:
	for station_position in fuel_station_zones:
		if bus.global_position.distance_to(station_position) < 14.0:
			return true
	return false


func _create_bus_stops() -> void:
	var positions := [-130.0, -330.0, -530.0, -730.0, -930.0, -1130.0, -1330.0, -1530.0, -1730.0]
	for i in range(positions.size()):
		var stop := Area3D.new()
		stop.name = "BusStop_%d" % i
		stop.position = Vector3(0, 1.4, positions[i])
		var trigger := CollisionShape3D.new()
		var trigger_shape := BoxShape3D.new()
		trigger_shape.size = Vector3(ROAD_WIDTH - 1.0, 3.5, 16.0)
		trigger.shape = trigger_shape
		stop.add_child(trigger)
		stop.body_entered.connect(_on_stop_body_entered)
		stop.body_exited.connect(_on_stop_body_exited)
		add_child(stop)
		_add_box(self, Vector3(10.0, 0.12, positions[i]), Vector3(5.0, 0.24, 12.0), Color(0.55, 0.52, 0.43))
		_add_box(self, Vector3(10.0, 2.5, positions[i]), Vector3(5.0, 0.16, 12.0), Color(0.12, 0.22, 0.28))
		_add_box(self, Vector3(7.7, 1.3, positions[i] - 4.8), Vector3(0.18, 2.5, 0.18), Color(0.72, 0.72, 0.68))
		_add_box(self, Vector3(12.3, 1.3, positions[i] - 4.8), Vector3(0.18, 2.5, 0.18), Color(0.72, 0.72, 0.68))
		_add_box(self, Vector3(7.7, 1.3, positions[i] + 4.8), Vector3(0.18, 2.5, 0.18), Color(0.72, 0.72, 0.68))
		_add_box(self, Vector3(12.3, 1.3, positions[i] + 4.8), Vector3(0.18, 2.5, 0.18), Color(0.72, 0.72, 0.68))
		_add_box(self, Vector3(13.1, 1.6, positions[i]), Vector3(0.18, 3.2, 0.18), Color(0.18, 0.18, 0.16))
		_add_box(self, Vector3(13.1, 3.25, positions[i]), Vector3(2.8, 0.8, 0.16), Color(0.78, 0.12, 0.08))
		var stop_sign := Label3D.new()
		stop_sign.text = stop_names[i] + (" BUS STATION" if i == 1 else " BUS STOP")
		stop_sign.font_size = 30
		stop_sign.pixel_size = 0.012
		stop_sign.position = Vector3(13.1, 3.3, positions[i] - 0.08)
		# Roadside boards sit east of the carriageway; face their text west toward approaching traffic.
		stop_sign.rotation.y = -PI * 0.5
		stop_sign.modulate = Color(1.0, 0.94, 0.78)
		add_child(stop_sign)
		if i != 1:
			_create_regional_bus_station(stop_names[i], positions[i])


func _create_regional_bus_station(town_name: String, station_z: float) -> void:
	# Mid-sized regional bus station for each town apart from the flagship Nuzvid terminal.
	var station := Node3D.new()
	station.name = town_name.capitalize().replace(" ", "") + "BusStation"
	station.position = Vector3(17.0, 0.0, station_z)
	add_child(station)
	_add_box(station, Vector3(0, 0.10, 0), Vector3(25.0, 0.20, 29.0), Color(0.34, 0.36, 0.35))
	_add_box(station, Vector3(0, 4.1, -1.0), Vector3(24.0, 0.3, 26.0), Color(0.72, 0.10, 0.07))
	for x: float in [-11.0, -3.5, 4.0, 11.0]:
		for z: float in [-12.0, 10.0]:
			_add_box(station, Vector3(x, 2.0, z), Vector3(0.28, 4.0, 0.28), Color(0.80, 0.78, 0.70))
	for bay in range(3):
		var bay_x := -8.0 + float(bay) * 8.0
		_add_box(station, Vector3(bay_x, 0.22, 2.0), Vector3(6.6, 0.16, 17.0), Color(0.48, 0.49, 0.46))
		var bay_label := Label3D.new()
		bay_label.text = "BAY %d" % (bay + 1)
		bay_label.font_size = 22
		bay_label.pixel_size = 0.014
		bay_label.position = Vector3(bay_x, 3.55, 11.0)
		bay_label.modulate = Color(1.0, 0.94, 0.76)
		station.add_child(bay_label)
		_add_box(station, Vector3(bay_x, 0.72, -6.0), Vector3(2.8, 0.16, 0.5), Color(0.14, 0.20, 0.24))
		_add_box(station, Vector3(bay_x, 1.15, -6.2), Vector3(2.8, 0.7, 0.14), Color(0.14, 0.20, 0.24))
	_add_box(station, Vector3(13.0, 1.4, -7.0), Vector3(3.2, 2.6, 4.2), Color(0.78, 0.72, 0.60))
	var town_board := Label3D.new()
	town_board.text = town_name + " BUS STATION"
	town_board.font_size = 30
	town_board.pixel_size = 0.014
	town_board.position = Vector3(0, 4.8, 13.2)
	town_board.rotation.y = -PI * 0.5
	town_board.modulate = Color(1.0, 0.94, 0.72)
	station.add_child(town_board)
	var office_board := Label3D.new()
	office_board.text = "TICKETS  |  ENQUIRY"
	office_board.font_size = 18
	office_board.pixel_size = 0.012
	office_board.position = Vector3(13.0, 2.8, -4.7)
	office_board.rotation.y = -PI * 0.5
	office_board.modulate = Color.WHITE
	station.add_child(office_board)


func _create_nuzvid_bus_terminal() -> void:
	# Large roadside terminal with a forecourt, covered platforms, ticket office and destination signage.
	var terminal := Node3D.new()
	terminal.name = "NuzvidMajorBusStation"
	terminal.position = Vector3(23.5, 0.0, -330.0)
	add_child(terminal)
	_add_box(terminal, Vector3(0, 0.10, 0), Vector3(42.0, 0.20, 52.0), Color(0.30, 0.32, 0.31))
	_add_box(terminal, Vector3(-2.0, 0.16, 17.0), Vector3(34.0, 0.12, 15.0), Color(0.18, 0.19, 0.19))
	# Main terminal building and entrance canopy.
	_add_box(terminal, Vector3(0, 3.0, -18.0), Vector3(28.0, 6.0, 12.0), Color(0.82, 0.78, 0.66))
	_add_box(terminal, Vector3(0, 6.2, -18.0), Vector3(29.0, 0.45, 13.0), Color(0.72, 0.10, 0.07))
	_add_box(terminal, Vector3(0, 2.0, -11.2), Vector3(20.0, 0.35, 5.0), Color(0.72, 0.10, 0.07))
	for x: float in [-9.0, -3.0, 3.0, 9.0]:
		_add_box(terminal, Vector3(x, 1.65, -9.2), Vector3(0.45, 3.3, 0.45), Color(0.88, 0.84, 0.72))
	for x: float in [-8.0, 0.0, 8.0]:
		_add_box(terminal, Vector3(x, 2.0, -24.15), Vector3(3.8, 2.6, 0.18), Color(0.06, 0.19, 0.25))
	var main_sign := Label3D.new()
	main_sign.text = "NUZVID BUS STATION"
	main_sign.font_size = 64
	main_sign.pixel_size = 0.012
	main_sign.position = Vector3(0, 5.15, -11.0)
	main_sign.modulate = Color(1.0, 0.95, 0.72)
	terminal.add_child(main_sign)
	var entry_sign := Label3D.new()
	entry_sign.text = "ENTRANCE  |  PLATFORM 1-6"
	entry_sign.font_size = 30
	entry_sign.pixel_size = 0.014
	entry_sign.position = Vector3(0, 4.1, 7.0)
	entry_sign.modulate = Color(1.0, 0.94, 0.75)
	terminal.add_child(entry_sign)
	# Six bus bays, numbered platform boards, covered roofs and benches.
	for bay in range(6):
		var bay_x := -15.0 + float(bay) * 6.0
		_add_box(terminal, Vector3(bay_x, 0.20, 4.0), Vector3(5.4, 0.16, 22.0), Color(0.43, 0.44, 0.42))
		_add_box(terminal, Vector3(bay_x, 4.0, 3.0), Vector3(5.6, 0.28, 20.0), Color(0.72, 0.10, 0.07))
		for z: float in [-5.5, 11.5]:
			_add_box(terminal, Vector3(bay_x - 2.45, 2.0, z), Vector3(0.22, 4.0, 0.22), Color(0.78, 0.77, 0.69))
			_add_box(terminal, Vector3(bay_x + 2.45, 2.0, z), Vector3(0.22, 4.0, 0.22), Color(0.78, 0.77, 0.69))
		var bay_sign := Label3D.new()
		bay_sign.text = "PLATFORM %d" % (bay + 1)
		bay_sign.font_size = 26
		bay_sign.pixel_size = 0.014
		bay_sign.position = Vector3(bay_x, 3.35, 13.4)
		bay_sign.modulate = Color(1.0, 0.94, 0.72)
		terminal.add_child(bay_sign)
		_add_box(terminal, Vector3(bay_x, 0.72, -4.2), Vector3(2.8, 0.18, 0.55), Color(0.12, 0.16, 0.18))
		_add_box(terminal, Vector3(bay_x, 1.25, -4.42), Vector3(2.8, 0.85, 0.16), Color(0.15, 0.22, 0.25))
	# Ticket counter, information board, lamps and a landscaped entrance edge.
	_add_box(terminal, Vector3(-10.0, 1.45, -17.0), Vector3(6.0, 2.6, 3.2), Color(0.70, 0.62, 0.48))
	var ticket_sign := Label3D.new()
	ticket_sign.text = "TICKETS  |  ENQUIRY"
	ticket_sign.font_size = 24
	ticket_sign.pixel_size = 0.014
	ticket_sign.position = Vector3(-10.0, 3.0, -15.2)
	ticket_sign.modulate = Color(1.0, 0.94, 0.75)
	terminal.add_child(ticket_sign)
	for x: float in [-19.0, 19.0]:
		_add_box(terminal, Vector3(x, 3.4, 20.0), Vector3(0.28, 6.8, 0.28), Color(0.22, 0.23, 0.24))
		var lamp := OmniLight3D.new()
		lamp.position = Vector3(x, 6.5, 20.0)
		lamp.light_color = Color(1.0, 0.82, 0.58)
		lamp.light_energy = 1.2
		lamp.omni_range = 15.0
		terminal.add_child(lamp)
	var road_board := Label3D.new()
	road_board.text = "NUZVID  ->  BUS STATION"
	road_board.font_size = 38
	road_board.pixel_size = 0.014
	road_board.position = Vector3(13.0, 5.2, -300.0)
	road_board.rotation.y = -PI * 0.5
	road_board.modulate = Color(1.0, 0.95, 0.72)
	add_child(road_board)


func _on_stop_body_entered(body: Node3D) -> void:
	if body == bus:
		stop_zone = true
		stop_dwell_timer = 0.0
		if not stop_served:
			_announce_upcoming_stop()


func _announce_upcoming_stop() -> void:
	var town: String = str(stop_names[current_stop_index])
	var announcements := [
		"ప్రకటన: తదుపరి స్టాప్ %s. దిగే ప్రయాణికులు సిద్ధంగా ఉండండి." % town,
		"Announcement: We are arriving at %s bus stop. Please prepare to alight." % town,
		"ప్రకటన: %s బస్టాండ్ వచ్చింది. దయచేసి మీ సామాను తీసుకోండి." % town
	]
	_show_passenger_dialogue(announcements[dialogue_index % announcements.size()])
	dialogue_index += 1


func _on_stop_body_exited(body: Node3D) -> void:
	if body == bus:
		stop_zone = false
		stop_served = false
		stop_dwell_timer = 0.0


func _board_passengers() -> void:
	stop_served = true
	# Passengers alight first; only the waiting people who actually board leave the stop.
	var alighted := _alight_passengers()
	var free_seats := maxi(0, 10 - onboard_passenger_nodes.size())
	var available_waiting := 0
	if current_stop_index < stop_passenger_groups.size():
		for waiting_passenger in stop_passenger_groups[current_stop_index]:
			if is_instance_valid(waiting_passenger) and waiting_passenger.visible:
				available_waiting += 1
	var boarding_limit := mini(available_waiting, mini(4, free_seats))
	# If passengers are waiting and seats are free, board at least one rather than randomly producing an empty exchange.
	var boarded := randi_range(1, boarding_limit) if boarding_limit > 0 else 0
	if current_stop_index < stop_passenger_groups.size():
		var remaining_to_board := boarded
		for waiting_passenger in stop_passenger_groups[current_stop_index]:
			if remaining_to_board <= 0:
				break
			if is_instance_valid(waiting_passenger) and waiting_passenger.visible:
				# Walk from the shelter queue towards the coach before disappearing inside.
				var walk_target: Vector3 = waiting_passenger.position + Vector3(-2.0, 0.0, 0.0)
				var boarding_tween := create_tween()
				boarding_tween.set_trans(Tween.TRANS_SINE)
				boarding_tween.set_ease(Tween.EASE_IN_OUT)
				boarding_tween.tween_property(waiting_passenger, "position", walk_target, 0.75)
				boarding_tween.tween_callback(_finish_waiting_passenger_boarding.bind(waiting_passenger))
				remaining_to_board -= 1
	passenger_count = onboard_passenger_nodes.size()
	if boarded > 0:
		_spawn_onboard_passengers(boarded)
		fare_earned += boarded * 25
		wallet_balance += boarded * 25
	passenger_count = onboard_passenger_nodes.size()
	if boarded > 0:
		_show_boarding_conversation(boarded)
	else:
		_show_passenger_dialogue("STOP SERVICE  |  %d ALIGHTED  |  NO NEW PASSENGERS" % alighted)
	if horn_label:
		horn_label.text = "PASSENGER EXCHANGE COMPLETE"
		horn_time = 2.0
	completed_stops += 1
	if completed_stops % mission_target_stops == 0:
		var bonus := 1000
		wallet_balance += bonus
		route_bonus += bonus
		mission_complete = true
	current_stop_index += 1
	if current_stop_index >= stop_names.size():
		current_stop_index = 0
		# Replenish the route's waiting crowds when the coach starts a new circuit.
		for group in stop_passenger_groups:
			for waiting_passenger in group:
				if is_instance_valid(waiting_passenger):
					waiting_passenger.position = waiting_passenger.get_meta("waiting_home_position", waiting_passenger.position)
					waiting_passenger.visible = true
	if bus_destination_display:
		bus_destination_display.text = "APSRTC  |  " + stop_names[current_stop_index]
	_update_hud()
	_save_progress()


func _alight_passengers() -> int:
	if onboard_passenger_nodes.is_empty():
		return 0
	var alighted := randi_range(1, mini(4, onboard_passenger_nodes.size()))
	for i in range(alighted):
		var passenger: Node3D = onboard_passenger_nodes.pop_back()
		if is_instance_valid(passenger):
			# Briefly scale down as the passenger exits, instead of vanishing instantly.
			var exit_tween := create_tween()
			exit_tween.set_trans(Tween.TRANS_SINE)
			exit_tween.set_ease(Tween.EASE_IN)
			exit_tween.tween_property(passenger, "scale", Vector3(0.05, 0.05, 0.05), 0.55)
			exit_tween.tween_callback(passenger.queue_free)
	return alighted


func _finish_waiting_passenger_boarding(passenger: Node3D) -> void:
	if is_instance_valid(passenger):
		passenger.visible = false


func _update_passenger_animations(delta: float) -> void:
	passenger_animation_time += delta
	for i in range(onboard_passenger_nodes.size()):
		var passenger := onboard_passenger_nodes[i]
		if is_instance_valid(passenger):
			var phase := passenger_animation_time * 1.7 + float(i) * 0.83
			passenger.position.y = sin(phase) * 0.018
			passenger.rotation.y = sin(phase * 0.45) * 0.035

	# Subtle idle movement keeps visible bus-stop crowds from looking frozen.
	for group_index in range(stop_passenger_groups.size()):
		for person_index in range(stop_passenger_groups[group_index].size()):
			var waiting_person: Node3D = stop_passenger_groups[group_index][person_index]
			if is_instance_valid(waiting_person) and waiting_person.visible:
				var idle_phase := passenger_animation_time * 1.25 + float(group_index * 4 + person_index)
				waiting_person.position.y = sin(idle_phase) * 0.022
				waiting_person.rotation.y = sin(idle_phase * 0.4) * 0.045


func _show_boarding_conversation(boarded: int) -> void:
	var destination: String = str(stop_names[(current_stop_index + 1) % stop_names.size()])
	var lines := [
		"ప్రయాణికుడు: అన్నా, %s బస్సు వెళ్తుందా?\nకండక్టర్: అవును, ఎక్కండి. టికెట్ ₹25." % destination,
		"Passenger: Does this bus stop at %s?\nConductor: Yes, please board. Fare is ₹25." % destination,
		"ప్రయాణికుడు: రెండు టికెట్లు ఇవ్వండి.\nకండక్టర్: ఇదిగోండి. జాగ్రత్తగా కూర్చోండి.",
		"Passenger: Is there space for my luggage?\nConductor: Yes, place it on the rack safely."
	]
	_show_passenger_dialogue(lines[dialogue_index % lines.size()])
	dialogue_index += 1
	if horn_label:
		horn_label.text = "%d PASSENGERS BOARDED" % boarded
		horn_time = 2.0


func _show_ambient_passenger_conversation() -> void:
	var lines := [
		"ప్రయాణికుడు 1: విజయవాడలో దిగుతారా?\nప్రయాణికుడు 2: అవును, అక్కడి నుంచి గుంటూరు వెళ్తాను.",
		"Passenger 1: The countryside looks beautiful today.\nPassenger 2: Yes, this route is lovely.",
		"ప్రయాణికుడు: కిటికీ కొంచెం తెరవగలరా?\nమరొకరు: తప్పకుండా.",
		"Passenger 1: How long to the next bus station?\nPassenger 2: It should not be much longer."
	]
	_show_passenger_dialogue(lines[dialogue_index % lines.size()])
	dialogue_index += 1


func _show_passenger_dialogue(line: String) -> void:
	if passenger_dialogue_label:
		passenger_dialogue_label.text = line
		passenger_dialogue_timer = 6.5


func _spawn_onboard_passengers(boarded: int) -> void:
	var seat_positions: Array[Vector3] = []
	# Place visible passengers at the centre of real seat cushions, filling rows from front to back.
	for row_index in range(5):
		var seat_z := -0.18 + float(row_index) * 0.68
		for seat_x: float in [-0.62, 0.62]:
			seat_positions.append(Vector3(seat_x, 1.70, seat_z - 0.02))
	var remaining := mini(boarded, seat_positions.size() - onboard_passenger_nodes.size())
	for i in range(remaining):
		var passenger := Node3D.new()
		passenger.position = seat_positions[onboard_passenger_nodes.size()]
		bus_visual.add_child(passenger)
		var body := MeshInstance3D.new()
		var body_mesh := CapsuleMesh.new()
		body_mesh.radius = 0.17
		body_mesh.height = 0.56
		body.mesh = body_mesh
		body.position.y = -0.14
		var shirt := StandardMaterial3D.new()
		shirt.albedo_color = [Color(0.12, 0.38, 0.68), Color(0.72, 0.18, 0.12), Color(0.15, 0.48, 0.28), Color(0.72, 0.54, 0.12)][randi_range(0, 3)]
		body.material_override = shirt
		passenger.add_child(body)
		var head := MeshInstance3D.new()
		var head_mesh := SphereMesh.new()
		head_mesh.radius = 0.12
		head_mesh.height = 0.24
		head.mesh = head_mesh
		head.position.y = 0.24
		var skin := StandardMaterial3D.new()
		skin.albedo_color = Color(0.62, 0.40, 0.27)
		head.material_override = skin
		passenger.add_child(head)
		onboard_passenger_nodes.append(passenger)


func _create_waiting_passengers() -> void:
	var positions := [-130.0, -330.0, -530.0, -730.0, -930.0, -1130.0, -1330.0, -1530.0, -1730.0]
	var shirt_colors: Array[Color] = [Color(0.12, 0.35, 0.72), Color(0.72, 0.18, 0.12), Color(0.12, 0.48, 0.28), Color(0.72, 0.55, 0.12)]
	for stop_index in range(positions.size()):
		var group: Array[Node3D] = []
		for person_index in range(4):
			var person := Node3D.new()
			person.name = "WaitingPassenger_%d_%d" % [stop_index, person_index]
			person.position = Vector3(8.2 + float(person_index % 2) * 1.0, 0.0, positions[stop_index] + float(person_index / 2) * 1.25 - 0.6)
			person.set_meta("waiting_home_position", person.position)
			add_child(person)
			var body := MeshInstance3D.new()
			var body_mesh := CapsuleMesh.new()
			body_mesh.radius = 0.23
			body_mesh.height = 1.05
			body.mesh = body_mesh
			body.position.y = 0.88
			var body_material := StandardMaterial3D.new()
			body_material.albedo_color = shirt_colors[(stop_index + person_index) % shirt_colors.size()]
			body.material_override = body_material
			person.add_child(body)
			var head := MeshInstance3D.new()
			var head_mesh := SphereMesh.new()
			head_mesh.radius = 0.19
			head_mesh.height = 0.38
			head.mesh = head_mesh
			head.position.y = 1.58
			var skin := StandardMaterial3D.new()
			skin.albedo_color = Color(0.62, 0.40, 0.27)
			head.material_override = skin
			person.add_child(head)
			for leg_side: float in [-1.0, 1.0]:
				var leg := MeshInstance3D.new()
				var leg_mesh := BoxMesh.new()
				leg_mesh.size = Vector3(0.14, 0.55, 0.18)
				leg.mesh = leg_mesh
				leg.position = Vector3(leg_side * 0.12, 0.28, 0.0)
				var trouser := StandardMaterial3D.new()
				trouser.albedo_color = Color(0.12, 0.14, 0.18)
				leg.material_override = trouser
				person.add_child(leg)
			group.append(person)
		stop_passenger_groups.append(group)
		# Simple APSRTC roadside shelter at each scheduled pickup point.
		var shelter_x := 11.4
		_add_box(self, Vector3(shelter_x, 1.42, positions[stop_index]), Vector3(3.8, 0.16, 3.2), Color(0.42, 0.20, 0.12))
		for post_x: float in [-1.72, 1.72]:
			for post_z: float in [-1.38, 1.38]:
				_add_box(self, Vector3(shelter_x + post_x, 1.18, positions[stop_index] + post_z), Vector3(0.12, 2.36, 0.12), Color(0.48, 0.50, 0.50))
		_add_box(self, Vector3(shelter_x, 0.52, positions[stop_index] + 0.72), Vector3(2.35, 0.12, 0.48), Color(0.24, 0.20, 0.16))
		_add_box(self, Vector3(shelter_x, 2.68, positions[stop_index] - 1.38), Vector3(2.65, 0.58, 0.10), Color(0.05, 0.30, 0.18))
		var shelter_sign := Label3D.new()
		shelter_sign.text = "APSRTC  |  BUS STOP"
		shelter_sign.font_size = 22
		shelter_sign.pixel_size = 0.008
		shelter_sign.position = Vector3(shelter_x, 2.68, positions[stop_index] - 1.45)
		shelter_sign.modulate = Color(1.0, 0.95, 0.78)
		add_child(shelter_sign)


func _create_bus() -> void:
	bus = CharacterBody3D.new()
	bus.name = "PlayerBus"
	bus.position = Vector3(0, 0.15, -4)
	add_child(bus)

	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(2.45, 2.9, 7.2)
	collision.shape = shape
	collision.position.y = 1.35
	bus.add_child(collision)

	bus_visual = Node3D.new()
	bus.add_child(bus_visual)
	# Lower coach body and an open, framed upper cabin so cockpit camera has a clear view.
	var main_body := _add_box(bus_visual, Vector3(0, 0.88, 0), Vector3(2.35, 1.55, 7.0), bus_livery_colors[bus_livery_index])
	var coach_paint := StandardMaterial3D.new()
	coach_paint.albedo_color = bus_livery_colors[bus_livery_index]
	coach_paint.roughness = 0.38
	coach_paint.metallic = 0.12
	main_body.material_override = coach_paint
	bus_livery_parts.append(main_body)
	_add_box(bus_visual, Vector3(0, 2.72, 0), Vector3(2.35, 0.18, 7.0), Color(0.86, 0.82, 0.72))
	for side: float in [-1.0, 1.0]:
		for pillar_z: float in [-3.0, -1.45, 0.0, 1.45, 3.0]:
			_add_box(bus_visual, Vector3(side * 1.12, 2.12, pillar_z), Vector3(0.12, 1.05, 0.13), Color(0.78, 0.12, 0.08))
		for window_z: float in [-2.22, -0.72, 0.78, 2.22]:
			var side_glass := _add_box(bus_visual, Vector3(side * 1.13, 2.13, window_z), Vector3(0.045, 0.78, 1.25), Color(0.20, 0.43, 0.54, 0.42))
			var glass_material := StandardMaterial3D.new()
			glass_material.albedo_color = Color(0.20, 0.43, 0.54, 0.42)
			glass_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			glass_material.metallic = 0.28
			glass_material.roughness = 0.12
			side_glass.material_override = glass_material
	_add_box(bus_visual, Vector3(-1.05, 2.12, -3.38), Vector3(0.13, 1.0, 0.13), Color(0.78, 0.12, 0.08))
	_add_box(bus_visual, Vector3(1.05, 2.12, -3.38), Vector3(0.13, 1.0, 0.13), Color(0.78, 0.12, 0.08))
	_add_box(bus_visual, Vector3(0, 2.62, -3.38), Vector3(2.2, 0.12, 0.13), Color(0.78, 0.12, 0.08))
	# Right-hand-drive cockpit: driver's seat, dashboard and steering wheel.
	_add_box(bus_visual, Vector3(0.58, 1.15, -1.05), Vector3(0.62, 0.82, 0.62), Color(0.12, 0.13, 0.15))
	_add_box(bus_visual, Vector3(0.0, 1.55, -2.72), Vector3(2.12, 0.34, 0.62), Color(0.10, 0.12, 0.14))
	_add_box(bus_visual, Vector3(0.58, 1.88, -2.38), Vector3(0.08, 0.48, 0.08), Color(0.13, 0.13, 0.13))
	var steering_wheel := MeshInstance3D.new()
	var steering_mesh := CylinderMesh.new()
	steering_mesh.top_radius = 0.31
	steering_mesh.bottom_radius = 0.31
	steering_mesh.height = 0.07
	steering_wheel.mesh = steering_mesh
	steering_wheel_visual = steering_wheel
	steering_wheel.rotation.x = PI * 0.5
	steering_wheel.position = Vector3(0.58, 1.92, -2.34)
	var steering_material := StandardMaterial3D.new()
	steering_material.albedo_color = Color(0.035, 0.035, 0.04)
	steering_wheel.material_override = steering_material
	bus_visual.add_child(steering_wheel)
	# Simple driver figure in the right-hand seat.
	_add_box(bus_visual, Vector3(0.58, 1.47, -1.08), Vector3(0.48, 0.72, 0.42), Color(0.16, 0.28, 0.52))
	var driver_head := MeshInstance3D.new()
	var driver_head_mesh := SphereMesh.new()
	driver_head_mesh.radius = 0.19
	driver_head_mesh.height = 0.38
	driver_head.mesh = driver_head_mesh
	driver_head.position = Vector3(0.58, 1.98, -1.1)
	var driver_skin := StandardMaterial3D.new()
	driver_skin.albedo_color = Color(0.58, 0.37, 0.25)
	driver_head.material_override = driver_skin
	bus_visual.add_child(driver_head)
	# Passenger cabin: paired seats, aisle, overhead luggage racks and grab rails.
	for row_index in range(6):
		# Six paired reclining-style coach seats with a clear centre aisle.
		var seat_z := -0.18 + float(row_index) * 0.68
		for seat_x: float in [-0.62, 0.62]:
			var upholstery := Color(0.14, 0.27, 0.40)
			var upholstery_dark := Color(0.075, 0.13, 0.19)
			# Metal pedestal and under-seat frame keep the cushions visibly raised from the floor.
			_add_box(bus_visual, Vector3(seat_x, 0.91, seat_z + 0.02), Vector3(0.12, 0.30, 0.14), Color(0.34, 0.36, 0.37))
			_add_box(bus_visual, Vector3(seat_x, 1.04, seat_z + 0.02), Vector3(0.48, 0.07, 0.48), upholstery_dark)
			# Deep seat cushion, front roll and contrasting piping.
			_add_box(bus_visual, Vector3(seat_x, 1.13, seat_z), Vector3(0.56, 0.18, 0.58), upholstery)
			_add_box(bus_visual, Vector3(seat_x, 1.20, seat_z - 0.25), Vector3(0.48, 0.045, 0.08), Color(0.86, 0.70, 0.40))
			# Backrest, lumbar pad and padded headrest.
			_add_box(bus_visual, Vector3(seat_x, 1.49, seat_z + 0.22), Vector3(0.56, 0.66, 0.16), upholstery)
			_add_box(bus_visual, Vector3(seat_x, 1.49, seat_z + 0.125), Vector3(0.40, 0.22, 0.035), Color(0.18, 0.34, 0.48))
			_add_box(bus_visual, Vector3(seat_x, 1.85, seat_z + 0.22), Vector3(0.40, 0.17, 0.15), upholstery_dark)
			_add_box(bus_visual, Vector3(seat_x, 1.87, seat_z + 0.135), Vector3(0.28, 0.035, 0.025), Color(0.86, 0.70, 0.40))
			# Two padded armrests with metallic support brackets.
			for arm_side: float in [-1.0, 1.0]:
				_add_box(bus_visual, Vector3(seat_x + arm_side * 0.28, 1.30, seat_z + 0.02), Vector3(0.075, 0.075, 0.42), upholstery_dark)
				_add_box(bus_visual, Vector3(seat_x + arm_side * 0.28, 1.22, seat_z + 0.02), Vector3(0.035, 0.12, 0.045), Color(0.48, 0.50, 0.51))
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.72, 2.42, 0.25), Vector3(0.045, 0.08, 5.25), Color(0.62, 0.65, 0.67))
		_add_box(bus_visual, Vector3(side * 0.94, 2.34, 0.25), Vector3(0.045, 0.08, 5.25), Color(0.62, 0.65, 0.67))
	_add_box(bus_visual, Vector3(0, 2.48, 0.2), Vector3(1.9, 0.08, 5.5), Color(0.72, 0.72, 0.68))
	# Front instrument cluster and steering column details.
	_add_box(bus_visual, Vector3(0.58, 1.82, -2.55), Vector3(0.66, 0.16, 0.32), Color(0.035, 0.045, 0.055))
	_add_box(bus_visual, Vector3(0.58, 1.91, -2.55), Vector3(0.36, 0.035, 0.08), Color(0.18, 0.72, 0.48))
	# Extra cockpit instruments: three readable analogue-style dials and a centre console.
	for gauge_index in range(3):
		var gauge_x := 0.25 + float(gauge_index) * 0.33
		var gauge := MeshInstance3D.new()
		var gauge_mesh := CylinderMesh.new()
		gauge_mesh.top_radius = 0.105
		gauge_mesh.bottom_radius = 0.105
		gauge_mesh.height = 0.035
		gauge.mesh = gauge_mesh
		gauge.rotation.x = PI * 0.5
		gauge.position = Vector3(gauge_x, 1.99, -2.625)
		var gauge_material := StandardMaterial3D.new()
		gauge_material.albedo_color = Color(0.025, 0.035, 0.045)
		gauge_material.metallic = 0.25
		gauge.material_override = gauge_material
		bus_visual.add_child(gauge)
		_add_box(bus_visual, Vector3(gauge_x, 2.02, -2.65), Vector3(0.018, 0.075, 0.018), Color(0.95, 0.78, 0.32))
	_add_box(bus_visual, Vector3(-0.05, 1.82, -2.50), Vector3(0.42, 0.20, 0.30), Color(0.075, 0.09, 0.105))
	_add_box(bus_visual, Vector3(-0.05, 1.94, -2.51), Vector3(0.28, 0.025, 0.12), Color(0.16, 0.48, 0.58))
	var gear_lever := MeshInstance3D.new()
	var gear_mesh := CylinderMesh.new()
	gear_mesh.top_radius = 0.035
	gear_mesh.bottom_radius = 0.055
	gear_mesh.height = 0.34
	gear_lever.mesh = gear_mesh
	gear_lever.position = Vector3(0.95, 1.76, -1.82)
	gear_lever.rotation.z = deg_to_rad(-12.0)
	gear_lever.material_override = steering_material
	bus_visual.add_child(gear_lever)
	var gear_knob := MeshInstance3D.new()
	var knob_mesh := SphereMesh.new()
	knob_mesh.radius = 0.085
	knob_mesh.height = 0.13
	gear_knob.mesh = knob_mesh
	gear_knob.position = Vector3(0.91, 1.94, -1.82)
	gear_knob.material_override = steering_material
	bus_visual.add_child(gear_knob)
	_add_box(bus_visual, Vector3(0, 0.48, -3.53), Vector3(2.3, 0.55, 0.12), Color(0.92, 0.84, 0.63))
	_add_box(bus_visual, Vector3(0, 0.52, 3.53), Vector3(2.3, 0.5, 0.12), Color(0.15, 0.15, 0.16))
	# Exterior details to make the placeholder coach read more clearly as an Indian bus.
	_add_box(bus_visual, Vector3(0, 2.68, 0.0), Vector3(2.38, 0.12, 7.12), Color(0.88, 0.84, 0.72))
	_add_box(bus_visual, Vector3(0, 1.08, 0.0), Vector3(2.39, 0.16, 7.08), Color(0.96, 0.72, 0.08))
	# Replaceable livery stripes sit over the coach body and update from the skin selector.
	for side: float in [-1.0, 1.0]:
		bus_livery_parts.append(_add_box(bus_visual, Vector3(side * 1.205, 1.22, 0.0), Vector3(0.055, 0.48, 6.85), bus_livery_colors[bus_livery_index]))
	bus_livery_parts.append(_add_box(bus_visual, Vector3(0, 1.82, -3.57), Vector3(1.65, 0.12, 0.055), bus_livery_colors[bus_livery_index]))
	_apply_bus_livery()
	var front_windscreen := _add_box(bus_visual, Vector3(0, 2.35, -3.02), Vector3(2.02, 0.82, 0.07), Color(0.20, 0.43, 0.54, 0.32))
	var front_glass_material := StandardMaterial3D.new()
	front_glass_material.albedo_color = Color(0.20, 0.43, 0.54, 0.32)
	front_glass_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	front_glass_material.metallic = 0.22
	front_glass_material.roughness = 0.1
	front_windscreen.material_override = front_glass_material
	var rear_windscreen := _add_box(bus_visual, Vector3(0, 2.38, 3.02), Vector3(2.02, 0.72, 0.07), Color(0.20, 0.43, 0.54, 0.32))
	rear_windscreen.material_override = front_glass_material
	for wiper_x: float in [-0.48, 0.48]:
		var wiper_pivot := Node3D.new()
		wiper_pivot.position = Vector3(wiper_x, 1.98, -3.12)
		bus_visual.add_child(wiper_pivot)
		var blade := _add_box(wiper_pivot, Vector3(0.30 if wiper_x < 0.0 else -0.30, 0.0, 0.0), Vector3(0.66, 0.035, 0.045), Color(0.025, 0.03, 0.035))
		blade.material_override.roughness = 0.3
		wiper_nodes.append(wiper_pivot)
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.205, 1.65, 0.0), Vector3(0.045, 0.045, 6.6), Color(0.94, 0.88, 0.72))
	_add_box(bus_visual, Vector3(0, 2.76, 0), Vector3(0.72, 0.08, 1.1), Color(0.72, 0.12, 0.08))
	# Passenger entrance on the left side of this Indian right-hand-drive coach.
	passenger_door = Node3D.new()
	passenger_door.position = Vector3(-1.19, 0.92, -2.45)
	bus_visual.add_child(passenger_door)
	_add_box(passenger_door, Vector3(0, 0.78, 0.48), Vector3(0.07, 1.55, 0.92), Color(0.68, 0.10, 0.07))
	_add_box(passenger_door, Vector3(-0.045, 0.78, 0.48), Vector3(0.025, 0.72, 0.72), Color(0.07, 0.18, 0.23))
	_add_box(passenger_door, Vector3(-0.06, 0.12, 0.48), Vector3(0.035, 0.12, 0.88), Color(0.92, 0.72, 0.08))
	for side in [-1.0, 1.0]:
		for z in [-2.35, 2.35]:
			var wheel := MeshInstance3D.new()
			var wheel_mesh := CylinderMesh.new()
			wheel_mesh.top_radius = 0.55
			wheel_mesh.bottom_radius = 0.55
			wheel_mesh.height = 0.32
			wheel.mesh = wheel_mesh
			wheel.rotation.z = PI * 0.5
			wheel.position = Vector3(side * 1.18, 0.58, z)
			var wheel_mat := StandardMaterial3D.new()
			wheel_mat.albedo_color = Color(0.045, 0.045, 0.05)
			wheel_mat.roughness = 0.95
			wheel.material_override = wheel_mat
			bus_visual.add_child(wheel)
			bus_wheels.append(wheel)
			if z < 0.0:
				front_steer_wheels.append(wheel)

			# Metallic outer hub and six lug details rotate together with each wheel.
			var hub_root := Node3D.new()
			hub_root.position = Vector3(side * 1.375, 0.58, z)
			bus_visual.add_child(hub_root)
			bus_wheels.append(hub_root)
			if z < 0.0:
				front_steer_wheels.append(hub_root)
			var hub := MeshInstance3D.new()
			var hub_mesh := CylinderMesh.new()
			hub_mesh.top_radius = 0.235
			hub_mesh.bottom_radius = 0.235
			hub_mesh.height = 0.075
			hub.mesh = hub_mesh
			hub.rotation.z = PI * 0.5
			var hub_material := StandardMaterial3D.new()
			hub_material.albedo_color = Color(0.62, 0.65, 0.68)
			hub_material.metallic = 0.82
			hub_material.roughness = 0.28
			hub.material_override = hub_material
			hub_root.add_child(hub)
			for lug_index in range(6):
				var lug_angle := TAU * float(lug_index) / 6.0
				var lug := MeshInstance3D.new()
				var lug_mesh := SphereMesh.new()
				lug_mesh.radius = 0.035
				lug_mesh.height = 0.07
				lug.mesh = lug_mesh
				lug.position = Vector3(0.055, cos(lug_angle) * 0.15, sin(lug_angle) * 0.15)
				lug.material_override = hub_material
				hub_root.add_child(lug)

	# Stage 1 coach bodywork: layered lower side skirts and distinct luggage-bay panels.
	# The shallow panels break up the single-box silhouette while keeping the mesh count modest.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.19, 0.36, 0.0), Vector3(0.10, 0.38, 6.72), Color(0.70, 0.72, 0.73))
		for bay_z: float in [-2.45, -0.95, 0.65, 2.15]:
			var bay_panel := _add_box(bus_visual, Vector3(side * 1.247, 0.73, bay_z), Vector3(0.035, 0.43, 1.34), Color(0.16, 0.18, 0.20))
			var bay_material := StandardMaterial3D.new()
			bay_material.albedo_color = Color(0.16, 0.18, 0.20)
			bay_material.roughness = 0.58
			bay_panel.material_override = bay_material
			_add_box(bus_visual, Vector3(side * 1.27, 0.94, bay_z), Vector3(0.025, 0.025, 1.28), Color(0.86, 0.78, 0.58))
		# Continuous lower rub rail protects the coach side and visually separates the bays.
		_add_box(bus_visual, Vector3(side * 1.265, 0.48, 0.0), Vector3(0.035, 0.045, 6.82), Color(0.82, 0.84, 0.85))
	# Rear axle dual tyres: a coach should have paired tyres on each side for load-bearing stance.
	for side: float in [-1.0, 1.0]:
		var inner_rear_tyre := MeshInstance3D.new()
		var inner_tyre_mesh := CylinderMesh.new()
		inner_tyre_mesh.top_radius = 0.52
		inner_tyre_mesh.bottom_radius = 0.52
		inner_tyre_mesh.height = 0.27
		inner_rear_tyre.mesh = inner_tyre_mesh
		inner_rear_tyre.rotation.z = PI * 0.5
		inner_rear_tyre.position = Vector3(side * 0.88, 0.58, 2.35)
		var inner_tyre_material := StandardMaterial3D.new()
		inner_tyre_material.albedo_color = Color(0.035, 0.035, 0.04)
		inner_tyre_material.roughness = 0.98
		inner_rear_tyre.material_override = inner_tyre_material
		bus_visual.add_child(inner_rear_tyre)
		bus_wheels.append(inner_rear_tyre)
	# Subtle roof edge rails and front/rear corner caps give the body a finished coach profile.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.12, 2.79, 0.0), Vector3(0.055, 0.055, 6.92), Color(0.76, 0.78, 0.79))
		_add_box(bus_visual, Vector3(side * 1.12, 1.94, -3.48), Vector3(0.10, 1.25, 0.10), Color(0.82, 0.84, 0.85))
		_add_box(bus_visual, Vector3(side * 1.12, 1.94, 3.48), Vector3(0.10, 1.25, 0.10), Color(0.82, 0.84, 0.85))


	# Stage 1 undercarriage: twin chassis rails, crossmembers and visible axle/suspension hardware.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.72, 0.43, 0.0), Vector3(0.16, 0.22, 6.35), Color(0.075, 0.085, 0.095))
	for cross_z: float in [-2.45, -0.85, 0.85, 2.45]:
		_add_box(bus_visual, Vector3(0, 0.42, cross_z), Vector3(1.62, 0.16, 0.14), Color(0.12, 0.13, 0.14))
	for axle_z: float in [-2.35, 2.35]:
		var axle := MeshInstance3D.new()
		var axle_mesh := CylinderMesh.new()
		axle_mesh.top_radius = 0.105
		axle_mesh.bottom_radius = 0.105
		axle_mesh.height = 1.95
		axle.mesh = axle_mesh
		axle.rotation.z = PI * 0.5
		axle.position = Vector3(0, 0.56, axle_z)
		var axle_material := StandardMaterial3D.new()
		axle_material.albedo_color = Color(0.18, 0.19, 0.20)
		axle_material.metallic = 0.48
		axle_material.roughness = 0.72
		axle.material_override = axle_material
		bus_visual.add_child(axle)
		for side: float in [-1.0, 1.0]:
			var spring := MeshInstance3D.new()
			var spring_mesh := CylinderMesh.new()
			spring_mesh.top_radius = 0.16
			spring_mesh.bottom_radius = 0.16
			spring_mesh.height = 0.30
			spring.mesh = spring_mesh
			spring.position = Vector3(side * 0.72, 0.58, axle_z)
			var spring_material := StandardMaterial3D.new()
			spring_material.albedo_color = Color(0.20, 0.22, 0.23)
			spring_material.metallic = 0.35
			spring_material.roughness = 0.76
			spring.material_override = spring_material
			bus_visual.add_child(spring)
			var damper := MeshInstance3D.new()
			var damper_mesh := CylinderMesh.new()
			damper_mesh.top_radius = 0.055
			damper_mesh.bottom_radius = 0.055
			damper_mesh.height = 0.58
			damper.mesh = damper_mesh
			damper.position = Vector3(side * 0.93, 0.66, axle_z + (0.18 if axle_z < 0.0 else -0.18))
			damper.rotation.z = deg_to_rad(18.0) * side
			damper.material_override = axle_material
			bus_visual.add_child(damper)

	# Stage 2 interior pass: driver ergonomics, cockpit controls and passenger-cabin fittings.
	var driver_seat_base := _add_box(bus_visual, Vector3(0.58, 1.08, -1.08), Vector3(0.66, 0.20, 0.70), Color(0.075, 0.085, 0.095))
	driver_seat_base.material_override.roughness = 0.72
	_add_box(bus_visual, Vector3(0.58, 1.48, -0.78), Vector3(0.66, 0.76, 0.20), Color(0.12, 0.20, 0.28))
	_add_box(bus_visual, Vector3(0.58, 1.94, -0.79), Vector3(0.48, 0.22, 0.20), Color(0.075, 0.12, 0.17))
	for arm_side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(0.58 + arm_side * 0.37, 1.43, -1.02), Vector3(0.10, 0.09, 0.48), Color(0.10, 0.12, 0.14))
	# Three metal-faced foot pedals sit below the steering column.
	for pedal_index in range(3):
		var pedal_x := 0.18 + float(pedal_index) * 0.27
		var pedal := _add_box(bus_visual, Vector3(pedal_x, 0.79, -2.18), Vector3(0.16, 0.055, 0.22), Color(0.34, 0.37, 0.39))
		pedal.rotation.x = deg_to_rad(-18.0)
		_add_box(bus_visual, Vector3(pedal_x, 0.825, -2.18), Vector3(0.12, 0.018, 0.17), Color(0.12, 0.14, 0.15))
	# Steering wheel spokes and centre boss add depth to the right-hand-drive cockpit.
	_add_box(bus_visual, Vector3(0.58, 1.92, -2.30), Vector3(0.055, 0.055, 0.42), Color(0.42, 0.45, 0.47))
	_add_box(bus_visual, Vector3(0.58, 1.92, -2.30), Vector3(0.36, 0.055, 0.055), Color(0.42, 0.45, 0.47))
	var wheel_boss := MeshInstance3D.new()
	var wheel_boss_mesh := SphereMesh.new()
	wheel_boss_mesh.radius = 0.085
	wheel_boss_mesh.height = 0.12
	wheel_boss.mesh = wheel_boss_mesh
	wheel_boss.position = Vector3(0.58, 1.92, -2.30)
	wheel_boss.material_override = steering_material
	bus_visual.add_child(wheel_boss)
	# Console trim, air vents and a row of illuminated rocker switches.
	_add_box(bus_visual, Vector3(0.58, 1.73, -2.76), Vector3(1.28, 0.10, 0.08), Color(0.22, 0.25, 0.27))
	for vent_index in range(4):
		_add_box(bus_visual, Vector3(0.05 + float(vent_index) * 0.22, 1.83, -2.73), Vector3(0.15, 0.055, 0.025), Color(0.045, 0.055, 0.06))
	for switch_index in range(5):
		var switch_x := 0.10 + float(switch_index) * 0.19
		_add_box(bus_visual, Vector3(switch_x, 1.69, -2.72), Vector3(0.10, 0.045, 0.025), Color(0.12, 0.38, 0.28) if switch_index % 2 == 0 else Color(0.68, 0.42, 0.10))
	# Stainless vertical grab poles and short hanging grips along the passenger aisle.
	for pole_z: float in [-0.05, 1.35, 2.65]:
		var grab_pole := MeshInstance3D.new()
		var pole_mesh := CylinderMesh.new()
		pole_mesh.top_radius = 0.025
		pole_mesh.bottom_radius = 0.035
		pole_mesh.height = 1.12
		grab_pole.mesh = pole_mesh
		grab_pole.position = Vector3(-0.02, 1.88, pole_z)
		var pole_material := StandardMaterial3D.new()
		pole_material.albedo_color = Color(0.68, 0.70, 0.72)
		pole_material.metallic = 0.78
		pole_material.roughness = 0.24
		grab_pole.material_override = pole_material
		bus_visual.add_child(grab_pole)
		_add_box(bus_visual, Vector3(-0.02, 2.43, pole_z), Vector3(0.20, 0.035, 0.20), Color(0.78, 0.70, 0.48))
	# Warm cabin light strips and emergency-exit markers under the roof.
	for side: float in [-1.0, 1.0]:
		var cabin_light := _add_box(bus_visual, Vector3(side * 0.88, 2.57, 0.35), Vector3(0.055, 0.035, 4.85), Color(0.95, 0.82, 0.55))
		cabin_light.material_override.emission_enabled = true
		cabin_light.material_override.emission = Color(0.75, 0.58, 0.30)
	_add_box(bus_visual, Vector3(0, 2.57, 2.95), Vector3(0.52, 0.055, 0.12), Color(0.08, 0.42, 0.20))
	_add_box(bus_visual, Vector3(0, 2.57, -2.90), Vector3(0.52, 0.055, 0.12), Color(0.08, 0.42, 0.20))

	# Stage 2 exterior pass: framed glazing, rear engine ventilation and coach safety fittings.
	# Dark rubber seals outline the windscreen and rear glass without obscuring the view.
	for frame_x: float in [-1.04, 1.04]:
		_add_box(bus_visual, Vector3(frame_x, 2.35, -3.075), Vector3(0.045, 0.94, 0.055), Color(0.055, 0.065, 0.075))
		_add_box(bus_visual, Vector3(frame_x, 2.38, 3.075), Vector3(0.045, 0.82, 0.055), Color(0.055, 0.065, 0.075))
	_add_box(bus_visual, Vector3(0, 2.80, -3.075), Vector3(2.12, 0.045, 0.055), Color(0.055, 0.065, 0.075))
	_add_box(bus_visual, Vector3(0, 2.80, 3.075), Vector3(2.12, 0.045, 0.055), Color(0.055, 0.065, 0.075))
	# Rear engine service hatch and horizontal cooling louvers.
	_add_box(bus_visual, Vector3(0, 1.82, 3.615), Vector3(1.38, 0.92, 0.045), Color(0.12, 0.14, 0.15))
	for vent_index in range(8):
		var vent_y := 1.45 + float(vent_index) * 0.105
		_add_box(bus_visual, Vector3(0, vent_y, 3.65), Vector3(1.12, 0.035, 0.025), Color(0.48, 0.51, 0.52))
	# Rear service access catches and amber/red reflective corner markers.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.78, 1.83, 3.675), Vector3(0.07, 0.16, 0.025), Color(0.72, 0.74, 0.74))
		_add_box(bus_visual, Vector3(side * 1.13, 0.66, 3.66), Vector3(0.10, 0.28, 0.035), Color(0.92, 0.72, 0.12))
		var mudflap := _add_box(bus_visual, Vector3(side * 1.12, 0.30, 2.88), Vector3(0.045, 0.48, 0.48), Color(0.075, 0.08, 0.085))
		mudflap.material_override.roughness = 0.98
	# Roof-mounted cooling intake grilles and emergency roof hatch details.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 0.78, 3.105, 0.25), Vector3(0.28, 0.025, 1.32), Color(0.20, 0.22, 0.23))
		for grille_index in range(6):
			var grille_z := -0.28 + float(grille_index) * 0.21
			_add_box(bus_visual, Vector3(side * 0.78, 3.125, grille_z), Vector3(0.22, 0.018, 0.035), Color(0.58, 0.60, 0.60))
	_add_box(bus_visual, Vector3(0, 2.84, 1.78), Vector3(0.72, 0.045, 0.82), Color(0.58, 0.60, 0.60))
	_add_box(bus_visual, Vector3(0, 2.87, 1.78), Vector3(0.58, 0.025, 0.68), Color(0.18, 0.21, 0.22))
	# Front lower bumper corner guards and recovery points.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.04, 0.48, -3.70), Vector3(0.22, 0.26, 0.12), Color(0.22, 0.24, 0.25))
		_add_box(bus_visual, Vector3(side * 0.88, 0.34, -3.77), Vector3(0.12, 0.055, 0.08), Color(0.76, 0.78, 0.78))
	# High-visibility side safety strips continue along the passenger body.
	for side: float in [-1.0, 1.0]:
		_add_box(bus_visual, Vector3(side * 1.255, 1.00, 0.0), Vector3(0.025, 0.055, 6.45), Color(0.92, 0.82, 0.48))

	_add_bus_exterior_details()
	headlight_left = _make_headlight(Vector3(-0.72, 1.65, -3.4))
	headlight_right = _make_headlight(Vector3(0.72, 1.65, -3.4))
	var brake_emission := StandardMaterial3D.new()
	brake_emission.albedo_color = Color(0.95, 0.02, 0.01)
	brake_emission.emission_enabled = true
	brake_emission.emission = Color(1.0, 0.015, 0.005)
	brake_emission.emission_energy_multiplier = 1.6
	var indicator_emission := StandardMaterial3D.new()
	indicator_emission.albedo_color = Color(1.0, 0.55, 0.02)
	indicator_emission.emission_enabled = true
	indicator_emission.emission = Color(1.0, 0.34, 0.01)
	indicator_emission.emission_energy_multiplier = 1.2
	for x: float in [-0.82, 0.82]:
		var brake_lamp := _add_box(bus_visual, Vector3(x, 1.12, 3.57), Vector3(0.28, 0.22, 0.06), Color(0.95, 0.02, 0.01))
		brake_lamp.material_override = brake_emission
		brake_lamp.visible = false
		brake_lamps.append(brake_lamp)
		var indicator := _add_box(bus_visual, Vector3(x, 1.58, 3.58), Vector3(0.22, 0.16, 0.06), Color(1.0, 0.55, 0.02))
		indicator.material_override = indicator_emission
		indicator_lamps.append(indicator)
	var front_left_indicator := _add_box(bus_visual, Vector3(-1.02, 1.48, -3.58), Vector3(0.18, 0.16, 0.06), Color(1.0, 0.55, 0.02))
	var front_right_indicator := _add_box(bus_visual, Vector3(1.02, 1.48, -3.58), Vector3(0.18, 0.16, 0.06), Color(1.0, 0.55, 0.02))
	front_left_indicator.material_override = indicator_emission
	front_right_indicator.material_override = indicator_emission
	indicator_lamps.append(front_left_indicator)
	indicator_lamps.append(front_right_indicator)
	for lamp in indicator_lamps:
		lamp.visible = false


func _make_headlight(local_position: Vector3) -> SpotLight3D:
	var light := SpotLight3D.new()
	light.position = local_position
	light.rotation.x = deg_to_rad(-5.0)
	light.spot_range = 34.0
	light.spot_angle = 34.0
	light.light_energy = 2.0
	light.visible = false
	bus_visual.add_child(light)
	return light


func _create_traffic() -> void:
	# Mixed Indian highway traffic: hatchbacks, utility vans, a goods lorry and a coach.
	var body_colors := [Color(0.12, 0.35, 0.72), Color(0.78, 0.68, 0.12), Color(0.16, 0.48, 0.28), Color(0.62, 0.18, 0.12), Color(0.78, 0.78, 0.74), Color(0.16, 0.17, 0.19), Color(0.78, 0.78, 0.72), Color(0.12, 0.36, 0.62)]
	var vehicle_types := ["CAR", "VAN", "CAR", "TRUCK", "CAR", "BUS", "VAN", "CAR"]
	for i in range(vehicle_types.size()):
		var vehicle_wheels: Array[MeshInstance3D] = []
		var vehicle_brake_lamps: Array[MeshInstance3D] = []
		var vehicle := Node3D.new()
		vehicle.name = "Traffic_%s_%02d" % [vehicle_types[i], i]
		var direction := -1.0 if i % 2 == 0 else 1.0
		vehicle.position = Vector3(-3.15 if direction < 0.0 else 3.15, 0.0, -70.0 - float(i) * 105.0)
		if direction > 0.0:
			vehicle.rotation.y = PI
		add_child(vehicle)
		var body_length := 4.1
		var body_height := 1.35
		var body_width := 1.82
		if vehicle_types[i] == "VAN":
			body_length = 5.5
			body_height = 1.85
			body_width = 1.95
		elif vehicle_types[i] == "TRUCK":
			body_length = 7.2
			body_height = 2.25
			body_width = 2.05
		elif vehicle_types[i] == "BUS":
			body_length = 9.0
			body_height = 2.85
			body_width = 2.18
		_add_box(vehicle, Vector3(0, 0.78, 0), Vector3(body_width, body_height, body_length), body_colors[i])
		var cabin_z := -body_length * 0.20
		var cabin_height := 0.72 if vehicle_types[i] == "CAR" else body_height * 0.55
		_add_box(vehicle, Vector3(0, 1.15 + cabin_height * 0.5, cabin_z), Vector3(body_width * 0.86, cabin_height, body_length * 0.48), Color(0.12, 0.20, 0.25))
		var glass_material := StandardMaterial3D.new()
		glass_material.albedo_color = Color(0.15, 0.32, 0.40, 0.88)
		glass_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		glass_material.roughness = 0.18
		for end_z: float in [-body_length * 0.5 - 0.012, body_length * 0.5 + 0.012]:
			var glass := _add_box(vehicle, Vector3(0, 1.48, end_z), Vector3(body_width * 0.78, 0.48, 0.045), Color(0.15, 0.32, 0.40))
			glass.material_override = glass_material
		_add_box(vehicle, Vector3(0, 0.28, -body_length * 0.5 - 0.06), Vector3(body_width * 0.94, 0.16, 0.12), Color(0.42, 0.44, 0.45))
		_add_box(vehicle, Vector3(0, 0.28, body_length * 0.5 + 0.06), Vector3(body_width * 0.94, 0.16, 0.12), Color(0.42, 0.44, 0.45))
		for side: float in [-1.0, 1.0]:
			_add_box(vehicle, Vector3(side * body_width * 0.34, 0.88, -body_length * 0.5 - 0.075), Vector3(0.28, 0.18, 0.055), Color(1.0, 0.91, 0.66))
			var tail_lamp := _add_box(vehicle, Vector3(side * body_width * 0.34, 0.88, body_length * 0.5 + 0.075), Vector3(0.28, 0.18, 0.055), Color(0.82, 0.035, 0.025))
			var tail_material := StandardMaterial3D.new()
			tail_material.albedo_color = Color(0.82, 0.035, 0.025)
			tail_material.emission_enabled = true
			tail_material.emission = Color(0.8, 0.015, 0.008)
			tail_material.emission_energy_multiplier = 0.35
			tail_lamp.material_override = tail_material
			vehicle_brake_lamps.append(tail_lamp)
			for wheel_z: float in [-body_length * 0.32, body_length * 0.32]:
				var wheel := MeshInstance3D.new()
				var wheel_mesh := CylinderMesh.new()
				wheel_mesh.top_radius = 0.31 if vehicle_types[i] != "CAR" else 0.27
				wheel_mesh.bottom_radius = wheel_mesh.top_radius
				wheel_mesh.height = 0.18
				wheel.mesh = wheel_mesh
				wheel.rotation.z = PI * 0.5
				wheel.position = Vector3(side * (body_width * 0.5 + 0.015), 0.35, wheel_z)
				vehicle.add_child(wheel)
				vehicle_wheels.append(wheel)
		if vehicle_types[i] == "TRUCK":
			_add_box(vehicle, Vector3(0, 2.25, 1.35), Vector3(2.08, 1.75, 3.2), Color(0.48, 0.42, 0.31))
			_add_box(vehicle, Vector3(0, 3.15, 1.35), Vector3(2.12, 0.12, 3.25), Color(0.34, 0.31, 0.26))
		elif vehicle_types[i] == "BUS":
			for window_index in range(5):
				var window_z := -2.9 + float(window_index) * 1.35
				for side: float in [-1.0, 1.0]:
					var side_window := _add_box(vehicle, Vector3(side * 1.105, 2.05, window_z), Vector3(0.035, 0.82, 1.05), Color(0.13, 0.30, 0.38))
					var window_material := StandardMaterial3D.new()
					window_material.albedo_color = Color(0.13, 0.30, 0.38, 0.86)
					window_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
					side_window.material_override = window_material
			_add_box(vehicle, Vector3(0, 3.30, 0), Vector3(1.45, 0.12, 1.0), Color(0.24, 0.25, 0.26))
		vehicle.set_meta("traffic_length", body_length)
		vehicle.set_meta("traffic_width", body_width)
		traffic_vehicles.append(vehicle)
		traffic_wheel_groups.append(vehicle_wheels)
		traffic_brake_lamp_groups.append(vehicle_brake_lamps)
		traffic_speeds.append(9.0 + float(i % 4) * 1.7)
		traffic_speed_factors.append(1.0)
		traffic_directions.append(direction)


func _update_traffic(delta: float) -> void:
	for i in range(traffic_vehicles.size()):
		var vehicle := traffic_vehicles[i]
		var speed_factor := 1.0
		# Same-lane following: ease off when a slower vehicle is directly ahead.
		for j in range(traffic_vehicles.size()):
			if i == j or traffic_directions[i] != traffic_directions[j]:
				continue
			var gap := (vehicle.position.z - traffic_vehicles[j].position.z) * traffic_directions[i]
			if gap > 0.0 and gap < 17.0:
				speed_factor = minf(speed_factor, clampf((gap - 4.5) / 12.5, 0.18, 1.0))
		# Ease braking more firmly than acceleration to avoid robotic speed changes.
		var response_rate := 2.4 if speed_factor < traffic_speed_factors[i] else 0.85
		traffic_speed_factors[i] = move_toward(traffic_speed_factors[i], speed_factor, response_rate * delta)
		speed_factor = traffic_speed_factors[i]
		vehicle.position.z += traffic_directions[i] * traffic_speeds[i] * speed_factor * delta
		for lamp in traffic_brake_lamp_groups[i]:
			if is_instance_valid(lamp) and lamp.material_override is StandardMaterial3D:
				var lamp_material := lamp.material_override as StandardMaterial3D
				lamp_material.emission_energy_multiplier = 1.35 if speed_factor < 0.78 else 0.35
		for wheel in traffic_wheel_groups[i]:
			if is_instance_valid(wheel):
				wheel.rotate_object_local(Vector3.UP, traffic_directions[i] * traffic_speeds[i] * speed_factor * delta / 0.31)
		if traffic_directions[i] < 0.0 and vehicle.position.z < bus.position.z - 55.0:
			vehicle.position.z = bus.position.z - 310.0 - float(i) * 24.0
		elif traffic_directions[i] > 0.0 and vehicle.position.z > bus.position.z + 55.0:
			vehicle.position.z = bus.position.z - 350.0 - float(i) * 27.0


func _toggle_headlights() -> void:
	headlights_on = not headlights_on
	if headlight_left:
		headlight_left.visible = headlights_on
	if headlight_right:
		headlight_right.visible = headlights_on


func _create_camera() -> void:
	# Start in the elevated rear chase view used by the driving reference.
	camera_mode = 1
	orbit_yaw = PI
	camera = Camera3D.new()
	camera.fov = 72.0
	camera.near = 0.08
	camera.far = 1800.0
	add_child(camera)
	camera.make_current()
	camera.global_position = bus.global_position + Vector3(0, 3.8, 8.6)
	camera.look_at(bus.global_position + Vector3(0, 1.55, -8.0), Vector3.UP)


func _update_camera(delta: float) -> void:
	var offset := Vector3(sin(orbit_yaw) * 10.5, 3.0 + orbit_pitch * 4.0, cos(orbit_yaw) * 10.5)
	var look_offset := Vector3(0, 1.55, -5.0)
	var follow_speed := 5.0
	var camera_up := Vector3.UP
	match camera_mode:
		1:
			# Elevated rear chase: ease farther back as speed rises and look down the road.
			var speed_ratio := clampf(absf(speed) / MAX_SPEED, 0.0, 1.0)
			offset = Vector3(0, 3.8 + speed_ratio * 0.45, 8.6 + speed_ratio * 1.8)
			look_offset = Vector3(0, 1.45, -10.0 - speed_ratio * 2.0)
			follow_speed = 4.2
		2:
			# Right-hand-drive driver's eye, just behind the dashboard.
			offset = Vector3(0.58, 2.12, -1.78)
			look_offset = Vector3(0.58, 2.05, -28.0)
			follow_speed = 16.0
		3:
			# Front camera faces the bus, looking back towards its grille.
			offset = Vector3(0, 3.0, -11.5)
			look_offset = Vector3(0, 1.45, 1.0)
		4:
			# Overhead map-like view. A horizontal up vector avoids camera roll.
			offset = Vector3(0, 25.0, 0.05)
			look_offset = Vector3(0, 0.0, -0.1)
			camera_up = Vector3(0, 0, -1)
			follow_speed = 9.0
	var target := bus.global_position + bus.global_transform.basis * offset
	var look_target := bus.global_position + bus.global_transform.basis * look_offset
	var road_vibration := sin(Time.get_ticks_msec() * 0.035) * clampf(absf(speed) / MAX_SPEED, 0.0, 1.0) * 0.035
	target.y += road_vibration
	# Keep the camera on the near side of solid collision geometry instead of allowing it to pass through walls or vehicles.
	var camera_ray := PhysicsRayQueryParameters3D.create(look_target, target)
	camera_ray.exclude = [bus.get_rid()]
	camera_ray.collide_with_areas = false
	var camera_hit := get_world_3d().direct_space_state.intersect_ray(camera_ray)
	if not camera_hit.is_empty():
		# Move the camera back toward the bus along its boom. Using the hit normal
		# can push the camera underneath overhead canopies and into the obstruction.
		var boom_direction := (target - look_target).normalized()
		target = camera_hit.position - boom_direction * 0.45
		# Never smooth through the wall/roof we just detected.
		camera.global_position = target
	else:
		camera.global_position = camera.global_position.lerp(target, 1.0 - exp(-follow_speed * delta))
	camera.look_at(look_target, camera_up)
	if camera_label:
		var names := ["360 ORBIT", "REAR CHASE", "DRIVER VIEW", "FRONT VIEW", "TOP VIEW"]
		camera_label.text = names[camera_mode]


func _cycle_camera() -> void:
	camera_mode = (camera_mode + 1) % 5
	if camera_mode != 0:
		orbit_yaw = 0.0
		orbit_pitch = 0.34


func _create_mobile_ui() -> void:
	var layer := CanvasLayer.new()
	layer.process_mode = Node.PROCESS_MODE_ALWAYS
	add_child(layer)
	var screen := get_viewport().get_visible_rect().size

	# Route card and compact navigation schematic, inspired by a real coach dashboard.
	var route_card := Panel.new()
	route_card.position = Vector2(24, 20)
	route_card.size = Vector2(244, 104)
	route_card.add_theme_stylebox_override("panel", _button_style(Color(0.015, 0.025, 0.035, 0.78)))
	layer.add_child(route_card)
	var route_heading := Label.new()
	route_heading.text = "◆  APSRTC  •  LIVE ROUTE"
	route_heading.position = Vector2(16, 10)
	route_heading.size = Vector2(212, 24)
	route_heading.add_theme_font_size_override("font_size", 14)
	route_heading.add_theme_color_override("font_color", Color(1.0, 0.86, 0.35))
	route_card.add_child(route_heading)
	var route_map := Label.new()
	route_map.text = "VJA  →  NUZ  →  GNT  →  TEN"
	route_map.position = Vector2(12, 34)
	route_map.size = Vector2(214, 24)
	route_map.add_theme_font_size_override("font_size", 13)
	route_map.add_theme_color_override("font_color", Color(0.9, 0.93, 0.94))
	route_card.add_child(route_map)
	route_progress_bar = ProgressBar.new()
	route_progress_bar.position = Vector2(12, 62)
	route_progress_bar.size = Vector2(220, 9)
	route_progress_bar.min_value = 0.0
	route_progress_bar.max_value = 100.0
	route_progress_bar.value = 0.0
	route_progress_bar.show_percentage = false
	route_progress_bar.add_theme_stylebox_override("background", _button_style(Color(0.16, 0.20, 0.22, 0.95)))
	route_progress_bar.add_theme_stylebox_override("fill", _button_style(Color(0.96, 0.70, 0.20, 1.0)))
	route_card.add_child(route_progress_bar)
	clock_label = Label.new()
	clock_label.text = "●  LOCAL TIME  --:--"
	clock_label.position = Vector2(12, 80)
	clock_label.size = Vector2(220, 18)
	clock_label.add_theme_font_size_override("font_size", 11)
	clock_label.add_theme_color_override("font_color", Color(0.86, 0.9, 0.94))
	route_card.add_child(clock_label)

	# Compact two-row vehicle function panel keeps the road view clear.
	var controls_panel := Panel.new()
	controls_panel.position = Vector2(screen.x - 416.0, 18)
	controls_panel.size = Vector2(394, 94)
	controls_panel.add_theme_stylebox_override("panel", _button_style(Color(0.015, 0.025, 0.035, 0.68)))
	layer.add_child(controls_panel)
	var top_controls := [
		["CAM", Callable(self, "_cycle_camera")],
		["HORN", Callable(self, "_honk")],
		["WIPER", Callable(self, "_toggle_wipers")],
		["LIGHT", Callable(self, "_toggle_headlights")],
		["HAZ", Callable(self, "_toggle_hazards")]
	]
	for i in range(top_controls.size()):
		var item: Array = top_controls[i]
		var button := _make_control_button(layer, str(item[0]), Vector2(screen.x - 408.0 + float(i) * 78.0, 26), 70, 32)
		button.pressed.connect(item[1])
	var second_controls := [
		["DOOR", Callable(self, "_toggle_passenger_door")],
		["WEATHER", Callable(self, "_cycle_weather")],
		["SAVE", Callable(self, "_save_progress")],
		["FUEL", Callable(self, "_refuel_bus")],
		["PAUSE", Callable(self, "_toggle_pause")]
	]
	for i in range(second_controls.size()):
		var item: Array = second_controls[i]
		var button := _make_control_button(layer, str(item[0]), Vector2(screen.x - 408.0 + float(i) * 78.0, 66), 70, 32)
		button.pressed.connect(item[1])
		if str(item[0]) == "PAUSE":
			button.process_mode = Node.PROCESS_MODE_ALWAYS

	camera_label = Label.new()
	camera_label.text = "REAR CHASE"
	camera_label.position = Vector2(screen.x - 416.0, 116)
	camera_label.size = Vector2(390, 22)
	camera_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	camera_label.add_theme_font_size_override("font_size", 13)
	camera_label.add_theme_color_override("font_color", Color(1.0, 0.86, 0.42))
	layer.add_child(camera_label)

	# Large steering-wheel graphic with independent left/right touch zones.
	var wheel_center := Vector2(150.0, screen.y - 132.0)
	var wheel_visual := Panel.new()
	wheel_visual.position = wheel_center - Vector2(112, 112)
	wheel_visual.size = Vector2(224, 224)
	var wheel_style := StyleBoxFlat.new()
	wheel_style.bg_color = Color(0.015, 0.025, 0.035, 0.22)
	wheel_style.border_color = Color(0.88, 0.92, 0.94, 0.85)
	wheel_style.set_border_width_all(3)
	wheel_style.set_corner_radius_all(112)
	wheel_visual.add_theme_stylebox_override("panel", wheel_style)
	wheel_visual.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(wheel_visual)
	var wheel_mark := Label.new()
	wheel_mark.text = "╲   ◉   ╱\n  ╲___╱"
	wheel_mark.position = wheel_center - Vector2(86, 54)
	wheel_mark.size = Vector2(172, 108)
	wheel_mark.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	wheel_mark.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	wheel_mark.add_theme_font_size_override("font_size", 31)
	wheel_mark.add_theme_color_override("font_color", Color(0.94, 0.96, 0.97))
	wheel_mark.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(wheel_mark)
	_make_touch_control(layer, "◀", "steer_left", wheel_center + Vector2(-62, 0), 48.0)
	_make_touch_control(layer, "▶", "steer_right", wheel_center + Vector2(62, 0), 48.0)

	# Multi-zone coach instrument panel: speed, tachometer, gear, fuel and trip readouts.
	var cluster := Panel.new()
	var cluster_scale := minf(1.0, screen.x / 900.0)
	cluster.scale = Vector2(cluster_scale, cluster_scale)
	cluster.position = Vector2((screen.x - 620.0 * cluster_scale) * 0.5, screen.y - 158.0 * cluster_scale)
	cluster.size = Vector2(620, 140)
	cluster.add_theme_stylebox_override("panel", _button_style(Color(0.006, 0.012, 0.018, 0.94)))
	layer.add_child(cluster)
	var cluster_header := Label.new()
	cluster_header.text = "APSRTC  •  COACH INSTRUMENTATION"
	cluster_header.position = Vector2(14, 4)
	cluster_header.size = Vector2(590, 18)
	cluster_header.add_theme_font_size_override("font_size", 10)
	cluster_header.add_theme_color_override("font_color", Color(0.52, 0.72, 0.78))
	cluster.add_child(cluster_header)
	speed_label = Label.new()
	speed_label.position = Vector2(12, 22)
	speed_label.size = Vector2(170, 58)
	speed_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	speed_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	speed_label.add_theme_font_size_override("font_size", 39)
	speed_label.add_theme_color_override("font_color", Color(0.92, 0.98, 1.0))
	cluster.add_child(speed_label)
	var speed_caption := Label.new()
	speed_caption.text = "VEHICLE SPEED  •  km/h"
	speed_caption.position = Vector2(12, 78)
	speed_caption.size = Vector2(170, 16)
	speed_caption.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	speed_caption.add_theme_font_size_override("font_size", 10)
	speed_caption.add_theme_color_override("font_color", Color(0.58, 0.70, 0.76))
	cluster.add_child(speed_caption)
	var divider_a := ColorRect.new()
	divider_a.position = Vector2(190, 25)
	divider_a.size = Vector2(1, 88)
	divider_a.color = Color(0.30, 0.43, 0.48, 0.75)
	cluster.add_child(divider_a)
	gear_label = Label.new()
	gear_label.position = Vector2(204, 25)
	gear_label.size = Vector2(64, 55)
	gear_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	gear_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	gear_label.add_theme_font_size_override("font_size", 38)
	gear_label.add_theme_color_override("font_color", Color(1.0, 0.78, 0.24))
	cluster.add_child(gear_label)
	var gear_caption := Label.new()
	gear_caption.text = "GEAR"
	gear_caption.position = Vector2(204, 79)
	gear_caption.size = Vector2(64, 16)
	gear_caption.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	gear_caption.add_theme_font_size_override("font_size", 10)
	gear_caption.add_theme_color_override("font_color", Color(0.58, 0.70, 0.76))
	cluster.add_child(gear_caption)
	var divider_b := ColorRect.new()
	divider_b.position = Vector2(278, 25)
	divider_b.size = Vector2(1, 88)
	divider_b.color = Color(0.30, 0.43, 0.48, 0.75)
	cluster.add_child(divider_b)
	var rpm_caption := Label.new()
	rpm_caption.text = "ENGINE RPM"
	rpm_caption.position = Vector2(292, 25)
	rpm_caption.size = Vector2(145, 17)
	rpm_caption.add_theme_font_size_override("font_size", 10)
	rpm_caption.add_theme_color_override("font_color", Color(0.58, 0.70, 0.76))
	cluster.add_child(rpm_caption)
	rpm_bar = ProgressBar.new()
	rpm_bar.position = Vector2(292, 46)
	rpm_bar.size = Vector2(145, 13)
	rpm_bar.min_value = 0
	rpm_bar.max_value = 4000
	rpm_bar.show_percentage = false
	rpm_bar.add_theme_stylebox_override("background", _button_style(Color(0.10, 0.16, 0.19, 1.0)))
	rpm_bar.add_theme_stylebox_override("fill", _button_style(Color(0.20, 0.82, 0.52, 1.0)))
	cluster.add_child(rpm_bar)
	engine_label = Label.new()
	engine_label.position = Vector2(292, 64)
	engine_label.size = Vector2(145, 22)
	engine_label.add_theme_font_size_override("font_size", 15)
	engine_label.add_theme_color_override("font_color", Color(0.40, 1.0, 0.62))
	cluster.add_child(engine_label)
	var fuel_caption := Label.new()
	fuel_caption.text = "DIESEL"
	fuel_caption.position = Vector2(452, 25)
	fuel_caption.size = Vector2(145, 17)
	fuel_caption.add_theme_font_size_override("font_size", 10)
	fuel_caption.add_theme_color_override("font_color", Color(0.58, 0.70, 0.76))
	cluster.add_child(fuel_caption)
	fuel_bar = ProgressBar.new()
	fuel_bar.position = Vector2(452, 46)
	fuel_bar.size = Vector2(145, 13)
	fuel_bar.min_value = 0
	fuel_bar.max_value = 100
	fuel_bar.show_percentage = false
	fuel_bar.add_theme_stylebox_override("background", _button_style(Color(0.10, 0.16, 0.19, 1.0)))
	fuel_bar.add_theme_stylebox_override("fill", _button_style(Color(0.95, 0.66, 0.18, 1.0)))
	cluster.add_child(fuel_bar)
	distance_label = Label.new()
	distance_label.position = Vector2(452, 65)
	distance_label.size = Vector2(145, 18)
	distance_label.add_theme_font_size_override("font_size", 11)
	distance_label.add_theme_color_override("font_color", Color(0.86, 0.9, 0.92))
	cluster.add_child(distance_label)
	route_label = Label.new()
	route_label.position = Vector2(14, 103)
	route_label.size = Vector2(590, 17)
	route_label.add_theme_font_size_override("font_size", 10)
	route_label.add_theme_color_override("font_color", Color(1.0, 0.83, 0.38))
	cluster.add_child(route_label)

	# Twin analogue dials based on the supplied gameplay reference: speed and engine RPM.
	speed_gauge = InstrumentGauge.new()
	speed_gauge.set("title", "SPEED")
	speed_gauge.set("unit", "km/h")
	speed_gauge.set("maximum", 120.0)
	speed_gauge.set("accent", Color(0.25, 0.88, 0.72, 1.0))
	speed_gauge.position = Vector2(8, 7)
	speed_gauge.size = Vector2(126, 126)
	cluster.add_child(speed_gauge)
	tachometer_gauge = InstrumentGauge.new()
	tachometer_gauge.set("title", "ENGINE RPM")
	tachometer_gauge.set("unit", "rpm")
	tachometer_gauge.set("maximum", 4000.0)
	tachometer_gauge.set("accent", Color(1.0, 0.68, 0.22, 1.0))
	tachometer_gauge.position = Vector2(140, 7)
	tachometer_gauge.size = Vector2(126, 126)
	cluster.add_child(tachometer_gauge)
	# Keep the existing data labels and controls alive while the analogue dials
	# become the primary speed/RPM readouts.
	speed_label.visible = false
	rpm_caption.visible = false
	rpm_bar.visible = false
	gear_label.position = Vector2(286, 25)
	gear_label.size = Vector2(66, 55)
	gear_caption.position = Vector2(286, 79)
	engine_label.position = Vector2(354, 64)
	engine_label.size = Vector2(88, 22)
	engine_label.add_theme_font_size_override("font_size", 12)

	# Right-side gear selector and large accelerator/brake touch pads.
	var gear_panel := Panel.new()
	gear_panel.position = Vector2(screen.x - 230.0, screen.y - 210.0)
	gear_panel.size = Vector2(72, 160)
	gear_panel.add_theme_stylebox_override("panel", _button_style(Color(0.01, 0.02, 0.03, 0.78)))
	layer.add_child(gear_panel)
	var drive_button := _make_control_button(layer, "D", Vector2(screen.x - 222.0, screen.y - 198.0), 56, 54)
	drive_button.pressed.connect(func(): reverse_pressed = false)
	var reverse_button := _make_control_button(layer, "R", Vector2(screen.x - 222.0, screen.y - 136.0), 56, 54)
	reverse_button.button_down.connect(func(): reverse_pressed = true)
	reverse_button.button_up.connect(func(): reverse_pressed = false)
	_make_touch_control(layer, "BRAKE", "brake", Vector2(screen.x - 126.0, screen.y - 90.0), 48.0)
	_make_touch_control(layer, "ACCEL", "accelerate", Vector2(screen.x - 54.0, screen.y - 90.0), 48.0)

	weather_label = Label.new()
	weather_label.text = "CLEAR"
	weather_label.position = Vector2(screen.x - 410.0, 142)
	weather_label.size = Vector2(180, 22)
	weather_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	weather_label.add_theme_font_size_override("font_size", 12)
	weather_label.add_theme_color_override("font_color", Color(0.75, 0.9, 1.0))
	layer.add_child(weather_label)
	refuel_status_label = Label.new()
	refuel_status_label.position = Vector2(screen.x - 410.0, 164)
	refuel_status_label.size = Vector2(180, 26)
	refuel_status_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	refuel_status_label.add_theme_font_size_override("font_size", 11)
	refuel_status_label.add_theme_color_override("font_color", Color(1.0, 0.84, 0.52))
	layer.add_child(refuel_status_label)
	horn_label = Label.new()
	horn_label.position = Vector2(screen.x * 0.5 - 180.0, 118)
	horn_label.size = Vector2(360, 28)
	horn_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	horn_label.add_theme_font_size_override("font_size", 17)
	horn_label.add_theme_color_override("font_color", Color(1.0, 0.35, 0.18))
	layer.add_child(horn_label)
	save_label = Label.new()
	save_label.text = "ROUTE 1  •  SERVICE READY"
	save_label.position = Vector2(24, 116)
	save_label.size = Vector2(240, 22)
	save_label.add_theme_font_size_override("font_size", 12)
	save_label.add_theme_color_override("font_color", Color(0.94, 0.9, 0.72))
	layer.add_child(save_label)

	# Expose the saved coach paint selector as an in-game touch control.
	var livery_button := _make_control_button(layer, "BUS SKIN", Vector2(24, 146), 112, 34)
	livery_button.pressed.connect(_cycle_bus_livery)

	_create_menu_overlay(layer, screen)
	passenger_dialogue_label = Label.new()
	var dialogue_width := maxf(180.0, minf(500.0, screen.x - 32.0))
	passenger_dialogue_label.position = Vector2((screen.x - dialogue_width) * 0.5, 188.0)
	passenger_dialogue_label.size = Vector2(dialogue_width, 60.0)
	passenger_dialogue_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	passenger_dialogue_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	passenger_dialogue_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	passenger_dialogue_label.add_theme_font_size_override("font_size", 16)
	passenger_dialogue_label.add_theme_color_override("font_color", Color(1.0, 0.94, 0.76))
	passenger_dialogue_label.add_theme_color_override("font_shadow_color", Color(0.02, 0.03, 0.04, 0.95))
	passenger_dialogue_label.add_theme_constant_override("shadow_offset_x", 2)
	passenger_dialogue_label.add_theme_constant_override("shadow_offset_y", 2)
	layer.add_child(passenger_dialogue_label)
	_update_hud()


func _toggle_hazards() -> void:
	var was_active := indicator_left_on and indicator_right_on
	indicator_left_on = not was_active
	indicator_right_on = not was_active


func _make_control_button(layer: CanvasLayer, caption: String, position: Vector2, width: float, height: float) -> Button:
	var button := _make_button(caption, width, height)
	button.position = position
	button.custom_minimum_size = Vector2(width, height)
	button.size = Vector2(width, height)
	button.add_theme_font_size_override("font_size", 13)
	layer.add_child(button)
	return button


func _create_menu_overlay(layer: CanvasLayer, screen: Vector2) -> void:
	menu_overlay = Panel.new()
	menu_overlay.position = Vector2.ZERO
	menu_overlay.size = screen
	menu_overlay.z_index = 20
	var clear_style := StyleBoxFlat.new()
	clear_style.bg_color = Color(0.015, 0.025, 0.04, 0.10)
	menu_overlay.add_theme_stylebox_override("panel", clear_style)
	layer.add_child(menu_overlay)

	var top_bar := Panel.new()
	top_bar.position = Vector2.ZERO
	top_bar.size = Vector2(screen.x, 58)
	top_bar.add_theme_stylebox_override("panel", _button_style(Color(0.01, 0.015, 0.02, 0.72)))
	menu_overlay.add_child(top_bar)
	var top_title := Label.new()
	top_title.text = "MAIN MENU"
	top_title.position = Vector2(38, 10)
	top_title.size = Vector2(260, 40)
	top_title.add_theme_font_size_override("font_size", 27)
	top_title.add_theme_color_override("font_color", Color.WHITE)
	top_bar.add_child(top_title)

	menu_title = Label.new()
	menu_title.text = "ANDHRA PRADESH\nBUS SIMULATOR"
	menu_title.position = Vector2(48, 92)
	menu_title.size = Vector2(minf(520.0, screen.x * 0.62), 118)
	menu_title.add_theme_font_size_override("font_size", int(clampf(screen.x * 0.045, 22.0, 35.0)))
	menu_title.add_theme_color_override("font_color", Color(1.0, 0.78, 0.12))
	menu_overlay.add_child(menu_title)
	menu_message = Label.new()
	menu_message.text = "COACH SERVICE  •  VIJAYAWADA – NUZVID"
	menu_message.position = Vector2(52, 208)
	menu_message.size = Vector2(minf(490.0, screen.x - 76.0), 34)
	menu_message.add_theme_font_size_override("font_size", int(clampf(screen.x * 0.022, 12.0, 17.0)))
	menu_message.add_theme_color_override("font_color", Color(0.92, 0.95, 0.98))
	menu_overlay.add_child(menu_message)

	var start_width := 250.0 if screen.x >= 760.0 else minf(210.0, screen.x - 64.0)
	var start_height := 76.0 if screen.x >= 760.0 else 64.0
	start_button = _make_button("DRIVE  ▶", start_width, start_height)
	start_button.position = Vector2(screen.x - start_width - 42.0 if screen.x >= 760.0 else (screen.x - start_width) * 0.5, screen.y - start_height - 36.0)
	start_button.add_theme_font_size_override("font_size", int(clampf(screen.x * 0.036, 20.0, 28.0)))
	start_button.add_theme_color_override("font_color", Color.WHITE)
	menu_overlay.add_child(start_button)
	start_button.pressed.connect(_start_or_resume_game)

	var menu_help := Label.new()
	menu_help.text = "YOUR ROUTE. YOUR COACH. YOUR ANDHRA."
	menu_help.position = Vector2(48, screen.y - 58.0)
	menu_help.size = Vector2(520, 30)
	menu_help.add_theme_font_size_override("font_size", 15)
	menu_help.add_theme_color_override("font_color", Color(0.9, 0.92, 0.94))
	menu_overlay.add_child(menu_help)
	menu_overlay.visible = true


func _start_or_resume_game() -> void:
	game_started = true
	game_paused = false
	get_tree().paused = false
	camera_mode = 1
	if camera:
		_update_camera(1.0)
	if menu_overlay:
		menu_overlay.visible = false
	if start_button:
		start_button.text = "RESUME"
func _make_touch_control(layer: CanvasLayer, caption: String, action_name: String, touch_position: Vector2, radius: float) -> void:
	var touch := TouchScreenButton.new()
	touch.action = action_name
	touch.position = touch_position
	touch.passby_press = true
	var circle := CircleShape2D.new()
	circle.radius = radius
	touch.shape = circle
	touch.visibility_mode = TouchScreenButton.VISIBILITY_ALWAYS
	layer.add_child(touch)

	var visual := _make_box_control_visual(radius, Color(0.06, 0.13, 0.2, 0.78))
	visual.position = touch_position - Vector2(radius, radius)
	layer.add_child(visual)
	var label := Label.new()
	label.text = caption
	label.position = touch_position - Vector2(radius, 14)
	label.size = Vector2(radius * 2.0, 28)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	label.add_theme_font_size_override("font_size", 17)
	label.add_theme_color_override("font_color", Color.WHITE)
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(label)


func _make_box_control_visual(radius: float, color: Color) -> ColorRect:
	var visual := ColorRect.new()
	visual.size = Vector2(radius * 2.0, radius * 2.0)
	visual.position = Vector2(-radius, -radius)
	visual.color = color
	visual.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return visual


func _toggle_wipers() -> void:
	wipers_on = not wipers_on


func _update_wipers(delta: float) -> void:
	# Wipers sweep continuously while enabled and park at the lower windscreen edge when off.
	var sweep := sin(Time.get_ticks_msec() * 0.006) * 0.52
	for i in range(wiper_nodes.size()):
		var pivot := wiper_nodes[i]
		if is_instance_valid(pivot):
			var target_angle := sweep if wipers_on else 0.0
			pivot.rotation.z = lerpf(pivot.rotation.z, target_angle, 1.0 - exp(-12.0 * delta))


func _toggle_passenger_door() -> void:
	if absf(speed) > 0.8:
		if door_button:
			door_button.text = "STOP FIRST"
		return
	door_open = not door_open
	if passenger_door:
		if door_tween and door_tween.is_running():
			door_tween.kill()
		door_tween = create_tween()
		door_tween.set_trans(Tween.TRANS_CUBIC)
		door_tween.set_ease(Tween.EASE_OUT)
		var target_angle := deg_to_rad(-78.0) if door_open else 0.0
		door_tween.tween_property(passenger_door, "rotation:y", target_angle, 0.48)
	if door_button:
		door_button.text = "CLOSE" if door_open else "DOOR"


func _make_button(caption: String, width: float, height: float) -> Button:
	var button := Button.new()
	button.text = caption
	button.custom_minimum_size = Vector2(width, height)
	button.add_theme_font_size_override("font_size", 20)
	button.add_theme_color_override("font_color", Color.WHITE)
	button.add_theme_stylebox_override("normal", _button_style(Color(0.08, 0.12, 0.17, 0.88)))
	button.add_theme_stylebox_override("pressed", _button_style(Color(0.18, 0.35, 0.48, 0.96)))
	return button


func _button_style(color: Color) -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = color
	style.corner_radius_top_left = 14
	style.corner_radius_top_right = 14
	style.corner_radius_bottom_left = 14
	style.corner_radius_bottom_right = 14
	style.border_width_left = 1
	style.border_width_right = 1
	style.border_width_top = 1
	style.border_width_bottom = 1
	style.border_color = Color(0.75, 0.82, 0.88, 0.5)
	return style


func _panel_style() -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.025, 0.04, 0.06, 0.52)
	style.content_margin_left = 12
	style.content_margin_right = 12
	style.content_margin_top = 10
	style.content_margin_bottom = 10
	return style



func _cycle_bus_livery() -> void:
	bus_livery_index = (bus_livery_index + 1) % bus_livery_colors.size()
	_apply_bus_livery()
	_save_progress()
	if save_label:
		save_label.text = "BUS SKIN: " + bus_livery_names[bus_livery_index]


func _apply_bus_livery() -> void:
	for part in bus_livery_parts:
		if is_instance_valid(part):
			var material := StandardMaterial3D.new()
			material.albedo_color = bus_livery_colors[bus_livery_index]
			material.roughness = 0.72
			part.material_override = material


func _add_box(parent: Node, location: Vector3, dimensions: Vector3, color: Color) -> MeshInstance3D:
	var instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	instance.mesh = mesh
	instance.position = location
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = 0.9
	instance.material_override = material
	parent.add_child(instance)
	return instance


func _setup_audio() -> void:
	# A lightweight synthesised diesel idle/rev and dual-tone air horn; no external files required.
	var generator := AudioStreamGenerator.new()
	generator.mix_rate = 22050.0
	generator.buffer_length = 0.22
	engine_audio = AudioStreamPlayer.new()
	engine_audio.name = "DieselEngineAndHornAudio"
	engine_audio.stream = generator
	engine_audio.volume_db = -5.0
	add_child(engine_audio)
	engine_audio.play()
	engine_playback = engine_audio.get_stream_playback() as AudioStreamGeneratorPlayback


func _fill_engine_audio() -> void:
	if engine_playback == null or not is_instance_valid(engine_audio):
		return
	var available := engine_playback.get_frames_available()
	var sample_rate := 22050.0
	for i in range(available):
		# Diesel firing pulses with audible mid-range harmonics for phone speakers.
		var engine_frequency := 48.0 + engine_rpm / 36.0
		audio_phase = fmod(audio_phase + TAU * engine_frequency / sample_rate, TAU)
		var engine_load := clampf((engine_rpm - 700.0) / 2900.0, 0.0, 1.0)
		var engine_sample := sin(audio_phase) * 0.075 + sin(audio_phase * 2.0) * 0.052 + sin(audio_phase * 3.0) * 0.026 + sin(audio_phase * 5.0) * 0.012
		engine_sample *= 0.82 + engine_load * 0.28
		# Subtle rolling-tyre and airflow layers rise with road speed for a fuller coach sound.
		var road_speed := clampf(absf(speed) / MAX_SPEED, 0.0, 1.0)
		var road_rumble := sin(audio_phase * 0.31) * 0.012 * road_speed + sin(audio_phase * 0.57) * 0.008 * road_speed
		var wind_hiss := sin(audio_phase * 7.3 + 0.6) * 0.004 * road_speed
		var sample := engine_sample + road_rumble + wind_hiss
		if horn_active:
			var horn_phase := audio_phase * (445.0 / engine_frequency)
			sample += (sin(horn_phase) + sin(horn_phase * 1.245) + sin(horn_phase * 2.0) * 0.25) * 0.20
		var output := clampf(sample, -0.8, 0.8)
		engine_playback.push_frame(Vector2(output, output))


func _update_engine(delta: float, throttle: bool) -> void:
	if speed < -0.5:
		# Reverse is displayed as R and uses a lower-speed diesel load curve.
		current_gear = 0
		var reverse_load := clampf(absf(speed) / 8.0, 0.0, 1.0)
		var reverse_rpm := 950.0 + reverse_load * 1500.0
		if throttle:
			reverse_rpm += 180.0
		engine_rpm = move_toward(engine_rpm, reverse_rpm, 1900.0 * delta)
	elif speed < 0.5:
		current_gear = 1
		engine_rpm = move_toward(engine_rpm, 750.0 if not throttle else 1150.0, 1500.0 * delta)
	else:
		# Automatic six-speed coach gearbox with separate upshift/downshift thresholds.
		# Hysteresis prevents rapid gear hunting when speed sits near a shift point.
		current_gear = clampi(current_gear, 1, 6)
		if current_gear < 6 and speed > float(current_gear) * 5.2:
			current_gear += 1
		elif current_gear > 1 and speed < float(current_gear - 1) * 4.0:
			current_gear -= 1
		var gear_progress := clampf((speed - float(current_gear - 1) * 4.0) / 5.2, 0.0, 1.0)
		var target_rpm := 900.0 + gear_progress * 2050.0
		if throttle:
			target_rpm += 320.0
		engine_rpm = move_toward(engine_rpm, clampf(target_rpm, 800.0, 3600.0), 1900.0 * delta)
	if absf(speed) > 0.0 and (throttle or speed < -0.5):
		fuel_percent = maxf(0.0, fuel_percent - 0.012 * delta)


func _update_hud() -> void:
	if route_progress_bar:
		# Progress is measured by completed service stops, not an invented GPS distance.
		route_progress_bar.value = float(current_stop_index) / float(maxi(stop_names.size() - 1, 1)) * 100.0
	if clock_label:
		clock_label.text = "●  LOCAL TIME  " + Time.get_time_string_from_system().substr(0, 5)
	if speed_label:
		var speed_text := "REVERSE " if speed < -0.5 else "SPEED "
		speed_label.text = "%s%03d km/h" % [speed_text, int(round(absf(speed) * 3.6))]
	if speed_gauge:
		speed_gauge.set("value", absf(speed) * 3.6)
	if tachometer_gauge:
		tachometer_gauge.set("value", engine_rpm)
	if distance_label:
		distance_label.text = "%.2f km" % (distance_travelled / 1000.0)
	if route_label:
		route_label.text = "NEXT STOP: %s   •   ON BOARD: %d/10   •   FARES: ₹%d   •   CASH: ₹%d" % [stop_names[current_stop_index], passenger_count, fare_earned, wallet_balance]
	if engine_label:
		engine_label.text = "%04d rpm" % int(engine_rpm)
	if gear_label:
		gear_label.text = "R" if current_gear == 0 else str(current_gear)
	if rpm_bar:
		rpm_bar.value = clampf(engine_rpm, 0.0, 4000.0)
	if fuel_bar:
		fuel_bar.value = fuel_percent
	if save_label and not game_paused:
		save_label.text = "ROUTE %d/%d  |  MISSION STOPS %d/%d" % [current_stop_index + 1, stop_names.size(), completed_stops % mission_target_stops, mission_target_stops]


func _save_progress() -> void:
	var data := ConfigFile.new()
	data.set_value("career", "wallet", wallet_balance)
	data.set_value("career", "fares", fare_earned)
	data.set_value("career", "passengers", passenger_count)
	data.set_value("career", "stops", completed_stops)
	data.set_value("career", "route_bonus", route_bonus)
	data.set_value("career", "distance", distance_travelled)
	data.set_value("career", "route_distance", service_route_distance)
	data.set_value("career", "fuel", fuel_percent)
	data.set_value("career", "weather", weather_mode)
	data.set_value("career", "collisions", collision_count)
	data.set_value("career", "bus_livery", bus_livery_index)
	var save_error := data.save("user://career_save.cfg")
	if save_label:
		if save_error == OK:
			save_label.text = "CAREER SAVED  |  STOPS: %d  |  BONUS: ₹%d" % [completed_stops, route_bonus]
		else:
			save_label.text = "SAVE FAILED  |  CHECK DEVICE STORAGE"


func _load_progress() -> void:
	var data := ConfigFile.new()
	if data.load("user://career_save.cfg") != OK:
		return
	wallet_balance = clampi(int(data.get_value("career", "wallet", 0)), 0, 2000000000)
	fare_earned = clampi(int(data.get_value("career", "fares", 0)), 0, 2000000000)
	passenger_count = int(data.get_value("career", "passengers", 0))
	completed_stops = clampi(int(data.get_value("career", "stops", 0)), 0, 2000000000)
	route_bonus = clampi(int(data.get_value("career", "route_bonus", 0)), 0, 2000000000)
	distance_travelled = float(data.get_value("career", "distance", 0.0))
	service_route_distance = float(data.get_value("career", "route_distance", 0.0))
	fuel_percent = float(data.get_value("career", "fuel", 100.0))
	weather_mode = int(data.get_value("career", "weather", 0))
	collision_count = maxi(0, int(data.get_value("career", "collisions", 0)))
	bus_livery_index = clampi(int(data.get_value("career", "bus_livery", 0)), 0, bus_livery_colors.size() - 1)
	fuel_percent = clampf(fuel_percent, 0.0, 100.0)
	passenger_count = clampi(passenger_count, 0, 10)
	weather_mode = clampi(weather_mode, 0, 2)
	current_stop_index = completed_stops % stop_names.size()


func _refuel_bus() -> void:
	if absf(speed) > 0.8 or not _is_at_fuel_station():
		if refuel_status_label:
			refuel_status_label.text = "STOP AT A FUEL STATION TO REFUEL"
		return
	var fuel_needed := 100.0 - fuel_percent
	if fuel_needed < 0.5:
		if refuel_status_label:
			refuel_status_label.text = "FUEL TANK IS ALREADY FULL"
		return
	var cost := int(ceil(fuel_needed * 2.0))
	if wallet_balance < cost:
		if refuel_status_label:
			refuel_status_label.text = "NOT ENOUGH CASH  |  NEED ₹%d" % cost
		return
	wallet_balance -= cost
	fuel_percent = 100.0
	if refuel_status_label:
		refuel_status_label.text = "DIESEL REFILLED  |  PAID ₹%d" % cost
	_update_hud()
	_save_progress()


func _toggle_pause() -> void:
	if not game_started:
		return
	game_paused = not game_paused
	get_tree().paused = game_paused
	if menu_overlay:
		menu_overlay.visible = game_paused
	if menu_title:
		menu_title.text = "PAUSED" if game_paused else "ANDHRA PRADESH\nBUS SIMULATOR"
	if menu_message:
		menu_message.text = "YOUR SERVICE IS PAUSED" if game_paused else "INTERCITY SERVICE  •  ANDHRA ROUTE"
	if start_button:
		start_button.text = "RESUME DRIVING" if game_paused else "START DRIVING"
	if game_paused:
		_save_progress()
	if save_label:
		save_label.text = "GAME PAUSED" if game_paused else "CAREER  |  STOPS: %d" % completed_stops


func _notification(what: int) -> void:
	if what == NOTIFICATION_WM_CLOSE_REQUEST:
		_save_progress()
	elif what == NOTIFICATION_APPLICATION_PAUSED:
		# Android may suspend the process while the player switches apps or locks the phone.
		# Save immediately and freeze the simulation so the bus cannot keep moving in the background.
		_save_progress()
		if game_started and not game_paused:
			game_paused = true
			get_tree().paused = true
			if menu_overlay:
				menu_overlay.visible = true
			if menu_title:
				menu_title.text = "PAUSED"
			if menu_message:
				menu_message.text = "GAME PAUSED  |  PROGRESS SAVED"
			if start_button:
				start_button.text = "RESUME DRIVING"
	elif what == NOTIFICATION_APPLICATION_RESUMED:
		# Keep the game paused until the player explicitly taps Resume.
		if game_started and game_paused and menu_overlay:
			menu_overlay.visible = true


func _update_day_night(delta: float) -> void:
	# A complete in-game day lasts five real-world minutes.
	day_cycle_time = fmod(day_cycle_time + delta / 300.0, 1.0)
	var sun_angle := day_cycle_time * TAU - PI * 0.5
	var daylight := clampf(sin(sun_angle) * 1.25 + 0.18, 0.035, 1.0)
	if sun_light:
		sun_light.rotation_degrees.x = -rad_to_deg(sun_angle)
		sun_light.light_energy = daylight * 1.35
		sun_light.visible = daylight > 0.045
	if world_environment:
		world_environment.ambient_light_energy = 0.12 + daylight * 0.62
		world_environment.background_energy_multiplier = 0.25 + daylight * 0.75
	for lamp in roadside_lamps:
		lamp.visible = daylight < 0.30
	if daylight < 0.22 and not headlights_on:
		_toggle_headlights()
	elif daylight >= 0.28 and headlights_on:
		_toggle_headlights()


func _update_indicators() -> void:
	var blink := int(Time.get_ticks_msec() / 420) % 2 == 0
	for i in range(indicator_lamps.size()):
		var is_left := i == 0 or i == 2
		indicator_lamps[i].visible = blink and (indicator_left_on if is_left else indicator_right_on)