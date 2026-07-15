using ProjeAdin.Core;

using System.Collections.Generic;

using Unity.Netcode;

using Unity.VisualScripting;

using UnityEngine;



public class GridManager : NetworkBehaviour

{
    private List<ulong> spawnedPlayers = new List<ulong>();

    [SerializeField] private int width = 13;

    [SerializeField] private int height = 13;



    [SerializeField] private Tile tilePrefab;



    [Header("Bina Prefabrikleri")]

    [SerializeField] private GameObject palacePrefab;

    [SerializeField] private GameObject observatoryPrefab;

    [SerializeField] private GameObject libraryPrefab;

    [SerializeField] private GameObject villagePrefab;



    [SerializeField] private GameObject pawnPrefab;



    private Tile[,] gridArray;



    public static GridManager Instance { get; private set; }



    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;

        GenerateGrid();
    }



    public Tile GetTile(int x, int y)

    {

        if (x >= 0 && x < width && y >= 0 && y < height)

        {

            return gridArray[x, y];

        }

        return null;

    }



    public override void OnNetworkSpawn()
    {
        // Awake içine GenerateGrid() taşıdığımız için burada sadece sunucu işlemleri kaldı
        if (IsServer)
        {
            Vector2Int palacePos = spawnPalace();
            spawnObservatory(palacePos);
            spawnLibrary();
            spawnVillage();

            // Güvenli Piyon Spawn Mimarisi: Oyuncu bağlandıkça piyon oluştur
            NetworkManager.Singleton.OnClientConnectedCallback += OnPlayerConnected;

            // Host (0) zaten bağlandığı için döngüyle manuel tetikliyoruz
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                OnPlayerConnected(clientId);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        // Event dinleyicilerini temizlemek bellek sızıntısını (memory leak) önler
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnPlayerConnected;
        }
    }

    private void OnPlayerConnected(ulong clientId)
    {
        if (spawnedPlayers.Contains(clientId)) return;
        spawnedPlayers.Add(clientId);

        if (clientId < 4)
        {
            Vector2Int[] startPositions = new Vector2Int[]
            {
                new Vector2Int(6, 0),
                new Vector2Int(0, 6),
                new Vector2Int(12, 6),
                new Vector2Int(6, 12)
            };

            int pX = startPositions[clientId].x;
            int pY = startPositions[clientId].y;

            Vector3 spawnPos = new Vector3(pX, 0.0f, pY);
            GameObject newPawnObj = Instantiate(pawnPrefab, spawnPos, Quaternion.identity);

            Pawn newPawn = newPawnObj.GetComponent<Pawn>();
            newPawn.InitializePawn(clientId, pX, pY);

            NetworkObject netObj = newPawnObj.GetComponent<NetworkObject>();
            netObj.SpawnWithOwnership(clientId);

            gridArray[pX, pY].residentPawn = newPawn;
        }
    }



    private void GenerateGrid()

    {

        gridArray = new Tile[width, height];



        for (int x = 0; x < width; x++)

        {

            for (int y = 0; y < height; y++)

            {

                Vector3 spawnPos = new Vector3(x, 0, y);



                Tile spawnedTile = Instantiate(tilePrefab, spawnPos, Quaternion.identity);

                spawnedTile.name = $"Tile_{x}_{y}";

                spawnedTile.transform.SetParent(this.transform);

                spawnedTile.Init(x, y);



                Renderer r = spawnedTile.GetComponent<Renderer>();

                if ((x + y) % 2 == 0)

                {

                    r.material.color = new Color(0.7f, 0.7f, 0.7f);

                }

                else

                {

                    r.material.color = new Color(0.4f, 0.4f, 0.4f);

                }

                gridArray[x, y] = spawnedTile;

            }

        }

    }



    private void spawnBuilds(int gridX, int gridY, GameObject buildingPrefab, BuildingType buildingType)

    {

        if (gridX < 0 || gridY < 0 || gridX >= width || gridY >= height) return;

        if (gridArray[gridX, gridY].IsOccupied()) return;



        Vector3 buildingPos = new Vector3(gridX, 0.5f, gridY);



        GameObject newBuild = Instantiate(buildingPrefab, buildingPos, Quaternion.identity);

        newBuild.name = $"{buildingType}_{gridX}_{gridY}";



        newBuild.GetComponent<NetworkObject>().Spawn();

        gridArray[gridX, gridY].currentBuilding = buildingType;



        BuildingStats bStats = newBuild.GetComponent<BuildingStats>();

        gridArray[gridX, gridY].hostedBuilding = bStats;

    }



    private Vector2Int spawnPalace()

    {

        int posX = Random.Range(5, 8);

        int posY = Random.Range(5, 8);

        Vector2Int spawnPos = new Vector2Int(posX, posY);



        spawnBuilds(posX, posY, palacePrefab, BuildingType.Palace);



        for (int i = posX - 1; i <= posX + 1; i++)

        {

            for (int j = posY - 1; j <= posY + 1; j++)

            {

                if (i >= 0 && i < width && j >= 0 && j < height)

                {

                    gridArray[i, j].isRestrictedArea = true;

                }

            }

        }



        return spawnPos;

    }



    private void spawnObservatory(Vector2Int palacePos)

    {

        List<Vector2Int> placedObservatories = new List<Vector2Int>();



        for (int i = 0; i < 2; i++)

        {

            bool spawned = false;

            int tour = 0;



            while (!spawned && tour < 1000)

            {

                tour++;

                int randX = Random.Range(3, 10);

                int randY = Random.Range(3, 10);



                if (gridArray[randX, randY].IsOccupied()) continue;

                if (gridArray[randX, randY].isRestrictedArea) continue;



                int distanceToPalace = Mathf.Max(Mathf.Abs(palacePos.x - randX), Mathf.Abs(palacePos.y - randY));

                if (distanceToPalace > 4 || distanceToPalace < 3) continue;



                bool tooCloseToAnother = false;

                foreach (Vector2Int otherObs in placedObservatories)

                {

                    int otherDistance = Mathf.Max(Mathf.Abs(otherObs.x - randX), Mathf.Abs(otherObs.y - randY));

                    if (otherDistance < 4)

                    {

                        tooCloseToAnother = true;

                        break;

                    }

                }

                if (tooCloseToAnother) continue;



                spawnBuilds(randX, randY, observatoryPrefab, BuildingType.Observatory);

                placedObservatories.Add(new Vector2Int(randX, randY));



                for (int j = randX - 1; j <= randX + 1; j++)

                {

                    for (int k = randY - 1; k <= randY + 1; k++)

                    {

                        if (j >= 0 && j < width && k >= 0 && k < height)

                        {

                            gridArray[j, k].isRestrictedArea = true;

                        }

                    }

                }

                spawned = true;

            }



            if (!spawned)

            {

                Debug.LogError((i + 1) + ". Rasathane haritaya sığmadı!");

            }

        }

    }



    void spawnLibrary()

    {

        List<Vector2Int> placedLibraries = new List<Vector2Int>();



        for (int i = 0; i < 4; i++)

        {

            bool spawned = false;

            int tour = 0;

            while (!spawned && tour < 1000)

            {

                tour++;

                int randX = Random.Range(2, 11);

                int randY = Random.Range(2, 11);

                if (gridArray[randX, randY].IsOccupied()) continue;

                if (gridArray[randX, randY].isRestrictedArea) continue;



                bool tooCloseToAnother = false;

                foreach (Vector2Int otherLib in placedLibraries)

                {

                    int otherDistance = Mathf.Max(Mathf.Abs(otherLib.x - randX), Mathf.Abs(otherLib.y - randY));

                    if (otherDistance < 4)

                    {

                        tooCloseToAnother = true;

                        break;

                    }

                }

                if (tooCloseToAnother) continue;



                int distToPlayerOne = Mathf.Abs(randX - 6) + Mathf.Abs(randY - 0);

                int distToPlayerTwo = Mathf.Abs(randX - 0) + Mathf.Abs(randY - 6);

                int distToPlayerThree = Mathf.Abs(randX - 12) + Mathf.Abs(randY - 6);

                int distToPlayerFour = Mathf.Abs(randX - 6) + Mathf.Abs(randY - 12);



                if (distToPlayerOne < 3 || distToPlayerTwo < 3 || distToPlayerThree < 3 || distToPlayerFour < 3) continue;



                spawnBuilds(randX, randY, libraryPrefab, BuildingType.Library);

                placedLibraries.Add(new Vector2Int(randX, randY));

                for (int j = randX - 1; j <= randX + 1; j++)

                {

                    for (int k = randY - 1; k <= randY + 1; k++)

                    {

                        if (j >= 0 && j < width && k >= 0 && k < height)

                        {

                            gridArray[j, k].isRestrictedArea = true;

                        }

                    }

                }

                spawned = true;

            }

            if (!spawned)

            {

                Debug.LogError((i + 1) + ". Kütüphane haritaya sığmadı!");

            }

        }

    }



    void spawnVillage()

    {

        List<Vector2Int> placedVillages = new List<Vector2Int>();



        for (int i = 0; i < 4; i++)

        {

            bool spawned = false;

            int tour = 0;

            while (!spawned && tour < 1000)

            {

                tour++;

                int randX = Random.Range(0, 13);

                int randY = Random.Range(0, 13);

                if (gridArray[randX, randY].IsOccupied()) continue;

                if (gridArray[randX, randY].isRestrictedArea) continue;



                int distToPlayerOne = Mathf.Abs(randX - 6) + Mathf.Abs(randY - 0);

                int distToPlayerTwo = Mathf.Abs(randX - 0) + Mathf.Abs(randY - 6);

                int distToPlayerThree = Mathf.Abs(randX - 12) + Mathf.Abs(randY - 6);

                int distToPlayerFour = Mathf.Abs(randX - 6) + Mathf.Abs(randY - 12);



                if (distToPlayerOne < 3 || distToPlayerTwo < 3 || distToPlayerThree < 3 || distToPlayerFour < 3) continue;



                bool tooCloseToAnother = false;

                foreach (Vector2Int otherVillage in placedVillages)

                {

                    int otherDistance = Mathf.Max(Mathf.Abs(otherVillage.x - randX), Mathf.Abs(otherVillage.y - randY));

                    if (otherDistance < 6)

                    {

                        tooCloseToAnother = true;

                        break;

                    }

                }

                if (tooCloseToAnother) continue;



                spawnBuilds(randX, randY, villagePrefab, BuildingType.Village);

                placedVillages.Add(new Vector2Int(randX, randY));



                for (int j = randX - 1; j <= randX + 1; j++)

                {

                    for (int k = randY - 1; k <= randY + 1; k++)

                    {

                        if (j >= 0 && j < width && k >= 0 && k < height)

                        {

                            gridArray[j, k].isRestrictedArea = true;

                        }

                    }

                }



                spawned = true;

            }

            if (!spawned)

            {

                Debug.LogError((i + 1) + ". Köy haritaya sığmadı!");

            }

        }

    }
    public List<Tile> GetReachableTiles(int startX, int startY, int ap, ulong myOwnerId)
    {
        List<Tile> reachableTiles = new List<Tile>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, int> costSoFar = new Dictionary<Vector2Int, int>();
        Vector2Int startNode = new Vector2Int(startX, startY);

        queue.Enqueue(startNode);

        costSoFar[startNode] = 0;

        Vector2Int[] directions = new Vector2Int[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)

        {
            Vector2Int current = queue.Dequeue();
            int currentCost = costSoFar[current];

            foreach (Vector2Int dir in directions)
            {
                Vector2Int next = current + dir;

                if (next.x >= 0 && next.x < width && next.y >= 0 && next.y < height)
                {
                    Tile nextTile = gridArray[next.x, next.y];

                    int newCost = currentCost + 1;

                    if (newCost <= ap)
                    {
                        if (nextTile.residentPawn != null)
                        {
                            if (nextTile.residentPawn.ownerClientId.Value == myOwnerId)

                            {

                            }

                            else
                            {

                                if (!reachableTiles.Contains(nextTile))
                                {
                                    reachableTiles.Add(nextTile);
                                }
                                continue;
                            }
                        }

                        if (!costSoFar.ContainsKey(next) || newCost < costSoFar[next])

                        {

                            costSoFar[next] = newCost;

                            queue.Enqueue(next);



                            if (!reachableTiles.Contains(nextTile) && next != startNode)

                            {

                                reachableTiles.Add(nextTile);

                            }

                        }

                    }

                }

            }

        }

        return reachableTiles;

    }



    public int GetRealPathCost(int startX, int startY, int targetX, int targetY, ulong myOwnerId)

    {

        if (startX == targetX && startY == targetY) return 0;



        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        Dictionary<Vector2Int, int> costSoFar = new Dictionary<Vector2Int, int>();



        Vector2Int startNode = new Vector2Int(startX, startY);

        Vector2Int targetNode = new Vector2Int(targetX, targetY);



        queue.Enqueue(startNode);

        costSoFar[startNode] = 0;



        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };



        while (queue.Count > 0)

        {

            Vector2Int current = queue.Dequeue();

            int currentCost = costSoFar[current];



            foreach (Vector2Int dir in directions)

            {

                Vector2Int next = current + dir;



                if (next.x >= 0 && next.x < width && next.y >= 0 && next.y < height)

                {

                    Tile nextTile = gridArray[next.x, next.y];



                    if (nextTile.residentPawn != null && next != targetNode)

                    {

                        continue;

                    }



                    int newCost = currentCost + 1;



                    if (!costSoFar.ContainsKey(next) || newCost < costSoFar[next])

                    {

                        costSoFar[next] = newCost;



                        if (next == targetNode)

                        {

                            return newCost;

                        }



                        queue.Enqueue(next);

                    }

                }

            }

        }

        return -1;

    }
}