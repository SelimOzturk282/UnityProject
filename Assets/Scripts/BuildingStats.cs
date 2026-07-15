using Mono.Cecil;
using ProjeAdin.Core;
using Unity.Netcode;
using UnityEngine;

public class BuildingStats : NetworkBehaviour
{
    [Header("Bina Kimliği")]
    public BuildingType buildingType;

    [Header("Üretim Özellikleri")]
    public ResourceType resourceType;
    public int yieldAmount;

    [Header("İşgal Durumu (Ağda Senkronize)")]
    public NetworkVariable<bool> isOccupied = new NetworkVariable<bool>(false);
    public NetworkVariable<ulong> occupierOwnerId = new NetworkVariable<ulong>(999); // 999 = Kimse

    private Renderer r;
    private Color originalColor;

    private void Awake()
    {
        // İleride kendi modellerini koyduğunda sorun çıkmasın diye çocuk objelerdeki Renderer'ı buluyoruz
        r = GetComponentInChildren<Renderer>();
        if (r != null) originalColor = r.material.color;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        int gridX = Mathf.RoundToInt(transform.position.x);
        int gridY = Mathf.RoundToInt(transform.position.z);
        Tile myTile = GridManager.Instance.GetTile(gridX, gridY);

        if (myTile != null)
        {
            myTile.hostedBuilding = this;
            myTile.currentBuilding = this.buildingType;
        }

        isOccupied.OnValueChanged += OnOccupationChanged;
    }

    public override void OnNetworkDespawn()
    {
        isOccupied.OnValueChanged -= OnOccupationChanged;
    }

    private void OnOccupationChanged(bool previous, bool current)
    {
        if (r == null) return;

        if (current)
        {
            r.material.color = Color.yellow;
        }
        else
        {
            r.material.color = originalColor;
        }
    }

    public void UpdateOccupation(bool status, ulong clientId)
    {
        if (!IsServer) return;

        isOccupied.Value = status;
        occupierOwnerId.Value = status ? clientId : 999;

        if (status)
            Debug.Log($"Sunucu: {buildingType} binası Oyuncu {clientId} tarafından ele geçirildi! (+{yieldAmount} {resourceType})");
        else
            Debug.Log($"Sunucu: {buildingType} binası terk edildi. Üretim durdu.");
    }
}