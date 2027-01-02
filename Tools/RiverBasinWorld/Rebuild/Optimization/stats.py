"""동일 화각·위치가 확인된 연속 300프레임 세 구간을 따로 집계한다."""
from verify import d,read,write,stages
import numpy as np
import csv

keys=['village','plain','off','valley','river','delta','edge','road']
def conditions(stage):
    conditions=read(d/f'{stage}-conditions.csv')
    if stage=='before':
        conditions=[r for r in conditions if r['site']!='valley']+read(d/'before-valley-conditions.csv')
    return conditions

def metrics():
    measurements=[]
    groups=[]
    raw={}
    views=[conditions(s) for s in stages]
    for key in keys:
        rows=[r for group in views for r in group if r['site']==key]
        assert len(rows)==4
        fields=['x','y','z','cx','cy','cz','rx','ry','fov','width','height','quality','hour','distance','windX','windZ','windStrength']
        delta=np.ptp([[float(r[k]) for k in fields] for r in rows],axis=0)
        if delta.max()>.002:
            print(key,'구도 점검',dict(zip(fields,delta.round(4))))
        for stage in stages:
            series=np.genfromtxt(d/f'{stage}-{key}.csv',delimiter=',',names=True,encoding='utf-8-sig')
            assert len(series)==900
            raw[key,stage]=series
            for run in [0,1,2,3]:
                data=series if run==0 else series[series['run']==run]
                result=[stage,key,run,len(data),*np.percentile(data['ms'],[50,95,99])]
                result+=[np.median(data[x]) for x in ('cpu','gpu','totalBytes','batches','triangles','gcBytes','drawCalls','setPass')]
                result+=[np.ptp(data['gcCount']),np.ptp(data['frame'])+1-len(data)]
                measurements.append([round(float(x),4) if isinstance(x,np.floating) else x for x in result])
        old,new=(raw[key,s] for s in stages)
        p95=lambda a:np.percentile(a['ms'],95)
        ratios=[100*(p95(new[i:i+300])/p95(old[i:i+300])-1) for i in (0,300,600)]
        groups.append([key,round(delta.max(),5),round(p95(old),3),round(p95(new),3),round(100*(p95(new)/p95(old)-1),2),*np.round(ratios,2)])
        print(groups[-1])
    write('timing.csv','stage,site,run,n,median,p95,p99,cpu,gpu,totalBytes,batches,triangles,gcBytes,drawCalls,setPass,collections,skipped',measurements)
    write('change.csv','site,maxConditionDelta,p95Before,p95After,percent,run1,run2,run3',groups)
    for s in stages:
        print(s,'평야 순증',np.median(raw['plain',s]['triangles'])-np.median(raw['off',s]['triangles']))
    return groups
if __name__=='__main__': metrics()
