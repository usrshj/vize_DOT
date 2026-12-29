using System.Collections.Generic;
using System.IO;
using Cinemachine;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class FinalProjectSetup
{
    private const string VersionPath = "Assets/Scenes/FinalSetupVersion.txt";
    private const int Version = 8;
    private static Material floorMat, platformMat, playerMat, enemyMat, hazardMat, pickupMat, particleMaterial;
    private static ParticleSystem pickupFx, hitFx, landingFx;
    private static TMP_FontAsset font;

    static FinalProjectSetup()
    {
        EditorApplication.delayCall += EnsureScenes;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += EnsureScenes;
    }
    private static void EnsureScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(VersionPath) || File.ReadAllText(VersionPath).Trim() != Version.ToString()) GenerateFinalProject();
    }

    [MenuItem("DOTfinal/Generate Platformer Project")]
    public static void GenerateFinalProject()
    {
        EnsureFolders();
        CreateMaterials();
        pickupFx = CreateParticle("Pickup Spark", new Color(0.2f, 1f, 0.62f), 32f, 0.65f, 0.55f);
        hitFx = CreateParticle("Attack Impact", new Color(1f, 0.36f, 0.12f), 28f, 0.55f, 0.5f);
        landingFx = CreateGroundRiseParticle();
        AnimatorController controller = CreateCharacterAnimator();

        string menuPath = "Assets/Scenes/MainMenu.unity";
        string[] paths = { "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/Level3.unity" };
        List<EditorBuildSettingsScene> build = new List<EditorBuildSettingsScene>();
        BuildMainMenu(menuPath);
        build.Add(new EditorBuildSettingsScene(menuPath, true));
        for (int i = 0; i < paths.Length; i++)
        {
            BuildLevel(i + 1, paths[i], controller);
            build.Add(new EditorBuildSettingsScene(paths[i], true));
        }
        EditorBuildSettings.scenes = build.ToArray();
        File.WriteAllText(VersionPath, Version.ToString());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);
        Debug.Log("DOTfinal main menu and platformer scenes generated.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "FinalAssets");
        EnsureFolder("Assets/FinalAssets", "Animations");
        EnsureFolder("Assets/FinalAssets", "Materials");
        EnsureFolder("Assets/FinalAssets", "Effects");
    }
    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }
    private static Material MakeMaterial(string name, Color color, float metallic = 0f)
    {
        string path = "Assets/FinalAssets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.62f);
        EditorUtility.SetDirty(material);
        return material;
    }
    private static void CreateMaterials()
    {
        floorMat = MakeMaterial("DeepNavy", new Color(0.12f, 0.17f, 0.27f));
        platformMat = MakeMaterial("PlatformTeal", new Color(0.05f, 0.58f, 0.58f), 0.18f);
        playerMat = MakeMaterial("PlayerCyan", new Color(0.08f, 0.72f, 1f), 0.12f);
        enemyMat = MakeMaterial("TargetCoral", new Color(0.95f, 0.2f, 0.24f));
        hazardMat = MakeMaterial("HazardAmber", new Color(1f, 0.54f, 0.08f));
        pickupMat = MakeMaterial("PickupGold", new Color(1f, 0.83f, 0.12f), 0.3f);
        particleMaterial = CreateParticleMaterial();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/OyunYazisi SDF.asset");
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    private static Material CreateParticleMaterial()
    {
        const string path = "Assets/FinalAssets/Effects/ParticleGlow.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader) material.shader = shader;
        material.color = Color.white;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static ParticleSystem CreateParticle(string name, Color color, float rate, float lifetime, float size)
    {
        string path = "Assets/FinalAssets/Effects/" + name.Replace(' ', '_') + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        GameObject root = new GameObject(name);
        ParticleSystem ps = root.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.7f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = lifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
        main.startColor = color;
        main.maxParticles = 80;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)rate) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.22f;
        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = particleMaterial;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ParticleSystem>();
    }

    private static ParticleSystem CreateGroundRiseParticle()
    {
        const string path = "Assets/FinalAssets/Effects/Ground_Rise.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);
        GameObject root = new GameObject("Ground Rise");
        ParticleSystem ps = root.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.9f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new Color(0.2f, 0.82f, 1f);
        main.maxParticles = 80;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.55f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        velocity.y = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = particleMaterial;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ParticleSystem>();
    }

    private static AnimationClip CreateClip(string name, string path, float duration, AnimationCurve scaleY, AnimationCurve armZ)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { name = name, legacy = false, frameRate = 30f };
        if (scaleY != null)
        {
            clip.SetCurve("Visual", typeof(Transform), "localScale.y", scaleY);
            clip.SetCurve("Visual", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, duration, 0f));
        }
        if (armZ != null)
        {
            clip.SetCurve("Visual/RightArm", typeof(Transform), "localEulerAnglesRaw.x", armZ);
        }
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = name != "Sword Attack";
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
    private static AnimatorController CreateCharacterAnimator()
    {
        string path = "Assets/FinalAssets/Animations/Platformer.controller";
        AssetDatabase.DeleteAsset(path);
        AnimationCurve idleScale = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
        AnimationCurve moveScale = new AnimationCurve(new Keyframe(0f, 0.94f), new Keyframe(0.2f, 1.06f), new Keyframe(0.4f, 0.94f));
        AnimationClip idle = CreateClip("Idle", "Assets/FinalAssets/Animations/Idle.anim", 1f, idleScale, null);
        AnimationClip move = CreateClip("Move", "Assets/FinalAssets/Animations/Move.anim", 0.4f, moveScale, null);
        AnimationClip crouchIdle = CreateClip("Crouch Idle", "Assets/FinalAssets/Animations/CrouchIdle.anim", 1f,
            AnimationCurve.Constant(0f, 1f, 0.62f), null);
        AnimationClip crouchMove = CreateClip("Crouch Move", "Assets/FinalAssets/Animations/CrouchMove.anim", 0.6f,
            new AnimationCurve(new Keyframe(0f, 0.58f), new Keyframe(0.3f, 0.66f), new Keyframe(0.6f, 0.58f)), null);
        AnimationClip attack = CreateClip("Sword Attack", "Assets/FinalAssets/Animations/Attack.anim", 0.7f, null,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.22f, -105f), new Keyframe(0.38f, 50f), new Keyframe(0.7f, 0f)));
        AnimationUtility.SetAnimationEvents(attack, new[] { new AnimationEvent { time = 0.36f, functionName = "ApplyAttackHit" } });
        EditorUtility.SetDirty(attack);
        AssetDatabase.SaveAssets();
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("CrouchSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState normal = sm.AddState("Normal Blend Tree", new Vector3(280f, 80f));
        AnimatorState crouch = sm.AddState("Crouch Blend Tree", new Vector3(280f, 220f));
        AnimatorState attackState = sm.AddState("Attack Event", new Vector3(540f, 150f));
        sm.defaultState = normal;
        BlendTree normalTree = new BlendTree { name = "Normal Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(normalTree, controller);
        normalTree.AddChild(idle, 0f);
        normalTree.AddChild(move, 1f);
        normal.motion = normalTree;
        BlendTree crouchTree = new BlendTree { name = "Crouch Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "CrouchSpeed", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(crouchTree, controller);
        crouchTree.AddChild(crouchIdle, 0f);
        crouchTree.AddChild(crouchMove, 1f);
        crouch.motion = crouchTree;
        attackState.motion = attack;
        AnimatorStateTransition nToC = normal.AddTransition(crouch); nToC.hasExitTime = false; nToC.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
        AnimatorStateTransition cToN = crouch.AddTransition(normal); cToN.hasExitTime = false; cToN.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
        AnimatorStateTransition nAttack = normal.AddTransition(attackState); nAttack.hasExitTime = false; nAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        AnimatorStateTransition cAttack = crouch.AddTransition(attackState); cAttack.hasExitTime = false; cAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        AnimatorStateTransition aNormal = attackState.AddTransition(normal); aNormal.hasExitTime = true; aNormal.exitTime = 1f; aNormal.duration = 0.08f; aNormal.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
        AnimatorStateTransition aCrouch = attackState.AddTransition(crouch); aCrouch.hasExitTime = true; aCrouch.exitTime = 1f; aCrouch.duration = 0.08f; aCrouch.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void BuildLevel(int level, string path, AnimatorController controller)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.63f, 0.7f, 0.82f);
        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        var player = CreatePlayer(controller);
        Set(manager, "player", player.GetComponent<PlayerController>());
        Set(manager, "targetScore", 30 + (level - 1) * 10);
        Set(manager, "enemiesRequired", 3);
        Set(manager, "timeLimit", 180f - (level - 1) * 20f);

        Cube("Arena", new Vector3(0f, -0.3f, 0f), new Vector3(28f, 0.6f, 28f), floorMat);
        Cube("North Boundary", new Vector3(0f, 1f, 14f), new Vector3(28f, 2f, 0.5f), platformMat);
        Cube("South Boundary", new Vector3(0f, 1f, -14f), new Vector3(28f, 2f, 0.5f), platformMat);
        Cube("East Boundary", new Vector3(14f, 1f, 0f), new Vector3(0.5f, 2f, 28f), platformMat);
        Cube("West Boundary", new Vector3(-14f, 1f, 0f), new Vector3(0.5f, 2f, 28f), platformMat);
        CreatePlatforms(level);
        CreatePickups(level);
        CreateHazards(level);
        CreateEnemies(level, manager);
        CreateCamera(player.transform);
        CreateLight(level);
        CreateHud(manager);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
    }

    private static GameObject CreatePlayer(AnimatorController controller)
    {
        GameObject root = new GameObject("Player");
        root.tag = "Player";
        root.transform.position = new Vector3(-10f, 0.95f, -10f);
        root.AddComponent<CapsuleCollider>().height = 1.9f;
        // Keep vertical damping low so a full jump can clear the raised platforms.
        Rigidbody rb = root.AddComponent<Rigidbody>(); rb.mass = 1f; rb.linearDamping = 0.15f; rb.angularDamping = 5f; rb.useGravity = true;
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule); visual.name = "Visual"; visual.transform.SetParent(root.transform, false); visual.transform.localPosition = Vector3.zero; visual.transform.localScale = new Vector3(1f,0.9f,1f); visual.GetComponent<Renderer>().sharedMaterial = playerMat; Object.DestroyImmediate(visual.GetComponent<Collider>());
        GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube); arm.name = "RightArm"; arm.transform.SetParent(visual.transform, false); arm.transform.localPosition = new Vector3(0.45f, 0.15f, 0.22f); arm.transform.localScale = new Vector3(0.2f, 0.52f, 0.22f); arm.GetComponent<Renderer>().sharedMaterial = playerMat; Object.DestroyImmediate(arm.GetComponent<Collider>());
        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube); blade.name = "Training Blade"; blade.transform.SetParent(arm.transform, false); blade.transform.localPosition = new Vector3(0f, 0f, 1.35f); blade.transform.localScale = new Vector3(0.55f, 2.3f, 0.4f); blade.GetComponent<Renderer>().sharedMaterial = pickupMat; Object.DestroyImmediate(blade.GetComponent<Collider>());
        GameObject ground = new GameObject("GroundCheck"); ground.transform.SetParent(root.transform, false); ground.transform.localPosition = new Vector3(0f, -0.91f, 0f);
        GameObject attack = new GameObject("AttackOrigin"); attack.transform.SetParent(root.transform, false); attack.transform.localPosition = new Vector3(0f, 0.45f, 0.9f);
        Animator animator = root.AddComponent<Animator>(); animator.runtimeAnimatorController = controller;
        var hp = root.AddComponent<PlayerHealth>(); Set(hp, "isPlayer", true); Set(hp, "maxHealth", 100);
        CreateHealthBar(root.transform, "Player Health Bar");
        var movement = root.AddComponent<PlayerController>();
        Set(movement, "groundCheck", ground.transform); Set(movement, "animator", animator); Set(movement, "landingEffect", landingFx);
        var combat = root.AddComponent<PlayerCombat>();
        Set(combat, "animator", animator); Set(combat, "attackOrigin", attack.transform); Set(combat, "hitEffect", hitFx);
        return root;
    }
    private static void CreatePlatforms(int level)
    {
        float shift = (level - 1) * 0.55f;
        Cube("Jump Platform A", new Vector3(-5f, 0.65f, -3f), new Vector3(4f, 0.5f, 3f), platformMat);
        Cube("Jump Platform B", new Vector3(0f, 1.75f, 0f), new Vector3(4f, 0.5f, 3f), platformMat);
        Cube("Jump Platform C", new Vector3(5f, 2.85f, 3f + shift), new Vector3(4f, 0.5f, 3f), platformMat);
        Cube("Jump Platform D", new Vector3(8f, 1.3f, -5f - shift), new Vector3(3f, 0.5f, 4f), platformMat);
        Cube("Low Step A", new Vector3(-7f, 0.5f, 4f), new Vector3(3f, 0.5f, 3f), platformMat);
        Cube("Low Step B", new Vector3(-3.7f, 1.25f, 6f), new Vector3(3f, 0.5f, 3f), platformMat);
    }
    private static void CreatePickups(int level)
    {
        Vector3[] spots = { new Vector3(-8f,0.65f,-5f), new Vector3(-5f,1.25f,-3f), new Vector3(0f,2.35f,0f), new Vector3(5f,3.45f,3f+(level-1)*0.55f), new Vector3(8f,1.9f,-5f-(level-1)*0.55f), new Vector3(-3.7f,1.85f,6f), new Vector3(10f,0.55f,8f), new Vector3(2f,0.55f,-10f), new Vector3(11f,0.55f,-9f) };
        int count = 6 + level;
        for (int i = 0; i < count; i++)
        {
            GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pickup.name = "Collectible " + (i + 1); pickup.transform.position = spots[i]; pickup.transform.localScale = Vector3.one * 0.55f;
            pickup.GetComponent<Renderer>().sharedMaterial = pickupMat;
            pickup.GetComponent<Collider>().isTrigger = true;
            pickup.AddComponent<Collectible>().SetPoints(10);
            pickup.AddComponent<PickupEffect>(); Set(pickup.GetComponent<PickupEffect>(), "effect", pickupFx);
        }
    }
    private static void CreateHazards(int level)
    {
        for (int i = 0; i < 2 + level % 2; i++)
        {
            GameObject hazard = Cube("Hazard " + (i + 1), new Vector3(-1f + i * 5.5f, 0.18f, 7f - (i % 2) * 5f), new Vector3(2.2f, 0.35f, 0.8f), hazardMat);
            hazard.GetComponent<Collider>().isTrigger = true;
            hazard.AddComponent<Hazard>(); Set(hazard.GetComponent<Hazard>(), "contactEffect", hitFx);
        }
    }
    private static void CreateEnemies(int level, GameManager manager)
    {
        Vector3[] positions = { new Vector3(2f, 0.95f, -4f), new Vector3(9f, 0.95f, 4f), new Vector3(-8f, 0.95f, 8f) };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Training Target " + (i + 1); enemy.transform.position = positions[i]; enemy.transform.localScale = new Vector3(0.82f, 0.95f, 0.82f);
            enemy.GetComponent<Renderer>().sharedMaterial = enemyMat;
            Rigidbody body = enemy.AddComponent<Rigidbody>(); body.mass = 2f; body.constraints = RigidbodyConstraints.FreezeRotation; body.linearDamping = 3f;
            Health health = enemy.AddComponent<Health>(); Set(health, "maxHealth", 100); Set(health, "damageEffect", hitFx);
            EnemyTarget target = enemy.AddComponent<EnemyTarget>(); Set(target, "gameManager", manager);
            CreateHealthBar(enemy.transform, "Target Health Bar");
        }
    }
    private static void CreateHealthBar(Transform parent, string name)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(parent, false); canvasObject.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 8;
        RectTransform rect = canvasObject.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(150f, 20f); canvasObject.transform.localScale = Vector3.one * 0.01f;
        GameObject back = new GameObject("Background", typeof(RectTransform), typeof(Image)); back.transform.SetParent(canvasObject.transform, false); RectTransform br = back.GetComponent<RectTransform>(); br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero; back.GetComponent<Image>().color = new Color(0.07f,0.08f,0.1f,0.9f);
        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(back.transform, false); RectTransform fr = fill.GetComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(2f,2f); fr.offsetMax = new Vector2(-2f,-2f); Image image = fill.GetComponent<Image>(); image.color = parent.name == "Player" ? new Color(0.1f,0.9f,0.55f) : new Color(1f,0.25f,0.19f); image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal;
        HealthBar bar = canvasObject.AddComponent<HealthBar>(); Set(bar, "fill", image);
    }
    private static void CreateCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<Camera>().fieldOfView = 58f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CinemachineBrain>();
        GameObject rigObject = new GameObject("Cinemachine FreeLook Rig");
        CinemachineFreeLook freeLook = rigObject.AddComponent<CinemachineFreeLook>();
        freeLook.Follow = target; freeLook.LookAt = target;
        freeLook.m_XAxis.m_InputAxisName = "Mouse X"; freeLook.m_XAxis.m_MaxSpeed = 300f; freeLook.m_XAxis.m_AccelTime = 0.08f; freeLook.m_XAxis.m_DecelTime = 0.12f; freeLook.m_XAxis.m_InvertInput = false;
        freeLook.m_YAxis.m_InputAxisName = "Mouse Y"; freeLook.m_YAxis.m_MaxSpeed = 2f; freeLook.m_YAxis.m_AccelTime = 0.08f; freeLook.m_YAxis.m_DecelTime = 0.12f; freeLook.m_YAxis.m_InvertInput = false;
        freeLook.m_Orbits[0].m_Height = 4.4f; freeLook.m_Orbits[0].m_Radius = 4.2f;
        freeLook.m_Orbits[1].m_Height = 2.4f; freeLook.m_Orbits[1].m_Radius = 6.2f;
        freeLook.m_Orbits[2].m_Height = 0.8f; freeLook.m_Orbits[2].m_Radius = 4.5f;
        freeLook.m_Lens.FieldOfView = 58f;
        freeLook.m_YAxis.Value = 0.48f;
    }
    private static void CreateLight(int level)
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.35f;
        light.color = level == 2 ? new Color(0.82f,0.91f,1f) : new Color(1f,0.92f,0.8f);
        lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
    }
    private static void BuildMainMenu(string path)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(canvasObject.transform, false);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero; backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero; backgroundRect.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.085f, 1f);

        GameObject card = new GameObject("Menu Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(canvasObject.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f); cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f); cardRect.anchoredPosition = Vector2.zero; cardRect.sizeDelta = new Vector2(760f, 760f);
        card.GetComponent<Image>().color = new Color(0.055f, 0.085f, 0.14f, 0.97f);

        GameObject accent = new GameObject("Accent Line", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(card.transform, false);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0.5f, 1f); accentRect.anchorMax = new Vector2(0.5f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f); accentRect.anchoredPosition = Vector2.zero; accentRect.sizeDelta = new Vector2(760f, 8f);
        accent.GetComponent<Image>().color = new Color(0.05f, 0.82f, 0.88f, 1f);

        CreateMenuText("Game Title", card.transform, "RIFT RUNNER", new Vector2(0f, 230f), new Vector2(700f, 110f), 78, Color.white);
        CreateMenuText("Game Subtitle", card.transform, "3D ACTION PLATFORMER", new Vector2(0f, 165f), new Vector2(700f, 42f), 27, new Color(0.34f, 0.82f, 0.94f));
        CreateMenuText("Game Description", card.transform, "Zıpla, hedefleri alt et ve üç bölümü tamamla.", new Vector2(0f, 105f), new Vector2(700f, 48f), 25, new Color(0.76f, 0.84f, 0.94f));

        Button start = CreateMenuButton("Start Button", "OYUNA BAŞLA", card.transform, new Vector2(0f, 5f), new Color(0.04f, 0.65f, 0.7f));
        Button controls = CreateMenuButton("Controls Button", "KONTROLLER", card.transform, new Vector2(0f, -95f), new Color(0.13f, 0.21f, 0.32f));
        CreateMenuText("Footer", card.transform, "DOTfinal  •  UNITY 6", new Vector2(0f, -325f), new Vector2(700f, 38f), 20, new Color(0.5f, 0.61f, 0.72f));

        GameObject controlsPanel = new GameObject("Controls Panel", typeof(RectTransform), typeof(Image));
        controlsPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform controlsRect = controlsPanel.GetComponent<RectTransform>();
        controlsRect.anchorMin = new Vector2(0.5f, 0.5f); controlsRect.anchorMax = new Vector2(0.5f, 0.5f);
        controlsRect.pivot = new Vector2(0.5f, 0.5f); controlsRect.anchoredPosition = Vector2.zero; controlsRect.sizeDelta = new Vector2(760f, 590f);
        controlsPanel.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.11f, 0.99f);
        CreateMenuText("Controls Title", controlsPanel.transform, "KONTROLLER", new Vector2(0f, 215f), new Vector2(680f, 70f), 48, Color.white);
        CreateMenuText("Controls List", controlsPanel.transform,
            "HAREKET     WASD / OK TUŞLARI\nSPRINT       SOL SHIFT\nEĞİL             C / SOL CTRL\nZIPLA           SPACE\nSALDIRI       SOL TIK / J\nKAMERA       FARE",
            new Vector2(0f, 80f), new Vector2(620f, 270f), 28, new Color(0.78f, 0.88f, 0.97f));
        Button back = CreateMenuButton("Back Button", "GERİ", controlsPanel.transform, new Vector2(0f, -215f), new Color(0.04f, 0.65f, 0.7f));
        controlsPanel.SetActive(false);

        GameObject controllerObject = new GameObject("MainMenuController");
        MainMenuController menu = controllerObject.AddComponent<MainMenuController>();
        Set(menu, "startButton", start); Set(menu, "controlsButton", controls);
        Set(menu, "backButton", back); Set(menu, "controlsPanel", controlsPanel);

        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
    }

    private static Button CreateMenuButton(string name, string label, Transform parent, Vector2 position, Color color)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = new Vector2(420f, 76f);
        Image image = buttonObject.GetComponent<Image>(); image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors; colors.highlightedColor = new Color(0.3f, 0.85f, 0.88f); colors.pressedColor = new Color(0.03f, 0.42f, 0.47f); button.colors = colors;
        CreateMenuText(label + " Label", buttonObject.transform, label, Vector2.zero, new Vector2(400f, 70f), 27, Color.white);
        return button;
    }

    private static TMP_Text CreateMenuText(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f); rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = font; text.text = value; text.fontSize = fontSize; text.color = color;
        text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        return text;
    }

    private static void CreateHud(GameManager manager)
    {
        GameObject canvasObj = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = 0.5f;
        GameObject panel = new GameObject("Top Bar", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(canvasObj.transform,false);
        RectTransform pr = panel.GetComponent<RectTransform>(); pr.anchorMin = new Vector2(0f,1f); pr.anchorMax = new Vector2(1f,1f); pr.pivot = new Vector2(0.5f,1f); pr.sizeDelta = new Vector2(0f,100f);
        panel.GetComponent<Image>().color = new Color(0.035f,0.055f,0.09f,0.9f);
        Set(manager,"scoreText", HudText("Score",panel.transform,"SKOR  0",new Vector2(38,-22),new Vector2(270,55),32));
        Set(manager,"targetText",HudText("Target",panel.transform,"HEDEF  30",new Vector2(340,-22),new Vector2(300,55),32));
        Set(manager,"timerText",HudText("Timer",panel.transform,"SÜRE  180",new Vector2(690,-22),new Vector2(280,55),32));
        Set(manager,"enemyText",HudText("Targets",panel.transform,"HEDEFLER  0/3",new Vector2(1030,-22),new Vector2(400,55),32));
        TMP_Text controls = HudText("Controls",canvasObj.transform,"WASD Hareket    Shift Sprint    C Eğil    Space Zıpla    Sol Tık / J Saldır    Fare Kamera",new Vector2(28,52),new Vector2(1200,45),22);
        controls.alignment = TextAlignmentOptions.BottomLeft;
        TMP_Text state = HudText("Game State",canvasObj.transform,"",Vector2.zero,new Vector2(1100,250),48);
        RectTransform sr = state.rectTransform; sr.anchorMin = new Vector2(0.5f,0.5f); sr.anchorMax = new Vector2(0.5f,0.5f); sr.pivot = new Vector2(0.5f,0.5f); sr.anchoredPosition = new Vector2(0f,20f); state.alignment = TextAlignmentOptions.Center; state.color = new Color(1f,0.88f,0.38f);
        GameObject button = new GameObject("Restart Button",typeof(RectTransform),typeof(Image),typeof(Button)); button.transform.SetParent(canvasObj.transform,false);
        RectTransform rr=button.GetComponent<RectTransform>(); rr.anchorMin=new Vector2(0.5f,0.5f); rr.anchorMax=new Vector2(0.5f,0.5f); rr.anchoredPosition=new Vector2(0,-130); rr.sizeDelta=new Vector2(220,65);
        button.GetComponent<Image>().color=new Color(0.05f,0.65f,0.68f); HudText("Restart Label",button.transform,"RESTART",Vector2.zero,new Vector2(200,58),28).alignment=TextAlignmentOptions.Center;
        button.SetActive(false);
        Set(manager,"stateText",state); Set(manager,"restartButton",button.GetComponent<Button>());

        GameObject pausePanel = new GameObject("Pause Menu Panel", typeof(RectTransform), typeof(Image));
        pausePanel.transform.SetParent(canvasObj.transform, false);
        RectTransform pauseRect = pausePanel.GetComponent<RectTransform>();
        pauseRect.anchorMin = Vector2.zero; pauseRect.anchorMax = Vector2.one; pauseRect.offsetMin = Vector2.zero; pauseRect.offsetMax = Vector2.zero;
        pausePanel.GetComponent<Image>().color = new Color(0.01f, 0.025f, 0.05f, 0.82f);
        GameObject pauseCard = new GameObject("Pause Card", typeof(RectTransform), typeof(Image)); pauseCard.transform.SetParent(pausePanel.transform, false);
        RectTransform pauseCardRect = pauseCard.GetComponent<RectTransform>();
        pauseCardRect.anchorMin = new Vector2(0.5f,0.5f); pauseCardRect.anchorMax = new Vector2(0.5f,0.5f); pauseCardRect.sizeDelta = new Vector2(640f,460f);
        pauseCard.GetComponent<Image>().color = new Color(0.055f,0.085f,0.14f,1f);
        CreateMenuText("Pause Title", pauseCard.transform, "DURAKLATILDI", new Vector2(0f,135f), new Vector2(580f,75f), 46, Color.white);
        Button resume = CreateMenuButton("Resume Button", "OYUNA DÖN", pauseCard.transform, new Vector2(0f,30f), new Color(0.04f,0.65f,0.7f));
        Button mainMenu = CreateMenuButton("Main Menu Button", "ANA MENÜ", pauseCard.transform, new Vector2(0f,-75f), new Color(0.13f,0.21f,0.32f));
        CreateMenuText("Pause Hint", pauseCard.transform, "Devam etmek için ESC tuşuna da basabilirsin.", new Vector2(0f,-175f), new Vector2(600f,45f), 19, new Color(0.68f,0.78f,0.88f));
        pausePanel.SetActive(false);
        Set(manager,"pausePanel",pausePanel); Set(manager,"resumeButton",resume); Set(manager,"mainMenuButton",mainMenu);
        new GameObject("HUD EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }
    private static TMP_Text HudText(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); go.transform.SetParent(parent,false);
        RectTransform rect=go.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(0f,1f); rect.anchorMax=new Vector2(0f,1f); rect.pivot=new Vector2(0f,1f); rect.anchoredPosition=pos; rect.sizeDelta=size;
        TextMeshProUGUI text=go.GetComponent<TextMeshProUGUI>(); text.text=value; text.font=font; text.fontSize=fontSize; text.fontStyle=FontStyles.Bold; text.color=Color.white; text.textWrappingMode=TextWrappingModes.NoWrap; text.raycastTarget=false; return text;
    }
    private static GameObject Cube(string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=material; return go;
    }
    private static void Set(Object target,string propertyName,Object value)
    {
        SerializedObject so=new SerializedObject(target); SerializedProperty property=so.FindProperty(propertyName);
        if(property==null){Debug.LogWarning("Missing serialized field "+propertyName+" on "+target.name);return;}
        property.objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Set(Object target,string propertyName,int value)
    {
        SerializedObject so=new SerializedObject(target); SerializedProperty property=so.FindProperty(propertyName); if(property==null)return; property.intValue=value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Set(Object target,string propertyName,float value)
    {
        SerializedObject so=new SerializedObject(target); SerializedProperty property=so.FindProperty(propertyName); if(property==null)return; property.floatValue=value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Set(Object target,string propertyName,bool value)
    {
        SerializedObject so=new SerializedObject(target); SerializedProperty property=so.FindProperty(propertyName); if(property==null)return; property.boolValue=value; so.ApplyModifiedPropertiesWithoutUndo();
    }
}
