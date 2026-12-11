using System.Reflection;
using System.Runtime.InteropServices;

// Versionsangaben in der EXE (Rechtsklick → Eigenschaften → Details).
// Programme ohne diese Angaben stuft Windows Defender eher als verdächtig ein.
[assembly: AssemblyTitle("AudioSwitch")]
[assembly: AssemblyDescription("Wechselt das Audio-Ausgabegerät per Tastenkombination, mit eigenem Equalizer pro Gerät")]
[assembly: AssemblyProduct("AudioSwitch")]
[assembly: AssemblyCompany("AudioSwitch")]
[assembly: AssemblyCopyright("Freeware")]
[assembly: AssemblyVersion(AudioSwitch.AppInfo.AssemblyVersion)]
[assembly: AssemblyFileVersion(AudioSwitch.AppInfo.AssemblyVersion)]
[assembly: AssemblyInformationalVersion(AudioSwitch.AppInfo.Version)]
[assembly: ComVisible(false)]
