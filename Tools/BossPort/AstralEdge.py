"""바르덴의 공중검. 축을 따라 바뀌는 단면, 복합 가드와 홈, 보석을 별도 면으로 제작한다."""
import bpy, json, math
from pathlib import Path
from mathutils import Vector
folder=Path(__file__).parent
verts=[]; faces=[]; regions=[]
def facet(indices, material):
    faces.append(tuple(indices))
    regions.append(material)
def loft(sections, bands, n=8):
    first=len(verts)
    for j,(z,x,w,h) in enumerate(sections):
        start=len(verts)
        for i in range(n):
            a=math.tau*i/n
            verts.append((x+w*math.cos(a),h*math.sin(a),z))
        if j==0: facet(reversed(range(start,start+n)),bands[0])
        else:
            for i in range(n):
                a=start+i; b=start+(i+1)%n
                facet((a-n,b-n,b,a),bands[i%len(bands)])
    facet(range(start,start+n),bands[0])
def fin(points,depth,material):
    n=len(points); j=len(verts)
    for y in [-depth,depth]: verts.extend((x,y,z) for x,z in points)
    for i in range(n):
        a=j+i; b=j+(i+1)%n
        facet((a,b,b+n,a+n),material)
    for m in range(2):
        center=len(verts)
        verts.append((sum(p[0] for p in points)/n,depth*1.7*(2*m-1),sum(p[1] for p in points)/n))
        for i in range(n):facet((center,j+n*m+i,j+n*m+(i+1)%n),material)
# 가드에서 시작하는 양날. 칼날 어깨와 끝의 폭이 다르고 양면에 마력 홈이 있다.
loft([(0,0,.092,.048),(.21,0,.157,.048),(.31,0,.113,.044),(1.26,0,.079,.031),(1.52,0,.055,.022),(1.82,0,.001,.002)],[1,0,0,1],8)
for side in [-1,1]:
    fin([(0,.015),(.24*side,.014),(.36*side,.22),(.14*side,.105)],.05,2)
    fin([(.16*side,.052),(.36*side,.22),(.46*side,.36),(.305*side,.12)],.032,1)
    fin([(.045*side,.14),(.18*side,.21),(.145*side,.36),(.08*side,.26)],.047,2)
    fin([(.21*side,.06),(.33*side,.176),(.225*side,.108)],.07,3)
loft([(-.46,0,.048,.048),(-.395,0,.055,.055),(-.31,0,.035,.035),(-.075,0,.044,.044),(0,0,.067,.067)],[0])
for i in range(7):
    z=-.38+i*.05
    loft([(z,0,.041,.041),(z+.013,0,.047,.047),(z+.017,0,.043,.043)],[2])
loft([(-.52,0,.01,.01),(-.439,0,.068,.068),(-.382,0,.042,.042)],[2,1],6)
loft([(-.105,0,.024,.025),(.079,0,.132,.093),(.245,0,.056,.072),(.385,0,.008,.055)],[2,0],8)
loft([(-.019,0,.006,.085),(.105,0,.061,.116),(.259,0,.003,.076)],[3],4)
loft([(.24,0,.003,.081),(.35,0,.023,.061),(1.51,0,.004,.029),(1.63,0,.001,.021)],[3],4)
with bpy.data.temp_data() as db:
    mesh=db.meshes.new('AstralEdge')
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    obj=db.objects.new('AstralEdge',mesh)
    for title,col in [('Obsidian',(.095,.039,.19,1)),('MoonSilver',(.89,.84,.98,1)),('AntiqueGold',(.96,.48,.115,1)),('Amethyst',(.69,.16,1,1))]:
        mat=db.materials.new(title)
        mat.diffuse_color=col
        mesh.materials.append(mat)
    for poly,region in zip(mesh.polygons,regions):poly.material_index=region
    mesh.calc_loop_triangles()
    rows=[dict(a=tri.vertices[0],b=tri.vertices[1],c=tri.vertices[2],region=tri.material_index) for tri in mesh.loop_triangles]
    (folder/'AstralEdge.json').write_text(json.dumps(dict(points=[dict(x=x,y=y,z=z) for x,y,z in verts],faces=rows),separators=(',',':')))
    result=dict(vertices=len(verts),triangles=len(rows),materials=len(mesh.materials))
