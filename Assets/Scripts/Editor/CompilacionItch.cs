using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Genera las versiones del juego para subir a itch.io:
/// Builds/Windows (ejecutable) y Builds/WebGL (se juega en el navegador),
/// cada una con su zip listo para subir.
/// </summary>
public static class CompilacionItch
{
    private const string NOMBRE = "Operación Rescate";
    private const string ARCHIVO = "OperacionRescate";
    private const string CARPETA = "Builds";

    [MenuItem("SaludGame/Compilar para itch.io/Windows y WebGL")]
    public static void CompilarTodo()
    {
        if (CompilarWindows()) CompilarWebGL();
    }

    [MenuItem("SaludGame/Compilar para itch.io/Solo Windows")]
    public static void MenuWindows() => CompilarWindows();

    [MenuItem("SaludGame/Compilar para itch.io/Solo WebGL")]
    public static void MenuWebGL() => CompilarWebGL();

    public static bool CompilarWindows()
    {
        Preparar();
        string carpeta = CARPETA + "/Windows";
        bool ok = Compilar(carpeta + "/" + ARCHIVO + ".exe", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);
        if (ok) Comprimir(carpeta, CARPETA + "/" + ARCHIVO + "_Windows.zip");
        return ok;
    }

    public static bool CompilarWebGL()
    {
        Preparar();
        // itch.io no envía las cabeceras de compresión, así que el navegador descomprime el juego por su cuenta.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 600;

        string carpeta = CARPETA + "/WebGL";
        bool ok = Compilar(carpeta, BuildTarget.WebGL, BuildTargetGroup.WebGL);
        if (ok) Comprimir(carpeta, CARPETA + "/" + ARCHIVO + "_WebGL.zip");
        return ok;
    }

    private static void Preparar()
    {
        PlayerSettings.productName = NOMBRE;
        PlayerSettings.stripEngineCode = true;
    }

    private static bool Compilar(string ruta, BuildTarget destino, BuildTargetGroup grupo)
    {
        string carpeta = destino == BuildTarget.WebGL ? ruta : Path.GetDirectoryName(ruta);
        if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);

        BuildPlayerOptions opciones = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
            locationPathName = ruta,
            target = destino,
            targetGroup = grupo,
            options = BuildOptions.None
        };

        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        bool ok = reporte.summary.result == BuildResult.Succeeded;
        Debug.Log(ok
            ? "[Compilación] " + destino + " lista en " + carpeta + " (" + (reporte.summary.totalSize / 1048576f).ToString("0.0") + " MB)"
            : "[Compilación] Falló " + destino + ": " + reporte.summary.result);
        if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        return ok;
    }

    private static void Comprimir(string carpeta, string zip)
    {
        // Carpetas de depuración que no hacen falta para jugar.
        foreach (string sobra in Directory.GetDirectories(carpeta).Where(d => d.EndsWith("_BurstDebugInformation_DoNotShip") || d.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame")))
        {
            Directory.Delete(sobra, true);
        }

        if (File.Exists(zip)) File.Delete(zip);
        // Las rutas dentro del zip llevan "/": con "\" itch.io no encuentra el index.html.
        string raiz = Path.GetFullPath(carpeta);
        using (ZipArchive archivo = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            foreach (string f in Directory.GetFiles(raiz, "*", SearchOption.AllDirectories))
            {
                string nombre = f.Substring(raiz.Length + 1).Replace('\\', '/');
                archivo.CreateEntryFromFile(f, nombre, System.IO.Compression.CompressionLevel.Optimal);
            }
        }
        Debug.Log("[Compilación] Zip para itch.io: " + zip + " (" + (new FileInfo(zip).Length / 1048576f).ToString("0.0") + " MB)");
    }
}
