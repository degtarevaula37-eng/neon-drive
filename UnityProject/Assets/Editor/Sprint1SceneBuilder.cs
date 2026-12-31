#if UNITY_EDITOR
using System.IO;
using NeonDrive.Graphics;
using NeonDrive.Input;
using NeonDrive.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonDrive.Editor
{
    public static class Sprint1SceneBuilder
    {
        private const string Root = "Assets/NeonDriveGenerated";
        [MenuItem("RacingGame/Build Sprint 1 Scene")]
        public static void Build()
        {
            EnsureFolder("Assets/NeonDriveGenerated");
            EnsureFolder("Assets/NeonDriveGenerated/Textures");
            var pbr = TextureAtlasGenerator.GenerateAsphalt();
            SaveTexture(pbr.Albedo, Root + "/Textures/Asphalt_Albedo.png");
            SaveTexture(pbr.Normal, Root + "/Textures/Asphalt_Normal.png");
            SaveTexture(pbr.MetallicSmoothness, Root + "/Textures/Asphalt_MetallicSmoothness.png");
            var marking = TextureAtlasGenerator.GenerateLaneMarking();
            SaveTexture(marking, Root + "/Textures/Road_Marking_Dashed.png");
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.22f, .28f, .38f);
            RenderSettings.ambientEquatorColor = new Color(.12f, .14f, .2f);
            RenderSettings.ambientGroundColor = new Color(.035f, .04f, .06f);

            var roadMaterial = new Material(FindLitShader()) { name = "MAT_Asphalt_PBR" };
            roadMaterial.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Asphalt_Albedo.png")); roadMaterial.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Asphalt_Albedo.png"));
            roadMaterial.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Asphalt_Normal.png"));
            roadMaterial.EnableKeyword("_NORMALMAP"); roadMaterial.SetFloat("_Metallic", .08f); roadMaterial.SetFloat("_Glossiness", .38f); roadMaterial.SetFloat("_Smoothness", .38f);
            var normalImporter = AssetImporter.GetAtPath(Root + "/Textures/Asphalt_Normal.png") as TextureImporter;\n            if (normalImporter != null) { normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.SaveAndReimport(); }\n            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road_Track"; road.transform.position = new Vector3(0, -.2f, 25); road.transform.localScale = new Vector3(16, .35f, 180);
            road.GetComponent<Renderer>().sharedMaterial = roadMaterial;

            var lineMaterial = new Material(FindLitShader()); lineMaterial.color = new Color(.9f, .92f, .82f); lineMaterial.SetColor("_EmissionColor", new Color(.08f, .08f, .06f)); lineMaterial.EnableKeyword("_EMISSION");
            for (int z = -60; z < 110; z += 12)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "Lane_Dash"; line.transform.position = new Vector3(0, .005f, z);
                line.transform.localScale = new Vector3(.16f, .025f, 5f); line.GetComponent<Renderer>().sharedMaterial = lineMaterial;
                Object.DestroyImmediate(line.GetComponent<Collider>());
            }

            var car = BuildCar();
            var inputObject = new GameObject("MobileInputManager");
            var input = inputObject.AddComponent<MobileInputManager>();
            var controller = car.AddComponent<ArcadeCarController>();
            controller.FrontLeft = car.transform.Find("WheelCollider_FL").GetComponent<WheelCollider>();
            controller.FrontRight = car.transform.Find("WheelCollider_FR").GetComponent<WheelCollider>();
            controller.RearLeft = car.transform.Find("WheelCollider_RL").GetComponent<WheelCollider>();
            controller.RearRight = car.transform.Find("WheelCollider_RR").GetComponent<WheelCollider>();
            controller.FrontLeftVisual = car.transform.Find("WheelVisual_FL");
            controller.FrontRightVisual = car.transform.Find("WheelVisual_FR");
            controller.RearLeftVisual = car.transform.Find("WheelVisual_RL");
            controller.RearRightVisual = car.transform.Find("WheelVisual_RR");
            controller.Layout = DriveLayout.RearWheelDrive;
            var driver = car.AddComponent<CarInputBridge>();
            driver.Controller = controller; driver.InputManager = input;

            BuildHud(inputObject);
            var cameraObject = new GameObject("Main Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.fieldOfView = 65f; cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<FollowCarCamera>().Target = car.transform;
            cameraObject.transform.position = car.transform.position + new Vector3(0, 5, 9);
            var sunObject = new GameObject("Directional Light");
            var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.25f; sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>(); eventSystem.AddComponent<StandaloneInputModule>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/NeonDriveGenerated/Sprint1_Drive.unity");
            Selection.activeGameObject = car;
            Debug.Log("NEON DRIVE Sprint 1 scene created. Press Play to drive.");
        }

        private static GameObject BuildCar()
        {
            var car = new GameObject("PlayerCar");
            car.transform.position = new Vector3(0, .8f, 0);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body"; body.transform.SetParent(car.transform, false);
            body.transform.localPosition = new Vector3(0, .58f, 0); body.transform.localScale = new Vector3(1.9f, .55f, 3.8f);
            var paint = new Material(Shader.Find("Standard")); paint.color = new Color(.02f, .65f, .78f); paint.SetFloat("_Metallic", .72f); paint.SetFloat("_Glossiness", .88f); paint.SetFloat("_Smoothness", .88f);
            body.GetComponent<Renderer>().sharedMaterial = paint;

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin"; cabin.transform.SetParent(car.transform, false);
            cabin.transform.localPosition = new Vector3(0, 1.12f, .05f); cabin.transform.localScale = new Vector3(1.45f, .62f, 1.7f);
            var glassMaterial = new Material(Shader.Find("Standard")); glassMaterial.color = new Color(.04f, .1f, .16f); glassMaterial.SetFloat("_Metallic", .35f); glassMaterial.SetFloat("_Glossiness", .9f); glassMaterial.SetFloat("_Smoothness", .9f); cabin.GetComponent<Renderer>().sharedMaterial = glassMaterial;

            Vector3[] positions = { new Vector3(-.98f, .35f, -1.22f), new Vector3(.98f, .35f, -1.22f), new Vector3(-.98f, .35f, 1.22f), new Vector3(.98f, .35f, 1.22f) };
            string[] suffix = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
            {
                var wcObject = new GameObject("WheelCollider_" + suffix[i]);
                wcObject.transform.SetParent(car.transform, false); wcObject.transform.localPosition = positions[i];
                var wc = wcObject.AddComponent<WheelCollider>(); wc.radius = .36f; wc.mass = 20f; wc.suspensionDistance = .18f;
                var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                visual.name = "WheelVisual_" + suffix[i]; visual.transform.SetParent(car.transform, false);
                visual.transform.localPosition = positions[i]; visual.transform.localRotation = Quaternion.Euler(0, 0, 90);
                visual.transform.localScale = new Vector3(.72f, .22f, .72f);
                var tireMaterial = new Material(Shader.Find("Standard")); tireMaterial.color = new Color(.055f, .06f, .075f); tireMaterial.SetFloat("_Glossiness", .3f); tireMaterial.SetFloat("_Smoothness", .3f); visual.GetComponent<Renderer>().sharedMaterial = tireMaterial;
                Object.DestroyImmediate(visual.GetComponent<Collider>());
            }
            return car;
        }

        private static void BuildHud(GameObject inputObject)
        {
            var canvasObject = new GameObject("MobileHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            AddButton(canvasObject.transform, "LEFT", new Vector2(.08f, .16f), MobileControl.Left);
            AddButton(canvasObject.transform, "RIGHT", new Vector2(.18f, .16f), MobileControl.Right);
            AddButton(canvasObject.transform, "BRAKE", new Vector2(.76f, .16f), MobileControl.Brake);
            AddButton(canvasObject.transform, "GAS", new Vector2(.9f, .16f), MobileControl.Throttle);
            AddButton(canvasObject.transform, "DRIFT", new Vector2(.78f, .34f), MobileControl.Handbrake);
            AddButton(canvasObject.transform, "NITRO", new Vector2(.91f, .34f), MobileControl.Nitro);
        }

        private static void AddButton(Transform parent, string label, Vector2 anchor, MobileControl control)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(MobileControlButton));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(145, 125);
            var image = go.GetComponent<Image>(); image.color = new Color(.02f, .55f, .68f, .72f);
            go.GetComponent<MobileControlButton>().Control = control;
            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.GetComponent<Text>(); text.text = label; text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); text.fontSize = 24; text.color = Color.white;
            var textRect = textGo.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
        }

        private static Shader FindLitShader()\n        {\n            Shader shader = Shader.Find("Universal Render Pipeline/Lit");\n            return shader != null ? shader : Shader.Find("Standard");\n        }\n\n        private static void SaveTexture(Texture2D texture, string path)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

}
#endif
