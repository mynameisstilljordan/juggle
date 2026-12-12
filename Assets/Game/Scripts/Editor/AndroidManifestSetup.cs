using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;

/// <summary>
/// Manifest additions the game needs:
/// - VIBRATE, because haptics call Android's Vibrator directly (Unity only adds it for
///   Handheld.Vibrate).
/// - A FileProvider, so the share sheet can read the score card from our private cache.
/// </summary>
class AndroidManifestSetup : IPostGenerateGradleAndroidProject
{
    const string AndroidNs = "http://schemas.android.com/apk/res/android";
    const string Permission = "android.permission.VIBRATE";
    const string Provider = "androidx.core.content.FileProvider";

    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string main = Path.Combine(unityLibraryPath, "src", "main");
        string path = Path.Combine(main, "AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(path);
        AddVibrate(doc);
        AddShareProvider(doc);
        doc.Save(path);

        string xml = Path.Combine(main, "res", "xml");
        Directory.CreateDirectory(xml);
        File.WriteAllText(Path.Combine(xml, "juggle_share_paths.xml"),
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<paths>\n    <cache-path name=\"share\" path=\"share/\" />\n</paths>\n");
    }

    static void AddVibrate(XmlDocument doc)
    {
        foreach (XmlElement e in doc.DocumentElement.GetElementsByTagName("uses-permission"))
            if (e.GetAttribute("name", AndroidNs) == Permission) return;
        XmlElement permission = doc.CreateElement("uses-permission");
        permission.SetAttribute("name", AndroidNs, Permission);
        doc.DocumentElement.PrependChild(permission);
    }

    static void AddShareProvider(XmlDocument doc)
    {
        var app = (XmlElement)doc.DocumentElement.GetElementsByTagName("application")[0];
        foreach (XmlElement e in app.GetElementsByTagName("provider"))
            if (e.GetAttribute("name", AndroidNs) == Provider) return;

        XmlElement provider = doc.CreateElement("provider");
        provider.SetAttribute("name", AndroidNs, Provider);
        provider.SetAttribute("authorities", AndroidNs, PlayerSettings.applicationIdentifier + ".share");
        provider.SetAttribute("exported", AndroidNs, "false");
        provider.SetAttribute("grantUriPermissions", AndroidNs, "true");
        XmlElement meta = doc.CreateElement("meta-data");
        meta.SetAttribute("name", AndroidNs, "android.support.FILE_PROVIDER_PATHS");
        meta.SetAttribute("resource", AndroidNs, "@xml/juggle_share_paths");
        provider.AppendChild(meta);
        app.AppendChild(provider);
    }
}
