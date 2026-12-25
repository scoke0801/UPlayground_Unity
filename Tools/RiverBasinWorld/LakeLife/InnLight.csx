var h=root.Find("LakeHouse_08_01");var l=GameObject.Find("LakeLight_08_01").transform;
var post=h.GetComponentsInChildren<BoxCollider>().First(c=>c.name=="Post21");
Undo.RecordObject(l,"주막 앞 기둥에 각등 고정");
l.rotation=Quaternion.LookRotation(-h.forward,h.up);
var bracket=l.Find("벽 철물 받침");
l.position+=post.transform.TransformPoint(post.center+Vector3.back*(post.size.z*.5f-.018f))+Vector3.up*.86f-bracket.TransformPoint(Vector3.back*.5f);
return h.InverseTransformPoint(l.position);
