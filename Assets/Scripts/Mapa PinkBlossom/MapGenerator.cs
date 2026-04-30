using UnityEngine;
using UnityEngine.SceneManagement;

public class MapGenerator : MonoBehaviour
{
    [Header("═══ PREFABS BÁSICOS ═══")]
    public GameObject floorPrefab;
    public GameObject solidBlockPrefab;
    public GameObject destructibleBlockPrefab;

    [Header("═══ PREFABS GLITCHCORE (opcional) ═══")]
    [Tooltip("Bloque sólido redondo para Glitchcore. Si está vacío usa el normal.")]
    public GameObject solidBlockEsferaPrefab;
    [Tooltip("Bloque destructible redondo para Glitchcore. Si está vacío usa el normal.")]
    public GameObject destructibleBlockEsferaPrefab;

    [Header("═══ TAMAÑO DEL MAPA ═══")]
    public int width = 15;
    public int height = 13;

    [Header("═══ LAYOUT (se auto-genera según escena) ═══")]
    [TextArea(15, 15)]
    public string layoutDestructibles;

    // ═════════════════════════════════════════════════════════════════════════
    // [ LAYOUTS POR MUNDO ]
    // ═════════════════════════════════════════════════════════════════════════

    // Pink Blossom — jardín con pasillos amplios
    private const string LAYOUT_PINK_BLOSSOM =
        "...............\n" +   // z=12 (borde)
        "..DD.....DD.D..\n" +   // z=11
        ".....D.D...D...\n" +   // z=10
        ".DD....D..DDD..\n" +   // z=9
        "..D.DD...D..D..\n" +   // z=8
        ".D....D.D..DD..\n" +   // z=7
        "..DD.D...DD.D..\n" +   // z=6
        ".D....D.D..DD..\n" +   // z=5
        "..D.DD...D..D..\n" +   // z=4
        ".DD....D..DDD..\n" +   // z=3
        ".....D.D...D...\n" +   // z=2
        "..DD.....DD.D..\n" +   // z=1
        "...............";      // z=0 (borde)

    // Darkmoon Abyss — laberinto denso
    private const string LAYOUT_DARKMOON =
        "...............\n" +   // z=12 (borde)
        ".DDD..D..DDD.D.\n" +   // z=11
        "...D.DDD.D..D..\n" +   // z=10
        ".DD.D...D.DDD..\n" +   // z=9
        ".D.DDD.DDD.D.D.\n" +   // z=8
        ".DD.D.D.D.DDD..\n" +   // z=7
        "...DDD.D.DD.D..\n" +   // z=6
        ".DD.D.D.D.DDD..\n" +   // z=5
        ".D.DDD.DDD.D.D.\n" +   // z=4
        ".DD.D...D.DDD..\n" +   // z=3
        "...D.DDD.D..D..\n" +   // z=2
        ".DDD..D..DDD.D.\n" +   // z=1
        "...............";      // z=0 (borde)

    // Glitchcore — caótico
    private const string LAYOUT_GLITCHCORE =
        "...............\n" +   // z=12 (borde)
        ".D.DDD.D.D.DD..\n" +   // z=11
        ".DD.D.DDD.D.D..\n" +   // z=10
        "...DDD.D.DDDD..\n" +   // z=9
        ".DDDD.DDD.D.DD.\n" +   // z=8
        ".D.D.D.D.DDDD..\n" +   // z=7
        ".DDD.DDD.D.DD..\n" +   // z=6
        ".D.D.D.D.DDDD..\n" +   // z=5
        ".DDDD.DDD.D.DD.\n" +   // z=4
        "...DDD.D.DDDD..\n" +   // z=3
        ".DD.D.DDD.D.D..\n" +   // z=2
        ".D.DDD.D.D.DD..\n" +   // z=1
        "...............";      // z=0 (borde)

    // ═════════════════════════════════════════════════════════════════════════
    // [ VARIABLES INTERNAS ]
    // ═════════════════════════════════════════════════════════════════════════

    private bool esGlitchcore = false;

    void Start()
    {
        if (floorPrefab == null)
        {
            Debug.LogError("FloorPrefab no asignado en: " + gameObject.name);
            return;
        }

        // Detectar escena actual y asignar layout
        string escena = SceneManager.GetActiveScene().name;

        if (escena.Contains("Pink") || escena.Contains("Blossom"))
        {
            layoutDestructibles = LAYOUT_PINK_BLOSSOM;
            esGlitchcore = false;
        }
        else if (escena.Contains("Darkmoon") || escena.Contains("Abyss"))
        {
            layoutDestructibles = LAYOUT_DARKMOON;
            esGlitchcore = false;
        }
        else if (escena.Contains("Glitchcore") || escena.Contains("Glitch"))
        {
            layoutDestructibles = LAYOUT_GLITCHCORE;
            esGlitchcore = true;
        }
        else
        {
            // Escena no reconocida — usa Darkmoon por defecto
            layoutDestructibles = LAYOUT_DARKMOON;
            esGlitchcore = false;
        }

        GenerateMap();
    }

    void GenerateMap()
    {
        bool[,] esDestructible = ParsearLayout();

        // Seleccionar prefabs según el mundo
        GameObject solidPrefab = esGlitchcore && solidBlockEsferaPrefab != null
            ? solidBlockEsferaPrefab
            : solidBlockPrefab;

        GameObject destructPrefab = esGlitchcore && destructibleBlockEsferaPrefab != null
            ? destructibleBlockEsferaPrefab
            : destructibleBlockPrefab;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 pos = new Vector3(x, 0, z);

                Instantiate(floorPrefab, pos, Quaternion.identity);

                bool esBorde = x == 0 || x == width - 1 ||
                                 z == 0 || z == height - 1;
                bool esColumna = x % 2 == 0 && z % 2 == 0;

                if (esBorde || esColumna)
                {
                    Instantiate(solidPrefab,
                                pos + Vector3.up, Quaternion.identity);
                }
                else if (EsEsquinaSegura(x, z))
                {
                    // Zona de spawn — siempre libre
                }
                else if (esDestructible[x, z])
                {
                    Instantiate(destructPrefab,
                                pos + Vector3.up, Quaternion.Euler(-90f, 0f, 0f));
                }
            }
        }
    }

    bool[,] ParsearLayout()
    {
        bool[,] grid = new bool[width, height];

        string[] filas = layoutDestructibles.Split('\n');

        for (int z = 0; z < height; z++)
        {
            int filaIdx = (height - 1) - z;
            if (filaIdx >= filas.Length) continue;
            string fila = filas[filaIdx];

            for (int x = 0; x < width; x++)
            {
                if (x >= fila.Length) continue;
                grid[x, z] = fila[x] == 'D';
            }
        }

        return grid;
    }

    bool EsEsquinaSegura(int x, int z)
    {
        return (x <= 2 && z <= 2) ||
               (x >= width - 3 && z <= 2) ||
               (x <= 2 && z >= height - 3) ||
               (x >= width - 3 && z >= height - 3);
    }
}