extends Node3D

const ROAD_LENGTH := 1800.0
const ROAD_HALF := 7.0
const MAX_SPEED := 78.0
const CAR_RED := Color(0.92, 0.025, 0.16)
const CYAN := Color(0.0, 0.86, 1.0)
const PINK := Color(1.0, 0.025, 0.38)

var car: Node3D
var camera: Camera3D
var speed := 0.0
var steer := 0.0
var nitro := 100.0
var distance := 0.0
var race_time := 0.0
var left_pressed := false
var right_pressed := false
var gas_pressed := false
var brake_pressed := false
var nitro_pressed := false
var traffic: Array[Node3D] = []
var road_props: Array[Node3D] = []
var speed_label: Label
var nitro_label: Label
var distance_label: Label
var time_label: Label
var status_label: Label
var nitro_bar: ProgressBar
var race_started := false
var start_panel: Control

func _ready() -> void:
	_build_environment()
	_build_city()
	_build_road()
	_build_player_car()
	_build_traffic()
	_build_hud()
	_show_start_screen()

func _material(color: Color, glow := 0.0, metallic := 0.0, roughness := 0.45) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.metallic = metallic
	mat.roughness = roughness
	if glow > 0.0:
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = glow
	return mat

func _box(parent: Node3D, label: String, pos: Vector3, size: Vector3, mat: Material) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var node := MeshInstance3D.new()
	node.name = label
	node.mesh = mesh
	node.position = pos
	node.material_override = mat
	parent.add_child(node)
	return node

func _cylinder(parent: Node3D, pos: Vector3, radius: float, height: float, mat: Material, sides := 16) -> MeshInstance3D:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	mesh.radial_segments = sides
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.position = pos
	node.material_override = mat
	parent.add_child(node)
	return node

func _build_environment() -> void:
	var env_node := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.008, 0.012, 0.045)
	sky_mat.sky_horizon_color = Color(0.12, 0.025, 0.12)
	sky_mat.ground_bottom_color = Color(0.008, 0.012, 0.025)
	sky_mat.ground_horizon_color = Color(0.06, 0.018, 0.08)
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.32, 0.42, 0.68)
	env.ambient_light_energy = 0.75
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.glow_enabled = true
	env.glow_intensity = 0.65
	env_node.environment = env
	add_child(env_node)
	# Large 3D ground plane gives the city a continuous horizon and road shadow base.
	var ground_mesh := PlaneMesh.new()
	ground_mesh.size = Vector2(4000.0, 4000.0)
	var ground := MeshInstance3D.new()
	ground.name = "Night city ground"
	ground.mesh = ground_mesh
	ground.position = Vector3(0, -0.46, -850)
	ground.material_override = _material(Color(0.012, 0.018, 0.035), 0.0, 0.05, 0.95)
	add_child(ground)
	var moon := DirectionalLight3D.new()
	moon.rotation_degrees = Vector3(-48, -28, 0)
	moon.light_color = Color(0.55, 0.65, 1.0)
	moon.light_energy = 0.55
	add_child(moon)
	var fill := OmniLight3D.new()
	fill.position = Vector3(0, 12, -30)
	fill.light_color = CYAN
	fill.light_energy = 3.0
	fill.omni_range = 55.0
	add_child(fill)

func _build_road() -> void:
	var asphalt := _material(Color(0.035, 0.045, 0.065), 0.05, 0.15, 0.82)
	var curb := _material(Color(0.12, 0.15, 0.2), 0.15)
	var white := _material(Color(0.7, 0.85, 0.95), 0.65)
	_box(self, "Race asphalt", Vector3(0, -0.22, -892), Vector3(14, 0.4, ROAD_LENGTH), asphalt)
	_box(self, "Left neon rail", Vector3(-7.05, 0.12, -892), Vector3(0.16, 0.24, ROAD_LENGTH), _material(CYAN, 2.2))
	_box(self, "Right neon rail", Vector3(7.05, 0.12, -892), Vector3(0.16, 0.24, ROAD_LENGTH), _material(PINK, 2.0))
	for x in [-4.65, 0.0, 4.65]:
		_box(self, "Lane stripe", Vector3(x, 0.015, -892), Vector3(0.075, 0.035, ROAD_LENGTH), white)
	for z in range(-1785, 15, 12):
		_box(self, "Dash", Vector3(0, 0.025, float(z)), Vector3(0.13, 0.04, 5.2), _material(Color(0.55, 0.75, 0.9), 0.55))
	for z in range(-1780, 10, 20):
		for side in [-1.0, 1.0]:
			var lamp := Node3D.new()
			lamp.position = Vector3(side * 8.1, 0, float(z))
			add_child(lamp)
			_box(lamp, "Lamp post", Vector3(0, 2.4, 0), Vector3(0.12, 4.8, 0.12), curb)
			_box(lamp, "Lamp arm", Vector3(-side * 0.5, 4.7, 0), Vector3(1.0, 0.1, 0.1), curb)
			_box(lamp, "Lamp glow", Vector3(-side * 0.9, 4.62, 0), Vector3(0.65, 0.12, 0.45), _material(CYAN if side < 0 else PINK, 2.5))
	# Repeating overhead gantries add depth and a recognizable race circuit silhouette.
	for z in range(-1740, 0, 150):
		var gate := Node3D.new()
		gate.name = "Track gantry"
		gate.position = Vector3(0, 0, float(z))
		add_child(gate)
		_box(gate, "Left support", Vector3(-7.8, 5.0, 0), Vector3(0.28, 10.0, 0.42), curb)
		_box(gate, "Right support", Vector3(7.8, 5.0, 0), Vector3(0.28, 10.0, 0.42), curb)
		_box(gate, "Overhead beam", Vector3(0, 9.8, 0), Vector3(15.8, 0.42, 0.55), _material(Color(0.025, 0.045, 0.09), 0.2, 0.45))
		_box(gate, "Neon gate strip", Vector3(0, 9.48, 0), Vector3(12.0, 0.08, 0.58), _material(CYAN, 2.2))
		for lamp_x in [-4.5, -2.25, 0.0, 2.25, 4.5]:
			_box(gate, "Gate light", Vector3(lamp_x, 9.15, 0), Vector3(0.55, 0.12, 0.32), _material(PINK if lamp_x < 0 else CYAN, 2.0))

func _build_city() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 91735
	for z in range(-1790, 25, 18):
		for side in [-1.0, 1.0]:
			var width := rng.randf_range(5.0, 9.0)
			var height := rng.randf_range(9.0, 30.0)
			var depth := rng.randf_range(7.0, 12.0)
			var building := Node3D.new()
			building.position = Vector3(side * rng.randf_range(13.0, 19.0), height * 0.5 - 0.1, float(z) + rng.randf_range(-4.0, 4.0))
			add_child(building)
			var base := Color(rng.randf_range(0.018, 0.055), rng.randf_range(0.025, 0.07), rng.randf_range(0.07, 0.15))
			_box(building, "Tower", Vector3.ZERO, Vector3(width, height, depth), _material(base, 0.12, 0.25, 0.65))
			var window_mat := _material(CYAN if rng.randf() > 0.5 else Color(1.0, 0.16, 0.45), 1.6)
			for floor in range(1, int(height / 2.6)):
				for col in range(2):
					if rng.randf() > 0.22:
						_box(building, "Window", Vector3((float(col) - 0.5) * width * 0.48, -height * 0.5 + float(floor) * 2.5, depth * 0.5 + 0.025), Vector3(width * 0.28, 0.72, 0.05), window_mat)
			var sign_mat := _material(PINK if side > 0 else CYAN, 2.0)
			_box(building, "Neon sign", Vector3(0, -height * 0.2, depth * 0.5 + 0.07), Vector3(width * 0.65, 0.22, 0.08), sign_mat)

func _build_player_car() -> void:
	car = Node3D.new()
	car.name = "Player car"
	car.position = Vector3(0, 0.15, 5)
	add_child(car)
	_create_player_visual()
	camera = Camera3D.new()
	camera.position = Vector3(0, 5.3, 10.8)
	camera.rotation_degrees = Vector3(-18, 0, 0)
	camera.fov = 72.0
	camera.current = true
	car.add_child(camera)

func _create_player_visual() -> void:
	# Detailed CC0 glTF sports car. Source forward is +X; Godot forward is -Z.
	var asset_path := "res://Assets/Vehicles/spectral_gt_rs_game_ready.glb"
	if ResourceLoader.exists(asset_path):
		var packed := load(asset_path) as PackedScene
		if packed != null:
			var visual := packed.instantiate()
			visual.name = "Spectral GT RS"
			visual.rotation_degrees.y = 90.0
			car.add_child(visual)
			return
	# Fallback keeps editor preview functional before CI downloads the asset.
	_create_car_model(car, CAR_RED, true)

func _create_car_model(parent: Node3D, paint: Color, player := false) -> void:
	var shell := _material(paint, 0.25, 0.72, 0.24)
	var glass := _material(Color(0.012, 0.07, 0.12), 0.45, 0.45, 0.12)
	var rubber := _material(Color(0.008, 0.01, 0.018), 0.0, 0.05, 0.9)
	var alloy := _material(Color(0.35, 0.48, 0.58), 0.2, 0.85, 0.22)
	_box(parent, "Lower chassis", Vector3(0, 0.48, 0), Vector3(1.92, 0.48, 3.8), shell)
	_box(parent, "Front hood", Vector3(0, 0.72, -1.12), Vector3(1.78, 0.24, 1.35), shell)
	_box(parent, "Cabin", Vector3(0, 1.0, 0.18), Vector3(1.48, 0.68, 1.72), glass)
	_box(parent, "Roof", Vector3(0, 1.36, 0.2), Vector3(1.42, 0.12, 1.42), shell)
	_box(parent, "Front splitter", Vector3(0, 0.28, -1.98), Vector3(2.05, 0.12, 0.32), rubber)
	_box(parent, "Rear diffuser", Vector3(0, 0.28, 1.9), Vector3(1.9, 0.13, 0.3), rubber)
	_box(parent, "Rear wing", Vector3(0, 1.18, 1.78), Vector3(2.0, 0.12, 0.34), shell)
	for x in [-0.73, 0.73]:
		_box(parent, "Headlight", Vector3(x, 0.7, -1.83), Vector3(0.34, 0.16, 0.07), _material(Color(0.65, 0.9, 1.0), 3.2))
		_box(parent, "Tail light", Vector3(x, 0.69, 1.92), Vector3(0.42, 0.14, 0.07), _material(Color(1.0, 0.015, 0.025), 2.6))
		for z in [-1.25, 1.25]:
			var wheel := _cylinder(parent, Vector3(x * 1.17, 0.42, z), 0.43, 0.25, rubber, 24)
			wheel.rotation_degrees.z = 90
			var hub := _cylinder(parent, Vector3(x * 1.17, 0.42, z - 0.005), 0.22, 0.27, alloy, 20)
			hub.rotation_degrees.z = 90
		_box(parent, "Side skirt", Vector3(x * 1.2, 0.42, 0), Vector3(0.12, 0.16, 2.0), shell)
	if player:
		var glow := OmniLight3D.new()
		glow.position = Vector3(0, 0.4, -2.0)
		glow.light_color = CYAN
		glow.light_energy = 2.0
		glow.omni_range = 9.0
		parent.add_child(glow)

func _build_traffic() -> void:
	var colors := [Color(0.05, 0.55, 0.95), Color(0.95, 0.62, 0.04), Color(0.38, 0.12, 0.9), Color(0.08, 0.72, 0.48)]
	for i in range(5):
		var rival := Node3D.new()
		rival.name = "Rival %d" % (i + 1)
		rival.position = Vector3([-4.5, 0.0, 4.5][i % 3], 0.15, -42.0 - float(i) * 34.0)
		add_child(rival)
		_create_rival_visual(rival, colors[i])
		traffic.append(rival)

func _create_rival_visual(parent: Node3D, paint: Color) -> void:
	var asset_path := "res://Assets/Vehicles/spectral_gt_rs_game_ready.glb"
	if ResourceLoader.exists(asset_path):
		var packed := load(asset_path) as PackedScene
		if packed != null:
			var visual := packed.instantiate()
			visual.name = "Rival sports car"
			visual.rotation_degrees.y = 90.0
			parent.add_child(visual)
			return
	_create_car_model(parent, paint, false)

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var top := PanelContainer.new()
	top.position = Vector2(18, 16)
	top.custom_minimum_size = Vector2(300, 112)
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.008, 0.018, 0.045, 0.88)
	style.border_color = Color(0.0, 0.75, 1.0, 0.8)
	style.set_border_width_all(2)
	style.corner_radius_top_left = 12
	style.corner_radius_top_right = 12
	style.corner_radius_bottom_left = 12
	style.corner_radius_bottom_right = 12
	top.add_theme_stylebox_override("panel", style)
	layer.add_child(top)
	var info := VBoxContainer.new()
	info.add_theme_constant_override("separation", 2)
	top.add_child(info)
	var title := Label.new()
	title.text = "  NEON DRIVE  /  NIGHT RUN"
	title.add_theme_color_override("font_color", CYAN)
	title.add_theme_font_size_override("font_size", 18)
	info.add_child(title)
	speed_label = _label(info, "SPEED  000 km/h", 23, Color.WHITE)
	distance_label = _label(info, "DISTANCE  0.00 km", 15, Color(0.65, 0.82, 0.95))
	time_label = _label(info, "TIME  00:00", 15, Color(0.65, 0.82, 0.95))
	var nitro_row := HBoxContainer.new()
	info.add_child(nitro_row)
	var nitro_title := _label(nitro_row, "NITRO", 14, CYAN)
	nitro_bar = ProgressBar.new()
	nitro_bar.custom_minimum_size = Vector2(140, 14)
	nitro_bar.max_value = 100
	nitro_bar.value = 100
	nitro_bar.show_percentage = false
	nitro_row.add_child(nitro_bar)
	status_label = Label.new()
	status_label.anchor_left = 0.5
	status_label.anchor_right = 0.5
	status_label.anchor_top = 0.0
	status_label.position = Vector2(-110, 22)
	status_label.text = "3  •  2  •  1"
	status_label.add_theme_font_size_override("font_size", 28)
	status_label.add_theme_color_override("font_color", Color(1.0, 0.9, 0.95))
	layer.add_child(status_label)
	# Large thumb controls: steering on the left, pedals on the right.
	_add_control(layer, "◀", Vector2(24, -112), "left", Vector2(88, 88))
	_add_control(layer, "▶", Vector2(122, -112), "right", Vector2(88, 88))
	_add_control(layer, "BRAKE", Vector2(-222, -112), "brake", Vector2(96, 88))
	_add_control(layer, "ACCEL", Vector2(-116, -112), "gas", Vector2(104, 88))
	_add_control(layer, "NITRO", Vector2(-170, -212), "nitro", Vector2(112, 76))

func _label(parent: Control, value: String, size: int, color: Color) -> Label:
	var label := Label.new()
	label.text = value
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", color)
	parent.add_child(label)
	return label

func _add_control(layer: CanvasLayer, caption: String, offset: Vector2, action: String, button_size: Vector2) -> void:
	var button := Button.new()
	button.text = caption
	button.size = button_size
	button.anchor_left = 0.0 if offset.x >= 0 else 1.0
	button.anchor_right = button.anchor_left
	button.anchor_top = 1.0
	button.anchor_bottom = 1.0
	button.position = offset
	button.add_theme_font_size_override("font_size", 18 if action in ["left", "right"] else 15)
	button.focus_mode = Control.FOCUS_NONE
	button.mouse_filter = Control.MOUSE_FILTER_STOP
	button.z_index = 5
	var skin := StyleBoxFlat.new()
	skin.bg_color = Color(0.015, 0.045, 0.09, 0.82)
	skin.border_color = CYAN if action in ["left", "right"] else PINK
	skin.set_border_width_all(2)
	skin.corner_radius_top_left = 14
	skin.corner_radius_top_right = 14
	skin.corner_radius_bottom_left = 14
	skin.corner_radius_bottom_right = 14
	button.add_theme_stylebox_override("normal", skin)
	var pressed_skin := skin.duplicate() as StyleBoxFlat
	pressed_skin.bg_color = Color(0.0, 0.28, 0.42, 0.96) if action in ["left", "right", "gas"] else Color(0.38, 0.025, 0.12, 0.96)
	button.add_theme_stylebox_override("pressed", pressed_skin)
	button.add_theme_stylebox_override("hover", pressed_skin)
	layer.add_child(button)
	button.button_down.connect(func(): _set_action(action, true))
	button.button_up.connect(func(): _set_action(action, false))

func _show_start_screen() -> void:
	start_panel = Control.new()
	start_panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	start_panel.mouse_filter = Control.MOUSE_FILTER_STOP
	var shade := ColorRect.new()
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	shade.color = Color(0.003, 0.008, 0.025, 0.72)
	start_panel.add_child(shade)
	var heading := Label.new()
	heading.text = "NEON DRIVE"
	heading.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	heading.anchor_left = 0.5
	heading.anchor_right = 0.5
	heading.anchor_top = 0.32
	heading.position = Vector2(-250, -35)
	heading.size = Vector2(500, 70)
	heading.add_theme_font_size_override("font_size", 48)
	heading.add_theme_color_override("font_color", CYAN)
	start_panel.add_child(heading)
	var subtitle := Label.new()
	subtitle.text = "NIGHT CITY  •  ARCADE RACING"
	subtitle.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	subtitle.anchor_left = 0.5
	subtitle.anchor_right = 0.5
	subtitle.anchor_top = 0.43
	subtitle.position = Vector2(-250, 0)
	subtitle.size = Vector2(500, 35)
	subtitle.add_theme_font_size_override("font_size", 17)
	subtitle.add_theme_color_override("font_color", Color(0.8, 0.86, 1.0))
	start_panel.add_child(subtitle)
	var start := Button.new()
	start.text = "START RACE"
	start.anchor_left = 0.5
	start.anchor_right = 0.5
	start.anchor_top = 0.55
	start.position = Vector2(-110, 0)
	start.size = Vector2(220, 64)
	start.add_theme_font_size_override("font_size", 22)
	start.pressed.connect(_start_race)
	start_panel.add_child(start)
	add_child(start_panel)

func _start_race() -> void:
	race_started = true
	start_panel.queue_free()
	status_label.text = "GO!"
	get_tree().create_timer(1.2).timeout.connect(func(): status_label.text = "")

func _set_action(action: String, value: bool) -> void:
	match action:
		"left": left_pressed = value
		"right": right_pressed = value
		"gas": gas_pressed = value
		"brake": brake_pressed = value
		"nitro": nitro_pressed = value

func _physics_process(delta: float) -> void:
	if not race_started:
		camera.position.x = lerpf(camera.position.x, 0.0, delta * 2.0)
		return
	race_time += delta
	var key_gas := Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)
	var key_brake := Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)
	var key_left := Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)
	var key_right := Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)
	var accelerating := gas_pressed or key_gas
	var braking := brake_pressed or key_brake
	var turning := float(right_pressed or key_right) - float(left_pressed or key_left)
	if accelerating:
		speed = move_toward(speed, MAX_SPEED, 18.0 * delta)
	else:
		speed = move_toward(speed, 0.0, 1.7 * delta)
	if braking:
		speed = move_toward(speed, 0.0, 48.0 * delta)
	if nitro_pressed and nitro > 0.0 and speed > 5.0:
		speed = minf(speed + 42.0 * delta, 96.0)
		nitro = maxf(nitro - 32.0 * delta, 0.0)
	else:
		nitro = minf(nitro + 8.0 * delta, 100.0)
	# Progressive steering: smooth input, stronger response as speed rises.
	steer = move_toward(steer, turning, (3.2 if turning != 0.0 else 4.8) * delta)
	var steering_strength := lerpf(0.65, 1.65, clampf(speed / MAX_SPEED, 0.0, 1.0))
	car.position.x = clampf(car.position.x + steer * steering_strength * delta * (2.0 + speed * 0.035), -5.35, 5.35)
	var steering_angle := -steer * lerpf(5.0, 13.0, clampf(speed / MAX_SPEED, 0.0, 1.0))
	car.rotation_degrees.y = lerpf(car.rotation_degrees.y, steering_angle, delta * 3.8)
	car.rotation_degrees.z = lerpf(car.rotation_degrees.z, -steer * 7.0, delta * 4.2)
	var travel := speed * delta * 0.34
	car.position.z -= travel
	distance += travel
	for rival in traffic:
		rival.position.z += travel * (0.65 + float(traffic.find(rival) % 3) * 0.12)
		if rival.position.z > 18.0:
			rival.position.z = -190.0 - randf_range(0.0, 55.0)
			rival.position.x = [-4.5, 0.0, 4.5][randi() % 3]
		if absf(rival.position.z - car.position.z) < 3.0 and absf(rival.position.x - car.position.x) < 1.7:
			speed = maxf(speed * 0.55, 12.0)
	camera.position.x = lerpf(camera.position.x, car.position.x * 0.34, delta * 2.0)
	camera.position.y = 5.3 + sin(race_time * 7.0) * minf(speed / 150.0, 0.16)
	camera.fov = lerpf(camera.fov, 72.0 + speed * 0.11, delta * 1.8)
	speed_label.text = "SPEED  %03d km/h" % int(speed * 3.6)
	distance_label.text = "DISTANCE  %.2f km" % (distance / 1000.0)
	time_label.text = "TIME  %02d:%02d" % [int(race_time) / 60, int(race_time) % 60]
	nitro_bar.value = nitro
