using System.IO;
using UnityEngine;
using UnityEditor;
using VRC.Udon;
using UdonSharpEditor;

public static class ElevatorPrefabBuilder
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string PrefabPath = "Assets/Prefabs/ElevatorRig.prefab";

    [MenuItem("Tools/KershVRC/Build Elevator Rig Prefab")]
    public static void BuildPrefab()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            Debug.LogWarning("[ElevatorPrefabBuilder] Wait for compilation to finish first.");
            return;
        }

        if (!Directory.Exists(PrefabFolder))
        {
            Directory.CreateDirectory(PrefabFolder);
        }

        GameObject root = new GameObject("ElevatorRig");

        // Outside proximity trigger
        GameObject outsideZoneObj = new GameObject("OutsideProximityZone");
        outsideZoneObj.transform.SetParent(root.transform, false);
        outsideZoneObj.transform.localPosition = new Vector3(0f, 1.2f, 2.2f);
        BoxCollider outsideCol = outsideZoneObj.AddComponent<BoxCollider>();
        outsideCol.isTrigger = true;
        outsideCol.size = new Vector3(3.2f, 2.4f, 2.4f);

        // Doors parent
        GameObject doorsRoot = new GameObject("Doors");
        doorsRoot.transform.SetParent(root.transform, false);
        doorsRoot.transform.localPosition = new Vector3(0f, 0f, 1.0f);

        GameObject leftDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftDoor.name = "LeftDoor";
        leftDoor.transform.SetParent(doorsRoot.transform, false);
        leftDoor.transform.localPosition = new Vector3(-0.55f, 1.1f, 0f);
        leftDoor.transform.localScale = new Vector3(1.1f, 2.2f, 0.15f);

        GameObject rightDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightDoor.name = "RightDoor";
        rightDoor.transform.SetParent(doorsRoot.transform, false);
        rightDoor.transform.localPosition = new Vector3(0.55f, 1.1f, 0f);
        rightDoor.transform.localScale = new Vector3(1.1f, 2.2f, 0.15f);

        // Inside cab trigger
        GameObject insideZoneObj = new GameObject("InsideCabZone");
        insideZoneObj.transform.SetParent(root.transform, false);
        insideZoneObj.transform.localPosition = new Vector3(0f, 1.2f, -0.4f);
        BoxCollider insideCol = insideZoneObj.AddComponent<BoxCollider>();
        insideCol.isTrigger = true;
        insideCol.size = new Vector3(2.4f, 2.4f, 2.4f);

        // AudioSources
        AudioSource buttonSrc = CreateAudioChild(root.transform, "ButtonAudioSource", false);
        AudioSource arrivalSrc = CreateAudioChild(root.transform, "ArrivalAudioSource", false);
        AudioSource musicSrc = CreateAudioChild(root.transform, "InsideMusicSource", true);

        ElevatorController controller = outsideZoneObj.AddComponent<ElevatorController>();
        controller.leftDoor = leftDoor.transform;
        controller.rightDoor = rightDoor.transform;
        controller.leftClosedLocalPos = leftDoor.transform.localPosition;
        controller.rightClosedLocalPos = rightDoor.transform.localPosition;
        controller.outsideProximityZone = outsideCol;
        controller.buttonAudioSource = buttonSrc;
        controller.arrivalAudioSource = arrivalSrc;
        controller.insideMusicSource = musicSrc;

        if (outsideZoneObj.GetComponent<UdonBehaviour>() == null)
        {
            outsideZoneObj.AddComponent<UdonBehaviour>();
        }

        UdonSharpEditorUtility.CopyProxyToUdon(controller);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(root);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UnityEngine.Object created = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Selection.activeObject = created;
        EditorGUIUtility.PingObject(created);
        Debug.Log($"[ElevatorPrefabBuilder] Created {PrefabPath}");
    }

    private static AudioSource CreateAudioChild(Transform parent, string objName, bool loop)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 1f;
        return src;
    }
}