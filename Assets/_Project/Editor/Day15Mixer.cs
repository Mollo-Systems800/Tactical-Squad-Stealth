using System;
using System.Reflection;
using UnityEditor;
using UnityEngine.Audio;

namespace BlackoutProtocol.Editor
{
    internal static class Day15Mixer
    {
        internal const string MixerPath = "Assets/_Project/Art/Audio/M01.mixer";
        private static readonly string[] Groups = { "Master", "SFX", "Music", "UI" };
        private static readonly string[] Exposed = { "MasterDb", "SfxDb", "MusicDb", "UiDb" };
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        internal static AudioMixer LoadOrCreate()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Type controller = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController")
                ?? FindController();
            if (mixer == null)
                mixer = (AudioMixer)Method(controller, "CreateMixerControllerAtPath").Invoke(null, new object[] { MixerPath });

            // Unity exposes runtime AudioMixer APIs. The editor controller authors mixer assets and GUID-backed volumes.
            object master = controller.GetProperty("masterGroup", Members).GetValue(mixer);
            Type groupType = master.GetType();
            PropertyInfo children = groupType.GetProperty("children", Members);
            Array old = (Array)children.GetValue(master);
            var groupObjects = new object[Groups.Length];
            groupObjects[0] = master;
            var merged = new System.Collections.Generic.List<object>();
            foreach (object group in old) merged.Add(group);
            for (int i = 1; i < Groups.Length; i++)
            {
                object group = merged.Find(candidate => ((AudioMixerGroup)candidate).name == Groups[i]);
                if (group == null)
                {
                    group = Method(controller, "CreateNewGroup").Invoke(mixer, new object[] { Groups[i], true });
                    merged.Add(group);
                }
                groupObjects[i] = group;
            }
            Array values = Array.CreateInstance(groupType, merged.Count);
            for (int i = 0; i < merged.Count; i++) values.SetValue(merged[i], i);
            children.SetValue(master, values);
            EnsureView(mixer, controller, groupType, master, values);

            PropertyInfo exposed = controller.GetProperty("exposedParameters", Members);
            Type entryType = exposed.PropertyType.GetElementType();
            Array entries = Array.CreateInstance(entryType, Groups.Length);
            for (int i = 0; i < Groups.Length; i++)
            {
                object entry = Activator.CreateInstance(entryType);
                entryType.GetField("guid", Members).SetValue(entry, Method(groupType, "GetGUIDForVolume").Invoke(groupObjects[i], null));
                entryType.GetField("name", Members).SetValue(entry, Exposed[i]);
                entries.SetValue(entry, i);
                EditorUtility.SetDirty((AudioMixerGroup)groupObjects[i]);
            }
            exposed.SetValue(mixer, entries);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }

        private static void EnsureView(AudioMixer mixer, Type controller, Type groupType, object master, Array children)
        {
            PropertyInfo views = controller.GetProperty("views", Members);
            if (views.GetValue(mixer) is Array current && current.Length != 0) return;

            Type viewType = views.PropertyType.GetElementType();
            FieldInfo guids = viewType.GetField("guids", Members);
            PropertyInfo groupId = groupType.GetProperty("groupID", Members);
            Array ids = Array.CreateInstance(guids.FieldType.GetElementType(), children.Length + 1);
            ids.SetValue(groupId.GetValue(master), 0);
            for (int i = 0; i < children.Length; i++)
                ids.SetValue(groupId.GetValue(children.GetValue(i)), i + 1);

            object view = Activator.CreateInstance(viewType);
            viewType.GetField("name", Members).SetValue(view, "All");
            guids.SetValue(view, ids);
            Array firstView = Array.CreateInstance(viewType, 1);
            firstView.SetValue(view, 0);
            views.SetValue(mixer, firstView);
        }

        internal static AudioMixerGroup Group(AudioMixer mixer, string name)
        {
            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(name))
                if (group.name == name) return group;
            throw new InvalidOperationException("Missing audio mixer group " + name);
        }

        internal static void Validate(AudioMixer mixer)
        {
            if (mixer == null) throw new InvalidOperationException("Missing M01 audio mixer.");
            foreach (string name in Groups) Group(mixer, name);
            Type controller = mixer.GetType();
            if (controller.GetProperty("views", Members).GetValue(mixer) is not Array views || views.Length == 0)
                throw new InvalidOperationException("Missing M01 audio mixer view.");
            foreach (string parameter in Exposed)
                if (!mixer.GetFloat(parameter, out _)) throw new InvalidOperationException("Missing mixer attenuation " + parameter);
        }

        private static Type FindController()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("UnityEditor.Audio.AudioMixerController");
                if (type != null) return type;
            }
            throw new InvalidOperationException("Unity audio mixer editor is unavailable.");
        }

        private static MethodInfo Method(Type type, string name) => type.GetMethod(name, Members)
            ?? throw new MissingMethodException(type.FullName, name);
    }
}
