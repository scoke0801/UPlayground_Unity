from mathutils import Matrix
sc.render.engine='BLENDER_WORKBENCH'
use(preview);sh.color_type='TEXTURE'
preview.node_tree.nodes.active=next(n for n in preview.node_tree.nodes if n.type=='TEX_IMAGE')
def pose(label,angles,camangle=32,tps=False,lift=False):
    for p in rig.pose.bones:p.matrix_basis.identity()
    for name,axis,deg in angles:
        p=rig.pose.bones[name]
        q=p.bone.matrix_local.to_3x3()
        p.matrix_basis=(q.inverted()@Matrix.Rotation(radians(deg),3,axis)@q).to_4x4()
    for o in obs:
        if o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks:
                if k.name.startswith('SkirtLift'):k.value=float(lift and k.name.endswith('Left'))
    bpy.context.view_layer.update()
    if tps:view('Blender_'+label,camangle,410,930,1280,720,0,.12,True,94)
    else:view('Blender_'+label,camangle,389,1060,520,760)
idle=[('LeftUpperArm','Y',14),('RightUpperArm','Y',-14)]
runpose=[('LeftUpperLeg','X',-45),('RightUpperLeg','X',23),('LeftLowerLeg','X',49),('RightLowerLeg','X',70),('Chest','X',12),('RightUpperArm','X',-31),('LeftUpperArm','X',34),('LeftLowerArm','X',-64),('RightLowerArm','X',-50)]
pose('Explore',idle,173,True)
pose('Combat',runpose,157,True,True)
pose('Run',runpose,45,False,True)
pose('Knee',[('LeftUpperLeg','X',-89),('LeftLowerLeg','X',127)],37)
pose('Corrected',[('LeftUpperLeg','X',-89),('LeftLowerLeg','X',127)],37,False,True)
pose('Reach',[('LeftUpperArm','Y',-140),('RightUpperArm','Y',140)])
pose('Twist',[('Chest','Z',49)])
pose('Idle',idle)
pose('Dodge',[('Chest','Y',34),('LeftUpperLeg','Y',-36),('RightUpperLeg','Y',31),('LeftLowerLeg','X',55),('RightLowerLeg','X',27)])
pose('Jump',[('Chest','X',18),('LeftUpperLeg','X',-52),('RightUpperLeg','X',-25),('LeftLowerLeg','X',101),('RightLowerLeg','X',97),('RightUpperArm','X',-68)],48,False,True)
pose('Sprint',[*runpose,('LeftUpperLeg','X',-70),('Chest','X',27)],48,False,True)
pose('Strike',[('Chest','Z',-36),('RightUpperArm','X',-80),('RightLowerArm','X',-27),('LeftUpperArm','Y',-36),('RightUpperLeg','X',-35),('RightLowerLeg','X',44)])
pose('Gaze',[('RightEye','Z',5),('LeftEye','Z',5)])
view('Gaze',0,86,146,520,520)
pose('Neutral',[])
use(toon);sc.render.engine='CYCLES'
view('Front',0,434,920,860,1560,16)
