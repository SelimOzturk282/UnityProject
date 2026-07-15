using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerManager : NetworkBehaviour

{

    [Header("Bellek (Pointerlar)")]

    private Pawn selectedPawn = null;

    private GameObject lastHoveredObject = null;



    private List<Tile> highlightedTiles = new List<Tile>();



    private void Update()

    {
        if (!IsOwner) return;
        if (Mouse.current == null) return;

        HandleHover();
        if (TurnManager.Instance != null && TurnManager.Instance.currentTurnPlayerId.Value != OwnerClientId)
        {
            if (selectedPawn != null)
            {
                ClearHighlights();
                selectedPawn = null;
            }
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TrySelectPawn();
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)

        {

            if (selectedPawn != null && highlightedTiles.Count > 0)

            {

                Vector2 mousePos = Mouse.current.position.ReadValue();

                Ray ray = Camera.main.ScreenPointToRay(mousePos);

                RaycastHit hit;



                if (Physics.Raycast(ray, out hit, 100f))
                {
                    int clickedX = -1;
                    int clickedY = -1;

                    Pawn hitPawn = hit.collider.GetComponentInParent<Pawn>();
                    BuildingStats hitBuilding = hit.collider.GetComponentInParent<BuildingStats>();
                    Tile hitTile = hit.collider.GetComponentInParent<Tile>();

                    if (hitPawn != null)
                    {
                        clickedX = hitPawn.gridX;
                        clickedY = hitPawn.gridY;
                    }
                    else if (hitBuilding != null)
                    {
                        clickedX = Mathf.RoundToInt(hitBuilding.transform.position.x);
                        clickedY = Mathf.RoundToInt(hitBuilding.transform.position.z);
                    }
                    else if (hitTile != null)
                    {
                        clickedX = hitTile.x;
                        clickedY = hitTile.y;
                    }

                    if (clickedX != -1 && clickedY != -1)
                    {
                        Tile targetTile = GridManager.Instance.GetTile(clickedX, clickedY);
                        if (targetTile != null && highlightedTiles.Contains(targetTile))
                        {
                            selectedPawn.ExecuteActionServerRpc(clickedX, clickedY);
                            ClearHighlights();
                            selectedPawn = null;
                        }
                    }
                }

            }

        }

    }
    private void HandleHover()

    {

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        RaycastHit hit;



        if (Physics.Raycast(ray, out hit, 100f))

        {

            GameObject currentHitObject = hit.collider.gameObject;



            if (currentHitObject != lastHoveredObject)

            {

                lastHoveredObject = currentHitObject;



                int targetX = -1;

                int targetY = -1;



                Pawn hitPawn = currentHitObject.GetComponent<Pawn>();

                if (hitPawn != null)

                {

                    targetX = hitPawn.gridX;

                    targetY = hitPawn.gridY;

                }



                BuildingStats hitBuilding = currentHitObject.GetComponent<BuildingStats>();

                if (hitBuilding != null)

                {

                    targetX = Mathf.RoundToInt(currentHitObject.transform.position.x);

                    targetY = Mathf.RoundToInt(currentHitObject.transform.position.z);

                }



                if (targetX != -1 && targetY != -1)

                {

                    Tile targetTile = GridManager.Instance.GetTile(targetX, targetY);



                    if (targetTile != null)

                    {

                        string finalInfo = "";



                        if (targetTile.hostedBuilding != null)
                        {
                            finalInfo += $"<b>{targetTile.hostedBuilding.buildingType.ToString().ToUpper()}</b>\n";

                            if (targetTile.hostedBuilding.isOccupied.Value)
                            {
                                finalInfo += $"<color=yellow>Sahibi: Oyuncu {targetTile.hostedBuilding.occupierOwnerId.Value}</color>\n";
                            }

                            finalInfo += $"Üretim: {targetTile.hostedBuilding.resourceType} (+{targetTile.hostedBuilding.yieldAmount})\n";
                        }



                        if (targetTile.hostedBuilding != null && targetTile.residentPawn != null)

                        {

                            finalInfo += "---------------------\n";

                        }



                        if (targetTile.residentPawn != null)

                        {

                            Pawn p = targetTile.residentPawn;

                            finalInfo += $"<b>BİRİM (Oyuncu {p.ownerClientId.Value})</b>\n";

                            finalInfo += $"Saldırı: {p.attackPower.Value} | Savunma: {p.defensePower.Value}\n";

                            finalInfo += $"AP: {p.currentActionPoints.Value}/{p.maxActionPoints.Value}";

                        }



                        if (!string.IsNullOrEmpty(finalInfo))

                        {

                            UIManager.Instance.ShowInfo(finalInfo);

                            return;

                        }

                    }

                }

                UIManager.Instance.HideInfo();

            }

        }

        else

        {

            if (lastHoveredObject != null)

            {

                lastHoveredObject = null;

                UIManager.Instance.HideInfo();

            }

        }

    }



    private void TrySelectPawn()

    {

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        RaycastHit hit;



        if (Physics.Raycast(ray, out hit, 100f))

        {

            ClearHighlights();



            Pawn hitPawn = hit.collider.GetComponent<Pawn>();



            if (hitPawn != null && hitPawn.ownerClientId.Value == OwnerClientId)

            {

                selectedPawn = hitPawn;

                Debug.Log($"Piyon Seçildi: {selectedPawn.name}. Gidebileceği yerler hesaplanıyor...");



                int realX = Mathf.RoundToInt(selectedPawn.transform.position.x);

                int realY = Mathf.RoundToInt(selectedPawn.transform.position.z);

                highlightedTiles = GridManager.Instance.GetReachableTiles(realX, realY, selectedPawn.currentActionPoints.Value, OwnerClientId);



                foreach (Tile t in highlightedTiles)

                {

                    t.ToggleHighlight(true);

                }

            }

            else

            {

                selectedPawn = null;

                Debug.Log("Seçim iptal edildi.");

            }

        }

    }

    private void ClearHighlights()

    {

        foreach (Tile t in highlightedTiles)

        {

            if (t != null) t.ToggleHighlight(false);

        }

        highlightedTiles.Clear();

    }
}