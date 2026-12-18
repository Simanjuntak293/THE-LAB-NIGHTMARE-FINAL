using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using GedungE;

/// Menu: Tools > The Lab Nightmare > Spawn Monster di Titik Scene View
/// Memunculkan monster "The Shepbird" (model + rig + animasi dari Blender) di titik tengah Scene view:
///  - berpatroli di sekitar titik spawn, mengejar & menangkap pemain (SatpamAI), bergerak luwes (SatpamGerakHalus)
///  - animasi Idle / Jalan / Lari / Lumpuh (kena APAR) / Serang
/// Aset asli (source/Character_Lowpoly_UVs.fbx & tekstur) tidak diubah; model ber-rig adalah salinan turunan.
public static class PasangMonster
{
    const string FOLDER = "Assets/Models/Monster";
    public const string FBX = FOLDER + "/Monster_Shepbird.fbx";
    const string TEX = FOLDER + "/Textures/";
    const string CONTROLLER = FOLDER + "/Monster_Shepbird.controller";
    const float TINGGI = 2.1f;
    static readonly string[] KLIP_LOOP = { "Idle", "Jalan", "Lari", "Lumpuh" };

    [MenuItem("Tools/The Lab Nightmare/Spawn Monster di Titik Scene View")]
    public static void Spawn()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) { EditorUtility.DisplayDialog("Spawn Monster", "Buka jendela Scene dulu, arahkan ke tempat monster muncul.", "OK"); return; }
        if (!File.Exists(FBX)) { EditorUtility.DisplayDialog("Spawn Monster", FBX + " belum ada.", "OK"); return; }

        SiapkanImport();
        var controller = BuatController();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);

        // ---- titik spawn: tengah Scene view, jatuhkan ke tanah
        Vector3 titik = sv.pivot;
        if (Physics.Raycast(titik + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)) titik = hit.point;
        NavMeshHit nh; bool adaNavMesh = NavMesh.SamplePosition(titik, out nh, 3f, NavMesh.AllAreas);
        if (adaNavMesh) titik = nh.position;
        Vector3 hadap = sv.camera ? sv.camera.transform.forward : Vector3.forward; hadap.y = 0f;
        if (hadap.sqrMagnitude < 0.01f) hadap = Vector3.forward;

        var root = JadikanMonster(null, model, controller, titik, Quaternion.LookRotation(-hadap.normalized, Vector3.up));
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        string info = "Monster muncul di " + titik.ToString("F1") + " (6 titik patroli radius 9 m).";
        if (!adaNavMesh) info += "\n\nPERHATIAN: belum ada NavMesh di titik ini, jadi monster akan diam. Bake NavMesh dulu (Window > AI > Navigation / NavMeshSurface > Bake), lalu Play.";
        Debug.Log("[Monster] " + info.Replace("\n", " "));
        EditorUtility.DisplayDialog("Spawn Monster", info + "\n\nJangan lupa Ctrl+S.", "OK");
    }


    /// Membuat monster lengkap (AI, animasi, collider, titik patroli). 'vis' = instance model yang sudah ada di scene
    /// (mis. FBX yang diseret manual ke scene) atau null untuk membuat instance baru.
    public static GameObject JadikanMonster(GameObject visLama, GameObject model, RuntimeAnimatorController controller, Vector3 titik, Quaternion rotasi)
    {
        int nomor = Object.FindObjectsByType<MonsterAnimasi>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length + 1;
        var root = new GameObject("Monster_Shepbird_" + nomor);
        Undo.RegisterCreatedObjectUndo(root, "Spawn Monster");
        root.transform.position = titik;
        root.transform.rotation = rotasi;

        GameObject vis;
        if (visLama)
        {
            vis = visLama;
            Undo.SetTransformParent(vis.transform, root.transform, "Monster");
        }
        else vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        vis.name = "Model";
        vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;
        var b = BatasRenderer(vis);
        if (b.size.y > 0.01f && Mathf.Abs(b.size.y - TINGGI) > 0.05f) vis.transform.localScale = Vector3.one * (TINGGI / b.size.y);
        b = BatasRenderer(vis);
        vis.transform.position += new Vector3(0f, titik.y - b.min.y, 0f);
        var anim = vis.GetComponent<Animator>();
        if (anim == null) anim = vis.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        foreach (var smr in vis.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = false;

        // ---- AI (pakai SatpamAI milik game supaya bisa ditangkap & dilumpuhkan APAR)
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.45f; agent.height = TINGGI; agent.speed = 1.25f; agent.angularSpeed = 720f; agent.acceleration = 6f; agent.stoppingDistance = 0.2f;
        var cap = root.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, TINGGI / 2f, 0f); cap.height = TINGGI; cap.radius = 0.4f;

        var ai = root.AddComponent<SatpamAI>();
        var contoh = Object.FindObjectsByType<SatpamAI>(FindObjectsSortMode.None).FirstOrDefault(s => s != ai);
        if (contoh)
        {
            ai.viewRadius = contoh.viewRadius; ai.viewAngle = contoh.viewAngle; ai.obstacleMask = contoh.obstacleMask;
            ai.pengaliJarakSenter = contoh.pengaliJarakSenter; ai.pengaliJarakJongkok = contoh.pengaliJarakJongkok;
            ai.pengaliJarakMengintip = contoh.pengaliJarakMengintip; ai.radiusSuaraLari = contoh.radiusSuaraLari;
            ai.searchWaitTime = contoh.searchWaitTime; ai.catchDistance = contoh.catchDistance; ai.jarakTangkapLoker = contoh.jarakTangkapLoker;
        }
        else { ai.viewRadius = 12f; ai.viewAngle = 110f; ai.obstacleMask = 1; }

        // titik patroli melingkar di sekitar spawn
        var grupTitik = new GameObject("Titik_Patroli");
        grupTitik.transform.SetParent(root.transform.parent, false);
        Undo.RegisterCreatedObjectUndo(grupTitik, "Titik patroli monster");
        grupTitik.name = root.name + "_Titik_Patroli";
        var titikList = new List<Transform>();
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2f / 6f;
            Vector3 p = titik + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 9f;
            if (NavMesh.SamplePosition(p, out NavMeshHit h2, 5f, NavMesh.AllAreas)) p = h2.position;
            else if (Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out RaycastHit h3, 200f, ~0, QueryTriggerInteraction.Ignore)) p = h3.point;
            var t = new GameObject("Titik_" + (i + 1)).transform;
            t.SetParent(grupTitik.transform, false); t.position = p;
            titikList.Add(t);
        }
        ai.waypoints = titikList.ToArray();

        var gerak = root.AddComponent<SatpamGerakHalus>();
        gerak.animator = anim; gerak.parameterKecepatan = "Speed";
        gerak.suaraLangkah = false;           // jubah menyapu lantai: tanpa suara langkah
        gerak.senterNyala = false;
        root.AddComponent<MonsterAnimasi>().animator = anim;

        return root;
    }

    static Bounds BatasRenderer(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    // ------------------------------------------------------------------ import model, material, klip
    public static void SiapkanImport()
    {
        // tekstur normal map
        foreach (var f in Directory.GetFiles(TEX, "*_Normal.png"))
        {
            var ti = AssetImporter.GetAtPath(f.Replace('\\', '/')) as TextureImporter;
            if (ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        foreach (var nama in new[] { "Mat_Feathers_BaseAlpha.png" })
        {
            var ti = AssetImporter.GetAtPath(TEX + nama) as TextureImporter;
            if (ti && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
        }
        var imp = (ModelImporter)AssetImporter.GetAtPath(FBX);
        bool ubah = false;
        if (imp.animationType != ModelImporterAnimationType.Generic) { imp.animationType = ModelImporterAnimationType.Generic; ubah = true; }
        if (!imp.importAnimation) { imp.importAnimation = true; ubah = true; }
        foreach (var nm in new[] { "Mat_Body_Fur", "Mat_Eyes", "Mat_Skull", "Mat_Feathers", "Mat_Body_Cloth", "Mat_Leather_Belt" })
        {
            var m = BuatMaterial(nm);
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), nm);
            Object lama;
            if (!imp.GetExternalObjectMap().TryGetValue(id, out lama) || lama != m) { imp.AddRemap(id, m); ubah = true; }
        }
        if (ubah) imp.SaveAndReimport();
        // klip: nama pendek & loop
        imp = (ModelImporter)AssetImporter.GetAtPath(FBX);
        var klip = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
        bool ubahKlip = imp.clipAnimations.Length == 0;
        foreach (var c in klip)
        {
            string pendek = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
            if (c.name != pendek) { c.name = pendek; ubahKlip = true; }
            bool loop = KLIP_LOOP.Contains(pendek);
            if (c.loopTime != loop) { c.loopTime = loop; ubahKlip = true; }
        }
        if (ubahKlip) { imp.clipAnimations = klip; imp.SaveAndReimport(); }
    }

    static Material BuatMaterial(string nm)
    {
        string path = FOLDER + "/Materials/" + nm + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        bool bulu = nm == "Mat_Feathers";
        var dasar = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + (bulu ? "Mat_Feathers_BaseAlpha.png" : nm + "_Base_color.png"));
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + nm + "_Normal.png");
        var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + nm + "_Ambient_occlusion.png");
        if (dasar) { m.SetTexture("_BaseMap", dasar); m.SetTexture("_MainTex", dasar); }
        m.SetColor("_BaseColor", Color.white);
        if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (ao) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", nm == "Mat_Skull" ? 0.35f : 0.18f);
        if (bulu)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);          // dua sisi
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        if (nm == "Mat_Eyes")
        {
            var em = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + "Mat_Eyes_Emissive.png");
            if (em) { m.SetTexture("_EmissionMap", em); m.SetColor("_EmissionColor", Color.white * 2.5f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        }
        if (baru) { Directory.CreateDirectory(FOLDER + "/Materials"); AssetDatabase.CreateAsset(m, path); }
        else EditorUtility.SetDirty(m);
        return m;
    }

    public static AnimatorController BuatController()
    {
        var klip = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name, c => c);
        System.Func<string, AnimationClip> K = n => klip.TryGetValue(n, out var c) ? c : klip.Values.FirstOrDefault(x => x.name.EndsWith(n));
        if (File.Exists(CONTROLLER)) AssetDatabase.DeleteAsset(CONTROLLER);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Lumpuh", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Serang", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;

        var gerak = ac.CreateBlendTreeInController("Gerak", out BlendTree bt, 0);
        bt.blendParameter = "Speed"; bt.blendType = BlendTreeType.Simple1D; bt.useAutomaticThresholds = false;
        bt.AddChild(K("Idle"), 0f); bt.AddChild(K("Jalan"), 1.25f); bt.AddChild(K("Lari"), 3.4f);
        sm.defaultState = gerak;

        var lumpuh = sm.AddState("Lumpuh"); lumpuh.motion = K("Lumpuh");
        var t1 = sm.AddAnyStateTransition(lumpuh); t1.AddCondition(AnimatorConditionMode.If, 0, "Lumpuh"); t1.duration = 0.15f; t1.canTransitionToSelf = false;
        var t2 = lumpuh.AddTransition(gerak); t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Lumpuh"); t2.duration = 0.3f;

        var serang = sm.AddState("Serang"); serang.motion = K("Serang");
        var t3 = sm.AddAnyStateTransition(serang); t3.AddCondition(AnimatorConditionMode.If, 0, "Serang"); t3.duration = 0.1f; t3.canTransitionToSelf = false;
        var t4 = serang.AddTransition(gerak); t4.hasExitTime = true; t4.exitTime = 0.95f; t4.duration = 0.2f;
        AssetDatabase.SaveAssets();
        return ac;
    }
}
