using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.Linq;
using Depot;
using System.IO;
using System;
public static class Assemble {
    static T Asset<T>(string p) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/"+p);
    static string Scene(string name)=>"Assets/Scenes/"+name+"Scene.unity";
    static string[] Names=>new[]{"Loading","MainMenu","Game"}.Select(Scene).ToArray();
    static void Unpack(GameObject g){
        if(PrefabUtility.IsAnyPrefabInstanceRoot(g))PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
    }
    static void Clean(GameObject g){
        Unpack(g);
        foreach(var x in g.GetComponentsInChildren<MonoBehaviour>(true))if(x)UnityEngine.Object.DestroyImmediate(x);
        foreach(var x in g.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(x);
        foreach(var x in g.GetComponentsInChildren<Rigidbody>(true))UnityEngine.Object.DestroyImmediate(x);
        foreach(var x in g.GetComponentsInChildren<Light>(true))UnityEngine.Object.DestroyImmediate(x);
    }
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene(Scene("Game"));
        if(!GameObject.Find("Складская смена")){
            var roots=scene.GetRootGameObjects();
            var host=new GameObject("Складская смена");
            var app=host.AddComponent<ShiftApp>();
            var w=host.AddComponent<Warehouse>();app.world=w;
            var templates=new GameObject("Модели склада");
            GameObject Template(string name){
                var g=roots.First(x=>x.name.Trim()==name);
                Clean(g);g.transform.SetParent(templates.transform);g.SetActive(false);return g;
            }
            w.shelf=Template("Стеллаж");w.full=Template("Стеллаж_С_Коробками");w.trolley=Template("Тележка");
            w.lamp=Template("Large_round_lamp");w.box=Template("Box");
            var outline=w.box.transform.Find("OutlineObject");if(outline)UnityEngine.Object.DestroyImmediate(outline.gameObject);
            w.concrete=Asset<Material>("Material/Plane.mat");w.wood=Asset<Material>("Material/Stena.mat");
            w.roof=Asset<Material>("Image/Materials/e161c95f7c6d1135dc1251d3961180cb.mat");
            w.steel=Asset<Material>("Prefabs/Materials/Untitled.001.mat");
            w.font=Asset<Font>("TextMesh Pro/Fonts/LiberationSans.ttf");w.labels=Shader.Find("Warehouse/Labels");
            var player=GameObject.Find("PlayerArmature");Unpack(player);
            foreach(var x in player.GetComponentsInChildren<MonoBehaviour>(true))if(x && x.GetType().Name=="ThirdPersonController")UnityEngine.Object.DestroyImmediate(x);
            foreach(var x in player.GetComponentsInChildren<MonoBehaviour>(true))if(x)UnityEngine.Object.DestroyImmediate(x);
            w.actor=player.GetComponent<CharacterController>();player.AddComponent<Footsteps>();
            var cam=new GameObject("Камера оператора");w.eye=cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();cam.tag="MainCamera";
            w.eye.nearClipPlane=.055f;w.eye.farClipPlane=85;w.eye.fieldOfView=60;
            cam.transform.position=new Vector3(0,2.4f,-3);cam.transform.eulerAngles=new Vector3(15,0,0);
            var preview=new GameObject("Макет исходного зала");app.preview=preview;
            foreach(var g in roots){
                if(!g||g==player||g.transform.parent)continue;
                if(g.name.StartsWith("Стеллаж_")||g.name=="Стены"||g.name=="Plane"||g.name=="Лампы"||g.name=="Lighting"){
                    g.transform.SetParent(preview.transform);continue;
                }
                UnityEngine.Object.DestroyImmediate(g);
            }
            EditorSceneManager.SaveScene(scene);
        }
        foreach(string name in new[]{"Loading","MainMenu"}){
            scene=EditorSceneManager.OpenScene(Scene(name));
            if(!GameObject.Find("Складская смена")){
                var roots=scene.GetRootGameObjects();
                var app=new GameObject("Складская смена").AddComponent<ShiftApp>();
                app.background=Asset<Texture2D>(name=="Loading"?"Image/skladd.png":"Image/skladd4.jpg");app.type=Asset<Font>("TextMesh Pro/Fonts/LiberationSans.ttf");
                foreach(var g in roots){
                    if(g.name=="Canvas"){app.preview=g;continue;}
                    if(g.GetComponent<Camera>())continue;
                    UnityEngine.Object.DestroyImmediate(g);
                }
                EditorSceneManager.SaveScene(scene);
            }
        }
        EditorBuildSettings.scenes=Names.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.warehouselab.operator3d");
        PlayerSettings.SplashScreen.show=false;
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Warehouse/Build Windows x64")]
    public static void Build(){

        var report=BuildPipeline.BuildPlayer(Names,"Build/складской оператор 3д.exe", BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed");
    }
}
