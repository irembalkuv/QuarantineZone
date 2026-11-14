#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuarantineZone.EditorTools
{
    /// <summary>
    /// Builds the Phase 3 scenes: Welcome (main menu), Level1_Streets (tutorial level) and GameOver.
    /// Menu: Quarantine Zone > Build Level 1 (all scenes)
    /// </summary>
    public static class Level1Builder
    {
        const string ScenesDir = "Assets/Scenes";
        const string GenDir = "Assets/Generated";
        static Font fTitle, fUI, fNote, fMono;

        // ------------------------------------------------------------------ entry
        [MenuItem("Quarantine Zone/Build Level 1 (all scenes)")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(GenDir); EnsureFolder(ScenesDir);
            fTitle = A<Font>("Assets/Fonts/BlackOpsOne-Regular.ttf");
            fUI = A<Font>("Assets/Fonts/Oswald.ttf");
            fNote = A<Font>("Assets/Fonts/SpecialElite-Regular.ttf");
            fMono = A<Font>("Assets/Fonts/ShareTechMono-Regular.ttf");

            var zombieAC = BuildZombieController();
            var bottle = BuildThrowable("loot_bottle", "Throwable_Bottle", "sfx_bottle_break", true);
            var can = BuildThrowable("loot_can", "Throwable_Can", "sfx_can_clank", false);

            BuildWelcome();
            BuildGameOver();
            BuildLevel1(zombieAC, bottle, can);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + "/Welcome.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Level1_Streets.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/GameOver.unity", true),
            };
            PlayerSettings.productName = "Quarantine Zone";
            PlayerSettings.companyName = "Quarantine Zone Team";
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenesDir + "/Level1_Streets.unity");
            EditorUtility.DisplayDialog("Quarantine Zone", "Level 1 is built!\n\nScenes: Welcome, Level1_Streets, GameOver\nPress Play to test the level, or open Welcome to start from the menu.", "OK");
        }

        // ------------------------------------------------------------------ helpers
        static T A<T>(string path) where T : Object
        {
            var o = AssetDatabase.LoadAssetAtPath<T>(path);
            if (o == null) Debug.LogWarning("[QZ Builder] Missing asset: " + path);
            return o;
        }
        static AudioClip Clip(string name)
        {
            foreach (var dir in new[] { "SFX", "Enemies", "UI", "Music", "Ambience" })
                foreach (var ext in new[] { ".wav", ".ogg" })
                {
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + dir + "/" + name + ext);
                    if (c != null) return c;
                }
            Debug.LogWarning("[QZ Builder] Missing clip: " + name);
            return null;
        }
        static Sprite S(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/" + name + ".png");
            if (s == null) s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Icons/" + name + ".png");
            if (s == null) Debug.LogWarning("[QZ Builder] Missing sprite: " + name);
            return s;
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        static GameObject Model(string folder, string name)
        {
            return A<GameObject>("Assets/Models/" + folder + "/" + name + ".fbx");
        }
        static GameObject Place(string folder, string name, Vector3 pos, float rotY, Transform parent, bool collider = true, float scale = 1f)
        {
            var src = Model(folder, name);
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f) * src.transform.localRotation; // keep the FBX import rotation (Blender -90 X)
            go.transform.localScale = src.transform.localScale * scale;
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            go.isStatic = collider;
            return go;
        }
        static void SetMat(GameObject go, string matPath)
        {
            var m = A<Material>(matPath); if (m == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { var arr = r.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = m; r.sharedMaterials = arr; }
        }
        static GameObject Empty(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }
        static AudioSource Source(GameObject go, AudioClip clip, bool loop, float volume, bool spatial, bool playOnAwake)
        {
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = loop; s.volume = volume; s.playOnAwake = playOnAwake;
            s.spatialBlend = spatial ? 1f : 0f;
            if (spatial) { s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1.5f; s.maxDistance = 28f; }
            return s;
        }
        static Material TiledMaterial(string baseMat, string newName, Vector2 tiling)
        {
            EnsureFolder(GenDir + "/Materials");
            var src = A<Material>("Assets/Materials/environment/" + baseMat + ".mat");
            if (src == null) return null;
            string path = GenDir + "/Materials/" + newName + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.SetTextureScale("_BaseMap", tiling);
            m.mainTextureScale = tiling;
            EditorUtility.SetDirty(m);
            return m;
        }
        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = pos; go.transform.localScale = size;
            if (mat) go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        // ------------------------------------------------------------------ animator
        static AnimationClip AnimClip(string file)
        {
            return AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/" + file + ".fbx").OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }
        static AnimatorController BuildZombieController()
        {
            EnsureFolder(GenDir + "/Animators");
            string path = GenDir + "/Animators/AC_Zombie.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            BlendTree tree;
            var loco = ac.CreateBlendTreeInController("Locomotion", out tree, 0);
            tree.blendParameter = "Speed"; tree.blendType = BlendTreeType.Simple1D; tree.useAutomaticThresholds = false;
            tree.AddChild(AnimClip("anim_zombie_idle"), 0f);
            tree.AddChild(AnimClip("anim_zombie_walk"), 1.0f);
            tree.AddChild(AnimClip("anim_zombie_run"), 3.2f);

            var sm = ac.layers[0].stateMachine;
            sm.defaultState = loco;
            var attack = sm.AddState("Attack"); attack.motion = AnimClip("anim_zombie_attack");
            var hit = sm.AddState("Hit"); hit.motion = AnimClip("anim_zombie_hit");
            var dead = sm.AddState("Death"); dead.motion = AnimClip("anim_zombie_death");

            var tAtk = sm.AddAnyStateTransition(attack);
            tAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack"); tAtk.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            tAtk.duration = 0.1f; tAtk.canTransitionToSelf = false;
            var tHit = sm.AddAnyStateTransition(hit);
            tHit.AddCondition(AnimatorConditionMode.If, 0, "Hit"); tHit.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            tHit.duration = 0.08f; tHit.canTransitionToSelf = false;
            var tDead = sm.AddAnyStateTransition(dead);
            tDead.AddCondition(AnimatorConditionMode.If, 0, "Dead"); tDead.duration = 0.15f; tDead.canTransitionToSelf = false;
            foreach (var st in new[] { attack, hit })
            {
                var back = st.AddTransition(loco); back.hasExitTime = true; back.exitTime = 0.85f; back.duration = 0.15f;
            }
            AssetDatabase.SaveAssets();
            return ac;
        }

        // ------------------------------------------------------------------ throwables
        static GameObject BuildThrowable(string model, string prefabName, string clip, bool breaks)
        {
            EnsureFolder(GenDir + "/Prefabs");
            var src = Model("Loot", model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = prefabName;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.04f; col.height = breaks ? 0.27f : 0.12f; col.center = new Vector3(0f, col.height / 2f, 0f);
            var t = go.AddComponent<Throwable>(); t.impactClip = Clip(clip); t.breaksOnImpact = breaks; t.noiseRadius = breaks ? 18f : 14f;
            string path = GenDir + "/Prefabs/" + prefabName + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ UI helpers
        static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }
        static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
        static RectTransform Rect(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var rt = go.GetComponent<RectTransform>(); if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }
        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        static Image Img(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Rect(go, parent, anchor, pos, size);
            var img = go.AddComponent<Image>(); img.sprite = sprite; img.raycastTarget = raycast; img.preserveAspect = false;
            return img;
        }
        static Image FullImg(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = Img(name, parent, sprite, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            Stretch(img.rectTransform); img.color = color; return img;
        }
        static Text Txt(string name, Transform parent, string text, Font font, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align, bool shadow = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Rect(go, parent, anchor, pos, box);
            var t = go.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow) { var s = go.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.85f); s.effectDistance = new Vector2(2, -2); }
            return t;
        }
        static Button Btn(string name, Transform parent, string normal, string hover, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action, string label = null)
        {
            var img = Img(name, parent, S(normal), anchor, pos, size, true);
            img.type = Image.Type.Sliced;
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            var ss = new SpriteState(); ss.highlightedSprite = S(hover); ss.pressedSprite = S("ui_button_pressed"); ss.selectedSprite = S(normal);
            b.spriteState = ss;
            if (label != null) Txt("Label", img.transform, label, fUI, 40, new Color(0.9f, 0.88f, 0.83f), new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter);
            if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }
        static Slider MakeSlider(Transform parent, Vector2 pos, float min, float max)
        {
            var res = new DefaultControls.Resources();
            res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            res.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var go = DefaultControls.CreateSlider(res);
            var rt = Rect(go, parent, new Vector2(0.5f, 0.5f), pos, new Vector2(420, 30));
            var s = go.GetComponent<Slider>(); s.minValue = min; s.maxValue = max;
            var fill = go.transform.Find("Fill Area/Fill"); if (fill) fill.GetComponent<Image>().color = new Color(0.88f, 0.7f, 0.08f);
            return s;
        }
        static Camera UICamera()
        {
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        // ------------------------------------------------------------------ Welcome
        static void BuildWelcome()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UICamera();
            MakeEventSystem();
            var canvas = MakeCanvas("Menu Canvas", 0);
            var menu = canvas.gameObject.AddComponent<MainMenu>();
            menu.uiSource = Source(canvas.gameObject, null, false, 0.8f, false, false);
            menu.clickClip = Clip("ui_click");
            Source(new GameObject("Menu Music"), Clip("music_menu"), true, 0.55f, false, true);

            FullImg("Background", canvas.transform, S("ui_bg_main_menu"), Color.white);
            Img("Logo", canvas.transform, S("ui_logo"), new Vector2(0f, 1f), new Vector2(120, -80), new Vector2(1000, 400)).rectTransform.pivot = new Vector2(0f, 1f);
            Btn("Start", canvas.transform, "ui_button_start", "ui_button_start_hover", new Vector2(0f, 0.5f), new Vector2(220, -120), new Vector2(420, 92), menu.StartGame).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            Btn("Options", canvas.transform, "ui_button_options", "ui_button_options_hover", new Vector2(0f, 0.5f), new Vector2(220, -235), new Vector2(420, 92), menu.OpenOptions).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            Btn("Exit", canvas.transform, "ui_button_exit", "ui_button_exit_hover", new Vector2(0f, 0.5f), new Vector2(220, -350), new Vector2(420, 92), menu.ExitGame).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            Txt("Controls", canvas.transform, "WASD move   ·   Shift run   ·   C crouch   ·   F flashlight   ·   E interact   ·   G throw   ·   1 knife / 2 pistol   ·   R reload   ·   H bandage   ·   Tab inventory   ·   Esc pause",
                fUI, 24, new Color(0.8f, 0.8f, 0.75f, 0.8f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1800, 40), TextAnchor.MiddleCenter);

            // options panel
            var optRoot = FullImg("Options Root", canvas.transform, null, new Color(0f, 0f, 0f, 0.8f));
            var opt = Img("Options Panel", optRoot.transform, S("ui_panel_options"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 520), true);
            opt.type = Image.Type.Sliced;
            Txt("Volume Label", opt.transform, "MASTER VOLUME", fUI, 34, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(600, 50), TextAnchor.MiddleCenter);
            menu.volumeSlider = MakeSlider(opt.transform, new Vector2(0, 60), 0f, 1f);
            Txt("Sens Label", opt.transform, "MOUSE SENSITIVITY", fUI, 34, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(600, 50), TextAnchor.MiddleCenter);
            menu.sensitivitySlider = MakeSlider(opt.transform, new Vector2(0, -70), 0.2f, 3f);
            Btn("Back", opt.transform, "ui_button_normal", "ui_button_hover", new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(360, 80), menu.CloseOptions, "BACK");
            menu.optionsPanel = optRoot.gameObject;

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenesDir + "/Welcome.unity");
        }

        // ------------------------------------------------------------------ GameOver
        static void BuildGameOver()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UICamera();
            MakeEventSystem();
            var canvas = MakeCanvas("GameOver Canvas", 0);
            var menu = canvas.gameObject.AddComponent<MainMenu>();
            menu.uiSource = Source(canvas.gameObject, null, false, 0.8f, false, false);
            menu.clickClip = Clip("ui_click");
            Source(new GameObject("Game Over Sound"), Clip("ui_game_over"), false, 0.9f, false, true);
            FullImg("Background", canvas.transform, S("ui_bg_gameover"), Color.white);
            Img("Title", canvas.transform, S("ui_title_gameover"), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1400, 300));
            Btn("Retry", canvas.transform, "ui_button_retry", "ui_button_retry_hover", new Vector2(0.5f, 0.5f), new Vector2(-230, -150), new Vector2(420, 92), menu.Retry);
            Btn("Main Menu", canvas.transform, "ui_button_mainmenu", "ui_button_mainmenu_hover", new Vector2(0.5f, 0.5f), new Vector2(230, -150), new Vector2(420, 92), menu.ToMainMenu);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenesDir + "/GameOver.unity");
        }

        // ------------------------------------------------------------------ Level 1
        static void BuildLevel1(AnimatorController zombieAC, GameObject bottlePrefab, GameObject canPrefab)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var env = new GameObject("Environment").transform;
            var props = new GameObject("Props").transform;

            // ---- lighting & atmosphere (night, fog) ----
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.075f, 0.085f, 0.11f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.035f; RenderSettings.fogColor = new Color(0.035f, 0.045f, 0.055f);
            var moonGo = new GameObject("Moonlight");
            var moon = moonGo.AddComponent<Light>(); moon.type = LightType.Directional; moon.intensity = 0.22f;
            moon.color = new Color(0.55f, 0.65f, 0.9f); moon.shadows = LightShadows.Soft;
            moonGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            BuildPostFX();

            // ---- ground ----
            var asphalt = TiledMaterial("mat_surface_asphalt", "mat_L1_asphalt", new Vector2(16, 18));
            var concrete = TiledMaterial("mat_surface_concrete", "mat_L1_sidewalk", new Vector2(1, 20));
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground"; ground.transform.SetParent(env, false);
            ground.transform.position = new Vector3(8f, 0f, -2f); ground.transform.localScale = new Vector3(9f, 1f, 9f);
            ground.GetComponent<Renderer>().sharedMaterial = asphalt; ground.isStatic = true;
            Box("Sidewalk West", env, new Vector3(-8.5f, 0.07f, -2f), new Vector3(3f, 0.14f, 74f), concrete);
            Box("Sidewalk East", env, new Vector3(8.5f, 0.07f, -2f), new Vector3(3f, 0.14f, 74f), concrete);

            // ---- buildings (facade front = +Z, so west side rotY 90, east side rotY -90) ----
            foreach (float z in new[] { -30f, -20f, -10f, 0f, 10f, 20f }) Place("Environment", "env_building_apartment", new Vector3(-10.3f, 0f, z), 90f, env);
            foreach (float z in new[] { 27f, 31f }) Place("Environment", "env_wall_segment", new Vector3(-10.3f, 0f, z), 90f, env);
            foreach (float z in new[] { -30f, -20f }) Place("Environment", "env_building_apartment", new Vector3(10.3f, 0f, z), -90f, env);
            Place("Environment", "env_building_apartment", new Vector3(10.3f, 0f, -2f), -90f, env);
            foreach (float z in new[] { 5f, 9f }) Place("Environment", "env_wall_segment", new Vector3(10.3f, 0f, z), -90f, env);
            Place("Environment", "env_building_apartment", new Vector3(10.3f, 0f, 16f), -90f, env);
            foreach (float z in new[] { 23f, 27f, 31f }) Place("Environment", "env_wall_segment", new Vector3(10.3f, 0f, z), -90f, env);
            // north end: the supermarket (goal) + walls
            Place("Environment", "env_building_market", new Vector3(0f, 0f, 34.5f), 180f, env);
            foreach (float x in new[] { -8f, 8f }) Place("Environment", "env_wall_segment", new Vector3(x, 0f, 34.5f), 180f, env);
            // south end: quarantine wall behind the start
            foreach (float x in new[] { -6f, -4f, -2f, 0f, 2f, 4f, 6f }) Place("Environment", "env_concrete_barrier", new Vector3(x, 0f, -37f), 90f, props);
            foreach (float x in new[] { -8f, -4f, 0f, 4f, 8f }) Place("Environment", "env_wall_segment", new Vector3(x, 0f, -39f), 0f, env);
            // east side alley (dark)
            foreach (float x in new[] { 13.5f, 17.5f, 21.5f, 25.5f }) { Place("Environment", "env_wall_segment", new Vector3(x, 0f, -6.8f), 0f, env); Place("Environment", "env_wall_segment", new Vector3(x, 0f, -15.2f), 0f, env); }
            foreach (float z in new[] { -13f, -9f }) Place("Environment", "env_wall_segment", new Vector3(27.5f, 0f, z), 90f, env);

            // ---- street props ----
            Place("Environment", "env_burnt_car", new Vector3(3.2f, 0f, -24f), 80f, props);
            Place("Environment", "env_burnt_car", new Vector3(-3.6f, 0f, -8f), 20f, props);
            Place("Environment", "env_burnt_car", new Vector3(2.8f, 0f, 10f), -35f, props);
            Place("Environment", "env_sawhorse_barricade", new Vector3(-1.5f, 0f, -16f), 10f, props);
            Place("Environment", "env_traffic_cone", new Vector3(0.6f, 0f, -15.2f), 0f, props);
            Place("Environment", "env_traffic_cone", new Vector3(-4.2f, 0f, -17f), 0f, props);
            Place("Environment", "env_traffic_cone", new Vector3(5f, 0f, -21f), 0f, props);
            Place("Environment", "env_oil_drum", new Vector3(6.2f, 0.14f, -27f), 0f, props);
            Place("Environment", "env_oil_drum", new Vector3(-6.4f, 0.14f, 5f), 40f, props);
            Place("Environment", "env_trash_bags", new Vector3(-6.4f, 0.14f, -20f), 0f, props);
            Place("Environment", "env_trash_bags", new Vector3(6.3f, 0.14f, 14f), 120f, props);
            Place("Environment", "env_body_bag", new Vector3(1.5f, 0f, -12f), 70f, props);
            Place("Environment", "env_quarantine_sign", new Vector3(5.6f, 0.14f, -34f), 200f, props);
            Place("Environment", "env_quarantine_sign", new Vector3(-5.8f, 0.14f, 24f), 160f, props);
            Place("Environment", "env_sawhorse_barricade", new Vector3(3f, 0f, 22f), -15f, props);
            Place("Environment", "env_concrete_barrier", new Vector3(-4.5f, 0f, 22f), 90f, props);
            Place("Environment", "env_concrete_barrier", new Vector3(-2.5f, 0f, 22f), 90f, props);
            Place("Environment", "env_decal_blood_pool", new Vector3(1.2f, 0.01f, -11.4f), 0f, props, false);
            Place("Environment", "env_decal_blood_pool", new Vector3(-2f, 0.01f, 18f), 50f, props, false);
            Place("Environment", "env_decal_blood_splatter", new Vector3(-10f, 0f, -14.5f), 90f, props, false);
            Place("Environment", "env_decal_they_lied", new Vector3(9.9f, -0.3f, 7f), -90f, props, false);
            // alley props
            Place("Environment", "env_trash_bags", new Vector3(14f, 0f, -8f), 0f, props);
            Place("Environment", "env_oil_drum", new Vector3(19f, 0f, -14.4f), 0f, props);
            Place("Environment", "env_oil_drum", new Vector3(19.8f, 0f, -14.2f), 30f, props);
            Place("Environment", "env_body_bag", new Vector3(24f, 0f, -10f), 10f, props);
            Place("Environment", "env_decal_blood_pool", new Vector3(23.5f, 0.01f, -11f), 0f, props, false);
            Place("Environment", "env_decal_help_us", new Vector3(20f, 0f, -7.15f), 180f, props, false);

            // ---- street lamps (one flickers) ----
            var lampDefs = new[] { new Vector4(-8f, 0.14f, -26f, 90f), new Vector4(-8f, 0.14f, 6f, 90f), new Vector4(8f, 0.14f, -12f, -90f), new Vector4(8f, 0.14f, 20f, -90f) };
            for (int i = 0; i < lampDefs.Length; i++)
            {
                var d = lampDefs[i];
                var lamp = Place("Environment", "env_street_lamp", new Vector3(d.x, d.y, d.z), d.w, props);
                var lgo = Empty("Lamp Light", lamp.transform, Vector3.zero);
                lgo.transform.localPosition = new Vector3(0f, 3.85f, 1.0f);
                var l = lgo.AddComponent<Light>(); l.type = LightType.Spot; l.range = 14f; l.spotAngle = 95f; l.intensity = 9f;
                l.color = new Color(1f, 0.72f, 0.42f); l.shadows = i < 2 ? LightShadows.Soft : LightShadows.None;
                lgo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                if (i == 2) lgo.AddComponent<LightFlicker>();
            }
            // fire glow by a burnt car + dim alley light
            var fire = Empty("Car Embers", props, new Vector3(3.2f, 0.6f, -24f)).AddComponent<Light>();
            fire.type = LightType.Point; fire.range = 6f; fire.intensity = 2.2f; fire.color = new Color(1f, 0.38f, 0.1f);
            fire.gameObject.AddComponent<LightFlicker>().maxOn = 0.4f;
            var alleyL = Empty("Alley Light", props, new Vector3(25f, 2.6f, -11f)).AddComponent<Light>();
            alleyL.type = LightType.Point; alleyL.range = 8f; alleyL.intensity = 1.5f; alleyL.color = new Color(0.6f, 0.75f, 1f);
            alleyL.gameObject.AddComponent<LightFlicker>();

            // ---- navmesh (bake before characters / pickups are placed) ----
            var navGo = new GameObject("NavMesh");
            var surf = navGo.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.All;
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.BuildNavMesh();
            string navPath = ScenesDir + "/Level1_Streets_NavMesh.asset";
            AssetDatabase.DeleteAsset(navPath);
            if (surf.navMeshData != null) AssetDatabase.CreateAsset(surf.navMeshData, navPath);

            // ---- player ----
            var player = BuildPlayer(bottlePrefab, canPrefab);
            player.transform.position = new Vector3(0f, 0.1f, -33.5f);

            // ---- HUD + pause ----
            var hud = BuildHUD(player);

            // ---- loot ----
            var loot = new GameObject("Loot").transform;
            AddPickup(loot, "loot_note", new Vector3(1.2f, 0.02f, -32.2f), PickupType.Note, 1, "Note",
                "Evacuation notice (torn)",
                "SECTOR 7 - QUARANTINE ORDER\n\nAll residents must stay indoors. The army is in control of the city.\n\nOn the back, in pen:\n\"They said it was a flu. Then the trucks came at night and took people to the old shelter under the supermarket street.\nSomething called the RESEARCH PROGRAM. Echo...?\nIf the soldiers come, don't let them take you underground.\"");
            AddPickup(loot, "loot_bottle", new Vector3(-1.6f, 0.02f, -31f), PickupType.Bottle, 1, "Bottle");
            AddPickup(loot, "loot_bandage", new Vector3(-6.4f, 0.16f, -23f), PickupType.Bandage, 1, "Bandage");
            AddPickup(loot, "loot_pistol_ammo", new Vector3(4.8f, 0.02f, -21.5f), PickupType.PistolAmmo, 12, "Pistol ammo");
            AddPickup(loot, "loot_can", new Vector3(-0.8f, 0.02f, -14f), PickupType.Can, 1, "Can");
            AddPickup(loot, "loot_bottle", new Vector3(-5.8f, 0.16f, -2f), PickupType.Bottle, 1, "Bottle");
            AddPickup(loot, "loot_battery", new Vector3(-6.4f, 0.16f, 12f), PickupType.Battery, 1, "Battery");
            AddPickup(loot, "loot_bottle", new Vector3(6.2f, 0.16f, 8f), PickupType.Bottle, 1, "Bottle");
            AddPickup(loot, "loot_bandage", new Vector3(24.5f, 0.02f, -8.5f), PickupType.Bandage, 1, "Bandage");
            AddPickup(loot, "loot_pistol_ammo", new Vector3(21f, 0.02f, -14.4f), PickupType.PistolAmmo, 12, "Pistol ammo");
            AddPickup(loot, "loot_note", new Vector3(25.5f, 0.02f, -12.4f), PickupType.Note, 1, "Note",
                "Soldier's notebook",
                "Day 3.\nCommand keeps saying the infected are \"subjects\". Subjects of what?\n\nThe research program under the shelter is still running. We were told to shoot anyone who tries to go down there.\n\nThe doctor - Voss - sent a message on the old radio: \"It was never a cure.\"\n\nI'm not going back to the checkpoint.");

            // ---- enemies ----
            var enemies = new GameObject("Enemies").transform;
            var wp = new GameObject("Waypoints").transform; wp.SetParent(enemies, false);
            var z1 = AddEnemy(enemies, "char_enemy_normal", "Zombie Patrol 1", new Vector3(-2.5f, 0f, -18f), 0f, zombieAC, false);
            z1.waypoints = new[] { WP(wp, -2.5f, -18f), WP(wp, 3.5f, -5f), WP(wp, -2f, 3f) };
            var z2 = AddEnemy(enemies, "char_enemy_normal", "Zombie Takedown Practice", new Vector3(1.5f, 0f, 1.5f), 10f, zombieAC, false); // back to the player
            var z3 = AddEnemy(enemies, "char_enemy_normal", "Zombie Alley", new Vector3(22.5f, 0f, -10.5f), 90f, zombieAC, false);
            var z4 = AddEnemy(enemies, "char_enemy_normal", "Zombie Patrol 2", new Vector3(-3f, 0f, 16f), 0f, zombieAC, false);
            z4.waypoints = new[] { WP(wp, -3f, 16f), WP(wp, 3.5f, 27f), WP(wp, -4f, 28f) };
            var f1 = AddEnemy(enemies, "char_enemy_normal", "Zombie Market Entrance", new Vector3(0.5f, 0f, 29.5f), 180f, zombieAC, false); // GDD: the first fast enemy appears in the Supermarket (Level 2)

            // ---- tutorial triggers + exit ----
            var trig = new GameObject("Triggers").transform;
            AddTrigger(trig, -33f, "Reach the supermarket at the end of the street", "WASD move  ·  Mouse look  ·  Shift run  ·  F flashlight  ·  E pick up / read");
            AddTrigger(trig, -27f, null, "Running is loud and enemies hear it. Hold C to crouch and sneak.");
            AddTrigger(trig, -19f, null, "Pick up bottles and cans, then press G to throw one. The noise pulls enemies away.");
            AddTrigger(trig, -5f, null, "Knife = 1. Sneak up BEHIND an enemy that hasn't seen you and click: silent takedown.");
            AddTrigger(trig, 12f, "Get past the barricade to the supermarket", "Pistol = 2, R = reload. Gunshots alert every enemy nearby - use them only when you must.");
            var exitGo = new GameObject("Level Exit (Supermarket door)");
            exitGo.transform.SetParent(trig, false); exitGo.transform.position = new Vector3(0f, 1.5f, 32.5f);
            var exitCol = exitGo.AddComponent<BoxCollider>(); exitCol.isTrigger = true; exitCol.size = new Vector3(9f, 3f, 2f);
            exitGo.AddComponent<LevelExit>().completeClip = Clip("sfx_keycard_accept");

            // ---- audio: ambience + music ----
            var audio = new GameObject("Audio");
            Source(audio, Clip("amb_streets"), true, 0.55f, false, true);
            var mm = audio.AddComponent<MusicManager>();
            mm.calmSource = Source(audio, Clip("music_calm_loop"), true, 0.45f, false, true);
            mm.tenseSource = Source(audio, Clip("music_tense_loop"), true, 0f, false, true);
            mm.stingerSource = Source(audio, null, false, 1f, false, false);
            mm.stingerClip = Clip("sfx_stinger_detected");
            foreach (var e in new[] { z1, z2, z3, z4, f1 }) if (e == null) Debug.LogWarning("[QZ Builder] An enemy failed to build.");

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenesDir + "/Level1_Streets.unity");
        }

        static void BuildPostFX()
        {
            EnsureFolder(GenDir + "/Settings");
            string path = GenDir + "/Settings/Level1_PostFX.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.7f); bloom.threshold.Override(0.95f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.38f); vig.smoothness.Override(0.5f);
            var ca = profile.Add<ColorAdjustments>(true); ca.saturation.Override(-28f); ca.contrast.Override(18f); ca.postExposure.Override(0.3f);
            var grain = profile.Add<FilmGrain>(true); grain.intensity.Override(0.3f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            var vgo = new GameObject("Global Volume (Post FX)");
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile;
        }

        static Transform WP(Transform parent, float x, float z)
        {
            var g = new GameObject("WP"); g.transform.SetParent(parent, false); g.transform.position = new Vector3(x, 0f, z); return g.transform;
        }

        static void AddTrigger(Transform parent, float z, string objective, string hint)
        {
            var g = new GameObject("Tutorial Trigger z=" + z);
            g.transform.SetParent(parent, false); g.transform.position = new Vector3(0f, 1.5f, z);
            var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(20f, 3f, 1.5f);
            var t = g.AddComponent<ObjectiveTrigger>(); t.objective = objective; t.hint = hint;
        }

        static void AddPickup(Transform parent, string model, Vector3 pos, PickupType type, int amount, string label, string title = null, string text = null)
        {
            var go = Place("Loot", model, pos, Random.Range(0f, 360f), parent, false);
            if (go == null) return;
            go.isStatic = false;
            var r = go.GetComponentInChildren<Renderer>();
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true;
            if (r != null)
            {
                Bounds b = r.bounds;
                col.center = go.transform.InverseTransformPoint(b.center);
                col.size = Vector3.Max(b.size, new Vector3(0.35f, 0.3f, 0.35f));
            }
            var p = go.AddComponent<Pickup>();
            p.type = type; p.amount = amount; p.displayName = label; p.noteTitle = title; p.noteText = text;
            p.pickupClip = Clip(type == PickupType.PistolAmmo ? "sfx_ammo_pickup" : (type == PickupType.Note ? "ui_note_open" : "sfx_item_pickup"));
            var glow = Empty("Glow", go.transform, pos + Vector3.up * 0.25f).AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 1.4f; glow.intensity = 0.8f; glow.color = new Color(1f, 0.85f, 0.55f);
        }

        static EnemyAI AddEnemy(Transform parent, string model, string name, Vector3 pos, float rotY, AnimatorController ac, bool fast)
        {
            var go = Place("Characters", model, pos, rotY, parent, false);
            if (go == null) return null;
            go.name = name; go.isStatic = false;
            var anim = go.GetComponent<Animator>(); if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ac; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0f, 0.9f, 0f); cap.height = 1.8f; cap.radius = 0.35f;
            var agent = go.AddComponent<NavMeshAgent>(); agent.radius = 0.35f; agent.height = 1.8f; agent.angularSpeed = 300f; agent.acceleration = 10f; agent.stoppingDistance = 0.4f;
            var ai = go.AddComponent<EnemyAI>();
            ai.voice = Source(go, null, false, 1f, true, false);
            if (fast)
            {
                ai.enemyName = "Fast enemy"; ai.maxHealth = 30f; ai.walkSpeed = 1.6f; ai.chaseSpeed = 5.6f; ai.sightRange = 18f; ai.attackDamage = 10f; ai.attackCooldown = 0.9f; ai.canBeTakenDown = true;
                ai.idleGrowls = new[] { Clip("enemy_fast_growl") }; ai.alertClip = Clip("enemy_fast_scream"); ai.attackClip = Clip("enemy_fast_attack"); ai.hurtClip = Clip("enemy_fast_growl"); ai.deathClip = Clip("enemy_fast_death");
            }
            else
            {
                ai.enemyName = "Normal enemy"; ai.maxHealth = 50f; ai.walkSpeed = 1.0f; ai.chaseSpeed = 3.0f; ai.sightRange = 14f; ai.attackDamage = 15f;
                ai.idleGrowls = new[] { Clip("enemy_normal_growl_01"), Clip("enemy_normal_growl_02") }; ai.alertClip = Clip("enemy_normal_alert"); ai.attackClip = Clip("enemy_normal_attack"); ai.hurtClip = Clip("enemy_normal_hurt"); ai.deathClip = Clip("enemy_normal_death");
            }
            return ai;
        }

        // ------------------------------------------------------------------ Player
        static GameObject BuildPlayer(GameObject bottlePrefab, GameObject canPrefab)
        {
            var player = new GameObject("Player");
            var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f); cc.stepOffset = 0.4f;

            var camRoot = new GameObject("Camera"); camRoot.transform.SetParent(player.transform, false); camRoot.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camRoot.tag = "MainCamera";
            var cam = camRoot.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            camRoot.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData(); camData.renderPostProcessing = true;

            // flashlight
            var flGo = new GameObject("Flashlight"); flGo.transform.SetParent(camRoot.transform, false); flGo.transform.localPosition = new Vector3(0.05f, -0.05f, 0.6f); // in front of the weapon so it does not over-light it
            var spot = flGo.AddComponent<Light>(); spot.type = LightType.Spot; spot.range = 26f; spot.spotAngle = 55f; spot.innerSpotAngle = 25f;
            spot.intensity = 14f; spot.color = new Color(1f, 0.95f, 0.85f); spot.shadows = LightShadows.Soft; spot.enabled = true;

            // weapons (attached to the camera)
            var holder = new GameObject("Weapons"); holder.transform.SetParent(camRoot.transform, false);
            var pistol = Place("Weapons", "weapon_pistol", Vector3.zero, 0f, holder.transform, false);
            pistol.isStatic = false; pistol.transform.localPosition = new Vector3(0.15f, -0.15f, 0.34f); pistol.transform.localScale = Vector3.one * 1.2f; pistol.transform.localRotation = Quaternion.Euler(2f, 176f, 0f) * Model("Weapons", "weapon_pistol").transform.localRotation;
            SetMat(pistol, "Assets/Materials/weapons/mat_weapon_pistol.mat");
            var knife = Place("Weapons", "weapon_knife", Vector3.zero, 0f, holder.transform, false);
            knife.isStatic = false; knife.transform.localPosition = new Vector3(0.22f, -0.22f, 0.38f); knife.transform.localRotation = Quaternion.Euler(-10f, 165f, -15f) * Model("Weapons", "weapon_knife").transform.localRotation;
            SetMat(knife, "Assets/Materials/weapons/mat_weapon_knife.mat");
            foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var flashGo = new GameObject("Muzzle Flash"); flashGo.transform.SetParent(pistol.transform, false); flashGo.transform.localPosition = new Vector3(0f, 0.1f, -0.2f);
            var mflash = flashGo.AddComponent<Light>(); mflash.type = LightType.Point; mflash.range = 8f; mflash.intensity = 6f; mflash.color = new Color(1f, 0.75f, 0.4f);

            // audio
            var footsteps = Source(player, null, false, 0.6f, false, false);
            var sfx = Source(player, null, false, 0.9f, false, false);
            var heartbeat = Source(player, Clip("sfx_heartbeat_loop"), true, 0.8f, false, false);

            var pc = player.AddComponent<PlayerController>();
            pc.cameraRoot = camRoot.transform; pc.footstepSource = footsteps;
            pc.crouchSteps = new[] { Clip("sfx_footstep_crouch_01"), Clip("sfx_footstep_crouch_02"), Clip("sfx_footstep_crouch_03") };
            pc.walkSteps = new[] { Clip("sfx_footstep_walk_01"), Clip("sfx_footstep_walk_02"), Clip("sfx_footstep_walk_03"), Clip("sfx_footstep_walk_04") };
            pc.runSteps = new[] { Clip("sfx_footstep_run_01"), Clip("sfx_footstep_run_02"), Clip("sfx_footstep_run_03"), Clip("sfx_footstep_run_04") };

            var health = player.AddComponent<PlayerHealth>();
            health.sfxSource = sfx; health.heartbeatSource = heartbeat; health.damageClip = Clip("sfx_player_damage"); health.healClip = Clip("sfx_bandage_use");

            var inv = player.AddComponent<PlayerInventory>();
            var fl = flGo.AddComponent<Flashlight>(); fl.spot = spot; fl.sfxSource = sfx; fl.clickClip = Clip("sfx_flashlight_click"); fl.baseIntensity = 14f;

            var wc = player.AddComponent<WeaponController>();
            wc.cam = cam; wc.knifeModel = knife; wc.pistolModel = pistol; wc.muzzleFlash = mflash; wc.sfxSource = sfx;
            wc.pistolShot = Clip("sfx_pistol_shot"); wc.pistolEmpty = Clip("sfx_pistol_empty"); wc.pistolReload = Clip("sfx_pistol_reload");
            wc.knifeSwing = Clip("sfx_knife_swing"); wc.knifeHit = Clip("sfx_knife_hit");

            var tc = player.AddComponent<ThrowController>();
            tc.cam = cam; tc.bottlePrefab = bottlePrefab; tc.canPrefab = canPrefab; tc.sfxSource = sfx; tc.throwClip = Clip("sfx_bottle_throw");

            var pi = player.AddComponent<PlayerInteract>(); pi.cam = cam;
            return player;
        }

        // ------------------------------------------------------------------ HUD
        static GameHUD BuildHUD(GameObject player)
        {
            MakeEventSystem();
            var canvas = MakeCanvas("HUD", 10);
            var root = canvas.transform;
            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.health = player.GetComponent<PlayerHealth>(); hud.controller = player.GetComponent<PlayerController>();
            hud.weapons = player.GetComponent<WeaponController>(); hud.flashlight = player.GetComponentInChildren<Flashlight>();
            hud.inventory = player.GetComponent<PlayerInventory>();
            hud.uiSource = Source(canvas.gameObject, null, false, 0.8f, false, false); hud.noteOpenClip = Clip("ui_note_open");

            var vign = FullImg("Damage Vignette", root, S("ui_damage_vignette"), new Color(1, 1, 1, 0)); vign.raycastTarget = false;
            hud.health.damageVignette = vign;

            Color off = new Color(0.9f, 0.88f, 0.83f);
            var bl = new Vector2(0f, 0f); var br = new Vector2(1f, 0f); var tl = new Vector2(0f, 1f); var tc = new Vector2(0.5f, 1f); var c = new Vector2(0.5f, 0.5f);

            // health
            Img("Health Icon", root, S("icon_hud_health"), bl, new Vector2(40, 52), new Vector2(56, 56));
            Img("Health Frame", root, S("ui_health_frame"), bl, new Vector2(110, 44), new Vector2(520, 72));
            var hf = Img("Health Fill", root, S("ui_health_fill"), bl, new Vector2(130, 60), new Vector2(480, 40));
            hf.type = Image.Type.Filled; hf.fillMethod = Image.FillMethod.Horizontal; hud.healthFill = hf;
            // battery
            Img("Battery Icon", root, S("icon_hud_battery"), bl, new Vector2(660, 52), new Vector2(52, 52));
            Img("Battery Frame", root, S("ui_battery_frame"), bl, new Vector2(720, 44), new Vector2(220, 72));
            var bf = Img("Battery Fill", root, S("ui_battery_fill"), bl, new Vector2(736, 60), new Vector2(176, 40));
            bf.type = Image.Type.Filled; bf.fillMethod = Image.FillMethod.Horizontal; hud.batteryFill = bf;
            // noise
            hud.noiseIcon = Img("Noise Icon", root, S("icon_noise_silent"), bl, new Vector2(965, 44), new Vector2(72, 72));
            hud.noiseSprites = new[] { S("icon_noise_silent"), S("icon_noise_low"), S("icon_noise_medium"), S("icon_noise_high") };
            // ammo + items
            Img("Ammo Icon", root, S("icon_hud_ammo"), br, new Vector2(-330, 48), new Vector2(64, 64)).rectTransform.pivot = new Vector2(1f, 0f);
            hud.ammoText = Txt("Ammo", root, "12 / 12", fUI, 54, off, br, new Vector2(-40, 40), new Vector2(290, 80), TextAnchor.MiddleRight);
            hud.ammoText.rectTransform.pivot = new Vector2(1f, 0f);
            hud.itemsText = Txt("Items", root, "", fUI, 26, new Color(0.8f, 0.8f, 0.75f), br, new Vector2(-40, 120), new Vector2(600, 40), TextAnchor.MiddleRight);
            hud.itemsText.rectTransform.pivot = new Vector2(1f, 0f);
            // objective
            Img("Objective Bar", root, S("ui_objective_bar"), tl, new Vector2(30, -30), new Vector2(760, 70)).rectTransform.pivot = new Vector2(0f, 1f);
            hud.objectiveText = Txt("Objective", root, "Reach the supermarket at the end of the street", fUI, 30, off, tl, new Vector2(56, -42), new Vector2(720, 50), TextAnchor.MiddleLeft);
            hud.objectiveText.rectTransform.pivot = new Vector2(0f, 1f);
            // eye + hint
            hud.eyeIcon = Img("Awareness Eye", root, S("icon_eye_hidden"), tc, new Vector2(0, -30), new Vector2(80, 80));
            hud.eyeHidden = S("icon_eye_hidden"); hud.eyeSuspicious = S("icon_eye_suspicious"); hud.eyeDetected = S("icon_eye_detected");
            hud.hintText = Txt("Hint", root, "", fUI, 30, new Color(1f, 0.86f, 0.35f), tc, new Vector2(0, -130), new Vector2(1400, 90), TextAnchor.UpperCenter);
            // crosshair + prompt + message
            hud.crosshair = Img("Crosshair", root, S("ui_crosshair"), c, Vector2.zero, new Vector2(40, 40));
            hud.crosshairNormal = S("ui_crosshair"); hud.crosshairInteract = S("ui_crosshair_interact");
            var prompt = new GameObject("Interact Prompt", typeof(RectTransform)); Rect(prompt, root, c, new Vector2(0, -120), new Vector2(600, 70));
            Img("Key E", prompt.transform, S("ui_key_e"), new Vector2(0f, 0.5f), new Vector2(20, 0), new Vector2(60, 60)).rectTransform.pivot = new Vector2(0f, 0.5f);
            hud.promptText = Txt("Prompt Text", prompt.transform, "", fUI, 34, off, new Vector2(0f, 0.5f), new Vector2(95, 0), new Vector2(500, 60), TextAnchor.MiddleLeft);
            hud.promptText.rectTransform.pivot = new Vector2(0f, 0.5f);
            hud.promptRoot = prompt;
            hud.messageText = Txt("Message", root, "", fUI, 34, off, c, new Vector2(0, -210), new Vector2(1000, 60), TextAnchor.MiddleCenter);

            // note panel
            var note = FullImg("Note Panel", root, null, new Color(0f, 0f, 0f, 0.75f));
            var paper = Img("Paper", note.transform, S("ui_note_paper"), c, Vector2.zero, new Vector2(620, 826));
            hud.noteTitle = Txt("Note Title", paper.transform, "", fNote, 34, new Color(0.15f, 0.12f, 0.15f), new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(520, 60), TextAnchor.UpperCenter, false);
            hud.noteBody = Txt("Note Body", paper.transform, "", fNote, 25, new Color(0.15f, 0.12f, 0.17f), new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(510, 600), TextAnchor.UpperLeft, false);
            hud.noteTitle.rectTransform.pivot = hud.noteBody.rectTransform.pivot = new Vector2(0.5f, 1f);
            Txt("Close Hint", note.transform, "E / Esc - close", fUI, 26, new Color(0.8f, 0.8f, 0.75f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(600, 40), TextAnchor.MiddleCenter);
            hud.notePanel = note.gameObject;

            // level complete panel
            var done = FullImg("Level Complete Panel", root, null, new Color(0f, 0f, 0f, 0.78f));
            var dp = Img("Panel", done.transform, S("ui_panel"), c, Vector2.zero, new Vector2(900, 520), true); dp.type = Image.Type.Sliced;
            Txt("Title", dp.transform, "STREETS CLEARED", fTitle, 72, new Color(0.88f, 0.7f, 0.08f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(860, 100), TextAnchor.MiddleCenter);
            Txt("Body", dp.transform, "You reached the supermarket.\nLevel 2 - Supermarket is coming in the next phase.", fUI, 32, off, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(800, 120), TextAnchor.MiddleCenter);
            Btn("Play Again", dp.transform, "ui_button_retry", "ui_button_retry_hover", new Vector2(0.5f, 0f), new Vector2(-200, 90), new Vector2(360, 80), hud.RestartLevel);
            Btn("Main Menu", dp.transform, "ui_button_mainmenu", "ui_button_mainmenu_hover", new Vector2(0.5f, 0f), new Vector2(200, 90), new Vector2(360, 80), hud.GoToMainMenu);
            hud.levelCompletePanel = done.gameObject;

            // inventory (Tab) - layout is created at runtime by InventoryUI
            var inv = canvas.gameObject.AddComponent<InventoryUI>();
            inv.inventory = hud.inventory; inv.weapons = hud.weapons; inv.flashlight = hud.flashlight; inv.hud = hud;
            inv.titleFont = fTitle; inv.bodyFont = fUI;
            inv.panelSprite = S("ui_panel_inventory"); inv.slotSprite = S("ui_inventory_slot"); inv.slotSelectedSprite = S("ui_inventory_slot_selected");
            inv.buttonSprite = S("ui_button_normal"); inv.buttonHoverSprite = S("ui_button_hover");
            inv.iconKnife = S("icon_weapon_knife"); inv.iconPistol = S("icon_weapon_pistol"); inv.iconBandage = S("icon_bandage");
            inv.iconBottle = S("icon_bottle"); inv.iconCan = S("icon_can"); inv.iconBattery = S("icon_battery"); inv.iconNote = S("icon_note");
            inv.uiSource = hud.uiSource; inv.openClip = Clip("ui_inventory_open"); inv.clickClip = Clip("ui_click");
            // keep the note panel above the inventory panel (inventory root is created as last child at runtime)
            note.gameObject.AddComponent<Canvas>().overrideSorting = true; note.GetComponent<Canvas>().sortingOrder = 20; note.gameObject.AddComponent<GraphicRaycaster>();

            // pause
            var pauseRoot = FullImg("Pause Panel", root, null, new Color(0f, 0f, 0f, 0.7f));
            var pp = Img("Panel", pauseRoot.transform, S("ui_panel_pause"), c, Vector2.zero, new Vector2(620, 600), true); pp.type = Image.Type.Sliced;
            var pm = canvas.gameObject.AddComponent<PauseMenu>(); pm.panel = pauseRoot.gameObject; pm.hud = hud; pm.uiSource = hud.uiSource; pm.clickClip = Clip("ui_click");
            Btn("Resume", pp.transform, "ui_button_resume", "ui_button_resume_hover", c, new Vector2(0, 40), new Vector2(420, 92), pm.Resume);
            Btn("Main Menu", pp.transform, "ui_button_mainmenu", "ui_button_mainmenu_hover", c, new Vector2(0, -80), new Vector2(420, 92), pm.MainMenu);
            return hud;
        }
    }
}
#endif
