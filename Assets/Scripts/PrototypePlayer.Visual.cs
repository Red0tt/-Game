using UnityEngine;

public sealed partial class PrototypePlayer
{
    private Mesh capsuleVisualMesh;

    private void FitCapsuleVisual()
    {
        // A primitive capsule's mesh is 1 wide / 2 high. Setting Collider radius
        // and height does not resize that mesh. Keep physics and the visible feet
        // together without scaling the player (and therefore its collider) again.
        var filter=GetComponent<MeshFilter>();
        if(filter==null || filter.sharedMesh==null || filter.sharedMesh.name!="Capsule")return;
        var original=filter.sharedMesh;var bounds=original.bounds;
        float radius=capsule.radius;
        float straightHalf=Mathf.Max(0,capsule.height*.5f-radius);
        Vector3 axis=capsule.direction==0?Vector3.right:capsule.direction==2?Vector3.forward:Vector3.up;
        Quaternion rotate=Quaternion.FromToRotation(Vector3.up,axis);
        var vertices=original.vertices;var normals=original.normals;
        for(int i=0;i<vertices.Length;i++)
        {
            var v=vertices[i]-bounds.center;
            float y=v.y/bounds.extents.y,abs=Mathf.Abs(y);
            float height=abs<=.5f ? y*2*straightHalf : Mathf.Sign(y)*(straightHalf+(abs*2-1)*radius);
            vertices[i]=capsule.center+rotate*new Vector3(v.x/bounds.extents.x*radius,height,v.z/bounds.extents.z*radius);
            if(i<normals.Length)normals[i]=rotate*normals[i];
        }
        capsuleVisualMesh=Instantiate(original);capsuleVisualMesh.name="Player capsule visual · collider matched";
        capsuleVisualMesh.vertices=vertices;capsuleVisualMesh.normals=normals;capsuleVisualMesh.RecalculateBounds();filter.sharedMesh=capsuleVisualMesh;
    }
}
