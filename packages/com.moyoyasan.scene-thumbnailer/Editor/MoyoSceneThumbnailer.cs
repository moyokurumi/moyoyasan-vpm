using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
internal static class MoyoSceneThumbnailer
{

    const string Cache = "Assets/Moyoyasan/SceneThumbnailer/Thumbnails";
    const string Menu = "Assets/Moyo Scene Thumbnailer/";
    const int Size = 256;
    static readonly Dictionary<string,Texture2D> Icons = new Dictionary<string,Texture2D>();
    static MoyoSceneThumbnailer()
    {
        EditorApplication.projectWindowItemOnGUI += Draw;

        AssemblyReloadEvents.beforeAssemblyReload += () => { foreach(var t in Icons.Values) if(t) Object.DestroyImmediate(t); Icons.Clear(); };
    }
    static string Png(string guid) => Path.Combine(Cache,guid+".png");
    static bool IsTarget(string p) => p!=null && p.StartsWith("Assets/",StringComparison.Ordinal) && p.EndsWith(".unity",StringComparison.OrdinalIgnoreCase);
    static IEnumerable<string> Selected => Selection.objects.OfType<SceneAsset>().Select(AssetDatabase.GetAssetPath).Where(IsTarget).Distinct();

    [MenuItem(Menu+"Generate or Update Selected", true)]
    static bool CanGenerate() => Selected.Any();
    [MenuItem(Menu+"Generate or Update Selected")]
    static void Generate() => Run(Selected.ToArray());
    [MenuItem(Menu+"Hide Selected Previews", true)]
    static bool CanHide() => Selected.Any(p=>File.Exists(Png(AssetDatabase.AssetPathToGUID(p))));
    [MenuItem(Menu+"Hide Selected Previews")]
    static void Hide()
    {
        foreach(var p in Selected.ToArray()) { var g=AssetDatabase.AssetPathToGUID(p); AssetDatabase.DeleteAsset(Png(g).Replace('\\','/')); Forget(g); }
        EditorApplication.RepaintProjectWindow();
    }
    static string[] SelectedFolders() => Selection.objects.Select(AssetDatabase.GetAssetPath).Where(p=>AssetDatabase.IsValidFolder(p) && (p=="Assets" || p.StartsWith("Assets/",StringComparison.Ordinal))).Distinct().ToArray();
    [MenuItem(Menu+"Generate in Selected Folders", true)]
    static bool CanGenerateFolders() => SelectedFolders().Length > 0;
    [MenuItem(Menu+"Generate in Selected Folders")]
    static void GenerateFolders()
    {
        var folders=SelectedFolders();
        if(folders.Length==0)return;
        var paths=AssetDatabase.FindAssets("t:Scene",folders).Select(AssetDatabase.GUIDToAssetPath).Where(IsTarget).Distinct().OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).ToArray();
        if(paths.Length>0 && EditorUtility.DisplayDialog("Moyo Scene Thumbnailer",$"Generate thumbnails for {paths.Length} scene files in the selected folders (including subfolders)?","Generate","Cancel")) Run(paths);
    }

    static void Forget(string guid)
    {
        if(Icons.TryGetValue(guid,out var old) && old) Object.DestroyImmediate(old);
        Icons.Remove(guid);
    }
    static Texture2D Icon(string guid)
    {
        if(Icons.TryGetValue(guid,out var t)) return t;
        var path=Png(guid);
        if(File.Exists(path)){
            t=new Texture2D(2,2,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
            if(!t.LoadImage(File.ReadAllBytes(path),true)){Object.DestroyImmediate(t);t=null;}
        }
        Icons[guid]=t;
        return t;
    }
    static void Draw(string guid,Rect r)
    {
        if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(guid))return;
        if(!IsTarget(AssetDatabase.GUIDToAssetPath(guid)))return;
        var t=Icon(guid); if(!t)return;
        bool grid=r.height>25f;
        float side=grid?Mathf.Min(r.width,r.height-14f):Mathf.Min(16,r.height);
        if(side<8)return;
        // Leave the standard label, selection handling and double-click intact.
        GUI.DrawTexture(new Rect(grid?r.center.x-side/2:r.x,r.y,side,side),t,ScaleMode.ScaleToFit,false);
    }

    static void Run(string[] paths)
    {
        Directory.CreateDirectory(Cache);
        var errors = new List<string>();
        if (EditorApplication.isPlayingOrWillChangePlaymode || paths.Length == 0) return;
        int ok=0, fail=0;
        try{
            foreach(var p in paths){
                var g=AssetDatabase.AssetPathToGUID(p);
                if(!IsTarget(p)||string.IsNullOrEmpty(g)){fail++;continue;}

                if(EditorUtility.DisplayCancelableProgressBar("Moyo Scene Thumbnails",Path.GetFileNameWithoutExtension(p),(float)(ok+fail)/paths.Length))break;
                try{ Capture(p,g);Forget(g);ok++; }
                catch(Exception e){fail++;errors.Add(Path.GetFileNameWithoutExtension(p)+": "+e.GetBaseException().Message);}
            }
        }finally{
            EditorUtility.ClearProgressBar();
            Debug.Log($"[Moyo Scene Thumbnailer] {ok}/{paths.Length} rendered, {fail} failed."); if(errors.Count>0) Debug.LogWarning(string.Join("\n",errors));
            AssetDatabase.Refresh();
            EditorApplication.RepaintProjectWindow();
        }
    }
    static GameObject NewObject(Scene scene,string name)
    {
        var go=EditorUtility.CreateGameObjectWithHideFlags(name,HideFlags.HideAndDontSave);
        SceneManager.MoveGameObjectToScene(go,scene);
        return go;
    }
    static void AddLight(Scene scene,string name,Vector3 euler,Color color,float intensity)
    {
        var go=NewObject(scene,name);
        go.transform.rotation=Quaternion.Euler(euler);
        var l=go.AddComponent<Light>(); l.type=LightType.Directional;l.color=color;l.intensity=intensity;
        l.shadows=LightShadows.None;
    }
    static void Capture(string p,string guid)
    {
        var open=typeof(EditorSceneManager).GetMethod("OpenPreviewScene",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,null,new[]{typeof(string)},null);
        if(open==null)throw new NotSupportedException("This Unity version cannot open a scene in isolation.");
        var scene=(Scene)open.Invoke(null,new object[]{p});
        if(!scene.IsValid()||!EditorSceneManager.IsPreviewScene(scene))throw new InvalidOperationException("Could not open isolated scene.");
        RenderTexture rt=null;
        Texture2D image=null;
        var oldRT=RenderTexture.active;
        try{
            var roots=scene.GetRootGameObjects();
            var candidates=roots.Where(r=>r.GetComponentsInChildren<Animator>(true).Any(x=>x.avatar&&x.avatar.isHuman)).ToArray();
            if(candidates.Length!=1) throw new InvalidOperationException("Expected one humanoid avatar; found "+candidates.Length);
            var avatar=candidates[0]; avatar.SetActive(true);
            foreach(var other in roots) if(other!=avatar)other.SetActive(false);
            var animator=avatar.GetComponentsInChildren<Animator>(true).First(x=>x.avatar&&x.avatar.isHuman);
            var head=animator.GetBoneTransform(HumanBodyBones.Head);
            var chest=animator.GetBoneTransform(HumanBodyBones.UpperChest)??animator.GetBoneTransform(HumanBodyBones.Chest)??animator.GetBoneTransform(HumanBodyBones.Spine);
            if(!head||!chest)throw new InvalidOperationException("Missing Head or Chest bone.");
            var upper=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var lower=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var shoulderWidth=upper&&lower?Vector3.Distance(upper.position,lower.position):0;
            Vector3 up=avatar.transform.up,forward=avatar.transform.forward,right=avatar.transform.right;
            var bodyScale=Mathf.Max(shoulderWidth,Vector3.Distance(head.position,chest.position)*1.15f);
            if(bodyScale<.02f)throw new InvalidOperationException("Unusable head/chest scale.");
            var center=head.position-up*(bodyScale*0.08f);
            var camera=NewObject(scene,"Moyo temporary portrait camera").AddComponent<Camera>();
            camera.enabled=false;camera.cameraType=CameraType.Preview;camera.scene=scene;
            camera.transform.position=center+(forward+right*.12f+up*.055f).normalized*bodyScale*2.78f;
            camera.transform.rotation=Quaternion.LookRotation(center-camera.transform.position,up);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.26f,.28f,.35f,1f);
            camera.fieldOfView=31;camera.nearClipPlane=bodyScale*.04f;camera.farClipPlane=bodyScale*12f;
            camera.allowHDR=false;camera.allowMSAA=true;
            var yaw=avatar.transform.eulerAngles.y;
            AddLight(scene,"Key",new Vector3(30,yaw+195,0),new Color(1,.94f,.89f),1.03f);
            AddLight(scene,"Fill",new Vector3(5,yaw+145,0),new Color(.84f,.92f,1),.62f);
            AddLight(scene,"Rim",new Vector3(40,yaw+12,0),new Color(.91f,.94f,1),.48f);
            rt=RenderTexture.GetTemporary(Size,Size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            camera.targetTexture=rt;
            camera.Render();
            RenderTexture.active=rt;
            image=new Texture2D(Size,Size,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Size,Size),0,0);
            var px=image.GetPixels32();var bg=px[0];int visible=0;
            foreach(var q in px)if(Math.Abs(q.r-bg.r)+Math.Abs(q.g-bg.g)+Math.Abs(q.b-bg.b)>36)visible++;
            if(visible<Size*Size/30)throw new InvalidOperationException("Render was blank or the avatar was outside the frame.");
            File.WriteAllBytes(Png(guid),image.EncodeToPNG());
            camera.targetTexture=null;
        }finally{
            RenderTexture.active=oldRT;
            if(image)Object.DestroyImmediate(image);
            if(rt)RenderTexture.ReleaseTemporary(rt);
            if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}