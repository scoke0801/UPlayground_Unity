"""한 격리 세션에서 전후 버전을 바꾼 구간의 매 프레임 시점과 소요 시간을 대조한다."""
from verify import d,write,stages
import numpy as np

def paired():
    stats=[]
    details=[]
    for key in ['village','plain','river','delta','valley','edge','road']:
        path=d/f'paired-{key}.csv'
        if not path.exists(): continue
        data=np.genfromtxt(path,delimiter=',',names=True,encoding='utf-8-sig',dtype=None)
        assert len(data)==1800
        xyz=np.array([data[k] for k in ('cx','cy','cz','pitch','yaw','fov')])
        span=np.ptp(xyz,axis=1)
        result=[key]
        series=[]
        for s in stages:
            subset=data[data['version']==s]
            assert len(subset)==900
            result.extend(np.percentile(subset['ms'],[50,95,99]).round(3))
            result.append(int(np.median(subset['triangles'])))
            values=[]
            for run in (1,2,3):
                r=subset[subset['run']==run]
                assert len(r)==300
                percentiles=np.percentile(r['ms'],[50,95,99]).round(3)
                values.append(percentiles[1])
                details.append([key,s,run,*percentiles,*[round(np.median(r[col]),3) for col in ['cpu','gpu','triangles','batches','draws','gcBytes']]])
            series.append(values)
        result.extend([round((result[6]/result[2]-1)*100,2),*np.round((np.divide(series[1],series[0])-1)*100,2),round(span[:3].max(),6),round(span[3:].max(),6)])
        stats.append(result)
        print(key,*result[1:])
    if len(stats)==7:
        write('paired.csv','site,medianBefore,p95Before,p99Before,trianglesBefore,medianAfter,p95After,p99After,trianglesAfter,p95Change,run1,run2,run3,maxPositionSpan,maxAngleSpan',stats)
        write('paired-300.csv','site,stage,run,median,p95,p99,cpu,gpu,triangles,batches,draws,gcBytes',details)
    return stats
def edge_trial():
    data=np.genfromtxt(d/'edge-trial.csv',delimiter=',',names=True,encoding='utf-8-sig',dtype=None)
    assert len(data)==5400
    span=np.ptp(np.array([data[k] for k in ('cx','cy','cz','pitch','yaw','fov')]),axis=1)
    print('숲 가장자리 시점 차',span)
    assert span.max()<.001
    table=[]
    for key in ['before','after','thin']:
        x=data[data['version']==key]
        assert len(x)==1800
        runs=[]
        for run in range(1,7):
            y=x[x['run']==run]
            assert len(y)==300
            runs.append(np.percentile(y['ms'],95))
        row=[key,*np.percentile(x['ms'],[50,95,99]).round(3),*[round(np.median(x[col]),3) for col in ['cpu','gpu','triangles','batches','gcBytes']],*np.round(runs,3)]
        print(' '.join(map(str,row)))
        table.append(row)
    write('edge-trial-summary.csv','version,median,p95,p99,cpu,gpu,triangles,batches,gcBytes,run1,run2,run3,run4,run5,run6',table)
    return table

def turns():
    rows=[]
    for site in ('village','road'):
        a=np.genfromtxt(d/f'turn-{site}.csv',delimiter=',',names=True,encoding='utf-8-sig',dtype=None)
        assert len(a)==1800
        angles=a['yaw'].reshape(6,300)
        err=np.abs((angles-angles[0]+180)%360-180).max()
        stride=(np.diff(angles,axis=1)+180)%360-180
        print(site,'방위 최대 차이',err,'도 · 프레임당 각도',np.percentile(stride,[0,50,100]))
        for key in stages:
            series=a[a['version']==key]
            for run in (0,1,2,3):
                x=series[series['run']==run] if run else series
                assert len(x)==(300 if run else 900)
                row=[site,key,run,*np.percentile(x['ms'],[50,95,99,100]).round(3),*[round(np.median(x[col]),3) for col in ['cpu','gpu','triangles','batches','gcBytes']],round(err,4)]
                if not run: print(' '.join(map(str,row)))
                rows.append(row)
    write('turn-summary.csv','site,version,run,median,p95,p99,max,cpu,gpu,triangles,batches,gcBytes,maxYawDelta',rows)
    return [r for r in rows if not r[2]]

def intervention():
    def pair(path,a,b):
        t=np.genfromtxt(d/path,delimiter=',',names=True,encoding='utf-8-sig',dtype=None)
        assert len(t)==1800
        xs=[t[t['version']==v] for v in (a,b)]
        result=[]
        for col in ['ms','triangles','gpu','cpu']:
            result.append([round(np.percentile(x[col],95 if col=='ms' else 50),3) for x in xs])
        ratios=[]
        for r in [1,2,3]:
            f,g=[np.percentile(x['ms'][x['run']==r],95) for x in xs]
            ratios.append(round((g/f-1)*100,2))
        span=np.ptp(np.array([t[k] for k in ('cx','cy','cz','pitch','yaw','fov')]),axis=1)
        return result,ratios,span
    for path,a,b in [('control-village.csv','on','off'),('reverse-edge.csv','before','after')]:
        if (d/path).exists():
            print(path,pair(path,a,b))
if __name__=='__main__':
    paired()
    intervention()
    if (d/'edge-trial.csv').exists(): edge_trial()
    if (d/'turn-road.csv').exists(): turns()
