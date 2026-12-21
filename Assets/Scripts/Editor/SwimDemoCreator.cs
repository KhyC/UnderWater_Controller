using UnityEditor;
using UnityEngine;

public static class SwimDemoCreator
{
    private const float FloorY = -6f;
    private const string AvatarPath = "Assets/Meshes/Avatar.fbx";
    private const float AvatarScale = 1f;
    private const float AvatarYawOffset = 180f;

    [MenuItem("Tools/Underwater Controller/Create Swimmer Demo")]
    private static void CreateSwimmerDemo()
    {
        TryDestroy("SeaCreature");
        TryDestroy("Greybox");

        Material creatureMaterial = CreateMaterial("GreyboxCreature", new Color(0.75f, 0.78f, 0.82f));
        Material environmentMaterial = CreateMaterial("GreyboxEnvironment", new Color(0.45f, 0.47f, 0.5f));
        Material markerMaterial = CreateMaterial("GreyboxMarkers", new Color(0.3f, 0.55f, 0.7f));

        GameObject creature = CreateCreature(creatureMaterial);
        SwimController swimmer = creature.GetComponent<SwimController>();
        CreateEnvironment(environmentMaterial, markerMaterial);

        Camera cam = Camera.main;
        GameObject cameraObject;
        if (cam != null)
        {
            cameraObject = cam.gameObject;
        }
        else
        {
            cameraObject = new GameObject("Swim Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 2f, -8f);
            cameraObject.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(cameraObject, "Create Swimmer Demo");
        }

        if (cameraObject.GetComponent<AudioListener>() == null) cameraObject.AddComponent<AudioListener>();
        SwimCameraRig rig = cameraObject.GetComponent<SwimCameraRig>();
        if (rig == null) rig = cameraObject.AddComponent<SwimCameraRig>();

        SerializedObject swimmerSo = new SerializedObject(swimmer);
        swimmerSo.FindProperty("cameraTransform").objectReferenceValue = cameraObject.transform;
        swimmerSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject rigSo = new SerializedObject(rig);
        rigSo.FindProperty("target").objectReferenceValue = creature.transform;
        rigSo.FindProperty("swimmer").objectReferenceValue = swimmer;
        rigSo.FindProperty("distance").floatValue = 7f;
        rigSo.FindProperty("heightOffset").floatValue = 0.5f;
        rigSo.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = creature;
    }

    private static GameObject CreateCreature(Material material)
    {
        GameObject root = new GameObject("SeaCreature");
        Undo.RegisterCreatedObjectUndo(root, "Create Swimmer Demo");

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.freezeRotation = true;
        body.linearDamping = 1.2f;

        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.size = new Vector3(2.4f, 0.5f, 2.8f);

        root.AddComponent<SwimController>();
        root.AddComponent<SwimHaptics>();

        GameObject visual = new GameObject("CreatureVisual");
        visual.transform.SetParent(root.transform, false);

        GameObject avatarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath);
        if (avatarPrefab != null)
        {
            GameObject avatar = Object.Instantiate(avatarPrefab);
            avatar.name = "AvatarModel";
            avatar.transform.SetParent(visual.transform, false);
            avatar.transform.localPosition = Vector3.zero;
            avatar.transform.localRotation = Quaternion.Euler(0f, AvatarYawOffset, 0f);
            avatar.transform.localScale = Vector3.one * AvatarScale;
            root.AddComponent<SwimSecondaryMotion>();
        }
        else
        {
            CreateVisual(PrimitiveType.Sphere, "Body", visual.transform, Vector3.zero, new Vector3(1.2f, 0.18f, 0.9f), Vector3.zero, material);
            CreateVisual(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 0f, 1f), new Vector3(0.55f, 0.14f, 0.7f), Vector3.zero, material);
            CreateVisual(PrimitiveType.Cube, "FinLeft", visual.transform, new Vector3(-1.15f, 0f, -0.15f), new Vector3(1.5f, 0.06f, 0.6f), new Vector3(0f, -20f, 0f), material);
            CreateVisual(PrimitiveType.Cube, "FinRight", visual.transform, new Vector3(1.15f, 0f, -0.15f), new Vector3(1.5f, 0.06f, 0.6f), new Vector3(0f, 20f, 0f), material);
            CreateVisual(PrimitiveType.Cube, "Tail", visual.transform, new Vector3(0f, 0f, -1.4f), new Vector3(0.08f, 0.05f, 1.6f), Vector3.zero, material);
        }

        return root;
    }

    private static void CreateEnvironment(Material environmentMaterial, Material markerMaterial)
    {
        GameObject root = new GameObject("Greybox");
        Undo.RegisterCreatedObjectUndo(root, "Create Swimmer Demo");
        Transform parent = root.transform;

        CreateSolid(PrimitiveType.Plane, "SeaFloor", parent, new Vector3(0f, FloorY, 0f), new Vector3(6f, 1f, 6f), Vector3.zero, environmentMaterial);

        CreateSolid(PrimitiveType.Cylinder, "PillarA", parent, new Vector3(9f, FloorY + 3f, 4f), new Vector3(1.6f, 3f, 1.6f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cylinder, "PillarB", parent, new Vector3(-11f, FloorY + 4f, 7f), new Vector3(2f, 4f, 2f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cylinder, "PillarC", parent, new Vector3(4f, FloorY + 5f, -13f), new Vector3(1.2f, 5f, 1.2f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cylinder, "PillarD", parent, new Vector3(-7f, FloorY + 2f, -9f), new Vector3(2.4f, 2f, 2.4f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cube, "RockA", parent, new Vector3(14f, FloorY + 1f, -6f), new Vector3(3f, 2f, 2.5f), new Vector3(0f, 30f, 0f), environmentMaterial);

        CreateSolid(PrimitiveType.Cube, "ArchLeft", parent, new Vector3(-3f, FloorY + 4.5f, -12f), new Vector3(1f, 9f, 1f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cube, "ArchRight", parent, new Vector3(3f, FloorY + 4.5f, -12f), new Vector3(1f, 9f, 1f), Vector3.zero, environmentMaterial);
        CreateSolid(PrimitiveType.Cube, "ArchTop", parent, new Vector3(0f, 3.5f, -12f), new Vector3(7f, 1f, 1f), Vector3.zero, environmentMaterial);

        CreateGate(parent, "GateA", new Vector3(7f, 1f, -3f), Vector3.zero, 1.5f, markerMaterial);
        CreateGate(parent, "GateB", new Vector3(-6f, -2f, 5f), new Vector3(0f, 45f, 0f), 1.5f, markerMaterial);
        CreateGate(parent, "GateC", new Vector3(0f, 4f, 6f), new Vector3(90f, 0f, 0f), 1.5f, markerMaterial);

        CreateSolid(PrimitiveType.Sphere, "FloatA", parent, new Vector3(3f, 3f, 2f), Vector3.one, Vector3.zero, markerMaterial);
        CreateSolid(PrimitiveType.Sphere, "FloatB", parent, new Vector3(-4f, 1.5f, -4f), new Vector3(1.5f, 1.5f, 1.5f), Vector3.zero, markerMaterial);
        CreateSolid(PrimitiveType.Sphere, "FloatC", parent, new Vector3(0f, -3f, 7f), Vector3.one, Vector3.zero, markerMaterial);
    }

    private static void CreateGate(Transform parent, string name, Vector3 position, Vector3 euler, float size, Material material)
    {
        GameObject gate = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(gate, "Create Swimmer Demo");
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = position;
        gate.transform.localEulerAngles = euler;

        float t = 0.15f;
        CreateSolid(PrimitiveType.Cube, name + "_Top", gate.transform, new Vector3(0f, size, 0f), new Vector3(size * 2f, t, t), Vector3.zero, material);
        CreateSolid(PrimitiveType.Cube, name + "_Bottom", gate.transform, new Vector3(0f, -size, 0f), new Vector3(size * 2f, t, t), Vector3.zero, material);
        CreateSolid(PrimitiveType.Cube, name + "_Left", gate.transform, new Vector3(-size, 0f, 0f), new Vector3(t, size * 2f, t), Vector3.zero, material);
        CreateSolid(PrimitiveType.Cube, name + "_Right", gate.transform, new Vector3(size, 0f, 0f), new Vector3(t, size * 2f, t), Vector3.zero, material);
    }

    private static GameObject CreateSolid(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Vector3 euler, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        Undo.RegisterCreatedObjectUndo(obj, "Create Swimmer Demo");
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.transform.localEulerAngles = euler;

        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        return obj;
    }

    private static void CreateVisual(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Vector3 euler, Material material)
    {
        GameObject obj = CreateSolid(type, name, parent, position, scale, euler, material);
        Collider col = obj.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
    }

    private static Material CreateMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.name = name;
        material.SetColor("_BaseColor", color);
        return material;
    }

    private static void TryDestroy(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);
    }
}
