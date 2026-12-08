using System.Linq;
using UnityEditor;
using UnityEngine;

// Fabularium > Colocar Narizinho no lugar da Ellen
// 1) importa o FBX como Humanoid  2) cria o material URP  3) põe a Narizinho dentro do prefab da Ellen
public static class SetupNarizinho
{
    const string Dir = "Assets/Fabularium/Characters/Narizinho";
    const string Fbx = Dir + "/Narizinho.fbx";
    const string Tex = Dir + "/Narizinho_Albedo.png";
    const string Mat = Dir + "/Narizinho.mat";
    const string EllenPrefab = "Assets/3DGamekit/Prefabs/Characters/Ellen/Ellen.prefab";

    [MenuItem("Fabularium/Colocar Narizinho no lugar da Ellen")]
    public static void Run()
    {
        // 1. importação humanoide
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = false;
        // se o modelo mudou (ex.: novo esqueleto do Tripo/Mixamo), apaga o mapeamento antigo
        // para o Unity mapear os ossos de novo automaticamente
        var hd = imp.humanDescription;
        var nomes = new System.Collections.Generic.HashSet<string>(
            AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Transform>().Select(t => t.name));
        if (hd.human == null || hd.human.Length == 0 || hd.human.Any(h => !nomes.Contains(h.boneName)))
        {
            imp.humanDescription = new HumanDescription();
            Debug.Log("[Fabularium] Mapeamento humanoide antigo apagado; remapeando.");
        }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        Debug.Log($"[Fabularium] Avatar da Narizinho: {(avatar != null ? (avatar.isHuman && avatar.isValid ? "Humanoid OK" : "INVÁLIDO") : "não criado")}");

        // 2. material URP com a textura assada
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, Mat);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex));
        mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);

        // 3. dentro do prefab da Ellen
        var root = PrefabUtility.LoadPrefabContents(EllenPrefab);
        var old = root.transform.Find("Narizinho");
        if (old) Object.DestroyImmediate(old.gameObject);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx), root.transform);
        model.name = "Narizinho";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        var anim = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
        anim.avatar = avatar;
        anim.runtimeAnimatorController = null;

        // mesma altura da Ellen
        float hEllen = Altura(root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith("Ellen") && !r.name.Contains("Staff")));
        model.transform.localScale = Vector3.one;
        float hNar = Altura(model.GetComponentsInChildren<SkinnedMeshRenderer>());
        if (hEllen > 0 && hNar > 0) model.transform.localScale = Vector3.one * (hEllen / hNar);
        Debug.Log($"[Fabularium] Altura Ellen {hEllen:F2}, Narizinho {hNar:F2}, escala {model.transform.localScale.x:F3}");

        var copia = root.GetComponent<CopiarPoseHumanoide>() ?? root.AddComponent<CopiarPoseHumanoide>();
        copia.avatarOrigem = AvatarDaEllen(root, model.transform);
        copia.raizOrigem = root.transform;
        copia.destino = anim;

        PrefabUtility.SaveAsPrefabAsset(root, EllenPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[Fabularium] Narizinho colocada no prefab da Ellen.");
    }

    // A Ellen é "Generic": cria um avatar humanoide que só serve para ler o esqueleto dela.
    static Avatar AvatarDaEllen(GameObject root, Transform ignorar)
    {
        // preferido: uma cópia do Ellen.fbx importada como Humanoid pelo próprio Unity
        const string copia = "Assets/Fabularium/Characters/EllenLeitura/Ellen_Humanoide.fbx";
        var ci = (ModelImporter)AssetImporter.GetAtPath(copia);
        if (ci != null)
        {
            if (ci.animationType != ModelImporterAnimationType.Human)
            {
                ci.animationType = ModelImporterAnimationType.Human;
                ci.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                ci.importAnimation = false;
                ci.materialImportMode = ModelImporterMaterialImportMode.None;
                ci.SaveAndReimport();
            }
            var a = AssetDatabase.LoadAllAssetsAtPath(copia).OfType<Avatar>().FirstOrDefault();
            Debug.Log($"[Fabularium] Avatar da Ellen pelo importador: {(a != null && a.isValid && a.isHuman ? "OK" : "falhou")}");
            if (a != null && a.isValid && a.isHuman) return a;
        }
        return AvatarDaEllenManual(root, ignorar);
    }

    static Avatar AvatarDaEllenManual(GameObject root, Transform ignorar)
    {
        var map = new System.Collections.Generic.Dictionary<string, string> {
            {"Hips","Ellen_Hips"},{"Spine","Ellen_Spine"},{"Chest","Ellen_Chest"},{"UpperChest","Ellen_UpperChest"},
            {"Neck","Ellen_Neck"},{"Head","Ellen_Head"},
            {"LeftShoulder","Ellen_Left_Shoulder"},{"LeftUpperArm","Ellen_Left_UpperArm"},{"LeftLowerArm","Ellen_Left_Arm"},{"LeftHand","Ellen_Left_Hand"},
            {"RightShoulder","Ellen_Right_Shoulder"},{"RightUpperArm","Ellen_Right_UpperArm"},{"RightLowerArm","Ellen_Right_Arm"},{"RightHand","Ellen_Right_Hand"},
            {"LeftUpperLeg","Ellen_Left_UpperLeg"},{"LeftLowerLeg","Ellen_Left_LowerLeg"},{"LeftFoot","Ellen_Left_Foot"},{"LeftToes","Ellen_Left_Toes"},
            {"RightUpperLeg","Ellen_Right_UpperLeg"},{"RightLowerLeg","Ellen_Right_LowerLeg"},{"RightFoot","Ellen_Right_Foot"},{"RightToes","Ellen_Right_Toes"},
        };
        var human = map.Select(kv => { var hb = new HumanBone { humanName = HumanTrait.BoneName.First(n => n.Replace(" ", "") == kv.Key), boneName = kv.Value }; hb.limit.useDefaultValues = true; return hb; }).ToArray();
        var skel = root.GetComponentsInChildren<Transform>(true).Where(t => !t.IsChildOf(ignorar))
            .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
        var desc = new HumanDescription { human = human, skeleton = skel, upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .05f, legStretch = .05f, feetSpacing = 0, hasTranslationDoF = false };
        var av = AvatarBuilder.BuildHumanAvatar(root, desc);
        av.name = "Ellen_LeituraHumanoide";
        Debug.Log($"[Fabularium] Avatar de leitura da Ellen: valido={av.isValid} humano={av.isHuman}");
        const string path = Dir + "/Ellen_LeituraHumanoide.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(av, path);
        return av;
    }

    static float Altura(System.Collections.Generic.IEnumerable<SkinnedMeshRenderer> rs)
    {
        Bounds? b = null;
        foreach (var r in rs)
        {
            var m = r.sharedMesh; if (!m) continue;
            var lb = m.bounds;
            var c = r.rootBone ? r.rootBone : r.transform;
            // usa a malha "assada" na pose de repouso
            var baked = new Mesh(); r.BakeMesh(baked, true);
            var wb = new Bounds(r.transform.TransformPoint(baked.vertices[0]), Vector3.zero);
            foreach (var v in baked.vertices) wb.Encapsulate(r.transform.TransformPoint(v));
            Object.DestroyImmediate(baked);
            if (b == null) b = wb; else { var x = b.Value; x.Encapsulate(wb); b = x; }
        }
        return b?.size.y ?? 0;
    }
}
