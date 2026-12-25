using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Abyssal.EditorTools
{
    /// <summary>Cria os dados (ScriptableObjects), prefabs jogáveis e o registro GameAssets.</summary>
    public static class PrefabBuilder
    {
        const string DataDir = "Assets/ScriptableObjects", Dir = "Assets/Prefabs";
        static GameAssets ga;

        /// <summary>Dados existentes são preservados: os valores ajustados no Inspector não são sobrescritos.</summary>
        static T Data<T>(string name, Action<T> defaults) where T : ScriptableObject
        {
            Directory.CreateDirectory(DataDir);
            string p = DataDir + "/" + name + ".asset"; var d = AssetDatabase.LoadAssetAtPath<T>(p);
            if (d != null) return d;
            d = ScriptableObject.CreateInstance<T>(); defaults(d); AssetDatabase.CreateAsset(d, p); return d;
        }
        static GameObject Save(GameObject go, string name)
        {
            Directory.CreateDirectory(Dir); var p = PrefabUtility.SaveAsPrefabAsset(go, Dir + "/" + name + ".prefab"); Object.DestroyImmediate(go); return p;
        }
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static Transform F(Component c, string n) { var t = ModelLib.Find(c.transform, n); if (t == null) Debug.LogError(c.name + " sem a peça " + n); return t; }
        static Transform F(GameObject c, string n) => F(c.transform, n);
        static GameObject Child(string n, Transform p, Vector3 pos = default) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; return g; }

        [MenuItem("Abyssal/3. Gerar dados e prefabs")]
        public static void Run()
        {
            Directory.CreateDirectory("Assets/Resources");
            ga = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
            if (ga == null) { ga = ScriptableObject.CreateInstance<GameAssets>(); AssetDatabase.CreateAsset(ga, "Assets/Resources/GameAssets.asset"); }
            DataAssets(); Materials(); Ui(); Sounds(); SmallPrefabs(); Pickups(); PlayerPrefab();
            ga.enemyPrefabs = new[] { Humanoid(EnemyKind.Deformado, "mutant"), Humanoid(EnemyKind.Atirador, "gunner"), Humanoid(EnemyKind.Executor, "brute"), Dog(), Humanoid(EnemyKind.Inchado, "bloater") };
            EditorUtility.SetDirty(ga); AssetDatabase.SaveAssets();
            Debug.Log("Prefabs gerados");
        }

        // ---------------------------------------------------------------- dados
        static void DataAssets()
        {
            ga.player = Data<PlayerData>("Jogador", d => { });
            ga.revolver = Data<WeaponData>("Revolver", d => { d.kind = WeaponKind.Revolver; d.displayName = "REVÓLVER .44"; });
            ga.shotgun = Data<WeaponData>("Escopeta", d =>
            {
                d.kind = WeaponKind.Shotgun; d.displayName = "ESCOPETA DE ALAVANCA"; d.damage = 14f; d.pellets = 10; d.headshotMultiplier = 2f; d.impactForce = 9f; d.magazine = 6; d.maxReserve = 36; d.fireInterval = 0.9f;
                d.reloadTime = 0.55f; d.effectiveRange = 8f; d.maxRange = 45f; d.minDamageFraction = 0.12f; d.spread = 3.4f; d.moveSpread = 0.8f; d.recoilPitch = 6.4f; d.recoilYaw = 1.6f; d.recoilRecovery = 6.5f; d.cameraShake = 0.5f; d.noiseRadius = 40f;
            });
            ga.rifle = Data<WeaponData>("Fuzil", d =>
            {
                d.kind = WeaponKind.Rifle; d.displayName = "FUZIL BALEEIRO"; d.damage = 220f; d.pellets = 1; d.headshotMultiplier = 2f; d.impactForce = 30f; d.pierce = 1f; d.magazine = 5; d.maxReserve = 10; d.fireInterval = 1.2f;
                d.reloadTime = 0.55f; d.effectiveRange = 120f; d.maxRange = 120f; d.minDamageFraction = 1f; d.spread = 0.04f; d.moveSpread = 1.5f; d.recoilPitch = 7f; d.recoilYaw = 1.2f; d.recoilRecovery = 6f; d.cameraShake = 0.55f; d.noiseRadius = 48f;
            });
            ga.shock = Data<AbilityData>("Descarga Abissal", d => { d.kind = AbilityKind.Shock; d.displayName = "DESCARGA ABISSAL"; d.color = C(.25f, .8f, 1f); d.secondaryColor = C(.8f, .97f, 1f); d.manaCost = 15f; d.damage = 25f; d.duration = 2f; d.range = 18f; d.radius = 5f; d.cooldown = .8f; d.maxTargets = 3; });
            ga.levitate = Data<AbilityData>("Mare Gravitacional", d => { d.kind = AbilityKind.Levitate; d.displayName = "MARÉ GRAVITACIONAL"; d.color = C(.66f, .28f, 1f); d.secondaryColor = C(1f, .8f, .35f); d.manaCost = 30f; d.damage = 0f; d.duration = 3f; d.range = 9f; d.radius = 5f; d.cooldown = 3f; d.maxTargets = 8; d.levitateHeight = 1.8f; d.fallDamage = 20f; d.castDelay = .12f; });
            ga.freeze = Data<AbilityData>("Zero Abissal", d => { d.kind = AbilityKind.Freeze; d.displayName = "ZERO ABISSAL"; d.color = C(.6f, .9f, 1f); d.secondaryColor = Color.white; d.manaCost = 25f; d.damage = 10f; d.duration = 4f; d.range = 12f; d.radius = 2.5f; d.cooldown = 2f; d.maxTargets = 3; d.castDelay = .1f; });
            ga.enemies = new[]
            {
                Data<EnemyData>("Deformado", d => { d.kind = EnemyKind.Deformado; d.displayName = "Deformado"; d.painThreshold = 20f; d.mass = 60f; }),
                Data<EnemyData>("Atirador", d => { d.kind = EnemyKind.Atirador; d.displayName = "Atirador"; d.health = 100f; d.chaseSpeed = 3.5f; d.acceleration = 18f; d.turnSpeed = 420f; d.sightRange = 32f; d.reactionTime = .55f; d.attackDamage = 12f; d.attackInterval = 1.5f; d.attackRange = 26f; d.attackWindup = .4f; d.preferredMin = 10f; d.preferredMax = 20f; d.accuracy = .55f; d.magazine = 6; d.reloadTime = 2.4f; d.painThreshold = 34f; d.mass = 75f; d.dropItem = ItemKind.RevolverAmmo; d.dropMin = 3; d.dropMax = 5; }),
                Data<EnemyData>("Executor", d => { d.kind = EnemyKind.Executor; d.displayName = "Executor"; d.health = 200f; d.patrolSpeed = 1.2f; d.chaseSpeed = 3.8f; d.acceleration = 14f; d.turnSpeed = 300f; d.sightRange = 26f; d.reactionTime = .5f; d.attackDamage = 30f; d.attackInterval = 2f; d.attackRange = 11f; d.attackWindup = .55f; d.preferredMin = 3f; d.preferredMax = 8f; d.magazine = 5; d.reloadTime = 3f; d.painThreshold = 80f; d.mass = 120f; d.dropItem = ItemKind.ShotgunAmmo; d.dropMin = 2; d.dropMax = 3; }),
                Data<EnemyData>("Cao Abissal", d => { d.kind = EnemyKind.Cao; d.displayName = "Cão Abissal"; d.health = 40f; d.patrolSpeed = 1.8f; d.chaseSpeed = 8.5f; d.acceleration = 34f; d.turnSpeed = 620f; d.hearingMultiplier = 1.4f; d.attackDamage = 10f; d.attackInterval = 1f; d.attackRange = 1.5f; d.attackWindup = .22f; d.leapDamage = 15f; d.leapRange = 6f; d.leapCooldown = 3f; d.painThreshold = 18f; d.mass = 35f; }),
                // No Inchado, "leap" guarda o raio e o dano da explosão contra outros inimigos; "attackDamage" é o dano no jogador.
                Data<EnemyData>("Inchado", d => { d.kind = EnemyKind.Inchado; d.displayName = "Inchado"; d.health = 1f; d.patrolSpeed = 1.1f; d.chaseSpeed = 6.6f; d.acceleration = 26f; d.turnSpeed = 480f; d.sightRange = 24f; d.reactionTime = .45f; d.attackDamage = 45f; d.attackRange = 2.1f; d.attackWindup = .9f; d.leapDamage = 130f; d.leapRange = 4f; d.painThreshold = 999f; d.mass = 55f; }),
            };
            ga.items = new[]
            {
                Data<ItemData>("Kit Medico", d => { d.kind = ItemKind.Medkit; d.displayName = "Kit médico"; d.restore = 40f; d.maxCarried = 3; d.glow = C(.3f, 1f, .5f); }),
                Data<ItemData>("Pocao de Mana", d => { d.kind = ItemKind.ManaPotion; d.displayName = "Poção de mana"; d.restore = 50f; d.maxCarried = 3; d.glow = C(.2f, .7f, 1f); }),
                Data<ItemData>("Balas de Revolver", d => { d.kind = ItemKind.RevolverAmmo; d.displayName = "Balas de revólver"; d.amount = 12; d.maxCarried = 72; d.glow = C(1f, .7f, .3f); }),
                Data<ItemData>("Cartuchos", d => { d.kind = ItemKind.ShotgunAmmo; d.displayName = "Cartuchos de escopeta"; d.amount = 6; d.maxCarried = 36; d.glow = C(1f, .35f, .2f); }),
                Data<ItemData>("Item Escopeta", d => { d.kind = ItemKind.ShotgunPickup; d.displayName = "Escopeta de alavanca"; d.maxCarried = 1; d.glow = C(1f, .8f, .45f); }),
                Data<ItemData>("Soro Gravitacional", d => { d.kind = ItemKind.LevitatePower; d.displayName = "Maré Gravitacional"; d.maxCarried = 1; d.glow = C(.7f, .3f, 1f); }),
                Data<ItemData>("Soro Congelante", d => { d.kind = ItemKind.FreezePower; d.displayName = "Zero Abissal"; d.maxCarried = 1; d.glow = C(.6f, .92f, 1f); }),
                Data<ItemData>("Balas de Fuzil", d => { d.kind = ItemKind.RifleAmmo; d.displayName = "Cartuchos de fuzil"; d.amount = 3; d.maxCarried = 10; d.glow = C(1f, .95f, .6f); }),
                Data<ItemData>("Item Fuzil", d => { d.kind = ItemKind.RiflePickup; d.displayName = "Fuzil Baleeiro"; d.maxCarried = 1; d.glow = C(1f, .85f, .5f); }),
            };
        }

        static void Materials()
        {
            ga.particleLit = ModelLib.Fx("particula", "FX/particles", false); ga.particleGlow = ModelLib.Fx("particula_brilho", "FX/particles", true, m => m.SetColor("_Color", Color.white * 1.6f));
            ga.beam = ModelLib.Fx("raio", "FX/beam", true, m => m.SetColor("_Color", Color.white * 2.2f));
            ga.lightCone = ModelLib.Fx("cone_luz", "FX/white", true, m => { m.SetFloat("_Cone", 1f); m.SetColor("_Color", new Color(1f, .9f, .7f, .13f)); });
            ga.decalBlood = ModelLib.Decal("blood"); ga.decalBullet = ModelLib.Decal("bullet"); ga.decalPool = ModelLib.Decal("pool"); ga.decalScorch = ModelLib.Decal("scorch"); ga.decalFrost = ModelLib.Decal("frost");
            ga.ice = Ice(false); ga.gibMaterial = ModelLib.Get("hands");
            ga.gibMeshes = new[] { ModelLib.FirstMesh("gib0"), ModelLib.FirstMesh("gib1"), ModelLib.FirstMesh("gib2"), ModelLib.FirstMesh("gib3") };
            ga.iceMeshes = new[] { ModelLib.FirstMesh("ice0"), ModelLib.FirstMesh("ice1"), ModelLib.FirstMesh("ice2") };
        }
        static Material Ice(bool vm) => ModelLib.Mat("gelo" + (vm ? "_vm" : ""), "Abyssal/RetroLit", m =>
        { m.SetTexture("_BaseMap", ModelLib.Tex("Environment/glass")); m.SetColor("_BaseColor", new Color(1.1f, 1.5f, 1.7f, 1f)); m.SetColor("_EmissionColor", new Color(.03f, .1f, .14f)); m.SetFloat("_Specular", 2.4f); m.SetFloat("_Gloss", 60f); m.SetFloat("_Translucent", .8f); m.SetFloat("_ViewModel", vm ? 1f : 0f); });

        static void Ui()
        {
            ga.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/VT323-Regular.ttf"); ga.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Limelight-Regular.ttf");
            var l = new List<Sprite>(); foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/Textures/UI" })) l.Add(AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g)));
            ga.icons = l.ToArray(); if (l.Count < 10) Debug.LogError("Sprites da interface não importados: " + l.Count);
        }

        [Serializable] class SoundMeta { public string key; public float volume, pitch, min, max; public int n; public bool loop; }
        [Serializable] class SoundList { public SoundMeta[] list; }
        static void Sounds()
        {
            var meta = JsonUtility.FromJson<SoundList>("{\"list\":" + File.ReadAllText("ArtSource/Export/_sounds.json") + "}");
            ga.sounds.Clear(); int missing = 0;
            foreach (var s in meta.list)
            {
                var clips = new List<AudioClip>();
                for (int i = 0; i < s.n; i++) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + s.key + "_" + i + ".wav"); if (c != null) clips.Add(c); else missing++; }
                ga.sounds.Add(new SoundEntry { key = s.key, clips = clips.ToArray(), volume = s.volume, pitchVariation = s.pitch, minDistance = s.min, maxDistance = s.max });
            }
            if (missing > 0) Debug.LogError("Clipes ausentes: " + missing);
        }

        // ---------------------------------------------------------------- itens e cápsulas
        static void SmallPrefabs()
        {
            GameObject Casing(string model, string sound, string name)
            {
                var g = ModelLib.Build(model, true); Layers.SetRecursive(g, Layers.Debris); g.transform.localScale = Vector3.one * 1.25f;
                var rb = g.AddComponent<Rigidbody>(); rb.mass = .02f; rb.angularDamping = .6f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var c = g.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = .009f; c.height = .045f; var s = g.AddComponent<Casing>(); s.sound = sound;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                return Save(g, name);
            }
            ga.revolverCasing = Casing("casing_revolver", "casing_brass", "CapsulaRevolver"); ga.shotgunCasing = Casing("casing_shotgun", "casing_shell", "CapsulaEscopeta");
            ga.rifleCasing = Casing("casing_rifle", "casing_brass", "CapsulaFuzil"); ga.liveRifle = Save(ModelLib.Build("rifle_live", true, true), "BalaFuzilViva");
            ga.liveRound = Save(ModelLib.Build("round_live", true, true), "BalaViva"); ga.liveShell = Save(ModelLib.Build("shell_live", true, true), "CartuchoVivo");
        }

        static void Pickups()
        {
            string[] models = { "pk_medkit", "pk_potion", "pk_ammo_revolver", "pk_ammo_shotgun", "shotgun_world", "pk_levitate", "pk_freeze", "pk_ammo_rifle", "rifle_world" };
            string[] names = { "ItemKit", "ItemPocao", "ItemBalas", "ItemCartuchos", "ItemEscopeta", "ItemLevitacao", "ItemGelo", "ItemBalasFuzil", "ItemFuzil" };
            for (int i = 0; i < models.Length; i++)
            {
                var root = new GameObject(names[i]); var v = ModelLib.Build(models[i], false); v.transform.SetParent(root.transform, false);
                if (i == 4 || i == 8) { v.transform.localPosition = new Vector3(0f, .1f, -.2f); v.transform.localRotation = Quaternion.Euler(0f, 0f, 84f); }
                else if (i < 4 || i == 7) v.transform.localScale = Vector3.one * 1.15f;
                bool big = ((ItemKind)i).IsMajor();
                var c = root.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = big ? .55f : .8f; c.center = Vector3.up * .3f;
                var p = root.AddComponent<Pickup>(); p.kind = (ItemKind)i; p.amount = i == 2 ? 12 : i == 3 ? 6 : i == 7 ? 3 : 1; p.requireInteract = big; p.visual = v.transform;
                var l = Child("Brilho", root.transform, Vector3.up * .55f).AddComponent<Light>(); l.type = LightType.Point; l.range = big ? 4f : 2.4f; l.color = ga.items[i].glow; l.intensity = .7f; l.shadows = LightShadows.None; p.glow = l;
                Layers.SetRecursive(root, Layers.Interact);
                ga.items[i].prefab = Save(root, names[i]); EditorUtility.SetDirty(ga.items[i]);
            }
        }

        // ---------------------------------------------------------------- jogador
        static Transform Pivot(string name, Transform parent, Vector3 pos) => Child(name, parent, pos).transform;
        static MeshRenderer Flash(Transform muzzle, bool vm)
        {
            var g = new GameObject("Clarao"); g.transform.SetParent(muzzle, false); g.AddComponent<MeshFilter>().sharedMesh = FlashMesh(); var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = ModelLib.Fx("clarao" + (vm ? "_vm" : ""), "FX/muzzle", true, m => { m.SetColor("_Color", new Color(1f, .82f, .5f) * 2.6f); m.SetFloat("_ViewModel", vm ? 1f : 0f); m.SetFloat("_FogFade", 0f); });
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }
        /// <summary>Estrela frontal mais dois planos cruzados ao longo do cano.</summary>
        static Mesh FlashMesh()
        {
            string p = ModelLib.MeshDir + "/clarao.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (m != null) return m;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Q(Vector3 c, Vector3 a, Vector3 b) { int i = v.Count; v.Add(c - a - b); v.Add(c + a - b); v.Add(c + a + b); v.Add(c - a + b); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1)); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            Q(new Vector3(0, 0, .1f), Vector3.right * .55f, Vector3.up * .55f); Q(new Vector3(0, 0, .4f), Vector3.right * .3f, Vector3.forward * .5f); Q(new Vector3(0, 0, .4f), Vector3.up * .3f, Vector3.forward * .5f);
            m = new Mesh { name = "clarao" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); var n = new Vector3[v.Count]; var c = new Color[v.Count]; for (int i = 0; i < n.Length; i++) { n[i] = Vector3.back; c[i] = Color.white; } m.normals = n; m.colors = c; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, p); return m;
        }

        static void PlayerPrefab()
        {
            var go = new GameObject("Jogador") { layer = Layers.Player, tag = "Player" };
            var cc = go.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .34f; cc.center = Vector3.up * .9f; cc.stepOffset = .38f; cc.skinWidth = .03f; cc.slopeLimit = 48f; cc.minMoveDistance = 0f;
            var rig = go.AddComponent<PlayerRig>(); var motor = go.AddComponent<PlayerMotor>(); motor.data = ga.player; var vit = go.AddComponent<PlayerVitals>(); vit.data = ga.player;
            var inv = go.AddComponent<PlayerInventory>(); var inter = go.AddComponent<PlayerInteraction>(); var wc = go.AddComponent<WeaponController>(); var ac = go.AddComponent<AbilityController>();
            var sh = go.AddComponent<ShockAbility>(); sh.data = ga.shock; var lv = go.AddComponent<LevitateAbility>(); lv.data = ga.levitate; var fr = go.AddComponent<FreezeAbility>(); fr.data = ga.freeze;
            ac.shock = sh; ac.levitate = lv; ac.freeze = fr;
            var head = Child("Camera", go.transform, Vector3.up * 1.66f); head.tag = "MainCamera";
            var cam = head.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 140f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowMSAA = false;
            var ucd = cam.GetUniversalAdditionalCameraData(); ucd.renderPostProcessing = true; ucd.antialiasing = AntialiasingMode.None;
            head.AddComponent<AudioListener>(); var pc = head.AddComponent<PlayerCamera>(); pc.cam = cam;
            // Lanterna fraca: preenche o primeiro plano sem apagar as sombras do cenário.
            var fill = Child("LuzPropria", head.transform, new Vector3(0f, -.1f, .1f)).AddComponent<Light>(); fill.type = LightType.Point; fill.range = 7f; fill.intensity = .38f; fill.color = C(.62f, .82f, .9f); fill.shadows = LightShadows.None;

            var vm = Child("Maos", head.transform).AddComponent<ViewModelRig>(); vm.viewFov = 54f;
            var right = Pivot("Direita", vm.transform, new Vector3(.155f, -.15f, .36f)); var left = Pivot("Esquerda", vm.transform, new Vector3(-.19f, -.165f, .42f)); vm.right = right; vm.left = left;
            var holder = Pivot("Suporte", right, Vector3.zero); wc.holder = holder;

            // Revólver
            var rgo = Child("Revolver", holder); var rw = rgo.AddComponent<RevolverWeapon>(); var rm = ModelLib.Build("revolver", true, true); rm.name = "Modelo"; rm.transform.SetParent(rgo.transform, false);
            rm.transform.localRotation = Quaternion.Euler(-1f, -2.5f, 0f);
            rw.data = ga.revolver; rw.model = rm.transform; rw.muzzle = F(rm, "Muzzle"); rw.crane = F(rm, "Crane"); rw.cylinder = F(rm, "Cylinder"); rw.hammer = F(rm, "Hammer"); rw.trigger = F(rm, "Trigger"); rw.finger = F(rm, "FingerR"); rw.ejector = F(rm, "Ejector");
            rw.rounds = new Transform[6]; for (int i = 0; i < 6; i++) rw.rounds[i] = F(rm, "Round" + i);
            rw.floating = new Transform[6]; for (int i = 0; i < 6; i++) { var f = (GameObject)PrefabUtility.InstantiatePrefab(ga.liveRound); f.name = "Flutuante" + i; f.transform.SetParent(rgo.transform, false); f.transform.localScale = Vector3.one * 1.3f; f.SetActive(false); rw.floating[i] = f.transform; }
            rw.muzzleFlash = Flash(rw.muzzle, true);

            // Escopeta: o corpo gira em torno do laço da alavanca.
            var sgo = Child("Escopeta", holder); var sw = sgo.AddComponent<ShotgunWeapon>(); var sm = ModelLib.Build("shotgun", true, true); sm.name = "Modelo"; sm.transform.SetParent(sgo.transform, false);
            sm.transform.localPosition = new Vector3(0f, .0f, -.02f); sm.transform.localRotation = Quaternion.Euler(-1f, -2.5f, 0f);
            var spin = Pivot("Giro", sm.transform, new Vector3(0f, -.03f, -.01f)); F(sm, "Body").SetParent(spin, true);
            sw.data = ga.shotgun; sw.model = sm.transform; sw.spin = spin; sw.lever = F(sm, "Lever"); sw.hand = F(sm, "HandS"); sw.gate = F(sm, "Gate"); sw.ejector = F(sm, "Ejector"); sw.muzzle = F(sm, "Muzzle");
            var shell = (GameObject)PrefabUtility.InstantiatePrefab(ga.liveShell); shell.name = "CartuchoFlutuante"; shell.transform.SetParent(sgo.transform, false); shell.SetActive(false); sw.shell = shell.transform; sw.muzzleFlash = Flash(sw.muzzle, true);
            // Fuzil de ferrolho
            var fgo = Child("Fuzil", holder); var fw = fgo.AddComponent<RifleWeapon>(); var fm = ModelLib.Build("rifle", true, true); fm.name = "Modelo"; fm.transform.SetParent(fgo.transform, false);
            fm.transform.localPosition = new Vector3(0f, .0f, -.03f); fm.transform.localRotation = Quaternion.Euler(-1f, -2.5f, 0f);
            fw.data = ga.rifle; fw.model = fm.transform; fw.bolt = F(fm, "Bolt"); fw.knob = F(fm, "Knob"); fw.hand = F(fm, "HandR"); fw.finger = F(fm, "FingerR"); fw.port = F(fm, "Port"); fw.foreGrip = F(fm, "ForeGrip"); fw.ejector = F(fm, "Ejector"); fw.topRound = F(fm, "TopRound"); fw.muzzle = F(fm, "Muzzle");
            var lr = (GameObject)PrefabUtility.InstantiatePrefab(ga.liveRifle); lr.name = "BalaFlutuante"; lr.transform.SetParent(fgo.transform, false); lr.SetActive(false); fw.round = lr.transform; fw.muzzleFlash = Flash(fw.muzzle, true);
            wc.revolver = rw; wc.shotgun = sw; wc.rifle = fw;

            // Mão esquerda mutante
            var lgo = Child("MaoMutante", left); var lh = lgo.AddComponent<LeftHandView>(); var lm = ModelLib.Build("hand_left", true, true); lm.name = "Modelo"; lm.transform.SetParent(lgo.transform, false);
            lh.model = lm.transform; lh.palm = F(lm, "PalmPoint"); lh.fingerA = new Transform[5]; lh.fingerB = new Transform[5]; lh.tips = new Transform[5];
            for (int i = 0; i < 5; i++) { lh.fingerA[i] = F(lm, "F" + i + "A"); lh.fingerB[i] = F(lm, "F" + i + "B"); lh.tips[i] = F(lm, "Tip" + i); }
            var ic = F(lm, "IceCrystals"); lh.iceCrystals = ic.gameObject; ic.GetComponent<MeshRenderer>().sharedMaterial = Ice(true);
            var skin = new List<Renderer>(); foreach (var r in lm.GetComponentsInChildren<Renderer>()) if (r.transform != ic) skin.Add(r); lh.skin = skin.ToArray();
            var gl = Child("BrilhoPoder", lgo.transform, new Vector3(0f, .05f, .12f)).AddComponent<Light>(); gl.type = LightType.Point; gl.range = 3.2f; gl.intensity = .5f; gl.shadows = LightShadows.None; lh.glow = gl;

            Layers.SetRecursive(vm.gameObject, Layers.ViewModel);
            rig.motor = motor; rig.cam = pc; rig.vitals = vit; rig.inventory = inv; rig.interaction = inter; rig.weapons = wc; rig.abilities = ac; rig.viewModel = vm; rig.leftHand = lh;
            ga.playerPrefab = Save(go, "Jogador");
        }

        // ---------------------------------------------------------------- inimigos
        static BoxCollider Box(Transform t, Vector3 grow, float extendDown = 0f)
        {
            var b = t.gameObject.AddComponent<BoxCollider>(); var bb = t.GetComponent<MeshFilter>().sharedMesh.bounds; Vector3 s = Vector3.Scale(bb.size, grow), c = bb.center;
            if (extendDown > 0f) { s.y += extendDown; c.y -= extendDown * .5f; }
            b.size = s; b.center = c; return b;
        }
        static Enemy Base(GameObject go, EnemyData d, float height, float radius)
        {
            go.layer = Layers.Enemy;
            var cap = go.AddComponent<CapsuleCollider>(); cap.height = height; cap.radius = radius; cap.center = Vector3.up * height * .5f;
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var ag = go.AddComponent<NavMeshAgent>(); ag.enabled = false; ag.height = height; ag.radius = radius; ag.speed = d.chaseSpeed; ag.stoppingDistance = 0f; ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; ag.autoTraverseOffMeshLink = true;
            var e = go.AddComponent<Enemy>(); e.data = d; e.move = go.AddComponent<EnemyLocomotion>(); e.move.agent = ag; e.move.bodyHeight = height; e.move.bodyRadius = radius; e.ragdoll = go.AddComponent<EnemyRagdoll>(); go.AddComponent<EnemySenses>(); return e;
        }
        static GameObject Weapon(string model, Transform socket) { var w = ModelLib.Build(model, true); w.transform.SetParent(socket, false); return w; }

        static GameObject Humanoid(EnemyKind kind, string model)
        {
            var d = ga.enemies[(int)kind]; var go = new GameObject(d.displayName); bool brute = kind == EnemyKind.Executor;
            var e = Base(go, d, brute ? 1.95f : 1.85f, brute ? .42f : .34f);
            var m = ModelLib.Build(model, true); m.name = "Modelo"; m.transform.SetParent(go.transform, false);
            var an = go.AddComponent<HumanoidAnimator>(); e.animator = an; an.style = kind == EnemyKind.Deformado || kind == EnemyKind.Inchado ? HumanoidAnimator.Style.Brawler : brute ? HumanoidAnimator.Style.Shotgun : HumanoidAnimator.Style.Pistol;
            an.root = F(m, "Hips"); an.spine = F(m, "Spine"); an.head = F(m, "Head"); an.upperArmL = F(m, "UpperArmL"); an.foreArmL = F(m, "ForeArmL"); an.handL = F(m, "HandL"); an.upperArmR = F(m, "UpperArmR"); an.foreArmR = F(m, "ForeArmR"); an.handR = F(m, "HandR");
            an.thighL = F(m, "ThighL"); an.shinL = F(m, "ShinL"); an.footL = F(m, "FootL"); an.thighR = F(m, "ThighR"); an.shinR = F(m, "ShinR"); an.footR = F(m, "FootR");
            an.bones = new[] { an.root, an.spine, an.head, an.upperArmL, an.foreArmL, an.handL, an.upperArmR, an.foreArmR, an.handR, an.thighL, an.shinL, an.footL, an.thighR, an.shinR, an.footR };
            e.head = an.head; e.chest = Pivot("Peito", an.spine, new Vector3(0f, .24f, 0f));

            // Pedaço da cabeça em objeto próprio para poder sumir sem desligar o osso.
            var hm = Child("Cabeca", an.head).transform; hm.gameObject.AddComponent<MeshFilter>().sharedMesh = an.head.GetComponent<MeshFilter>().sharedMesh; var hr = hm.gameObject.AddComponent<MeshRenderer>(); hr.sharedMaterials = an.head.GetComponent<MeshRenderer>().sharedMaterials;

            float k = brute ? 1.7f : 1f;
            var defs = new (Transform t, BodyPart p, float mass, int parent, bool cut, Vector3 grow, float down)[]
            {
                (an.root, BodyPart.Torso, 14f, -1, false, new Vector3(1.05f, 1f, 1f), 0f), (an.spine, BodyPart.Torso, 22f, 0, false, new Vector3(1f, 1f, 1f), 0f), (an.head, BodyPart.Head, 5f, 1, false, new Vector3(1.1f, 1.02f, 1.1f), 0f),
                (an.upperArmL, BodyPart.Arm, 3f, 1, true, Vector3.one * 1.1f, 0f), (an.foreArmL, BodyPart.Arm, 2.2f, 3, true, new Vector3(1.2f, 1f, 1.2f), .1f), (an.upperArmR, BodyPart.Arm, 3f, 1, true, Vector3.one * 1.1f, 0f), (an.foreArmR, BodyPart.Arm, 2.2f, 5, true, new Vector3(1.2f, 1f, 1.2f), .1f),
                (an.thighL, BodyPart.Leg, 7f, 0, true, Vector3.one * 1.05f, 0f), (an.shinL, BodyPart.Leg, 4.5f, 7, true, new Vector3(1.1f, 1f, 1.3f), .08f), (an.thighR, BodyPart.Leg, 7f, 0, true, Vector3.one * 1.05f, 0f), (an.shinR, BodyPart.Leg, 4.5f, 9, true, new Vector3(1.1f, 1f, 1.3f), .08f),
            };
            Parts(e, m, defs, an.bones, k, brute);
            Object.DestroyImmediate(an.head.GetComponent<MeshRenderer>()); Object.DestroyImmediate(an.head.GetComponent<MeshFilter>());
            e.ragdoll.headPieces = new[] { hm.gameObject }; e.ragdoll.headStump = F(m, "Stump_Head").gameObject;

            if (kind == EnemyKind.Deformado) { an.weapon = F(m, "Weapon"); e.ragdoll.heldWeapon = an.weapon.gameObject; }
            else if (kind == EnemyKind.Inchado) an.sac = F(m, "Sac");
            else
            {
                var w = Weapon(brute ? "shotgun_world" : "revolver_world", F(m, "WeaponR")); an.weapon = w.transform; e.ragdoll.heldWeapon = w;
                var gun = go.AddComponent<EnemyGun>(); gun.shotgun = brute; gun.muzzle = F(w, "Muzzle"); gun.flash = Flash(gun.muzzle, false); gun.flash.transform.localScale = Vector3.one * (brute ? .42f : .28f);
                if (brute) { an.weaponLever = F(w, "Lever"); an.foreGrip = F(w, "ForeGrip"); }
            }
            return Finish(e, go, m);
        }

        static void Parts(Enemy e, GameObject m, (Transform t, BodyPart p, float mass, int parent, bool cut, Vector3 grow, float down)[] defs, Transform[] bones, float massK, bool armoured)
        {
            var parts = new EnemyRagdoll.Part[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i]; Box(d.t, d.grow, d.down); d.t.gameObject.layer = Layers.Hitbox;
                var h = d.t.gameObject.AddComponent<Hitbox>(); h.owner = e; h.part = d.p; h.boneIndex = Array.IndexOf(bones, d.t); h.armored = armoured && d.p == BodyPart.Torso;
                var part = parts[i] = new EnemyRagdoll.Part { bone = d.t, box = h, mass = d.mass * massK, parent = d.parent, severable = d.cut };
                if (!d.cut) continue;
                var a = ModelLib.Find(m.transform, "Stump_" + d.t.name); var b = ModelLib.Find(m.transform, "Cap_" + d.t.name);
                part.stumpOnBody = a != null ? a.gameObject : null; part.stumpOnLimb = b != null ? b.gameObject : null;
            }
            e.ragdoll.parts = parts;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Stump_") || t.name.StartsWith("Cap_")) t.gameObject.SetActive(false);
        }

        static GameObject Dog()
        {
            var d = ga.enemies[(int)EnemyKind.Cao]; var go = new GameObject(d.displayName); var e = Base(go, d, .95f, .36f);
            var m = ModelLib.Build("dog", true); m.name = "Modelo"; m.transform.SetParent(go.transform, false);
            var an = go.AddComponent<DogAnimator>(); e.animator = an; an.root = F(m, "Hips"); an.chest = F(m, "Chest"); an.neck = F(m, "Neck"); an.head = F(m, "Head"); an.jaw = F(m, "Jaw"); an.tail = F(m, "Tail");
            string[] l = { "FL", "FR", "BL", "BR" }; an.legUpper = new Transform[4]; an.legLower = new Transform[4]; for (int i = 0; i < 4; i++) { an.legUpper[i] = F(m, "Leg" + l[i] + "U"); an.legLower[i] = F(m, "Leg" + l[i] + "L"); }
            var bones = new List<Transform> { an.root, an.chest, an.neck, an.head, an.jaw, an.tail }; bones.AddRange(an.legUpper); bones.AddRange(an.legLower); an.bones = bones.ToArray();
            e.head = an.head; e.chest = Pivot("Peito", an.chest, new Vector3(0f, .03f, .1f));
            var hm = Child("Cabeca", an.head).transform; hm.gameObject.AddComponent<MeshFilter>().sharedMesh = an.head.GetComponent<MeshFilter>().sharedMesh; hm.gameObject.AddComponent<MeshRenderer>().sharedMaterials = an.head.GetComponent<MeshRenderer>().sharedMaterials;
            var defs = new List<(Transform, BodyPart, float, int, bool, Vector3, float)>
            { (an.root, BodyPart.Torso, 8f, -1, false, Vector3.one * 1.05f, 0f), (an.chest, BodyPart.Torso, 11f, 0, false, Vector3.one, 0f), (an.neck, BodyPart.Torso, 3f, 1, false, Vector3.one, 0f), (an.head, BodyPart.Head, 3f, 2, false, new Vector3(1.35f, 1.25f, 1.15f), 0f) };
            for (int i = 0; i < 4; i++) { defs.Add((an.legUpper[i], BodyPart.Leg, 1.6f, i < 2 ? 1 : 0, true, Vector3.one * 1.15f, 0f)); defs.Add((an.legLower[i], BodyPart.Leg, 1f, defs.Count - 1, false, Vector3.one * 1.2f, 0f)); }
            Parts(e, m, defs.ToArray(), an.bones, 1f, false);
            Object.DestroyImmediate(an.head.GetComponent<MeshRenderer>()); Object.DestroyImmediate(an.head.GetComponent<MeshFilter>());
            e.ragdoll.headPieces = new[] { hm.gameObject, an.jaw.gameObject }; e.ragdoll.headStump = F(m, "Stump_Head").gameObject;
            return Finish(e, go, m);
        }

        static GameObject Finish(Enemy e, GameObject go, GameObject m)
        {
            e.brain = go.AddComponent<EnemyBrain>();
            var rs = new List<Renderer>(); foreach (var r in m.GetComponentsInChildren<Renderer>(true)) if (r.name != "Clarao") rs.Add(r); e.renderers = rs.ToArray();
            return Save(go, e.data.name);
        }
    }
}
