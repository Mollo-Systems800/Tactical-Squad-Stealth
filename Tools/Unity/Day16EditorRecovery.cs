using System;
using System.IO;
using System.Reflection;
using UnityEditor;

public static class Day16EditorRecovery
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before changing Editor indexing.");
        Directory.CreateDirectory("Logs/Day16/EditorRecovery");
        Backup("UserSettings/Search.index");
        Backup("UserSettings/Search.settings");

        Type settingsType = FindType("UnityEditor.Search.SearchSettings");
        settingsType.GetProperty("indexOnEditorStartup", Static).SetValue(null, false);
        settingsType.GetMethod("Save", Static).Invoke(null, null);

        Type databaseType = FindType("UnityEditor.Search.SearchDatabase");
        object database = databaseType.GetMethod("GetDefaultSearchDatabase", Static).Invoke(null, null);
        object settings = databaseType.GetField("settings", Instance).GetValue(database);
        object options = settings.GetType().GetField("options", Instance).GetValue(settings);
        options.GetType().GetField("disabled", Instance).SetValue(options, true);
        databaseType.GetMethod("SaveSettingsOptions", Instance).Invoke(database, new object[] { false });
        databaseType.GetMethod("Reload", Instance, null, new[] { typeof(string) }, null)
            .Invoke(database, new object[] { "UserSettings/Search.index" });
        File.WriteAllText("Logs/Day16/EditorRecovery/Applied.txt",
            "Disabled the default Search property index and indexing on Editor startup. Original settings backed up here.\n");
    }

    private static void Backup(string path)
    {
        string destination = "Logs/Day16/EditorRecovery/" + Path.GetFileName(path);
        if (File.Exists(path) && !File.Exists(destination)) File.Copy(path, destination);
    }

    private static Type FindType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new TypeLoadException(name);
    }
}
