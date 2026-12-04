using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public partial class NinjaRecoveryWindow : EditorWindow
{
    [Serializable] class Catalog { public Model[] models; }
    [Serializable] class Pose { public float[] t,q,s; }
    [Serializable] class Node : Pose { public string name,path; public int parent; }
    [Serializable] class Model {
        public string id,name,note,sourceCab,sourceOffset,sourceMesh;
        public bool main,originalHierarchy;
        public int vertices,indices,bones,textureBytes,meshNode;
        public Node[] nodes; public int[] joints; public Pose mesh; public float[] color;
        public ClipRef[] clips; public Jutsu[] jutsus;
    }
    [Serializable] class ClipRef {
        public string state,name,pathId,file,status;
        public float fps,duration; public int tracks,missing,invalid; public int[] accepted;
    }
    [Serializable] class Jutsu { public string id,motion,plugins,times,status; public string[] states; }
    [Serializable] class Nac { public string name,cab,path_id; public Track[] tracks; }
    [Serializable] class Track { public string channel,path; public int count,stride_f32,offset,pre,post,rotation_order; }

    Catalog catalog; int selected; bool includeClips=true, principalOnly=false; string query="";
    Vector2 scroll;
    static string ProjectDir => Directory.GetParent(Application.dataPath).FullName;
    static string DataDir
    {
        get
        {
            var configuredPath = Environment.GetEnvironmentVariable("HERO10_DATA_DIR");
            return string.IsNullOrWhiteSpace(configuredPath)
                ? Path.Combine(ProjectDir, "NinjaData")
                : Path.GetFullPath(Path.Combine(ProjectDir, configuredPath));
        }
    }
    const string Output="Assets/GeneratedHero10CloudModels";

    [MenuItem("Ninja/Reconstruir personagens")]
    static void Open() { GetWindow<NinjaRecoveryWindow>("Ninja - montagem"); }
    void OnEnable() {
        try { catalog=JsonUtility.FromJson<Catalog>(File.ReadAllText(Path.Combine(DataDir,"catalogo.json"))); }
        catch(Exception ex) { Debug.LogError(ex); }
    }
    void OnGUI() {
        EditorGUILayout.LabelField("Ninja - reconstrução de modelos",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Cria Mesh, Material, SkinnedMeshRenderer, prefabs, AnimationClips e AnimatorControllers a partir dos dados recuperados. Clipes e associações de jutsu são experimentais; ver CSVs.",MessageType.Info);
        if(catalog==null || catalog.models==null) { if(GUILayout.Button("Reabrir catálogo")) OnEnable(); return; }
        query=EditorGUILayout.TextField("Buscar por nome ou ID",query);
        principalOnly=EditorGUILayout.Toggle("Somente registros principais",principalOnly);
        includeClips=EditorGUILayout.Toggle("Gerar animações",includeClips);
        var list=catalog.models.Where(m=>(!principalOnly||m.main)&&(m.id.Contains(query)||m.name.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
        if(list.Length==0) { EditorGUILayout.LabelField("Nenhum registro"); return; }
        selected=Mathf.Clamp(selected,0,list.Length-1);
        selected=EditorGUILayout.Popup("Personagem",selected,list.Select(m=>m.name+" ["+m.id+"]").ToArray());
        var model=list[selected];
        EditorGUILayout.LabelField("Ossos: "+model.bones+"   Clipes: "+model.clips.Length);
        EditorGUILayout.LabelField(model.note,EditorStyles.wordWrappedLabel);
        if(GUILayout.Button("Montar personagem selecionado")) Build(new[]{model});
        if(GUILayout.Button("Montar todos os resultados ("+list.Length+")"))
            if(EditorUtility.DisplayDialog("Gerar assets","A importação de muitos clipes pode ocupar bastante espaço e tempo. Os arquivos já existentes não serão sobrescritos.","Montar","Cancelar")) Build(list);
        if(GUILayout.Button("Abrir cena de teste deste personagem")) Preview(model);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var jt in model.jutsus) EditorGUILayout.LabelField(jt.id+" "+jt.motion+" • "+jt.status,EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }
    static void Folder(string path) {
        if(AssetDatabase.IsValidFolder(path)) return;
        string parent=Path.GetDirectoryName(path).Replace('\\','/');
        Folder(parent); AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    static byte[] Entry(ZipArchive z,string name) {
        var e=z.GetEntry(name); if(e==null) throw new FileNotFoundException(name);
        using(var s=e.Open()) using(var ms=new MemoryStream()) {s.CopyTo(ms);return ms.ToArray();}
    }
    static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);
    static Quaternion Q(float[] a)=>new Quaternion(a[0],a[1],a[2],a[3]);
    static void Apply(Transform t,Pose p) { t.localPosition=V(p.t);t.localRotation=Q(p.q);t.localScale=V(p.s); }
    static Vector3 Read3(BinaryReader br)=>new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
    static T Asset<T>(T obj,string path) where T:UnityEngine.Object {
        T old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old!=null) { DestroyImmediate(obj);return old; }
        AssetDatabase.CreateAsset(obj,path); return obj;
    }
    void Build(Model[] list) {
        Folder(Output); int success=0;var logs=new List<string>();
        try {
            using(var mz=ZipFile.OpenRead(Path.Combine(DataDir,"modelos.zip")))
            using(var az=ZipFile.OpenRead(Path.Combine(DataDir,"animacoes.zip"))) {
                for(int i=0;i<list.Length;i++) {
                    var m=list[i];
                    if(EditorUtility.DisplayCancelableProgressBar("Montando modelos",m.id+" "+m.name,(float)i/list.Length)) break;
                    try { BuildModel(m,mz,az,includeClips); success++; logs.Add(m.id+" OK (importação, não validação visual)"); }
                    catch(Exception ex) { logs.Add(m.id+" ERRO "+ex); Debug.LogError(m.id+" "+ex); }
                }
            }
        } finally {
            EditorUtility.ClearProgressBar(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            File.WriteAllLines(Path.Combine(DataDir,"resultado_importacao.txt"),logs);
            Debug.Log("Ninja: "+success+" modelos processados; confira resultado_importacao.txt e a cena de teste.");
        }
    }
    static void BuildModel(Model m,ZipArchive mz,ZipArchive az,bool withClips) {
        string dir=Output+"/"+m.id;Folder(dir);
        string prefabPath=dir+"/Personagem.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)!=null) {
            Debug.LogWarning("Prefab existente preservado: "+prefabPath+"; use uma pasta nova ou apague o prefab gerado para reconstruir.");
            return;
        }
        GameObject root=new GameObject(m.id+"_"+m.name);
        try {
            var tr=new Transform[m.nodes.Length];
            for(int i=0;i<tr.Length;i++) {
                var n=m.nodes[i];var go=new GameObject(n.name);
                tr[i]=go.transform;tr[i].SetParent(n.parent<0?root.transform:tr[n.parent],false);Apply(tr[i],n);
            }
            Mesh mesh=new Mesh{name=m.id+"_Mesh",indexFormat=m.vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            byte[] textureBytes;
            using(var br=new BinaryReader(new MemoryStream(Entry(mz,m.id+".bin")))) {
                var pos=new Vector3[m.vertices];var normals=new Vector3[m.vertices];var uv=new Vector2[m.vertices];var idx=new int[m.indices];
                for(int i=0;i<pos.Length;i++)pos[i]=Read3(br);
                for(int i=0;i<normals.Length;i++)normals[i]=Read3(br);
                for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(br.ReadSingle(),br.ReadSingle());
                for(int i=0;i<idx.Length;i++)idx[i]=br.ReadInt32();
                mesh.vertices=pos;mesh.normals=normals;mesh.uv=uv;mesh.triangles=idx;
                if(m.bones>0) {
                    var weights=new BoneWeight[m.vertices];
                    for(int i=0;i<weights.Length;i++) {
                        weights[i].boneIndex0=br.ReadInt32();weights[i].boneIndex1=br.ReadInt32();
                        weights[i].boneIndex2=br.ReadInt32();weights[i].boneIndex3=br.ReadInt32();
                    }
                    for(int i=0;i<weights.Length;i++) {
                        weights[i].weight0=br.ReadSingle();weights[i].weight1=br.ReadSingle();
                        weights[i].weight2=br.ReadSingle();weights[i].weight3=br.ReadSingle();
                    }
                    var bind=new Matrix4x4[m.bones];
                    for(int i=0;i<bind.Length;i++)for(int c=0;c<4;c++)for(int r=0;r<4;r++)bind[i][r,c]=br.ReadSingle();
                    mesh.boneWeights=weights;mesh.bindposes=bind;
                }
                textureBytes=br.ReadBytes(m.textureBytes);
                if(textureBytes.Length!=m.textureBytes || br.BaseStream.Position!=br.BaseStream.Length) throw new InvalidDataException("Comprimento do modelo");
            }
            mesh.RecalculateBounds();
            mesh=Asset(mesh,dir+"/Mesh.asset");
            Shader shader=Shader.Find("Standard");
            if(shader==null) shader=Shader.Find("Unlit/Texture");
            if(shader==null) throw new InvalidOperationException("Shader do Built-in Render Pipeline ausente");
            Material mat=new Material(shader){name=m.id+"_Material"};
            mat.color=new Color(m.color[0],m.color[1],m.color[2],m.color[3]);
            if(textureBytes.Length>0) {
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!ImageConversion.LoadImage(tex,textureBytes))throw new InvalidDataException("PNG inválido");
                tex=Asset(tex,dir+"/Textura.asset");mat.mainTexture=tex;
            }
            mat=Asset(mat,dir+"/Material.mat");
            GameObject body;
            if(m.meshNode>=0) body=tr[m.meshNode].gameObject;
            else { body=new GameObject("__RecoveredBody"); body.transform.SetParent(root.transform,false);Apply(body.transform,m.mesh); }
            if(m.bones>0) {
                var smr=body.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh=mesh;smr.sharedMaterial=mat;smr.bones=m.joints.Select(i=>tr[i]).ToArray();
                // Use renderer-relative skinning; root bone remains unset for the imported hierarchy.
                smr.updateWhenOffscreen=true;smr.localBounds=mesh.bounds;
            } else {
                body.AddComponent<MeshFilter>().sharedMesh=mesh;
                body.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            var preview=root.AddComponent<NinjaRecoveredPreview>();
            preview.entityId=m.id;preview.entityName=m.name;preview.importNote=m.note;
            var available=new List<ClipRef>();
            if(withClips && m.clips.Length>0) {
                string clipsDir=dir+"/Clips";Folder(clipsDir);
                string controllerPath=dir+"/Animator.controller";
                var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if(ac==null)ac=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var machine=ac.layers[0].stateMachine; bool idleSelected=false;
                foreach(var cr in m.clips) {
                    string cp=clipsDir+"/"+cr.state+".anim";
                    try {
                        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
                        if(clip==null) clip=Asset(BuildClip(cr,az,m.sourceCab),cp);
                        var state=machine.states.FirstOrDefault(st=>st.state.name==cr.state).state;
                        if(state==null)state=machine.AddState(cr.state);
                        state.motion=clip;available.Add(cr);
                        if(cr.name=="idle" && !idleSelected) {machine.defaultState=state;idleSelected=true;}
                    }catch(Exception ex){Debug.LogWarning(m.id+" "+cr.name+": "+ex.Message);}
                }
                if(available.Count>0) {
                    var animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=ac;animator.applyRootMotion=false;
                    animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                }
                EditorUtility.SetDirty(ac);
            }
            preview.states=available.Select(c=>c.state).ToArray();
            preview.clipNames=available.Select(c=>c.name+" ["+c.status+"]").ToArray();
            var stateSet=new HashSet<string>(preview.states);
            var js=m.jutsus.Where(a=>a.states!=null && a.states.Length==1 && stateSet.Contains(a.states[0])).ToArray();
            preview.jutsuLabels=js.Select(a=>a.id+" / "+a.motion+" (candidato)").ToArray();
            preview.jutsuStates=js.Select(a=>a.states[0]).ToArray();
            PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
        } finally {DestroyImmediate(root);}
    }
    static AnimationClip BuildClip(ClipRef cr,ZipArchive az,string expectedCab) {
        byte[] data=Entry(az,cr.file);
        var bindings=new List<EditorCurveBinding>();var curves=new List<AnimationCurve>();
        using(var br=new BinaryReader(new MemoryStream(data))) {
            int len=br.ReadInt32();
            if(len<=0 || len>data.Length-4)throw new InvalidDataException("NAC header");
            var md=JsonUtility.FromJson<Nac>(System.Text.Encoding.UTF8.GetString(br.ReadBytes(len)));
            if(md.cab!=expectedCab || md.path_id!=cr.pathId)throw new InvalidDataException("Identidade do clipe");
            long start=4L+len;
            foreach(int ti in cr.accepted) {
                var t=md.tracks[ti];int dim=t.channel=="rotation"?4:3;
                string prop=t.channel=="rotation"?"m_LocalRotation":t.channel=="translation"?"m_LocalPosition":t.channel=="scale"?"m_LocalScale":"localEulerAnglesRaw";
                var keys=new Keyframe[dim][];for(int c=0;c<dim;c++)keys[c]=new Keyframe[t.count];
                br.BaseStream.Position=start+t.offset;
                var v=new float[dim];var a=new float[dim];var b=new float[dim];var wi=new float[dim];var wo=new float[dim];
                for(int i=0;i<t.count;i++) {
                    float time=br.ReadSingle();
                    for(int c=0;c<dim;c++)v[c]=br.ReadSingle();
                    for(int c=0;c<dim;c++)a[c]=br.ReadSingle();
                    for(int c=0;c<dim;c++)b[c]=br.ReadSingle();
                    int weighted=br.ReadInt32();
                    for(int c=0;c<dim;c++)wi[c]=br.ReadSingle();
                    for(int c=0;c<dim;c++)wo[c]=br.ReadSingle();
                    for(int c=0;c<dim;c++) {
                        var k=new Keyframe(time,v[c],a[c],b[c],wi[c],wo[c]);
                        k.weightedMode=(WeightedMode)(weighted&3);keys[c][i]=k;
                    }
                }
                for(int c=0;c<dim;c++) {
                    bindings.Add(EditorCurveBinding.FloatCurve(t.path,typeof(Transform),prop+"."+"xyzw"[c]));
                    curves.Add(new AnimationCurve(keys[c]));
                }
            }
        }
        var result=new AnimationClip{name=cr.name+"_"+cr.state,frameRate=cr.fps>0?cr.fps:30f};
        AnimationUtility.SetEditorCurves(result,bindings.ToArray(),curves.ToArray());
        result.EnsureQuaternionContinuity();
        // Loop flag is a preview choice only; original controller transitions are not recovered.
        if(cr.name=="idle"||cr.name=="run"||cr.name=="stay") {
            var settings=AnimationUtility.GetAnimationClipSettings(result);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(result,settings);
        }
        return result;
    }
    static void Preview(Model m) {
        string path=Output+"/"+m.id+"/Personagem.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null){EditorUtility.DisplayDialog("Ninja","Monte o personagem primeiro.","OK");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var rr=go.GetComponentsInChildren<Renderer>();Bounds bounds=new Bounds(go.transform.position,Vector3.one);
        if(rr.Length>0){bounds=rr[0].bounds;foreach(var x in rr)bounds.Encapsulate(x.bounds);}
        float size=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z,0.5f);
        var camera=new GameObject("Camera").AddComponent<Camera>();
        camera.tag="MainCamera";camera.transform.position=bounds.center+new Vector3(size*.6f,size*.2f,-size*2.4f);
        camera.transform.LookAt(bounds.center);camera.nearClipPlane=.01f;camera.farClipPlane=size*20f+10f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.19f);
        var sun=new GameObject("Luz").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.3f;sun.transform.rotation=Quaternion.Euler(35,-30,0);
        RenderSettings.ambientLight=new Color(.6f,.6f,.6f);
        Selection.activeGameObject=go;EditorSceneManager.MarkSceneDirty(scene);
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Cena de teste criada. Pressione Play para selecionar os clipes; salve a cena se desejar.");
    }
}
