using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using B=UnityEngine.HumanBodyBones;
using V=UnityEngine.Vector3;

public class Worker {
    const string root="Assets/OperatorModel/";

    static Mesh ReadMesh(Animator actor, Transform space, out Transform[] bones) {
        using var r=new BinaryReader(File.OpenRead("Assets/Editor/Operator.bytes"));
        int n=r.ReadInt32(),triangles=r.ReadInt32();
        bones=new Transform[r.ReadInt32()];
        for(int i=0;i<bones.Length;i++){
            string key=r.ReadString();
            bones[i]=actor.GetBoneTransform((B)System.Enum.Parse(typeof(B),key));
            if(!bones[i])throw new InvalidDataException(key);
        }
        var p=new V[n];var uv=new Vector2[n];var colors=new Color32[n];var w=new BoneWeight[n];
        for(int i=0;i<n;i++){
            p[i]=space.InverseTransformPoint(new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
            uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            w[i]=new BoneWeight{
                boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),
                weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()
            };
        }
        var indices=new int[triangles*3];
        for(int i=0;i<indices.Length;i++)indices[i]=r.ReadInt32();
        const string assetPath=root+"Worker.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool create=!mesh;
        if(create)mesh=new Mesh();
        mesh.ClearBlendShapes();
        mesh.Clear(false);
        mesh.name="Worker";
        mesh.vertices=p;mesh.uv=uv;mesh.colors32=colors;
        mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*space.localToWorldMatrix).ToArray();
        mesh.boneWeights=w;
        mesh.triangles=indices;

        var close=new V[n];
        for(int i=0;i<n;i++){
            V pt=space.TransformPoint(p[i]);
            if(pt.z<.070f || uv[i].x>.76f || uv[i].y>.5f)continue;
            float x=(Mathf.Abs(pt.x)-.032f)/.016f;
            float y=pt.y-1.6524f;
            float envelope=Mathf.Clamp01((1.1f-x*x)*1.55f);
            float upper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.0002f,.0028f,y))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.017f,.005f,y));
            float lower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.0002f,-.0028f,y))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.011f,-.003f,y));
            close[i]=space.InverseTransformVector(new V(0,-.0079f*upper+.0019f*lower,.0021f*(upper+lower))*envelope);
        }
        mesh.AddBlendShapeFrame("Blink",100,close,null,null);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if(create)AssetDatabase.CreateAsset(mesh,assetPath);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        mesh=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if(mesh.vertexCount!=n || mesh.colors32.Length!=n || mesh.bindposes.Length!=bones.Length)
            throw new InvalidDataException("Worker mesh did not round-trip");
        Debug.Log($"Operator: {n} vertices, {triangles} triangles, {bones.Length} bones");
        return mesh;
    }
    [MenuItem("Warehouse/Rebuild worker")]
    public static void Generate(){
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity");
        var actor=GameObject.Find("PlayerArmature").GetComponent<Animator>();
        var render=actor.GetComponentInChildren<SkinnedMeshRenderer>();
        var t=actor.transform;
        var pos=t.position;var rot=t.rotation;
        t.SetPositionAndRotation(V.zero,Quaternion.identity);
        var mesh=ReadMesh(actor,render.transform,out var bones);
        var texPath=root+"Uniform.png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(texPath);
        imp.mipmapEnabled=true;imp.anisoLevel=4;imp.filterMode=FilterMode.Trilinear;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(root+"Worker.shader");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidDataException("Worker shader");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(root+"Uniform.mat");
        if(!mat){
            mat=new Material(shader);
            AssetDatabase.CreateAsset(mat,root+"Uniform.mat");
        }
        mat.shader=shader;
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        EditorUtility.SetDirty(mat);
        render.sharedMesh=mesh;render.sharedMaterials=new[]{mat};render.bones=bones;
        render.quality=SkinQuality.Bone4;
        render.localBounds=new Bounds(V.zero,V.one*4);render.updateWhenOffscreen=true;
        t.SetPositionAndRotation(pos,rot);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    public static void Build(){Generate();Assemble.Build();}
}
