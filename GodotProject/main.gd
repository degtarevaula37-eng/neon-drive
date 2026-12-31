extends Node3D

var car: CharacterBody3D
var camera: Camera3D
var speed := 0.0
var steer := 0.0
var nitro := 100.0
var road_offset := 0.0
var hud: Label
var speed_label: Label
var nitro_label: Label
var left_pressed := false
var right_pressed := false
var gas_pressed := false
var brake_pressed := false
var nitro_pressed := false

func _ready() -> void:
	_build_world()
	_build_car()
	_build_ui()

func _build_world() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.015, 0.02, 0.055)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.45, 0.55, 0.85)
	env.ambient_light_energy = 0.8
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-55, -25, 0)
	sun.light_energy = 1.4
	add_child(sun)
	_make_box("Road", Vector3(0, -0.15, -90), Vector3(12, 0.3, 220), Color(0.055, 0.065, 0.09))
	for x in [-3.0, 3.0]:
		_make_box("EdgeGlow", Vector3(x, 0.03, -90), Vector3(0.08, 0.06, 220), Color(0.0, 0.9, 1.0))
	for z in range(-190, 20, 8):
		_make_box("LaneDash", Vector3(0, 0.03, z), Vector3(0.12, 0.04, 3.5), Color(0.1, 0.8, 1.0))
	for side in [-1, 1]:
		for z in range(-180, 15, 18):
			_make_box("CityBlock", Vector3(side * 9.0, 2.5, z), Vector3(4.0, 5.0 + float(abs(z) % 4), 7.0), Color(0.035, 0.055, 0.11))

func _make_box(label: String, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var instance := MeshInstance3D.new()
	instance.name = label
	instance.mesh = mesh
	instance.position = pos
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.emission_enabled = true
	mat.emission = color
	mat.emission_energy_multiplier = 0.45
	instance.material_override = mat
	add_child(instance)
	return instance

func _build_car() -> void:
	car = CharacterBody3D.new()
	car.position = Vector3(0, 0.65, 5)
	add_child(car)
	var body := _make_box("CarBody", Vector3.ZERO, Vector3(1.8, 0.65, 3.4), Color(0.95, 0.035, 0.22))
	body.reparent(car)
	body.position = Vector3(0, 0.2, 0)
	var cabin := _make_box("Cabin", Vector3.ZERO, Vector3(1.35, 0.55, 1.55), Color(0.035, 0.12, 0.2))
	cabin.reparent(car)
	cabin.position = Vector3(0, 0.78, 0.1)
	camera = Camera3D.new()
	camera.position = Vector3(0, 5.0, 10.5)
	camera.rotation_degrees = Vector3(-19, 0, 0)
	camera.current = true
	car.add_child(camera)

func _build_ui() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var panel := ColorRect.new()
	panel.position = Vector2(18, 18)
	panel.size = Vector2(300, 100)
	panel.color = Color(0.01, 0.04, 0.09, 0.78)
	layer.add_child(panel)
	hud = Label.new()
	hud.position = Vector2(32, 24)
	hud.add_theme_font_size_override("font_size", 25)
	hud.text = "NEON DRIVE"
	layer.add_child(hud)
	speed_label = Label.new()
	speed_label.position = Vector2(32, 61)
	speed_label.add_theme_font_size_override("font_size", 22)
	layer.add_child(speed_label)
	nitro_label = Label.new()
	nitro_label.position = Vector2(32, 91)
	nitro_label.add_theme_font_size_override("font_size", 16)
	layer.add_child(nitro_label)
	_add_button(layer, "◀", Vector2(30, -115), "left")
	_add_button(layer, "▶", Vector2(120, -115), "right")
	_add_button(layer, "BRAKE", Vector2(-270, -115), "brake")
	_add_button(layer, "GAS", Vector2(-155, -115), "gas")
	_add_button(layer, "NITRO", Vector2(-155, -190), "nitro")

func _add_button(layer: CanvasLayer, caption: String, offset: Vector2, action: String) -> void:
	var b := Button.new()
	b.text = caption
	b.size = Vector2(90, 65)
	b.anchor_left = 0.0 if offset.x >= 0 else 1.0
	b.anchor_right = 0.0 if offset.x >= 0 else 1.0
	b.anchor_top = 1.0
	b.anchor_bottom = 1.0
	b.position = offset
	b.add_theme_font_size_override("font_size", 20)
	layer.add_child(b)
	b.button_down.connect(func(): _set_action(action, true))
	b.button_up.connect(func(): _set_action(action, false))

func _set_action(action: String, value: bool) -> void:
	match action:
		"left": left_pressed = value
		"right": right_pressed = value
		"gas": gas_pressed = value
		"brake": brake_pressed = value
		"nitro": nitro_pressed = value

func _physics_process(delta: float) -> void:
	var keyboard_gas := Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)
	var keyboard_brake := Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)
	var keyboard_left := Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)
	var keyboard_right := Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)
	var accelerating := gas_pressed or keyboard_gas
	var braking := brake_pressed or keyboard_brake
	var turning := float(right_pressed or keyboard_right) - float(left_pressed or keyboard_left)
	if accelerating:
		speed = minf(speed + 22.0 * delta, 62.0)
	else:
		speed = move_toward(speed, 0.0, 5.0 * delta)
	if braking:
		speed = move_toward(speed, 0.0, 38.0 * delta)
	if nitro_pressed and nitro > 0.0 and speed > 1.0:
		speed = minf(speed + 35.0 * delta, 82.0)
		nitro = maxf(nitro - 28.0 * delta, 0.0)
	else:
		nitro = minf(nitro + 7.0 * delta, 100.0)
	steer = move_toward(steer, turning, 4.0 * delta)
	car.position.x = clampf(car.position.x + steer * speed * 0.012 * delta, -4.7, 4.7)
	car.position.z -= speed * delta * 0.22
	if car.position.z < -170:
		car.position.z = 5
		car.position.x = 0
	speed_label.text = "SPEED  %03d km/h" % int(speed * 3.2)
	nitro_label.text = "NITRO  %d%%" % int(nitro)
	camera.position.x = lerpf(camera.position.x, car.position.x * 0.25, delta * 3.0)
