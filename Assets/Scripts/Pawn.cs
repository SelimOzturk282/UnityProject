using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class Pawn : NetworkBehaviour

{

    [Header("Manuel Kamera Ayarları")]

    public CameraConfig[] playerCameraConfigs = new CameraConfig[4];



    [System.Serializable]

    public struct CameraConfig

    {

        public Vector3 position;

        public Vector3 rotation;

    }



    [Header("Kimlik")]

    public NetworkVariable<ulong> ownerClientId = new NetworkVariable<ulong>();



    [Header("Temel İstatistikler (Ağda Senkronize)")]

    public NetworkVariable<int> attackPower = new NetworkVariable<int>(5);

    public NetworkVariable<int> defensePower = new NetworkVariable<int>(5);

    public NetworkVariable<float> gatheringMultiplier = new NetworkVariable<float>(1.0f);



    [Header("Hareket Sistemi")]

    public NetworkVariable<int> maxActionPoints = new NetworkVariable<int>(2);

    public NetworkVariable<int> currentActionPoints = new NetworkVariable<int>(2);



    [Header("Konum")]

    public int gridX;

    public int gridY;



    [Header("Görsel Optimizasyon (Pointerlar)")]

    [SerializeField] private Material[] playerMaterials;



    public void InitializePawn(ulong ownerId, int startX, int startY)

    {

        ownerClientId.Value = ownerId;

        gridX = startX;

        gridY = startY;

        currentActionPoints.Value = maxActionPoints.Value;

        gameObject.name = $"Pawn_Player{ownerId}_{startX}_{startY}";

    }



    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        gridX = Mathf.RoundToInt(transform.position.x);
        gridY = Mathf.RoundToInt(transform.position.z);

        Tile myTile = GridManager.Instance.GetTile(gridX, gridY);
        if (myTile != null)
        {
            myTile.residentPawn = this;
        }

        Renderer r = GetComponentInChildren<Renderer>();

        if (playerMaterials == null || playerMaterials.Length == 0)
        {
            Debug.LogError($"[HATA] {gameObject.name} üzerinde Player Materials dizisi boş!");
        }
        else if (r != null)
        {
            int materialIndex = (int)(ownerClientId.Value % (ulong)playerMaterials.Length);
            r.sharedMaterial = playerMaterials[materialIndex];
        }

        if (IsOwner)
        {
            if (playerCameraConfigs == null || playerCameraConfigs.Length == 0)
            {
                Debug.LogError($"[HATA] {gameObject.name} Kamera Ayarları boş!");
                return;
            }

            int cameraIndex = (int)(ownerClientId.Value % (ulong)playerCameraConfigs.Length);
            Camera.main.transform.position = playerCameraConfigs[cameraIndex].position;
            Camera.main.transform.rotation = Quaternion.Euler(playerCameraConfigs[cameraIndex].rotation);
        }
    }
    public void ConsumeActionPoint(int cost)

    {

        if (IsServer)

        {

            currentActionPoints.Value -= cost;

        }

    }



    [ServerRpc]
    public void ExecuteActionServerRpc(int targetX, int targetY)
    {
        if (TurnManager.Instance.currentTurnPlayerId.Value != ownerClientId.Value) return;

        Tile targetTile = GridManager.Instance.GetTile(targetX, targetY);
        if (targetTile == null) return;

        Pawn enemyPawn = targetTile.residentPawn;

        if (enemyPawn == null)
        {
            int distance = GridManager.Instance.GetRealPathCost(gridX, gridY, targetX, targetY, ownerClientId.Value);

            if (distance != -1 && currentActionPoints.Value >= distance)
            {
                Tile currentTile = GridManager.Instance.GetTile(gridX, gridY);
                if (currentTile.hostedBuilding != null)
                {
                    currentTile.hostedBuilding.UpdateOccupation(false, 999);
                }

                currentActionPoints.Value -= distance;
                MovePawnClientRpc(targetX, targetY);

                if (targetTile.hostedBuilding != null)
                {
                    targetTile.hostedBuilding.UpdateOccupation(true, ownerClientId.Value);
                }
            }
        }
        else if (enemyPawn.ownerClientId.Value != ownerClientId.Value)
        {
            Vector2Int combatPos = GetClosestAdjacentTile(targetX, targetY);
            int distance = GridManager.Instance.GetRealPathCost(gridX, gridY, combatPos.x, combatPos.y, ownerClientId.Value);

            if (distance != -1 && currentActionPoints.Value >= distance)
            {
                currentActionPoints.Value = 0;

                Tile currentTile = GridManager.Instance.GetTile(gridX, gridY);
                if (currentTile.hostedBuilding != null)
                {
                    currentTile.hostedBuilding.UpdateOccupation(false, 999);
                }

                MovePawnClientRpc(combatPos.x, combatPos.y);

                Tile newTile = GridManager.Instance.GetTile(combatPos.x, combatPos.y);
                if (newTile.hostedBuilding != null)
                {
                    newTile.hostedBuilding.UpdateOccupation(true, ownerClientId.Value);
                }

                ResolveCombat(enemyPawn);
            }
        }
    }

    private void ResolveCombat(Pawn defender)
    {
        int atk = this.attackPower.Value;
        int def = defender.defensePower.Value;

        if (atk > def)
        {
            int targetX = defender.gridX;
            int targetY = defender.gridY;

            Tile defenderTile = GridManager.Instance.GetTile(targetX, targetY);
            if (defenderTile != null)
            {
                defenderTile.residentPawn = null;
                if (defenderTile.hostedBuilding != null)
                {
                    defenderTile.hostedBuilding.UpdateOccupation(false, 999);
                }
            }

            defender.GetComponent<NetworkObject>().Despawn(true);

            Tile currentTile = GridManager.Instance.GetTile(this.gridX, this.gridY);
            if (currentTile != null)
            {
                currentTile.residentPawn = null;
                if (currentTile.hostedBuilding != null)
                {
                    currentTile.hostedBuilding.UpdateOccupation(false, 999);
                }
            }

            MovePawnClientRpc(targetX, targetY);

            if (defenderTile != null && defenderTile.hostedBuilding != null)
            {
                defenderTile.hostedBuilding.UpdateOccupation(true, ownerClientId.Value);
            }
        }
    }

    private void MoveToExactTile(int x, int y)
    {
        GridManager.Instance.GetTile(gridX, gridY).residentPawn = null;

        gridX = x;
        gridY = y;

        GridManager.Instance.GetTile(gridX, gridY).residentPawn = this;

        StopAllCoroutines();
        StartCoroutine(SmoothMovement(new Vector3(gridX, 0.0f, gridY)));
    }

    private System.Collections.IEnumerator SmoothMovement(Vector3 targetPos)
    {
        float duration = 0.25f;
        float elapsedTime = 0f;
        Vector3 startPos = transform.position;

        while (elapsedTime < duration)
        {
            transform.position = Vector3.Lerp(startPos, targetPos, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;
    }



    private Vector2Int GetClosestAdjacentTile(int enemyX, int enemyY)

    {

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        Vector2Int bestPos = new Vector2Int(gridX, gridY);

        int minDistance = int.MaxValue;



        foreach (Vector2Int dir in directions)

        {

            int checkX = enemyX + dir.x;

            int checkY = enemyY + dir.y;



            Tile t = GridManager.Instance.GetTile(checkX, checkY);



            if (t != null && (t.residentPawn == null || t.residentPawn == this))

            {

                int dist = Mathf.Abs(checkX - gridX) + Mathf.Abs(checkY - gridY);

                if (dist < minDistance)

                {

                    minDistance = dist;

                    bestPos = new Vector2Int(checkX, checkY);

                }

            }

        }

        return bestPos;

    }

    [ClientRpc]
    private void MovePawnClientRpc(int x, int y)
    {
        MoveToExactTile(x, y);
    }

}