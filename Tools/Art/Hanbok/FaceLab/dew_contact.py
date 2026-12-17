"""매화 얼굴 주변의 간격과 고개를 움직였을 때의 머리카락·옷 접촉을 검사한다."""
from pathlib import Path
import sys,bpy,numpy as np,json
from math import radians
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
assert bpy.app.background
tmp=Path('output/dew').resolve()
out=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
name=sys.argv[-1] if '--' in sys.argv else 'Dew'
path=out/'Maehwa.blend' if name=='Dew' else tmp/(name+'.blend')
bpy.ops.wm.open_mainfile(filepath=str(path))
sc=bpy.context.scene
rig=sc.objects['Hanbok']
def mesh(key):
    ob=sc.objects['MH_'+key].evaluated_get(bpy.context.evaluated_depsgraph_get())
    m=ob.data
    v=np.array([ob.matrix_world@p.co for p in m.vertices])*1000
    t=np.empty(len(m.loop_triangles)*3,np.int32)
    m.loop_triangles.foreach_get('vertices',t)
    return v,t.reshape(-1,3)
def tree(v,t):return BVHTree.FromPolygons(v.tolist(),t.tolist(),all_triangles=True)
def face_intervals():
    v,t=mesh('Head')
    n=t.min(axis=1)
    skin=tree(v,t[(n<8009)|(n>=14245)])
    brow=[];glints=[];far=[]
    def gap(bvh,p):
        x,y,z=p
        loc=bvh.ray_cast((x,-200,z),(0,1,0))[0]
        assert loc is not None
        return float(loc.y-y)
    for offset in (0,2738):
        iris=tree(v,t[(n>=8441+offset)&(n<8873+offset)])
        brow.extend(gap(skin,p) for p in v[10107+offset:10243+offset])
        pts=v[8873+offset:9161+offset]
        glints.extend(gap(iris,p) for p in pts)
        direction=np.array([1 if offset==0 else -1,-np.tan(radians(15)),0])
        far.append(sum(skin.ray_cast(p+direction*.02,direction)[0] is None for p in pts))
    return dict(brow_mm=[min(brow),max(brow)],glint_mm=[min(glints),max(glints)],far_glint_vertices_75=far)
def pose(yaw,pitch):
    for name,ratio in [('Head',.76),('Neck',.24)]:
        p=rig.pose.bones[name]
        m=p.bone.matrix_local.to_3x3()
        p.matrix_basis=(m.inverted()@Matrix.Rotation(radians(yaw*ratio),3,'Z')@Matrix.Rotation(radians(pitch*ratio),3,'X')@m).to_4x4()
    bpy.context.view_layer.update()
def crossings():
    v,t=mesh('Hair')
    hair=tree(v,t)
    n=t.min(1)
    result={}
    for key in ['Body','Wear']:
        hits=hair.overlap(tree(*mesh(key)))
        ids=n[[i for i,j in hits]]
        result[key]=dict(total=len(ids),scalp=int((ids<792).sum()),
            side=int((((ids>=1512)&(ids<2529))|((ids>=3249)&(ids<4402))|(ids>=13668)).sum()),
            tail=int(((ids>=6942)&(ids<9517)).sum()))
    return result
result=dict(eyes=face_intervals(),poses={})
for y,p in [(yaw,pitch) for yaw in [0,10,-10,20,-20,30,-30] for pitch in [0,5,-5,10,-10]]+[(23,4.5),(-23,-4.5),(23,-4.5),(-23,4.5)]:
    pose(y,p)
    case=crossings()
    print(y,p,case,flush=True)
    result['poses'][f'{y}/{p}']=case
print(result['eyes'])
(path.parent/('contact.json' if name=='Dew' else name+'_contact.json')).write_text(json.dumps(result,indent=2))
