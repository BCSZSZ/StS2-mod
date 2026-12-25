extends SceneTree

const HEROES = ["ironclad", "silent", "regent", "necrobinder", "defect", "fool"]
var animations := 0
var transforms := 0
var patterns := {}
var cuffs := {}
var roll_image: Image

func _initialize():
	call_deferred("run")

func run():
	root.add_child(load("res://TestHost.cs").new())
	# Only load individual skeleton resources. No game scenes, mods or saves.
	var mounted = ProjectSettings.load_resource_pack(OS.get_cmdline_user_args()[0], false)
	assert(mounted)
	for hero in HEROES:
		await exercise("characters/" + hero, hero)
		await exercise("merchant/" + hero, hero + "_merchant")
		await exercise("rest_site/" + hero, ("restsite_" if hero == "fool" else "rest_site_") + hero)
		await exercise("character_select/" + hero, ("character_select_" if hero == "fool" else "characterselect_") + hero)
	await exercise("rest_site/necrobinder", "rest_site_osty")
	for pet in ["byrdpip", "byrdine", "osty", "paels_legion", "wuppy"]:
		await exercise("monsters/" + pet, pet)
	await exercise("vfx/vfx_byrd_evolution", "byrdpip_evolution")
	await exercise("vfx/vfx_byrdine_overlay", "byrdine_overlay")
	for orb in ["dark", "frost", "glass", "lightning", "plasma"]:
		await exercise("ui/combat/orbs", orb + "_orb")
	await exercise("characters/regent", "regent_weapon")
	await diving_minion()
	await portraits()
	for slot in ["top_ear", "bottom_ear"]:
		assert(cuffs[slot].size.x > 0.1 and cuffs[slot].size.y > 0.25, "Rigid cuff on " + slot)
	assert(patterns.size() == HEROES.size(), "Each player needs a distinct silhouette")
	print("SantaHats PASS — %d animations, %d bone transforms" % [animations, transforms])
	quit()

func exercise(folder: String, rig: String):
	var data = load("res://animations/%s/%s_skel_data.tres" % [folder, rig])
	var sprite = ClassDB.instantiate("SpineSprite")
	sprite.set_skeleton_data_res(data)
	root.add_child(sprite)
	var skeleton = sprite.get_skeleton()
	if rig == "paels_legion":
		skeleton.set_skin_by_name("eyes")
	elif rig.begins_with("byrdpip"):
		skeleton.set_skin_by_name("version1")
	elif rig.begins_with("byrdine"):
		var skin = sprite.new_skin("custom")
		skin.add_skin(data.find_skin("hair/v1"))
		skin.add_skin(data.find_skin("eye/ironclad"))
		skeleton.set_skin(skin)
	skeleton.set_slots_to_setup_pose()
	await process_frame
	await process_frame
	# Game-over screens can move visuals to a new parent.
	root.remove_child(sprite)
	root.add_child(sprite)
	await process_frame
	await process_frame
	var anchors = sprite.find_children("SantaHat_*", "", false, false)
	var jester = rig.contains("fool")
	var expected = {"regent": 3, "regent_merchant": 3, "paels_legion": 3,
		"characterselect_necrobinder": 2, "regent_weapon": 0}.get(rig, 1)
	if jester:
		expected = 2
		assert(sprite.find_children("Fur*", "Sprite2D", true, false).size() == 2, rig)
	assert(anchors.size() == expected, rig)
	if rig in HEROES:
		if jester:
			var dye = sprite.find_child("Fur", true, false).get_parent().get_normal_material()
			patterns[dye.get_shader_parameter("wool")] = true
		else:
			patterns[anchors[0].get_node("SantaHat").texture] = true
	if rig in ["ironclad", "silent", "characterselect_silent", "rest_site_silent"]:
		await check_motion(sprite, anchors[0].get_node("SantaHat"))
	if rig in ["characterselect_ironclad", "characterselect_silent", "rest_site_silent"]:
		check_head_fit(rig, anchors[0].get_node("SantaHat"))
	if rig == "restsite_fool":
		# Both arcs start and end at the original folds, above the ear shadow.
		for near in [true, false]:
			var fur = sprite.find_child("Fur" if near else "FurRight", true, false)
			assert(fur.z_index > 0 and fur.material is ShaderMaterial)
			var img = fur.texture.get_image()
			var arc = [Vector2(117, -54), Vector2(98, -28), Vector2(78, -35)] if near else [
				Vector2(108, 40), Vector2(95, 29), Vector2(82, 35)]
			for point in arc:
				var uv = fur.transform.affine_inverse() * point - fur.get_rect().position
				assert(Rect2(Vector2.ZERO, fur.get_rect().size).has_point(uv), "Cuff misses the root")
				assert(img.get_pixelv(Vector2i(uv + fur.region_rect.position)).a > 0.8, "Exposed ear root")
	for anim in data.get_animations():
		var action: String = anim.get_name()
		if action.begins_with("_") or expected == 0:
			continue
		if folder.begins_with("merchant/") and action != "relaxed_loop":
			continue
		if rig == "byrdine_overlay" and action not in ["attack_overlay", "stand_still"]:
			continue
		if rig == "byrdine" and action == "attack_overlay":
			continue
		sprite.get_animation_state().clear_tracks()
		skeleton.set_to_setup_pose()
		sprite.get_animation_state().set_animation(action, false, 0)
		animations += 1
		var steps := 60 if jester or "silent" in rig else 12
		for frame in steps + 1:
			sprite.scale.x = -1.0 if frame % 2 else 1.0
			sprite.update_skeleton(0.0 if frame == 0 else anim.get_duration() / steps)
			if jester:
				check_points(sprite, skeleton)
				continue
			if rig in ["silent", "silent_merchant"]:
				var ring = sprite.get_node("SantaHornBinding")
				assert(ring.global_transform.is_equal_approx(sprite.get_global_bone_transform("head_twist")))
				assert(ring.get_child(0).visible == anchors[0].get_node("SantaHat").visible)
				if action != "die":
					var cap = anchors[0].get_node("SantaHat")
					var opening = Vector2(-43, -13)
					var pull = cap.material.get_shader_parameter("pull")
					assert((opening + pull).distance_to(cap.to_local(ring.get_child(0).to_global(opening))) < 0.1, action)
					var order = skeleton.get_draw_order().map(func(slot): return slot.get_data().get_name())
					assert(order.find("bottom horn") < anchors[0].get_index(), action)
					assert(anchors[0].get_index() == order.find("top horn"), action)
			var shown := 0
			for anchor in anchors:
				var bone = anchor.name.trim_prefix("SantaHat_")
				var target = sprite.get_global_bone_transform(bone)
				var hat = anchor.get_node("SantaHat")
				var cloth = hat.get_node("Cloth")
				assert(hat.global_transform.is_finite(), rig)
				assert(cloth.global_transform.is_finite() and abs(cloth.skew) < 0.2, rig)
				if rig.begins_with("character") and bone != "palm":
					assert(hat.global_transform.y.y > 0, "Upside-down hat: " + rig)
				assert(anchor.global_transform.is_equal_approx(target), rig + "/" + action + "/" + bone)
				transforms += 1
				if hat.visible:
					shown += 1
			if rig == "paels_legion":
				assert(shown == 1, action)
			elif rig.begins_with("byrd"):
				var head = skeleton.find_slot("head")
				assert(shown == (1 if head.get_attachment() and head.get_color().a > 0 else 0), action)
			elif action in ["die", "dead_loop"]:
				assert(shown == 0, rig)
			else:
				assert(shown == expected, rig)
	sprite.free()

func check_points(sprite, skeleton):
	for piece in sprite.find_children("Fur*", "Sprite2D", true, false) + sprite.find_children("Pom", "Sprite2D", true, false):
		var anchor = piece.get_parent()
		var slot = skeleton.find_slot(anchor.get("slot_name"))
		var bone = str(slot.get_bone().get_data().get_bone_name())
		assert(anchor.global_transform.is_equal_approx(sprite.get_global_bone_transform(bone)), bone)
		if piece.name == "Pom":
			assert(piece.visible == (slot.get_attachment() != null), bone)
		else:
			var dye = anchor.get_normal_material()
			assert(dye is ShaderMaterial)
			if anchor.get("slot_name") in ["top_ear", "bottom_ear"]:
				assert(piece.visible == (slot.get_attachment() != null), bone)
				check_roll(piece, dye, str(anchor.get("slot_name")))
			assert(piece.get_rect().size.x * piece.scale.x > 50)
		transforms += 1

func check_roll(piece: Sprite2D, dye: ShaderMaterial, slot: String):
	var pinch: float = piece.material.get_shader_parameter("pinch")
	var pose = Vector2(piece.rotation, pinch)
	assert(pose.is_finite() and abs(pinch) < 1.0, slot)
	if piece.visible:
		cuffs[slot] = cuffs.get(slot, Rect2(pose, Vector2.ZERO)).expand(pose)
	assert(piece.has_node("HoodFold") == (slot == "top_ear"))
	var seam: Vector3 = dye.get_shader_parameter("seam")
	var across: Vector3 = dye.get_shader_parameter("across")
	if not roll_image:
		roll_image = piece.texture.get_image()
	# Sample the curved dye boundary through the moving mesh and the compressed pile.
	for x in [-80, -40, 0, 40, 80]:
		var local = Vector2(x, 0.004 * x * x - 16)
		var mesh = piece.get_parent().transform * (piece.transform * local)
		var point = Vector3(mesh.x, mesh.y, 1)
		var uv = Vector2(across.dot(point), seam.dot(point))
		assert(uv.distance_to(local) < 0.1, "The seam slipped off the ear")
		uv.y /= 1.0 - pinch * uv.x / piece.region_rect.size.x
		var sample = Vector2i(uv - piece.get_rect().position)
		assert(roll_image.get_pixelv(sample).a > 0.9, "Exposed dye at " + str(sample))

func check_head_fit(rig: String, hat: Sprite2D):
	# Sample the actual fur at features measured in the portrait's bone space.
	# The SVG may be rasterized at a higher resolution than its logical size.
	var image = hat.texture.get_image()
	var scale = Vector2(image.get_size()) / hat.texture.get_size()
	var pixel = func(point: Vector2):
		var uv = hat.transform.affine_inverse() * point - hat.offset + hat.region_rect.position
		assert(hat.region_rect.has_point(uv))
		return image.get_pixelv(Vector2i(uv * scale)).a
	if rig == "rest_site_silent":
		for point in [Vector2(86, 214), Vector2(118, 205), Vector2(125, 208), Vector2(143, 220)]:
			assert(pixel.call(hat.transform * (point + hat.offset)) > 0.9, "Daylight above the near horn")
		for point in [Vector2(85, 226), Vector2(108, 222), Vector2(131, 231)]:
			assert(pixel.call(hat.transform * (point + hat.offset)) < 0.1, "Near horn pinched shut")
	elif rig == "characterselect_ironclad":
		for point in [Vector2(806, -142), Vector2(692, -422), Vector2(624, 217)]:
			assert(pixel.call(point) > 0.9, "The cuff must cover all three visor peaks")
	else:
		assert(pixel.call(Vector2(-1347, 1413)) < 0.1, "Keep the near horn exposed")
		assert(pixel.call(Vector2(-1389, 1346)) > 0.9, "Wrap the fur under the horn")
		assert(pixel.call(Vector2(-1038, 1379)) > 0.9, "Seat the front on the hood")

func check_motion(sprite, hat):
	var cuff = hat.transform
	var cloth = hat.get_node("Cloth")
	var before = cloth.transform
	for step in 10:
		sprite.position.x += 20
		await process_frame
	assert(hat.transform == cuff and not cloth.transform.is_equal_approx(before), "The fitted panel must stay in place")
	if cloth.position != Vector2.ZERO:
		assert(cloth.position == before.origin and cloth.skew == 0 and cloth.scale.is_equal_approx(Vector2.ONE))
	sprite.position.x = 0

func diving_minion():
	var sprite = Sprite2D.new()
	sprite.name = "vfx_minion_dive_bomb_minion"
	root.add_child(sprite)
	await process_frame
	await process_frame
	var positions = []
	for pose in ["flop", "roll", "dive"]:
		sprite.texture = load("res://images/vfx/minion_divebomb/minion_divebomb_%s.png" % pose)
		var hat = sprite.get_node("SantaHat")
		assert(hat.visible and hat.position not in positions)
		positions.append(hat.position)
	sprite.self_modulate.a = 0
	await process_frame
	await process_frame
	assert(not sprite.get_node("SantaHat").visible)
	sprite.free()

func portraits():
	# Simulate the selection button without loading its game controller.
	var button = Control.new()
	button.scene_file_path = "res://scenes/screens/char_select/char_select_button.tscn"
	var icon = TextureRect.new()
	icon.name = "Icon"
	icon.size = Vector2(88, 130)
	icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	button.add_child(icon)
	icon.owner = button
	icon.unique_name_in_owner = true
	root.add_child(button)
	await process_frame
	await process_frame
	for hero in HEROES + ["ironclad_locked", "random"]:
		icon.texture = load("res://images/packed/character_select/char_select_%s.png" % hero)
		icon.draw.emit()
		var layers = button.find_children("SantaH*", "Sprite2D", false, false).filter(func(node): return node.visible)
		assert(layers.size() == (1 if hero in HEROES else 0), hero)
		if hero in HEROES:
			var hat = layers[0]
			assert(hat.transform.is_finite(), hero)
			if hero not in ["silent", "fool"]:
				assert(hat.texture in patterns, hero)
			var avatar = load("res://scenes/ui/character_icons/%s_icon.tscn" % hero).instantiate()
			root.add_child(avatar)
			await process_frame
			await process_frame
			var small = avatar.get_node(NodePath(hat.name))
			assert(small.visible and small.texture == hat.texture, hero)
			avatar.free()
	button.free()
