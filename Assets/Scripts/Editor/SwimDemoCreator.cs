using UnityEditor;
using UnityEngine;

public static class SwimDemoCreator
{
    [MenuItem("Tools/Underwater Controller/Create Swimmer Demo")]
    private static void CreateSwimmerDemo()
    {
        GameObject creature = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        creature.name = "SeaCreature";
        Undo.RegisterCreatedObjectUndo(creature, "Create Swimmer Demo");

        Rigidbody body = creature.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.freezeRotation = true;
        body.linearDamping = 1.2f;

        SwimController swimmer = creature.AddComponent<SwimController>();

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
            cameraObject.transform.position = new Vector3(0f, 2f, -6f);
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
        rigSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Sea Floor";
        floor.transform.position = new Vector3(0f, -6f, 0f);
        floor.transform.localScale = new Vector3(4f, 1f, 4f);
        Undo.RegisterCreatedObjectUndo(floor, "Create Swimmer Demo");

        Selection.activeGameObject = creature;
    }
}
