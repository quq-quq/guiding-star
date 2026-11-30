using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ShadowTan.Core.Audio;
using ShadowTan.Flow;
using ShadowTan.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace ShadowTan.EditorTools
{
    public static class MainMenuServicesBuilder
    {
        private const string RuntimePath = "Assets/_Project/Resources/MenuServices.asset";
        private const string InputPath = "Assets/_Project/Settings/Input/MenuHeroine.inputactions";
        private const string AudioFolder = "Assets/_Project/Audio/Menu";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static void Build(UIConfig ui)
        {
            Folder(AudioFolder);
            var config = AssetDatabase.LoadAssetAtPath<FlowConfig>(RuntimePath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<FlowConfig>();
                AssetDatabase.CreateAsset(config, RuntimePath);
            }
            config.firstScene = ui.firstScene;
            config.loadingCover = ui.loadingCover;
            config.heroineInput = Input();
            config.legacyInputs = new[] {
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Settings/Input/ShadowTanInput.inputactions"),
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Game/Data/Input/GameControls.inputactions") };
            Mixer(config);
            Audio(config);
            var defaults = ScriptableObject.CreateInstance<UIConfig>();
            var strings = new List<UIString>(ui.menuStrings ?? Array.Empty<UIString>());
            foreach (var entry in defaults.menuStrings)
                if (!strings.Exists(s => s.key == entry.key)) strings.Add(entry);
            ui.menuStrings = strings.ToArray();
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static InputActionAsset Input()
        {
            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "MenuHeroine";
            var map = new InputActionMap("Heroine");
            asset.AddActionMap(map);
            var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("up", "<Keyboard>/w").With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a").With("right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            Action(map, "Walk", "<Keyboard>/leftAlt", "<Keyboard>/rightAlt");
            Action(map, "Sprint", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/leftStickPress", "<Gamepad>/rightTrigger");
            Action(map, "Attack", "<Mouse>/leftButton", "<Keyboard>/f", "<Gamepad>/buttonWest");
            Action(map, "AttackRight", "<Mouse>/rightButton", "<Gamepad>/buttonEast");
            Action(map, "Grab", "<Keyboard>/e", "<Gamepad>/rightShoulder");
            Action(map, "Roll", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Action(map, "Gesture", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            map.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            map.AddAction("LookPad", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
            File.WriteAllText(InputPath, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        private static void Action(InputActionMap map, string name, params string[] paths)
        {
            var action = map.AddAction(name, InputActionType.Button, expectedControlLayout: "Button");
            foreach (string path in paths) action.AddBinding(path);
        }

        private static void Mixer(FlowConfig config)
        {
            string path = AudioFolder + "/ShadowTanMenu.mixer";
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (mixer == null)
            {
                // Unity's mixer-authoring API is internal; reflect the verified editor API, never write YAML.
                var controllerType = typeof(AudioImporter).Assembly.GetType("UnityEditor.Audio.AudioMixerController")
                    ?? Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor.CoreModule", true);
                mixer = (AudioMixer)controllerType.GetMethod("CreateMixerControllerAtPath", Flags).Invoke(null, new object[] { path });
                var groupType = controllerType.Assembly.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
                var parameterType = controllerType.Assembly.GetType("UnityEditor.Audio.ExposedAudioParameter", true);
                string[] names = { "Music", "Ambience", "Effects", "UI" };
                var children = Array.CreateInstance(groupType, names.Length);
                var parameters = Array.CreateInstance(parameterType, names.Length);
                for (int i = 0; i < names.Length; i++)
                {
                    var group = controllerType.GetMethod("CreateNewGroup", Flags).Invoke(mixer, new object[] { names[i], false });
                    children.SetValue(group, i);
                    var parameter = Activator.CreateInstance(parameterType);
                    parameterType.GetField("name", Flags).SetValue(parameter, names[i]);
                    parameterType.GetField("guid", Flags).SetValue(parameter, groupType.GetMethod("GetGUIDForVolume", Flags).Invoke(group, null));
                    parameters.SetValue(parameter, i);
                }
                var master = controllerType.GetProperty("masterGroup", Flags).GetValue(mixer);
                groupType.GetProperty("children", Flags).SetValue(master, children);
                controllerType.GetProperty("exposedParameters", Flags).SetValue(mixer, parameters);
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
            }
            config.mixer = mixer;
            config.musicGroup = Group(mixer, "Music");
            config.ambienceGroup = Group(mixer, "Ambience");
            config.effectsGroup = Group(mixer, "Effects");
            config.uiGroup = Group(mixer, "UI");
        }

        private static AudioMixerGroup Group(AudioMixer mixer, string name)
        {
            foreach (var group in mixer.FindMatchingGroups(name)) if (group.name == name) return group;
            throw new InvalidOperationException("Missing mixer group: " + name);
        }

        private static void Audio(FlowConfig config)
        {
            // Original generated audio, no external samples or licensing dependencies.
            GenerateWave(AudioFolder + "/Menu_CelestialRest.wav", config, true, 0);
            GenerateWave(AudioFolder + "/UI_Hover.wav", config, false, config.hoverFrequency);
            GenerateWave(AudioFolder + "/UI_Click.wav", config, false, config.clickFrequency);
            if (config.menuMusic == null) config.menuMusic = Cue("Cue_MenuMusic", "Menu_CelestialRest", config.musicVolume);
            if (config.hoverSound == null) config.hoverSound = Cue("Cue_MenuHover", "UI_Hover", config.hoverVolume);
            if (config.clickSound == null) config.clickSound = Cue("Cue_MenuClick", "UI_Click", config.clickVolume);
        }

        private static AudioCue Cue(string name, string clip, float volume)
        {
            string path = AudioFolder + "/" + name + ".asset";
            var cue = AssetDatabase.LoadAssetAtPath<AudioCue>(path);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<AudioCue>();
                cue.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/" + clip + ".wav");
                cue.volume = volume;
                AssetDatabase.CreateAsset(cue, path);
            }
            return cue;
        }

        private static void GenerateWave(string path, FlowConfig config, bool ambient, float frequency)
        {
            if (File.Exists(path)) return;
            float duration = ambient ? config.ambientSeconds : config.uiSoundSeconds;
            int count = Mathf.CeilToInt(config.audioSampleRate * duration);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                writer.Write((short)1); writer.Write((short)1); writer.Write(config.audioSampleRate);
                writer.Write(config.audioSampleRate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    double time = (double)i / config.audioSampleRate;
                    double sample;
                    if (ambient)
                    {
                        sample = 0;
                        for (int note = 0; note < config.ambientFrequencies.Length; note++)
                        {
                            double hz = Math.Round(config.ambientFrequencies[note] * duration) / duration;
                            double breathe = (1 + Math.Sin(Math.PI * 2 * time / duration + note)) * 0.5;
                            sample += Math.Sin(Math.PI * 2 * hz * time) * breathe * config.ambientAmplitude / config.ambientFrequencies.Length;
                        }
                        int beat = (int)(time / config.bellSeconds);
                        double local = time % config.bellSeconds;
                        double bell = config.ambientFrequencies[(beat * 2) % config.ambientFrequencies.Length] * 4;
                        sample += Math.Sin(Math.PI * 2 * bell * local) * (1 - Math.Exp(-local * config.uiSoundDecay)) * Math.Exp(-local / config.bellDecay) * config.bellAmplitude;
                        sample *= Math.Pow(Math.Sin(Math.PI * time / duration), 2); // Silent loop seam.
                    }
                    else sample = Math.Sin(Math.PI * 2 * frequency * time) * Math.Exp(-time * config.uiSoundDecay) * Math.Sin(Math.PI * time / duration);
                    writer.Write((short)(Math.Max(-1, Math.Min(1, sample)) * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var sampleSettings = importer.defaultSampleSettings;
            sampleSettings.loadType = ambient ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = sampleSettings;
            importer.SaveAndReimport();
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
