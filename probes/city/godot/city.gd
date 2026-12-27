extends Node3D
const SH := """shader_type spatial; render_mode cull_disabled;
uniform sampler2DArray tex : filter_linear_mipmap_anisotropic, repeat_enable;
void fragment(){ vec3 c=COLOR.rgb; vec4 t=vec4(0.5); if(UV2.y>0.5&&UV2.y<3.5) t=texture(tex,vec3(UV,floor(UV2.x+0.5)));
 if(UV2.y>1.5&&UV2.y<2.5&&t.a<0.5) discard; c*=t.rgb*2.0; ALBEDO=pow(clamp(c,0.0,1.0),vec3(2.2)); ROUGHNESS=0.85; if(!FRONT_FACING) NORMAL=NORMAL; }"""
func _ready():
	RenderingServer.render_loop_enabled=false # drawn only for the shots below
	var t0:=Time.get_ticks_msec()
	var j=JSON.parse_string(FileAccess.get_file_as_string("res://city.json")); var f:=FileAccess.open("res://city.bin",FileAccess.READ); var ts:int=j.ts
	var imgs:Array[Image]=[]
	for i in int(j.layers):
		var im:=Image.create_from_data(ts,ts,false,Image.FORMAT_RGBA8,f.get_buffer(ts*ts*4)); im.generate_mipmaps(); imgs.append(im)
	var ta:=Texture2DArray.new(); ta.create_from_images(imgs)
	var s:=Shader.new(); s.code=SH; var m:=ShaderMaterial.new(); m.shader=s; m.set_shader_parameter("tex",ta)
	for q in j.meshes:
		var n:=int(q[0]); var k:=int(q[1]); var a:=[]; a.resize(Mesh.ARRAY_MAX)
		a[Mesh.ARRAY_VERTEX]=v3(f.get_buffer(n*12)); a[Mesh.ARRAY_NORMAL]=v3(f.get_buffer(n*12)); a[Mesh.ARRAY_TEX_UV]=v2(f.get_buffer(n*8)); a[Mesh.ARRAY_TEX_UV2]=v2(f.get_buffer(n*8))
		a[Mesh.ARRAY_COLOR]=f.get_buffer(n*16).to_color_array(); a[Mesh.ARRAY_INDEX]=f.get_buffer(k*4).to_int32_array()
		var am:=ArrayMesh.new(); am.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a); var mi:=MeshInstance3D.new(); mi.mesh=am; mi.material_override=m; add_child(mi)
	print("loaded ms ",Time.get_ticks_msec()-t0)
	var l:=DirectionalLight3D.new(); l.rotation_degrees=Vector3(-42,35,0); l.shadow_enabled=true; l.directional_shadow_max_distance=400; l.light_energy=1.3; add_child(l)
	var e:=Environment.new(); e.background_mode=Environment.BG_SKY; e.sky=Sky.new(); e.sky.sky_material=ProceduralSkyMaterial.new(); e.ambient_light_source=Environment.AMBIENT_SOURCE_SKY; e.tonemap_mode=Environment.TONE_MAPPER_AGX; e.fog_enabled=true; e.fog_density=0.0012; e.fog_light_color=Color(.65,.72,.8); e.ssao_enabled=true
	var w:=WorldEnvironment.new(); w.environment=e; add_child(w)
	var c:=Camera3D.new(); c.far=4000; c.fov=65; add_child(c)
	var y:float=j.cam.yaw; var d:=Vector3(cos(y),0,sin(y))
	for v in [["start",Vector3(0,0,0),d+Vector3(0,-.12,0)],["air",Vector3(0,45,0),Vector3(-1,-.25,-.9)],["air2",Vector3(0,45,0),d+Vector3(0,-.25,0)]]:
		c.position=v[1]; c.look_at(c.position+v[2]); RenderingServer.render_loop_enabled=true
		for i in 4: await get_tree().process_frame
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png("res://"+v[0]+".png"); RenderingServer.render_loop_enabled=false
	print("done ",Time.get_ticks_msec()-t0); get_tree().quit()
func fl(b:PackedByteArray)->PackedFloat32Array: return b.to_float32_array()
func v3(b): return b.to_vector3_array()
func v2(b): return b.to_vector2_array()
