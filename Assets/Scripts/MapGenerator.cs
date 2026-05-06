using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour
{
    [Header("═══ PREFABS BÁSICOS ═══")]
    public GameObject floorPrefab;
    public GameObject solidBlockPrefab;
    public GameObject destructibleBlockPrefab;

    [Header("═══ OBSTÁCULOS MÓVILES ═══")]
    [Tooltip("Prefab del bloque móvil. Debe tener MovingObstacle.cs y Collider con Is Trigger = true.")]
    public GameObject movingObstaclePrefab;

    [Header("═══ SISTEMA DE RAYOS (solo Glitchcore) ═══")]
    [Tooltip("Referencia al LightningSpawner de la escena. Si está vacío, no se activa el sistema.")]
    public LightningSpawner lightningSpawner;

    [Header("═══ TAMAÑO DEL MAPA ═══")]
    public int width = 15;
    public int height = 13;

    [Header("═══ LAYOUT (se auto-genera según escena) ═══")]
    [TextArea(15, 15)]
    public string layoutDestructibles;

    private bool esGlitchcore = false;

    // ═════════════════════════════════════════════════════════════════════════
    // [ LAYOUTS POR MUNDO ]
    // ═════════════════════════════════════════════════════════════════════════

    private const string LAYOUT_PINK_BLOSSOM =
        "SSSSSSSSSSSSSSS\n" +
        "SDDD.DD..DD.D.S\n" +
        "SDSDSDS.SDSDS.S\n" +
        "S.DD.DD.D..DDDS\n" +
        "SDS.SDSDSDS.S.S\n" +
        "SDD.DD.D.D..DDS\n" +
        "SDS.SDSDSDS.S.S\n" +
        "SDD.DDDD.D..DDS\n" +
        "S.SDSDSDS.S.SDS\n" +
        "S.DD....D..DDDS\n" +
        "S.SDS.SDSDS.SDS\n" +
        "S.DD..DD.DD.D.S\n" +
        "SSSSSSSSSSSSSSS";

    private const string LAYOUT_DARKMOON =
    "SSSSSSSSSSSSSSS\n" +
    "SDDD.SmDD.D..DS\n" +
    "SDSS. MS.SS..SS\n" +
    "S.D.DSM.D.D.D.S\n" +
    "SSS..DM.D..SSDS\n" +
    "S.D.S.D.DS.D..S\n" +
    "S..SS..D..SSmMS\n" +
    "SD.D.DS.D.D.S.S\n" +
    "S.SS.D..DS.SS.S\n" +
    "SDD.mMM.D.D.D.S\n" +
    "S.D.SS..D.SS..S\n" +
    "SD..D.D..DD.D.S\n" +
    "SSSSSSSSSSSSSSS";

    private const string LAYOUT_GLITCHCORE =
    "SSSSSSSSSSSSSSS\n" +
    "SSSS.......SSSS\n" +
    "SS.D..DDD..D.SS\n" +
    "S.DD.DSmSD.DD.S\n" +
    "SMmD.D.M.D.D..S\n" +
    "S.D.S.DMD.S.D.S\n" +
    "S..D.S.M.S.D..S\n" +
    "S.DS..D.D..SD.S\n" +
    "S..D.D...D.D..S\n" +
    "S.DD.DS.SDmDD.S\n" +
    "S....DmMMD..DDS\n" +
    "SSSS.......SSSS\n" +
    "SSSSSSSSSSSSSSS";
    void Start()
    {
        if (floorPrefab == null)
        {
            Debug.LogError("FloorPrefab no asignado en: " + gameObject.name);
            return;
        }

        string escena = SceneManager.GetActiveScene().name;

        if (escena.Contains("Pink") || escena.Contains("Blossom"))
            layoutDestructibles = LAYOUT_PINK_BLOSSOM;
        else if (escena.Contains("Darkmoon") || escena.Contains("Abyss"))
            layoutDestructibles = LAYOUT_DARKMOON;
        else if (escena.Contains("Glitchcore") || escena.Contains("Glitch"))
        {
            layoutDestructibles = LAYOUT_GLITCHCORE;
            esGlitchcore = true; // ► NUEVO: marcamos que es Glitchcore
        }
        else
            layoutDestructibles = LAYOUT_DARKMOON;

        GenerateMap();
    }

    void GenerateMap()
    {
        string[] filas = layoutDestructibles.Split('\n');

        // Primera pasada: instanciar piso, sólidos y destructibles
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 pos = new Vector3(x, 0, z);
                GameObject pisoInstancia = Instantiate(floorPrefab, pos, Quaternion.identity);

                // ► NUEVO: registrar el piso en el LightningSpawner si estamos en Glitchcore
                if (esGlitchcore && lightningSpawner != null)
                {
                    Renderer r = pisoInstancia.GetComponentInChildren<Renderer>();
                    if (r != null) lightningSpawner.RegistrarTilePiso(r);
                }

                char celda = ObtenerCelda(filas, x, z);

                if (celda == 'S')
                {
                    Instantiate(solidBlockPrefab, pos + Vector3.up, Quaternion.identity);
                }
                else if (celda == 'D' && !EsEsquinaSegura(x, z))
                {
                    Instantiate(destructibleBlockPrefab, pos + Vector3.up, Quaternion.Euler(-90f, 0f, 0f));
                }
            }
        }

        // Segunda pasada: instanciar obstáculos móviles
        SpawnMovingObstacles(filas);
    }

    void SpawnMovingObstacles(string[] filas)
    {
        if (movingObstaclePrefab == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (ObtenerCelda(filas, x, z) != 'm') continue;

                List<Vector3> waypoints = RecolectarCamino(filas, x, z);

                if (waypoints.Count < 2)
                {
                    Debug.LogWarning($"Obstáculo en ({x},{z}) necesita al menos un tile M adyacente.");
                    continue;
                }

                GameObject go = Instantiate(
                    movingObstaclePrefab,
                    new Vector3(x, 1f, z),
                    Quaternion.Euler(-130f, 180f, 0f)
                );

                var mo = go.GetComponent<MovingObstacle>();
                if (mo != null)
                {
                    var wp = new List<Vector3>();
                    foreach (var p in waypoints)
                        wp.Add(new Vector3(p.x, 1f, p.z));
                    mo.waypoints = wp;
                }
            }
        }
    }

    List<Vector3> RecolectarCamino(string[] filas, int startX, int startZ)
    {
        var camino = new List<Vector3>();
        camino.Add(new Vector3(startX, 0, startZ));

        int[] dx = { 1, -1, 0, 0 };
        int[] dz = { 0, 0, 1, -1 };

        for (int d = 0; d < 4; d++)
        {
            int nx = startX + dx[d];
            int nz = startZ + dz[d];

            if (nx < 0 || nx >= width || nz < 0 || nz >= height) continue;
            if (ObtenerCelda(filas, nx, nz) != 'M') continue;

            int cx = nx, cz = nz;
            while (cx >= 0 && cx < width && cz >= 0 && cz < height &&
                   ObtenerCelda(filas, cx, cz) == 'M')
            {
                camino.Add(new Vector3(cx, 0, cz));
                cx += dx[d];
                cz += dz[d];
            }
            break;
        }

        return camino;
    }

    char ObtenerCelda(string[] filas, int x, int z)
    {
        int filaIdx = (height - 1) - z;
        if (filaIdx < 0 || filaIdx >= filas.Length) return '.';

        string fila = filas[filaIdx];
        if (x < 0 || x >= fila.Length) return '.';

        return fila[x];
    }

    bool EsEsquinaSegura(int x, int z)
    {
        return (x <= 2 && z <= 2) ||
               (x >= width - 3 && z <= 2) ||
               (x <= 2 && z >= height - 3) ||
               (x >= width - 3 && z >= height - 3);
    }
}