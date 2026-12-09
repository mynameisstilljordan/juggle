using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>
/// Haptics call Android's Vibrator directly, which needs the VIBRATE permission.
/// Unity only adds it automatically for Handheld.Vibrate, so add it here.
/// </summary>
class AndroidVibratePermission : IPostGenerateGradleAndroidProject
{
    const string AndroidNs = "http://schemas.android.com/apk/res/android";
    const string Permission = "android.permission.VIBRATE";

    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string path = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(path);

        foreach (XmlElement e in doc.DocumentElement.GetElementsByTagName("uses-permission"))
            if (e.GetAttribute("name", AndroidNs) == Permission) return;

        XmlElement permission = doc.CreateElement("uses-permission");
        permission.SetAttribute("name", AndroidNs, Permission);
        doc.DocumentElement.PrependChild(permission);
        doc.Save(path);
    }
}
