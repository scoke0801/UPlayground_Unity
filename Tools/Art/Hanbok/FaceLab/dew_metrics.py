"""저장한 정사영 단면에서 코끝·비근·볼·턱의 상대 거리를 구한다."""
import json
from pathlib import Path
import numpy as np
out=Path('ArtSource/Hanbok/FaceLab/Dew')
stats={}
for name in ['Nenmir','Bokusei','Hichi','Pearl','Before26/Dew','Dew']:
    data=json.loads((out/(name+'.json')).read_text())
    a=np.array(data['depth'],float)*.194
    z=.194*np.arange(1,len(a)+1)
    nose=np.where((z>45)&(z<61))[0]
    root=np.where((z>70)&(z<92))[0]
    tip=nose[np.nanargmax(a[nose,0])]
    bridge=root[np.nanargmin(a[root,0])]
    numbers=dict(tip_z=z[tip],tip_depth=a[tip,0],bridge_depth=a[bridge,0],
        projection=a[tip,0]-a[bridge,0],cheek=a[tip,7],relief=a[tip,0]-a[tip,7],
        chin=a[round(8/.194)-1,0])
    stats[name]={k:round(float(v),2) for k,v in numbers.items()}
print(stats)
(out/'metrics.json').write_text(json.dumps(stats,indent=2,allow_nan=False))
