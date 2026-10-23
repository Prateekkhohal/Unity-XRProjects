#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace WheelChangeTrainer.EditorTools
{
    /// <summary>
    /// Tools > Wheel Change Trainer > Build Wheel Change Demo
    /// Builds a fully wired, playable wheel-change training scene from primitives.
    /// Swap primitive visuals for CC0 models afterwards: keep the root objects & components, replace child meshes.
    /// </summary>
    public static class WheelChangeDemoBuilder
    {
        const string Root = "Assets/WheelChangeTrainer";
        const string Gen = Root + "/Generated";
        const string MatDir = Gen + "/Materials";

        static readonly string[] NutIds = { "lug_nut_1", "lug_nut_2", "lug_nut_3", "lug_nut_4", "lug_nut_5" };
        static readonly string[] StarPattern = { "lug_nut_1", "lug_nut_3", "lug_nut_5", "lug_nut_2", "lug_nut_4" };

        static Dictionary<string, Material> s_Mats;
        static Mesh s_CylinderMesh;

        [MenuItem("Tools/Wheel Change Trainer/Build Wheel Change Demo", priority = 1)]
        public static void Build()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro needed",
                    "Import TMP Essentials first:\nWindow > TextMeshPro > Import TMP Essential Resources\n\nThen run this builder again.", "OK");
                return;
            }

            if (Object.FindFirstObjectByType<XROrigin>() == null)
            {
                bool go = EditorUtility.DisplayDialog("No XR Origin in scene",
                    "Add an XR rig before testing:\nXR Interaction Toolkit Samples > Starter Assets (+ Hands Interaction Demo)\nDrag 'XR Origin (XR Rig)' into the scene at (-0.6, 0, -1.2).\n\nBuild the training content anyway?",
                    "Build anyway", "Cancel");
                if (!go) return;
            }

            var existing = GameObject.Find("WheelChangeTraining");
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Rebuild?", "A WheelChangeTraining object already exists. Replace it?", "Replace", "Cancel")) return;
                Undo.DestroyObjectImmediate(existing);
            }

            EnsureFolder(MatDir);
            EnsureFolder("Assets/StreamingAssets/procedures");
            CreateMaterials();
            s_CylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);

            var branding = LoadOrCreate<BrandingConfig>(Gen + "/Branding.asset");
            var procedure = CreateProcedure();

            if (Object.FindFirstObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            var root = new GameObject("WheelChangeTraining");
            Undo.RegisterCreatedObjectUndo(root, "Build Wheel Change Demo");

            // ---------------------------------------------------------- environment
            var env = Child(root.transform, "Environment");
            var floor = Prim(PrimitiveType.Plane, "Floor", env, new Vector3(0, 0, 0), Vector3.zero, new Vector3(2, 1, 2), M("floor"));
            floor.isStatic = true;

            // ---------------------------------------------------------- vehicle
            var vehicle = Child(root.transform, "Vehicle");
            vehicle.position = new Vector3(0, 0, 1.0f);
            var vBody = vehicle.gameObject.AddComponent<Rigidbody>();
            vBody.isKinematic = true;
            vBody.interpolation = RigidbodyInterpolation.Interpolate;

            Prim(PrimitiveType.Cube, "Body", vehicle, new Vector3(0, 0.75f, 0), Vector3.zero, new Vector3(4f, 0.8f, 1.6f), M("body"));
            Prim(PrimitiveType.Cube, "Cabin", vehicle, new Vector3(0.2f, 1.45f, 0), Vector3.zero, new Vector3(2.2f, 0.6f, 1.5f), M("glass"));
            foreach (var p in new[] { new Vector3(1.25f, 0.34f, -0.86f), new Vector3(-1.25f, 0.34f, 0.86f), new Vector3(1.25f, 0.34f, 0.86f) })
                Prim(PrimitiveType.Cylinder, "DecorWheel", vehicle, p, new Vector3(90, 0, 0), new Vector3(0.66f, 0.04f, 0.66f), M("tyre"), false);

            var hub = Child(vehicle, "FrontLeftHub");
            hub.localPosition = new Vector3(-1.25f, 0.34f, -0.82f);
            hub.localRotation = Quaternion.Euler(-90, 0, 0); // hub +Y points at the technician (-Z)
            Prim(PrimitiveType.Cylinder, "HubFace", hub, new Vector3(0, -0.02f, 0), Vector3.zero, new Vector3(0.16f, 0.02f, 0.16f), M("steel"), false);

            var threadStarts = new Transform[5];
            const float pcdRadius = 0.05715f; // 5 x 114.3
            for (int k = 0; k < 5; k++)
            {
                float a = (90f + k * 72f) * Mathf.Deg2Rad;
                var local = new Vector3(Mathf.Cos(a) * pcdRadius, 0, Mathf.Sin(a) * pcdRadius);
                Prim(PrimitiveType.Cylinder, $"Stud_{k + 1}", hub, local + new Vector3(0, 0.06f, 0), Vector3.zero, new Vector3(0.012f, 0.06f, 0.012f), M("steel"), false);
                var ts = Child(hub, $"ThreadStart_{k + 1}");
                ts.localPosition = local + new Vector3(0, 0.115f, 0);
                threadStarts[k] = ts;
            }

            var hubSocketT = Child(hub, "HubSocket");
            hubSocketT.localPosition = new Vector3(0, 0.04f, 0);
            var hubSocket = MakeSocket(hubSocketT.gameObject, "hub_socket", "Wheel hub", 0.16f, Vector3.zero, null, new[] { "wheel" });

            // Inspection point on the damaged tyre
            var inspT = Child(vehicle, "TyreInspectionPoint");
            inspT.localPosition = new Vector3(-1.25f, 0.1f, -0.93f);
            inspT.gameObject.AddComponent<TrainingId>().Configure("inspect_flat_tyre", "Damaged tyre");
            // Solid (not trigger) so XRI rays hit it with default trigger settings.
            var inspCol = inspT.gameObject.AddComponent<SphereCollider>();
            inspCol.radius = 0.05f;
            var inspMarker = Prim(PrimitiveType.Sphere, "Marker", inspT, Vector3.zero, Vector3.zero, Vector3.one * 0.035f, M("accent"), false);
            var inspProgress = Prim(PrimitiveType.Sphere, "Progress", inspT, Vector3.zero, Vector3.zero, Vector3.one * 0.07f, M("success"), false);
            var inspectable = inspT.gameObject.AddComponent<Inspectable>();
            Set(inspectable, "finding", "Sidewall puncture, tyre deflated. Wheel must be replaced with the spare.");
            Set(inspectable, "progressVisual", inspProgress.transform);
            Set(inspectable, "hideWhenInspected", inspMarker.gameObject);
            inspT.gameObject.AddComponent<Highlightable>();

            // ---------------------------------------------------------- jack point + drop zone (on the ground, not on the vehicle)
            var jackPointT = Child(root.transform, "JackPoint");
            jackPointT.position = new Vector3(-0.75f, 0f, 0.05f);
            Prim(PrimitiveType.Cylinder, "Marker", jackPointT, new Vector3(0, 0.002f, 0), Vector3.zero, new Vector3(0.35f, 0.002f, 0.5f), M("accent"), false);
            var jackPoint = MakeSocket(jackPointT.gameObject, "jack_point", "Jack point", 0.25f, new Vector3(0, 0.08f, 0), new[] { "floor_jack" }, null);

            var dropT = Child(root.transform, "TyreDropZone");
            dropT.position = new Vector3(-2.3f, 0.045f, -0.3f);
            Prim(PrimitiveType.Cylinder, "Marker", dropT, new Vector3(0, -0.042f, 0), Vector3.zero, new Vector3(0.8f, 0.002f, 0.8f), M("accent"), false);
            MakeSocket(dropT.gameObject, "tyre_drop_zone", "Wheel drop zone", 0.35f, new Vector3(0, 0.08f, 0), null, new[] { "wheel" });

            // ---------------------------------------------------------- jack
            var jack = BuildJack(root.transform, vehicle, jackPoint, out var liftJack);

            // ---------------------------------------------------------- wheels
            var flat = BuildWheel(root.transform, "FlatTyre", "flat_tyre", "Damaged wheel", hubSocketT.position, hubSocketT.rotation, M("tyre_flat"));
            var spare = BuildWheel(root.transform, "SpareTyre", "spare_tyre", "Spare wheel", new Vector3(-0.55f, 0.045f, -0.45f), Quaternion.identity, M("tyre"));
            hubSocket.startingSelectedInteractable = flat;

            // ---------------------------------------------------------- lug nuts
            var nuts = new List<Fastener>();
            for (int k = 0; k < 5; k++)
                nuts.Add(BuildNut(root.transform, k, threadStarts[k], hubSocket, liftJack));

            foreach (var w in new[] { flat, spare })
            {
                var so = new SerializedObject(w);
                var list = so.FindProperty("lockingFasteners");
                list.arraySize = nuts.Count;
                for (int i = 0; i < nuts.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = nuts[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------------------------------------------------- tool cart + tools
            var cart = Prim(PrimitiveType.Cube, "ToolCart", root.transform, new Vector3(0.55f, 0.4f, -0.35f), Vector3.zero, new Vector3(0.7f, 0.8f, 0.45f), M("dark"));
            cart.isStatic = true;

            BuildWrench(root.transform, "LugWrench_19mm", "lug_wrench_19", "19 mm lug wrench", "19mm", 0.34f,
                new Vector3(0.35f, 0.9f, -0.25f), M("tool"), WrenchTool.DriveMode.Manual, 200f, false, 0f, "19 mm");
            BuildWrench(root.transform, "LugWrench_17mm", "lug_wrench_17", "17 mm lug wrench", "17mm", 0.3f,
                new Vector3(0.45f, 0.9f, -0.47f), M("dark_steel"), WrenchTool.DriveMode.Manual, 180f, false, 0f, "17 mm");
            BuildWrench(root.transform, "TorqueWrench", "torque_wrench", "Torque wrench", "19mm", 0.45f,
                new Vector3(0.62f, 0.9f, -0.2f), M("torque"), WrenchTool.DriveMode.Ratchet, 220f, true, 110f, null);

            // ---------------------------------------------------------- managers
            var managers = Child(root.transform, "Managers");
            var feedback = managers.gameObject.AddComponent<FeedbackManager>();
            var manager = managers.gameObject.AddComponent<TrainingManager>();
            var telemetry = managers.gameObject.AddComponent<TelemetryClient>();
            managers.gameObject.AddComponent<HandGestureDetector>();
            Set(manager, "procedure", procedure);
            Set(manager, "branding", branding);
            Set(telemetry, "config", branding);

            var arrow = BuildHintArrow(root.transform);
            Set(manager, "hintArrow", arrow);

            // ---------------------------------------------------------- UI
            BuildInstructionPanel(root.transform, new Vector3(-0.7f, 1.72f, 0.12f));
            BuildResultsPanel(root.transform, new Vector3(-0.7f, 1.72f, 0.1f));

            // ---------------------------------------------------------- control pedestal
            var ped = Prim(PrimitiveType.Cube, "ControlPedestal", root.transform, new Vector3(0.1f, 0.5f, -0.95f), Vector3.zero, new Vector3(0.45f, 1f, 0.25f), M("dark"));
            ped.isStatic = true;
            float topY = 1.0f;
            BuildButton(root.transform, "Btn_Guided", "btn_guided", "GUIDED", new Vector3(-0.05f, topY, -0.95f), M("success"), manager.StartGuided);
            BuildButton(root.transform, "Btn_Assessment", "btn_assess", "ASSESS", new Vector3(0.05f, topY, -0.95f), M("primary"), manager.StartAssessment);
            BuildButton(root.transform, "Btn_Hint", "btn_hint", "HINT", new Vector3(0.15f, topY, -0.95f), M("accent"), manager.RequestHint);
            BuildButton(root.transform, "Btn_Restart", "btn_restart", "RESTART", new Vector3(0.25f, topY, -0.95f), M("error"), manager.RestartSession);

            // ---------------------------------------------------------- JSON export (for AI-authored procedures)
            File.WriteAllText("Assets/StreamingAssets/procedures/wheel_change.json", ProcedureJsonLoader.ToJson(procedure));
            AssetDatabase.Refresh();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            Debug.Log("[WheelChangeTrainer] Wheel change demo built. Place your XR Origin at (-0.6, 0, -1.2) facing +Z and press Play.");
        }

        // ================================================================== builders

        static PartSocket MakeSocket(GameObject go, string id, string display, float radius, Vector3 center, string[] ids, string[] types)
        {
            go.AddComponent<TrainingId>().Configure(id, display);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;
            col.center = center;
            var socket = go.AddComponent<PartSocket>();
            if (ids != null) Set(socket, "acceptedPartIds", ids);
            if (types != null) Set(socket, "acceptedPartTypes", types);
            go.AddComponent<Highlightable>();
            return socket;
        }

        static PartInteractable BuildWheel(Transform parent, string name, string id, string display, Vector3 pos, Quaternion rot, Material tyreMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);

            var tyre = Prim(PrimitiveType.Cylinder, "Tyre", go.transform, Vector3.zero, Vector3.zero, new Vector3(0.66f, 0.04f, 0.66f), tyreMat, false);
            var mc = tyre.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = s_CylinderMesh;
            mc.convex = true;
            Prim(PrimitiveType.Cylinder, "Rim", go.transform, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.042f, 0.42f), M("rim"), false);
            Prim(PrimitiveType.Cylinder, "CentreCap", go.transform, new Vector3(0, 0.043f, 0), Vector3.zero, new Vector3(0.12f, 0.003f, 0.12f), M("steel"), false);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 18f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            go.AddComponent<TrainingId>().Configure(id, display);
            var part = go.AddComponent<PartInteractable>();
            part.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            part.selectMode = InteractableSelectMode.Multiple;
            part.useDynamicAttach = true;
            Set(part, "partType", "wheel");
            Set(part, "heavy", true);
            Set(part, "lockedMessage", "Remove all lug nuts before pulling the wheel.");
            go.AddComponent<Highlightable>();
            return part;
        }

        static Fastener BuildNut(Transform parent, int k, Transform threadStart, PartSocket hubSocket, ActuatorBase jack)
        {
            var go = new GameObject($"LugNut_{k + 1}");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(threadStart.position, threadStart.rotation);

            Prim(PrimitiveType.Cylinder, "Nut", go.transform, Vector3.zero, Vector3.zero, new Vector3(0.022f, 0.01f, 0.022f), M("steel"), false);
            Prim(PrimitiveType.Cube, "Flat", go.transform, new Vector3(0, 0.0105f, 0), Vector3.zero, new Vector3(0.006f, 0.001f, 0.018f), M("dark"), false);
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.016f;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.useDynamicAttach = true;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;

            go.AddComponent<TrainingId>().Configure(NutIds[k], $"Lug nut {k + 1}");
            var fastener = go.AddComponent<Fastener>();
            var twist = go.AddComponent<FastenerTwistInteractable>();
            twist.enabled = false;
            go.AddComponent<Highlightable>();

            Set(fastener, "threadStart", threadStart);
            Set(fastener, "threadLength", 0.02f);
            Set(fastener, "turnsToSeat", 3f);
            Set(fastener, "engageFaceOffset", 0.01f);
            Set(fastener, "initialState", (int)FastenerState.Tight);
            Set(fastener, "requiresPartIn", hubSocket);
            Set(fastener, "sizeId", "19mm");
            Set(fastener, "targetTorque", 110f);
            Set(fastener, "maxTorque", 140f);
            Set(fastener, "spinsWhenActuatorAbove", jack);
            Set(fastener, "grab", grab);
            Set(fastener, "twist", twist);
            return fastener;
        }

        static PartInteractable BuildJack(Transform parent, Transform vehicle, PartSocket jackPoint, out LiftJack liftJack)
        {
            var go = new GameObject("FloorJack");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0.2f, 0f, -0.55f);

            var baseCube = Prim(PrimitiveType.Cube, "Base", go.transform, new Vector3(0, 0.05f, 0), Vector3.zero, new Vector3(0.22f, 0.1f, 0.45f), M("jack"));
            var saddle = Prim(PrimitiveType.Cube, "Saddle", go.transform, new Vector3(0, 0.12f, 0.18f), Vector3.zero, new Vector3(0.08f, 0.03f, 0.08f), M("steel"), false);
            Prim(PrimitiveType.Cube, "Arm", go.transform, new Vector3(0, 0.1f, 0.06f), new Vector3(-10, 0, 0), new Vector3(0.06f, 0.04f, 0.24f), M("jack"), false);

            // Pump handle (lever)
            var handle = Child(go.transform, "PumpHandle");
            handle.localPosition = new Vector3(0, 0.1f, -0.2f);
            Prim(PrimitiveType.Cylinder, "Grip", handle, new Vector3(0, 0, -0.3f), new Vector3(90, 0, 0), new Vector3(0.03f, 0.3f, 0.03f), M("steel"));
            handle.gameObject.AddComponent<TrainingId>().Configure("jack_handle", "Jack pump handle");
            var handleRot = handle.gameObject.AddComponent<RotaryInteractable>();
            Set(handleRot, "mode", (int)RotaryInteractable.Mode.Lever);
            Set(handleRot, "localAxis", Vector3.right);
            Set(handleRot, "minAngle", 0f);
            Set(handleRot, "maxAngle", 70f);
            Set(handleRot, "startAngle", 70f);
            handle.gameObject.AddComponent<Highlightable>();

            // Release valve (knob)
            var valve = Child(go.transform, "ReleaseValve");
            valve.localPosition = new Vector3(0.08f, 0.1f, -0.23f);
            Prim(PrimitiveType.Cylinder, "Knob", valve, Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.04f, 0.012f, 0.04f), M("error"), false);
            var vcol = valve.gameObject.AddComponent<SphereCollider>();
            vcol.radius = 0.03f;
            valve.gameObject.AddComponent<TrainingId>().Configure("jack_valve", "Jack release valve");
            var valveRot = valve.gameObject.AddComponent<RotaryInteractable>();
            Set(valveRot, "mode", (int)RotaryInteractable.Mode.Knob);
            Set(valveRot, "localAxis", Vector3.forward);
            Set(valveRot, "minAngle", 0f);
            Set(valveRot, "maxAngle", 180f);
            Set(valveRot, "startAngle", 0f);
            valve.gameObject.AddComponent<Highlightable>();

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 8f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            go.AddComponent<TrainingId>().Configure("floor_jack", "Floor jack");
            liftJack = go.AddComponent<LiftJack>();
            Set(liftJack, "pumpHandle", handleRot);
            Set(liftJack, "releaseValve", valveRot);
            Set(liftJack, "liftTarget", vehicle);
            Set(liftJack, "liftSaddle", saddle.transform);
            Set(liftJack, "requiredPlacement", jackPoint);

            var part = go.AddComponent<PartInteractable>();
            part.colliders.Clear();
            part.colliders.Add(baseCube.GetComponent<Collider>()); // handle & valve colliders belong to their own interactables
            part.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            part.useDynamicAttach = true;
            Set(part, "partType", "jack");
            Set(part, "lockWhileActuatorAbove", liftJack);
            Set(part, "lockedMessage", "Lower the vehicle before moving the jack.");
            go.AddComponent<Highlightable>();
            return part;
        }

        static WrenchTool BuildWrench(Transform parent, string name, string id, string display, string size, float length,
            Vector3 pos, Material mat, WrenchTool.DriveMode mode, float maxTorque, bool torqueWrench, float click, string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Prim(PrimitiveType.Cylinder, "Handle", go.transform, new Vector3(length * 0.5f, 0, 0), new Vector3(0, 0, 90), new Vector3(0.022f, length * 0.5f, 0.022f), mat);
            Prim(PrimitiveType.Cylinder, "Socket", go.transform, new Vector3(0, -0.03f, 0), Vector3.zero, new Vector3(0.032f, 0.03f, 0.032f), M("steel"));
            var head = Child(go.transform, "SocketHead");
            head.localPosition = new Vector3(0, -0.06f, 0);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = torqueWrench ? 1.6f : 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            go.AddComponent<TrainingId>().Configure(id, display);
            var tool = go.AddComponent<WrenchTool>();
            tool.useDynamicAttach = true;
            Set(tool, "sizeId", size);
            Set(tool, "socketHead", head);
            Set(tool, "driveMode", (int)mode);
            Set(tool, "maxTorque", maxTorque);
            Set(tool, "isTorqueWrench", torqueWrench);
            Set(tool, "clickTorque", click);

            if (torqueWrench)
            {
                var readout = Label(go.transform, "Readout", new Vector3(length * 0.55f, 0.02f, 0), new Vector2(0.12f, 0.05f), "0 Nm");
                Set(tool, "readout", readout);
            }
            else if (!string.IsNullOrEmpty(label))
            {
                Label(go.transform, "SizeLabel", new Vector3(length * 0.55f, 0.02f, 0), new Vector2(0.08f, 0.03f), label);
            }

            go.AddComponent<Highlightable>();
            return tool;
        }

        static void BuildButton(Transform parent, string name, string id, string text, Vector3 pos, Material mat, UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Prim(PrimitiveType.Cylinder, "Base", go.transform, new Vector3(0, 0.005f, 0), Vector3.zero, new Vector3(0.075f, 0.005f, 0.075f), M("dark_steel"), false);
            var cap = Prim(PrimitiveType.Cylinder, "Cap", go.transform, new Vector3(0, 0.02f, 0), Vector3.zero, new Vector3(0.058f, 0.012f, 0.058f), mat, false);
            Label(go.transform, "Label", new Vector3(0, 0.002f, -0.065f), new Vector2(0.09f, 0.025f), text);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.07f, 0.04f, 0.07f);
            col.center = new Vector3(0, 0.02f, 0);

            go.AddComponent<TrainingId>().Configure(id, text);
            var btn = go.AddComponent<TrainingButton>();
            Set(btn, "pressVisual", cap.transform);
            Set(btn, "pokeLocalPoint", new Vector3(0, 1f, 0));
            UnityEventTools.AddPersistentListener(btn.onPressed, action);
            go.AddComponent<Highlightable>();
        }

        static HintArrow BuildHintArrow(Transform parent)
        {
            var go = new GameObject("HintArrow");
            go.transform.SetParent(parent, false);
            var visual = Child(go.transform, "Visual");
            Prim(PrimitiveType.Sphere, "Orb", visual, Vector3.zero, Vector3.zero, Vector3.one * 0.03f, M("accent"), false);
            Prim(PrimitiveType.Cylinder, "Stem", visual, new Vector3(0, -0.035f, 0), Vector3.zero, new Vector3(0.008f, 0.02f, 0.008f), M("accent"), false);
            var arrow = go.AddComponent<HintArrow>();
            Set(arrow, "visual", visual);
            visual.gameObject.SetActive(false);
            return arrow;
        }

        static void BuildInstructionPanel(Transform parent, Vector3 pos)
        {
            var canvas = WorldCanvas(parent, "InstructionPanel", pos, new Vector2(900, 560));
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)content.transform);

            var bg = Img(content.transform, "Background", Vector2.zero, new Vector2(900, 560), new Color(0.07f, 0.08f, 0.1f, 0.92f));
            var accent = Img(content.transform, "AccentBar", new Vector2(0, 262), new Vector2(900, 36), new Color(0.11f, 0.47f, 0.95f));

            var header = Text(content.transform, "Header", new Vector2(0, 262), new Vector2(860, 36), 22, TextAlignmentOptions.Center, FontStyles.Bold);
            var counter = Text(content.transform, "StepCounter", new Vector2(-300, 210), new Vector2(260, 44), 26, TextAlignmentOptions.Left);
            var score = Text(content.transform, "Score", new Vector2(0, 210), new Vector2(340, 44), 24, TextAlignmentOptions.Center);
            var timer = Text(content.transform, "Timer", new Vector2(300, 210), new Vector2(260, 44), 26, TextAlignmentOptions.Right);
            var title = Text(content.transform, "Title", new Vector2(0, 150), new Vector2(840, 64), 40, TextAlignmentOptions.Left, FontStyles.Bold);
            var instr = Text(content.transform, "Instruction", new Vector2(0, 30), new Vector2(840, 170), 28, TextAlignmentOptions.TopLeft);
            var hint = Text(content.transform, "Hint", new Vector2(0, -105), new Vector2(840, 90), 24, TextAlignmentOptions.TopLeft, FontStyles.Italic);
            var alert = Text(content.transform, "Alert", new Vector2(0, -190), new Vector2(840, 70), 26, TextAlignmentOptions.Center, FontStyles.Bold);

            Img(content.transform, "ProgressBg", new Vector2(0, -250), new Vector2(840, 14), new Color(1, 1, 1, 0.12f));
            var fill = Img(content.transform, "ProgressFill", new Vector2(-420, -250), new Vector2(840, 14), new Color(0.11f, 0.47f, 0.95f));
            var fr = fill.rectTransform;
            fr.pivot = new Vector2(0, 0.5f);
            fr.anchoredPosition = new Vector2(-420, -250);

            var panel = canvas.gameObject.AddComponent<InstructionPanel>();
            Set(panel, "contentRoot", content);
            Set(panel, "headerText", header);
            Set(panel, "stepCounterText", counter);
            Set(panel, "timerText", timer);
            Set(panel, "scoreText", score);
            Set(panel, "titleText", title);
            Set(panel, "instructionText", instr);
            Set(panel, "hintText", hint);
            Set(panel, "alertText", alert);
            Set(panel, "progressFill", fr);
            Set(panel, "panelBackground", bg);
            Set(panel, "accentBar", accent);
        }

        static void BuildResultsPanel(Transform parent, Vector3 pos)
        {
            var canvas = WorldCanvas(parent, "ResultsPanel", pos, new Vector2(900, 620));
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)content.transform);

            Img(content.transform, "Background", Vector2.zero, new Vector2(900, 620), new Color(0.07f, 0.08f, 0.1f, 0.95f));
            var headline = Text(content.transform, "Headline", new Vector2(0, 260), new Vector2(860, 70), 48, TextAlignmentOptions.Center, FontStyles.Bold);
            var score = Text(content.transform, "Score", new Vector2(0, 185), new Vector2(860, 80), 28, TextAlignmentOptions.Center);
            var steps = Text(content.transform, "Steps", new Vector2(-200, -60), new Vector2(460, 400), 18, TextAlignmentOptions.TopLeft);
            var mistakes = Text(content.transform, "Mistakes", new Vector2(240, -60), new Vector2(400, 400), 18, TextAlignmentOptions.TopLeft);

            var panel = canvas.gameObject.AddComponent<ResultsPanel>();
            Set(panel, "root", content);
            Set(panel, "headlineText", headline);
            Set(panel, "scoreText", score);
            Set(panel, "stepsText", steps);
            Set(panel, "mistakesText", mistakes);
        }

        // ================================================================== procedure

        static ProcedureDefinition CreateProcedure()
        {
            string path = Gen + "/WheelChange_Procedure.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<ProcedureDefinition>();
            p.procedureId = "wheel_change_v1";
            p.title = "Roadside wheel change";
            p.description = "Replace a punctured front-left wheel with the spare, following workshop safety practice and torque specification (110 Nm, star pattern).";
            p.strictOrder = true;

            p.steps = new List<StepDefinition>
            {
                Step("inspect", "Inspect the damaged tyre", StepCompletion.Inspect,
                    "Point at the marker on the front-left tyre and hold until the inspection completes.",
                    "Aim your hand ray (or fingertip) at the glowing marker near the bottom of the tyre.",
                    new[] { "inspect_flat_tyre" }),

                Step("pick_wrench", "Pick up the correct lug wrench", StepCompletion.GrabPart,
                    "The lug nuts are 19 mm. Take the matching wrench from the tool cart.",
                    "The 17 mm wrench will not fit these nuts.",
                    new[] { "lug_wrench_19" }),

                Step("break_loose", "Break the lug nuts loose", StepCompletion.LoosenFasteners,
                    "With the wheel still on the ground, fit the wrench on each nut and turn anti-clockwise until it cracks loose. Do not remove them yet.",
                    "Push the socket onto a nut, then swing the handle anti-clockwise. You'll hear a crack.",
                    NutIds),

                Step("place_jack", "Position the floor jack", StepCompletion.PlacePart,
                    "Slide the jack under the marked jack point behind the front wheel.",
                    "Carry the jack by its base and drop it onto the yellow marker under the car.",
                    new[] { "floor_jack" }, socket: "jack_point"),

                Step("raise", "Raise the vehicle", StepCompletion.ActuatorValue,
                    "Pump the jack handle with full up-and-down strokes until the wheel clears the ground.",
                    "Release valve must be closed. Full strokes only: all the way up, then all the way down.",
                    new[] { "floor_jack" }, value: 0.8f, tol: 0.02f,
                    highlight: new[] { "jack_handle", "floor_jack" }),

                Step("remove_nuts", "Remove the lug nuts", StepCompletion.RemoveFasteners,
                    "Spin each nut off by hand or with the wrench. Keep them somewhere safe.",
                    "Grab a loosened nut and roll your wrist anti-clockwise.",
                    NutIds),

                Step("remove_wheel", "Remove the damaged wheel", StepCompletion.PlacePart,
                    "Lift the wheel off the hub with both hands and place it in the drop zone.",
                    "It's heavy: use two hands. Drop zone is the yellow circle to your left.",
                    new[] { "flat_tyre" }, socket: "tyre_drop_zone"),

                Step("fit_spare", "Fit the spare wheel", StepCompletion.PlacePart,
                    "Lift the spare and seat it onto the hub studs.",
                    "Line the wheel up with the hub and let go when the ghost preview appears.",
                    new[] { "spare_tyre" }, socket: "hub_socket"),

                Step("thread", "Hand-start the lug nuts", StepCompletion.ThreadFasteners,
                    "Push each nut onto a stud and turn it clockwise by hand to start the thread. Never start nuts with a tool.",
                    "Hold the nut flat against the stud tip until it clicks on, then twist clockwise.",
                    NutIds),

                Step("snug", "Snug the nuts in a star pattern", StepCompletion.TightenFasteners,
                    "Tighten each nut to snug (about 20 Nm) in a star pattern while the wheel is raised.",
                    "Criss-cross: 1, 3, 5, 2, 4. Each nut opposite the last one.",
                    StarPattern, value: 20f, tol: 1f, pattern: true),

                Step("lower", "Lower the vehicle", StepCompletion.ActuatorValue,
                    "Twist the jack release valve open slowly until the tyre is fully on the ground.",
                    "The red knob on the jack. Twist it anti-clockwise.",
                    new[] { "floor_jack" }, value: 0f, tol: 0.01f, lessOrEqual: true,
                    highlight: new[] { "jack_valve" }),

                Step("torque", "Torque to specification", StepCompletion.TightenFasteners,
                    "Use the torque wrench (set to 110 Nm) on every nut in the star pattern. Stop at the click.",
                    "Pull smoothly until it clicks. Going past the click over-torques the stud.",
                    StarPattern, value: 110f, tol: 3f, tool: "torque_wrench", pattern: true),

                Step("stow_jack", "Remove and stow the jack", StepCompletion.RemovePart,
                    "Pull the jack out from under the vehicle.",
                    "Grab the jack base and move it away from the jack point.",
                    new[] { "floor_jack" }, socket: "jack_point"),
            };

            AssetDatabase.CreateAsset(p, path);
            AssetDatabase.SaveAssets();
            return p;
        }

        static StepDefinition Step(string id, string title, StepCompletion c, string instruction, string hint, string[] targets,
            string socket = null, float value = 0f, float tol = 0f, bool lessOrEqual = false, string tool = null, bool pattern = false,
            string[] highlight = null)
        {
            return new StepDefinition
            {
                stepId = id,
                title = title,
                completion = c,
                instruction = instruction,
                hint = hint,
                targetIds = targets,
                socketId = socket,
                requiredValue = value,
                tolerance = tol,
                comparisonLessOrEqual = lessOrEqual,
                requiredToolId = tool,
                enforcePattern = pattern,
                maxScore = 100,
                highlightIds = highlight ?? Array.Empty<string>()
            };
        }

        // ================================================================== helpers

        static void CreateMaterials()
        {
            s_Mats = new Dictionary<string, Material>();
            Make("floor", new Color(0.35f, 0.36f, 0.38f), 0f, 0.2f);
            Make("body", new Color(0.12f, 0.32f, 0.62f), 0.3f, 0.7f);
            Make("glass", new Color(0.15f, 0.2f, 0.25f), 0.1f, 0.9f);
            Make("tyre", new Color(0.08f, 0.08f, 0.08f), 0f, 0.25f);
            Make("tyre_flat", new Color(0.12f, 0.07f, 0.07f), 0f, 0.2f);
            Make("rim", new Color(0.7f, 0.72f, 0.75f), 0.9f, 0.7f);
            Make("steel", new Color(0.75f, 0.76f, 0.78f), 1f, 0.6f);
            Make("dark_steel", new Color(0.3f, 0.31f, 0.33f), 0.9f, 0.5f);
            Make("dark", new Color(0.15f, 0.16f, 0.18f), 0.2f, 0.4f);
            Make("tool", new Color(0.85f, 0.85f, 0.88f), 1f, 0.75f);
            Make("torque", new Color(0.1f, 0.1f, 0.12f), 0.6f, 0.6f);
            Make("jack", new Color(0.8f, 0.12f, 0.1f), 0.4f, 0.55f);
            Make("accent", new Color(1f, 0.74f, 0.1f), 0f, 0.5f, true);
            Make("success", new Color(0.2f, 0.8f, 0.4f), 0f, 0.5f, true);
            Make("primary", new Color(0.11f, 0.47f, 0.95f), 0f, 0.5f, true);
            Make("error", new Color(0.9f, 0.2f, 0.2f), 0f, 0.5f, true);
        }

        static void Make(string key, Color color, float metallic, float smoothness, bool glow = false)
        {
            string path = $"{MatDir}/M_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            mat.EnableKeyword("_EMISSION"); // lets Highlightable pulse emission
            mat.SetColor("_EmissionColor", glow ? color * 0.6f : Color.black);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            s_Mats[key] = mat;
        }

        static Material M(string key) => s_Mats[key];

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 scale, Material mat, bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var tmp = GameObject.CreatePrimitive(type);
            var mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
            return mesh;
        }

        static TextMeshPro Label(Transform parent, string name, Vector3 localPos, Vector2 size, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90, 0, 0); // lies flat, readable from above
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = size;
            t.text = text;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.05f;
            t.fontSizeMax = 2f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            return t;
        }

        static Canvas WorldCanvas(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.position = pos;
            rt.localScale = Vector3.one * 0.001f;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            return canvas;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Image Img(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI Text(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = fontSize;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.text = "";
            return t;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Sets a private [SerializeField] by name.</summary>
        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"[WheelChangeTrainer] Field '{field}' not found on {target.GetType().Name}.");
                return;
            }

            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case string s: p.stringValue = s; break;
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case Vector3 v: p.vector3Value = v; break;
                case string[] arr:
                    p.arraySize = arr.Length;
                    for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).stringValue = arr[k];
                    break;
                case Object o: p.objectReferenceValue = o; break;
                default: Debug.LogError($"[WheelChangeTrainer] Unsupported value type for '{field}': {value.GetType()}"); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
