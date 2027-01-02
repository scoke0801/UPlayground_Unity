"""유역 4km의 저장본 대조와 기존 RGB 차이 측정의 가용 면적 보정."""
import csv, json, hashlib, re
from pathlib import Path
import numpy as np

d=Path("docs/work-status/river-basin-ecotope-optimization")
p=Path("output/basin-opt")
stages=('before','after')
def read(file):
    with file.open(encoding='utf-8-sig') as f: return list(csv.DictReader(f))
def write(name,header,rows):
    with (d/name).open("w",encoding="utf-8-sig",newline="") as f:
        out=csv.writer(f)
        out.writerow(header.split(','))
        out.writerows(rows)

def verify():
    old,new=(read(d/f"{s}-layers.csv") for s in stages)
    a,b=(read(d/f"{s}-terrain.csv") for s in stages)
    def original(rows):
        return [{k:v for k,v in r.items() if k!='meshBytes'} for r in rows if not 810100<=int(r['seed'])<=810109]
    assert len(a)==len(b)==64 and original(old)==original(new)
    digest=json.loads((p/'hash.json').read_text())
    rows=[]
    for i,(before,after) in enumerate(zip(a,b)):
        assert all(before[key]==after[key] for key in ('tile','guid','path','res','patch'))
        assert hashlib.sha256((p/f'{i}new').read_bytes()).hexdigest()==digest[i]
        path=Path(before['path'])
        assert (p/'backup'/f'{i}.asset.meta').read_bytes()==Path(str(path)+'.meta').read_bytes()
        saved=path.read_bytes()
        archived=(p/'backup'/f'{i}.asset').read_bytes()
        assert len(saved)==int(after['bytes']) and len(archived)==int(before['bytes'])
        same=saved==archived
        assert same==(i in [20,34,44])
        total=lambda rs:sum(int(r['amount']) for r in rs if int(r['tile'])==i and 810100<=int(r['seed'])<=810109)
        assert total(old)==np.fromfile(p/'original'/f'{i}new','u1').sum()
        assert total(new)==np.fromfile(p/f'{i}new','u1').sum()
        rows.append([i,before['guid'],same,total(old),total(new),digest[i],int(after['bytes'])-int(before['bytes']),int(after['memory'])-int(before['memory']),hashlib.sha256(archived).hexdigest(),hashlib.sha256(saved).hexdigest()])
    write('verify.csv','tile,guid,identicalFile,oldRoots,newRoots,repeatedSHA256,bytesDelta,memoryDelta,beforeAssetSHA256,afterAssetSHA256',rows)
    for s in stages:
        t=read(d/f'{s}-terrain.csv')
        print(s,[(k,sum(int(row[k]) for row in t)) for k in ['bytes','memory']])
    print('보존 레이어',len(original(old)))

def layer_memory():
    snapshots=[r for i in range(0,64,8) for r in read(d/f'memory-{i}.csv')]
    assert len(snapshots)==64
    for row,terrain in zip(snapshots,read(d/'after-terrain.csv')):
        assert row['tile']==terrain['tile'] and row['guid']==terrain['guid']
        assert row['resolution']==terrain['res']
        for s in stages:
            assert int(row[s+'LayerBytes'])==int(row[s+'Bytes'])-int(row['baseBytes'])
    write('layer-memory.csv',','.join(snapshots[0]),[list(r.values()) for r in snapshots])
    print('지형 복제본',[(k,sum(int(row[k]) for row in snapshots)) for k in list(snapshots[0])[3:]])
    return snapshots

def coverage():
    locations=[json.loads(line.rstrip(',')) for line in (d.parent/'river-basin-ecotope-atlas/index.html').read_text(encoding='utf8').splitlines() if line.startswith('["')]
    assert len(locations)==26
    eligible=np.zeros((4096,4096),bool)
    for i in range(64):
        z,x=divmod(i,8)
        eligible[512*z:512*z+512,512*x:512*x+512]=np.fromfile(p/f'{i}eligible','?').reshape(512,512)
    v,u=np.mgrid[:810,:1440:4]
    data={s:{r['site']:r for start in (0,8,16,6) if (d/f'coverage-{s}-{start}.csv').exists() for r in read(d/f'coverage-{s}-{start}.csv')} for s in stages}
    result=[]
    for key,label,x,z,*pose in locations[:24]:
        mask=eligible[(z+(v+.5-405)*12/810).astype(int),(x+(u+.5-720)*12/810).astype(int)]
        row=[key,label,x,z,*pose,round(mask.mean()*100,3)]
        for s in stages:
            source=data[s][key]
            hits=np.fromfile(p/f'{key}-{s}.bin','u1').reshape(mask.shape)
            assert abs(100*hits.mean()-float(source['ground']))<.001
            row.extend([source['screen'],source['ground'],round(100*hits[mask].mean(),3) if mask.any() else ''])
        result.append(row)
    write('coverage.csv','site,name,x,z,height,yaw,pitch,eligiblePct,screenBefore,groundBefore,eligibleBefore,screenAfter,groundAfter,eligibleAfter',result)
    return locations

if __name__=='__main__':
    verify()
    coverage()
