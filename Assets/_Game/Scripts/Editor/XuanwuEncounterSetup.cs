using System.Collections.Generic;
using System.IO;
using TanShadow.Seasons;
using TanShadow.Winter;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TanShadow.EditorTools
{
    // Собирает бой с Сюаньу в открытой зимней сцене (Winter_new 1): директор, змея, хребты, сердце,
    // погода, заливки, точка возрождения. Повторный запуск пересобирает объект «Xuanwu Encounter».
    public static class XuanwuEncounterSetup
    {
        const string DataDir = "Assets/_Game/Data/Winter";
        const string ArtDir = "Assets/_Game/Art/Winter/Xuanwu";
        const string RootName = "Xuanwu Encounter";

        // [Tbd] Положение по сцене Winter_new 1: центр панциря и начало подъёма к нему у головы.
        static readonly Vector3 ShellCenterXZ = new Vector3(-496.7f, 0f, 344.27f);
        static readonly Vector3 SpawnXZ = new Vector3(-285f, 0f, 705f);
        static readonly Vector3 SpawnLookXZ = new Vector3(-312f, 0f, 545f);

        [MenuItem("Tools/Tan Shadow/Winter/Setup Xuanwu Encounter")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var snakeGo = Find("WinterSnake");
            var heartGo = Find("Heart");
            var heroGo = Find("Guardian Player");   // героиня с motion matching; старый контроллер — «Player»
            if (heroGo == null) heroGo = Find("Player");
            if (snakeGo == null || heartGo == null || heroGo == null)
            {
                EditorUtility.DisplayDialog("Xuanwu", "В открытой сцене нужны объекты WinterSnake, Heart и Guardian Player (или Player).", "OK");
                return;
            }
            var terrains = Object.FindObjectsByType<Terrain>();

            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ArtDir);
            var tuning = LoadOrCreate<XuanwuTuning>(DataDir + "/XuanwuTuning.asset");
            var snowMat = SnowMaterial();

            var old = Find(RootName);
            var authoredRidges = old != null ? old.transform.Find("Ridges") : null;
            if (authoredRidges != null) authoredRidges.SetParent(null, true);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName);
            SceneManager_Move(root, scene);

            // Героиня
            var bridge = heroGo.GetComponent<HeroBridge>();
            if (bridge == null) bridge = heroGo.AddComponent<LegacyHeroBridge>();

            // Змея
            var snake = snakeGo.GetComponent<XuanwuSnake>();
            if (snake == null) snake = snakeGo.AddComponent<XuanwuSnake>();
            snake.terrains = terrains;

            // Директор
            var encounter = root.AddComponent<XuanwuEncounter>();
            encounter.tuning = tuning;
            encounter.hero = bridge;
            encounter.snake = snake;
            encounter.snakeGlow = snakeGo.GetComponent<WinterLocalizedGlow>();
            encounter.heart = heartGo.transform;
            encounter.heartGlow = heartGo.GetComponent<WinterLocalizedGlow>();
            var heartLight = heartGo.transform.Find("Heart Red Light");
            if (heartLight != null) encounter.heartLight = heartLight.GetComponent<Light>();
            encounter.terrains = terrains;
            encounter.cover = root.AddComponent<YinYangCover>();
            encounter.impulse = root.AddComponent<CinemachineImpulseSource>();

            var world = root.AddComponent<DeadWorld>();
            var worldRoots = new List<Transform>();
            foreach (var name in new[] { "XuanwuHead", "XuanwuPaw", "GameObject" })
            {
                var go = Find(name);
                if (go != null) worldRoots.Add(go.transform);
            }
            world.worldRoots = worldRoots.ToArray();
            world.exclude = new[] { heroGo.transform };
            encounter.world = world;

            // Точки
            encounter.shellCenter = Marker(root, "Shell center", OnGround(ShellCenterXZ, terrains, 0f));
            var spawn = Marker(root, "Hero spawn", OnGround(SpawnXZ, terrains, 1.5f));
            var look = SpawnLookXZ - SpawnXZ;
            spawn.rotation = Quaternion.LookRotation(new Vector3(look.x, 0f, look.z));
            encounter.heroSpawn = spawn;

            // При повторной сборке сохраняем подогнанные к модели коллайдеры.
            if (authoredRidges != null)
            {
                authoredRidges.SetParent(root.transform, true);
                encounter.ridges = authoredRidges.GetComponentsInChildren<XuanwuRidgeGrabPoint>(true);
            }
            else
            {
                encounter.ridges = System.Array.Empty<XuanwuRidgeGrabPoint>();
            }

            // Снег
            encounter.snowFx = SnowBursts(root.transform, snowMat);

            // Погода
            var weatherGo = new GameObject("Weather");
            weatherGo.transform.SetParent(root.transform, false);
            var weather = weatherGo.AddComponent<XuanwuWeather>();
            weather.routeFog = FogVolume(weatherGo.transform, "Atmosphere_Winter_Fog", 10f,
                FogProfile("Atmosphere_Winter_Fog", 600f, new Color(0.72f, 0.76f, 0.82f)));
            weather.blizzard = FogVolume(weatherGo.transform, "Atmosphere_Winter_Blizzard", 11f,
                FogProfile("Atmosphere_Winter_Blizzard", 90f, new Color(0.82f, 0.86f, 0.92f)));
            weather.blizzardSnow = BlizzardSnow(weatherGo.transform, snowMat);
            encounter.weather = weather;

            WireVictory();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log($"[Xuanwu] Бой собран: хребтов {encounter.ridges.Length}, террейнов {terrains.Length}, мост героини {bridge.GetType().Name}");
        }

        // Как в других сезонах: объект «Victory → space» ловит SeasonProgress.Defeated(Winter) и под белой
        // заливкой-загрузкой уводит в Space_AfterXuanwu (§13.5). Тот же объект ставит меню
        // «Wire season victories to space» (SpaceSceneBuilder.WireSeasons).
        static void WireVictory()
        {
            const string loadingPath = "Assets/_Project/Data/Narrative/Slideshows/LoadingCoverConfig.asset";
            var go = Find("Victory → space");
            if (go == null) go = new GameObject("Victory → space");
            var link = go.GetComponent<VictoryToSpace>();
            if (link == null) link = go.AddComponent<VictoryToSpace>();
            link.season = Season.Winter;
            link.spaceScene = "Space_AfterXuanwu";
            link.loadingConfig = AssetDatabase.LoadAssetAtPath<ShadowTan.Narrative.LoadingCoverConfig>(loadingPath);
            link.waitForPlayerReturn = false;
            EditorUtility.SetDirty(link);
            if (link.loadingConfig == null) Debug.LogWarning("[Xuanwu] Нет " + loadingPath);
        }

        static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

        static GameObject Find(string name)
        {
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Transform Marker(GameObject root, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.position = position;
            return go.transform;
        }

        static Vector3 OnGround(Vector3 p, Terrain[] terrains, float lift)
        {
            foreach (var t in terrains)
            {
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z)
                    return new Vector3(p.x, t.SampleHeight(p) + o.y + lift, p.z);
            }
            return p;
        }

        static Material SnowMaterial()
        {
            string path = ArtDir + "/M_Xuanwu_SnowParticle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("HDRP/Lit"));
            mat.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f));
            mat.SetFloat("_Smoothness", 0.15f);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
            HDMaterial.ValidateMaterial(mat);
            return mat;
        }

        static ParticleSystem SnowBursts(Transform parent, Material mat)
        {
            var go = new GameObject("Snow bursts");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 1.6f;
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static ParticleSystem BlizzardSnow(Transform parent, Material mat)
        {
            var go = new GameObject("Blizzard snow");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 4f;
            main.startSpeed = 2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 6000;
            var emission = ps.emission;
            emission.rateOverTime = 1500f;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(120f, 60f, 120f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-8f, -4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-4f, -2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static VolumeProfile FogProfile(string name, float meanFreePath, Color albedo)
        {
            string path = ArtDir + "/" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var fog = profile.Add<Fog>();
            AssetDatabase.AddObjectToAsset(fog, profile);
            fog.enabled.Override(true);
            fog.meanFreePath.Override(meanFreePath);   // [Tbd] плотность
            fog.albedo.Override(albedo);
            fog.baseHeight.Override(150f);
            fog.maximumHeight.Override(520f);
            fog.maxFogDistance.Override(5000f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static Volume FogVolume(Transform parent, string name, float priority, VolumeProfile profile)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = priority;
            v.sharedProfile = profile;
            v.weight = 0f;
            return v;
        }
    }
}
