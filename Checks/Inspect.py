import bpy,math,mathutils,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
bpy.ops.wm.ply_import(filepath=sys.argv[-2],import_colors='SRGB')
obj=bpy.context.object
mat=bpy.data.materials.new('Clay');mat.use_nodes=True
nodes=mat.node_tree.nodes
att=nodes.new('ShaderNodeVertexColor');att.layer_name=obj.data.color_attributes[0].name
p=nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.92
mat.node_tree.links.new(att.outputs[0],p.inputs['Base Color'])
obj.data.materials.append(mat)
world=bpy.data.worlds.new("Sky");world.use_nodes=True;s.world=world
world.node_tree.nodes['Background'].inputs[0].default_value=(.57,.72,1,1)
world.node_tree.nodes['Background'].inputs[1].default_value=.72
bpy.ops.object.light_add(type='SUN',location=(0,0,50))
sun=bpy.context.object;sun.rotation_euler=(.6,-.52,-.65);sun.data.energy=3.15;sun.data.angle=.13;sun.data.color=(1,.86,.65)
bpy.ops.object.camera_add(location=(28,-41,36))
cam=bpy.context.object;cam.rotation_euler=(mathutils.Vector((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=55;s.camera=cam
s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.max_bounces=2;s.cycles.use_denoising=False
s.render.resolution_x=1440;s.render.resolution_y=900;s.render.resolution_percentage=100
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
s.render.filepath=sys.argv[-1];bpy.ops.render.render(write_still=True)
