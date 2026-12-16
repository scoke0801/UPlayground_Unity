for o in obs:
    amount={'Limbus':.50,'Iris':.58,'Light':.63,'Pupil':.71,'Catchlight':.75}.get(o['part'],0)
    if amount:
        for v in o.data.vertices:v.co.y-=amount*.002
        for v in o.data.shape_keys.key_blocks[0].data:v.co.y-=amount*.002
        o.data.update()
