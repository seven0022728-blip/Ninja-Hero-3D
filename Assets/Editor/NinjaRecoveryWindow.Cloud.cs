using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Extends the recovered importer, without replacing the character data.
public partial class NinjaRecoveryWindow
{
    const string CloudScenes = "Assets/GeneratedHero10CloudScenes";
    static readonly string[] RequiredClips = { "stand_zc", "enter", "idle" };
    static readonly string[] HeroIds = {
        "1800000000", "1800000011", "1800000017", "1800000018", "1800000001",
        "1800000008", "1800000010", "1800000003", "1800000007", "1800000002"
    };

    // Unity Build Automation: Advanced settings > Pre-Export Method.
    [MenuItem("Ninja/Preparar validacao Hero10 (Cloud)")]
    public static void PrepareHero10Cloud()
    {
#if UNITY_CLOUD_BUILD
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HERO10_DATA_DIR")))
            throw new InvalidOperationException("Configure o Pre-Build Script da fase 40 para fornecer NinjaData.");
#endif
        foreach (string file in new[] { "catalogo.json", "modelos.zip", "animacoes.zip" })
        {
            if (!File.Exists(Path.Combine(DataDir, file)))
                throw new FileNotFoundException("Forneca os dados autorizados em NinjaData ou HERO10_DATA_DIR. Arquivo ausente: " + file);
        }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var data = JsonUtility.FromJson<Catalog>(File.ReadAllText(Path.Combine(DataDir, "catalogo.json")));
        if (data == null || data.models == null || data.models.Length != HeroIds.Length)
            throw new InvalidDataException("Catalogo Hero10 ausente ou com quantidade diferente de dez.");
        var models = HeroIds.Select(id => data.models.Single(m => m.id == id)).ToArray();
        using (var mz = ZipFile.OpenRead(Path.Combine(DataDir, "modelos.zip")))
        using (var az = ZipFile.OpenRead(Path.Combine(DataDir, "animacoes.zip")))
        {
            // Check completeness before generating or deleting any assets.
            foreach (var m in models)
            {
                if (m.vertices <= 0 || m.bones <= 0 || m.textureBytes <= 8)
                    throw new InvalidDataException(m.id + ": geometria, esqueleto ou PNG ausente.");
                var bytes = Entry(mz, m.id + ".bin");
                long expected = (long)m.vertices * 64 + (long)m.indices * 4 + (long)m.bones * 64 + m.textureBytes;
                if (bytes.LongLength != expected) throw new InvalidDataException(m.id + ": tamanho do modelo incorreto.");
                int p = bytes.Length - m.textureBytes;
                byte[] png = {137,80,78,71,13,10,26,10};
                if (!bytes.Skip(p).Take(8).SequenceEqual(png)) throw new InvalidDataException(m.id + ": textura nao e PNG.");
                foreach (string clip in RequiredClips)
                {
                    var cr = m.clips.Single(c => c.name == clip);
                    if (cr.accepted == null || cr.accepted.Length == 0 || az.GetEntry(cr.file) == null)
                        throw new InvalidDataException(m.id + ": clipe ausente ou sem curvas: " + clip);
                }
            }
            // These folders are reserved for generated assets only, never original resources.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (string path in new[] { Output, CloudScenes })
                if (AssetDatabase.IsValidFolder(path) && !AssetDatabase.DeleteAsset(path))
                    throw new IOException("Nao foi possivel limpar pasta gerada: " + path);
            Folder(Output);
            Folder(CloudScenes);
            foreach (var m in models) BuildModel(m, mz, az, true);
        }
        AssetDatabase.SaveAssets();
        var scenes = new EditorBuildSettingsScene[models.Length];
        var scenePaths = models.Select((model, index) =>
            CloudScenes + "/" + index.ToString("D2") + "_" + model.id + ".unity").ToArray();
        for (int i = 0; i < models.Length; i++)
        {
            var m = models[i];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output + "/" + m.id + "/Personagem.prefab");
            if (!prefab) throw new InvalidDataException(m.id + ": prefab ausente apos importacao.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var anim = character.GetComponent<Animator>();
            if (!anim || !anim.runtimeAnimatorController) throw new InvalidDataException(m.id + ": Animator ausente.");
            foreach (var cr in m.clips.Where(c => RequiredClips.Contains(c.name)))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + "/" + m.id + "/Clips/" + cr.state + ".anim");
                if (!clip || clip.length <= 0 || !anim.runtimeAnimatorController.animationClips.Contains(clip))
                    throw new InvalidDataException(m.id + ": clipe nao integrado: " + cr.name);
            }
            var renderers = character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0 || !renderers.Any(r => r.sharedMaterial && r.sharedMaterial.mainTexture))
                throw new InvalidDataException(m.id + ": material texturizado ausente.");
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z, .5f);
            var cam = new GameObject("Diagnostic Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.position = b.center + new Vector3(0, size * .15f, -size * 2.5f);
            cam.transform.LookAt(b.center);
            cam.nearClipPlane = .01f;
            cam.farClipPlane = size * 20f + 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.12f, .15f, .19f);
            var light = new GameObject("Diagnostic Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(35, -30, 0);
            RenderSettings.ambientLight = new Color(.6f, .6f, .6f);
            var old = character.GetComponent<NinjaRecoveredPreview>();
            if (old) old.enabled = false;
            var player = character.AddComponent<Hero10CloudValidation>();
            player.presentation = m.clips.Single(c => c.name == "stand_zc").state;
            player.entrance = m.clips.Single(c => c.name == "enter").state;
            player.idle = m.clips.Single(c => c.name == "idle").state;
            player.presentationSeconds = m.clips.Single(c => c.name == "stand_zc").duration;
            player.entranceSeconds = m.clips.Single(c => c.name == "enter").duration;
            player.characterName = m.name;
            player.nextScene = scenePaths[(i + 1) % scenePaths.Length];
            string scenePath = scenePaths[i];
            if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Falha ao salvar " + scenePath);
            scenes[i] = new EditorBuildSettingsScene(scenePath, true);
        }
        ValidateHero10ImportedAnimations();
#if UNITY_CLOUD_BUILD
        EditorBuildSettings.scenes = scenes;
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ninjahero3d.game");
            EditorUserBuildSettings.buildAppBundle = false;
        }
#else
        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Where(scene => !scene.path.StartsWith(CloudScenes + "/", StringComparison.Ordinal))
            .Concat(scenes)
            .ToArray();
#endif
        AssetDatabase.SaveAssets();
        Debug.Log("Hero10: dez cenas diagnosticas preparadas. Importacao nao comprova fidelidade visual, efeitos, acessorios ou audio.");
    }
}
